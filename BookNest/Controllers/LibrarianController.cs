using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Controllers;

// Whole controller is librarian-only.
[Authorize(Roles = Roles.Librarian)]
public class LibrarianController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly ILendingService _lending;
    private readonly UserManager<ApplicationUser> _users;

    public LibrarianController(ApplicationDbContext db, ILendingService lending, UserManager<ApplicationUser> users)
    {
        _db = db;
        _lending = lending;
        _users = users;
    }

    // User story L6: dashboard with overdue loans and popular titles.
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var popular = await _db.Loans
            .GroupBy(l => l.Copy!.Book!.Title)
            .Select(g => new { Title = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync();

        var vm = new LibrarianDashboardViewModel
        {
            Titles = await _db.Books.CountAsync(),
            Copies = await _db.Copies.CountAsync(),
            ActiveLoans = await _db.Loans.CountAsync(l => l.ReturnedOn == null),
            Members = await _db.Users.CountAsync(),
            Overdue = await _db.Loans
                .Include(l => l.User)
                .Include(l => l.Copy!).ThenInclude(c => c.Book)
                .Where(l => l.ReturnedOn == null && l.DueOn < today)
                .OrderBy(l => l.DueOn).ToListAsync(),
            Popular = popular.Select(p => new PopularTitle { Title = p.Title, Loans = p.Count }).ToList()
        };
        return View(vm);
    }

    // User story L3: issue loans and record returns at the desk.
    public async Task<IActionResult> Desk()
    {
        var active = await _db.Loans
            .Include(l => l.User)
            .Include(l => l.Copy!).ThenInclude(c => c.Book)
            .Where(l => l.ReturnedOn == null)
            .OrderBy(l => l.DueOn).ToListAsync();
        return View(active);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(string memberEmail, string barcode)
    {
        Flash(await _lending.IssueAsync(memberEmail, barcode));
        return RedirectToAction(nameof(Desk));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        Flash(await _lending.ReturnAsync(id));
        return RedirectToAction(nameof(Desk));
    }

    // User story L4: manage member accounts.
    public async Task<IActionResult> Members()
    {
        var currentId = _users.GetUserId(User);
        var librarianIds = (await _users.GetUsersInRoleAsync(Roles.Librarian)).Select(u => u.Id).ToHashSet();
        var loanCounts = await _db.Loans.Where(l => l.ReturnedOn == null)
            .GroupBy(l => l.UserId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var rows = (await _db.Users.OrderBy(u => u.Email).ToListAsync())
            .Select(u => new MemberRowViewModel
            {
                Id = u.Id,
                Name = string.IsNullOrWhiteSpace(u.DisplayName) ? (u.Email ?? "") : u.DisplayName,
                Email = u.Email ?? string.Empty,
                IsLibrarian = librarianIds.Contains(u.Id),
                IsSuspended = u.IsSuspended,
                IsSelf = u.Id == currentId,
                ActiveLoans = loanCounts.TryGetValue(u.Id, out var n) ? n : 0
            }).ToList();
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleSuspend(string id)
    {
        if (id == _users.GetUserId(User))
        {
            TempData["Error"] = "You cannot suspend your own account.";
            return RedirectToAction(nameof(Members));
        }
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        user.IsSuspended = !user.IsSuspended;
        await _users.UpdateAsync(user);
        TempData["Success"] = user.IsSuspended ? $"{user.Email} is suspended." : $"{user.Email} is active again.";
        return RedirectToAction(nameof(Members));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLibrarian(string id)
    {
        if (id == _users.GetUserId(User))
        {
            TempData["Error"] = "You cannot change your own role.";
            return RedirectToAction(nameof(Members));
        }
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        if (await _users.IsInRoleAsync(user, Roles.Librarian))
        {
            await _users.RemoveFromRoleAsync(user, Roles.Librarian);
            if (!await _users.IsInRoleAsync(user, Roles.Member)) await _users.AddToRoleAsync(user, Roles.Member);
            TempData["Success"] = $"{user.Email} is now a member.";
        }
        else
        {
            await _users.AddToRoleAsync(user, Roles.Librarian);
            TempData["Success"] = $"{user.Email} is now a librarian.";
        }
        return RedirectToAction(nameof(Members));
    }
}
