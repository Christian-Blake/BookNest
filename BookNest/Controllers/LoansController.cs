using BookNest.Models;
using BookNest.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookNest.Controllers;

[Authorize(Roles = $"{Roles.Member},{Roles.Librarian}")]
public class LoansController : AppController
{
    private readonly ILendingService _lending;
    private readonly UserManager<ApplicationUser> _users;

    public LoansController(ILendingService lending, UserManager<ApplicationUser> users)
    {
        _lending = lending;
        _users = users;
    }

    // User story M2: borrow an available book.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Borrow(int bookId)
    {
        Flash(await _lending.BorrowAsync(_users.GetUserId(User)!, bookId));
        return RedirectToAction("Details", "Books", new { id = bookId });
    }

    // User story M5: renew once.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Renew(int id)
    {
        Flash(await _lending.RenewAsync(_users.GetUserId(User)!, id));
        return RedirectToAction("Index", "Member");
    }
}
