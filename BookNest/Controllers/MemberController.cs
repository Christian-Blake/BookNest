using BookNest.Data;
using BookNest.Models;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Controllers;

// Logged-in pages. Librarians are allowed too (they can borrow like anyone else).
[Authorize(Roles = $"{Roles.Member},{Roles.Librarian}")]
public class MemberController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;

    public MemberController(ApplicationDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
    {
        _db = db;
        _users = users;
        _signIn = signIn;
    }

    // User story M4: current loans, due dates, fees, reservations and history on one page.
    public async Task<IActionResult> Index()
    {
        var userId = _users.GetUserId(User);

        var vm = new MemberHomeViewModel
        {
            Current = await _db.Loans
                .Include(l => l.Copy!).ThenInclude(c => c.Book)
                .Where(l => l.UserId == userId && l.ReturnedOn == null)
                .OrderBy(l => l.DueOn).ToListAsync(),
            Reservations = await _db.Reservations
                .Include(r => r.Book)
                .Where(r => r.UserId == userId && r.FulfilledOn == null)
                .OrderBy(r => r.ReservedOn).ToListAsync(),
            History = await _db.Loans
                .Include(l => l.Copy!).ThenInclude(c => c.Book)
                .Where(l => l.UserId == userId && l.ReturnedOn != null)
                .OrderByDescending(l => l.ReturnedOn).Take(10).ToListAsync()
        };
        return View(vm);
    }

    // User story M7: edit profile and change password.
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return NotFound();
        return View(new ProfileViewModel { DisplayName = user.DisplayName, Email = user.Email ?? string.Empty });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return NotFound();
        model.Email = user.Email ?? string.Empty;
        if (!ModelState.IsValid) return View(model);

        user.DisplayName = model.DisplayName.Trim();
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }
        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await _users.GetUserAsync(User);
        if (user == null) return NotFound();

        var result = await _users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }
        await _signIn.RefreshSignInAsync(user);
        TempData["Success"] = "Password changed.";
        return RedirectToAction(nameof(Profile));
    }
}
