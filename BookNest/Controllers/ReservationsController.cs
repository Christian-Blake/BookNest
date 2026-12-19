using BookNest.Models;
using BookNest.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookNest.Controllers;

[Authorize(Roles = $"{Roles.Member},{Roles.Librarian}")]
public class ReservationsController : AppController
{
    private readonly ILendingService _lending;
    private readonly UserManager<ApplicationUser> _users;

    public ReservationsController(ILendingService lending, UserManager<ApplicationUser> users)
    {
        _lending = lending;
        _users = users;
    }

    // User story M3: reserve a book that is on loan.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int bookId)
    {
        Flash(await _lending.ReserveAsync(_users.GetUserId(User)!, bookId));
        return RedirectToAction("Details", "Books", new { id = bookId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        Flash(await _lending.CancelReservationAsync(_users.GetUserId(User)!, id));
        return RedirectToAction("Index", "Member");
    }
}
