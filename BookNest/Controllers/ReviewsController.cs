using BookNest.Data;
using BookNest.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Controllers;

[Authorize(Roles = $"{Roles.Member},{Roles.Librarian}")]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public ReviewsController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    // User story M6: rate and review a book you have borrowed. One review per member per book.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int bookId, int rating, string? comment)
    {
        var userId = _users.GetUserId(User)!;

        if (rating < 1 || rating > 5)
        {
            TempData["Error"] = "Choose a rating from 1 to 5.";
            return RedirectToAction("Details", "Books", new { id = bookId });
        }

        var hasBorrowed = await _db.Loans.AnyAsync(l => l.UserId == userId && l.Copy!.BookId == bookId);
        if (!hasBorrowed)
        {
            TempData["Error"] = "You can review a book once you have borrowed it.";
            return RedirectToAction("Details", "Books", new { id = bookId });
        }

        comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (comment != null && comment.Length > 1000) comment = comment[..1000];

        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.UserId == userId && r.BookId == bookId);
        if (review == null)
        {
            _db.Reviews.Add(new Review { BookId = bookId, UserId = userId, Rating = rating, Comment = comment });
        }
        else
        {
            review.Rating = rating;
            review.Comment = comment;
            review.CreatedOn = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thanks, your review is saved.";
        return RedirectToAction("Details", "Books", new { id = bookId });
    }

    // Delete: the author can remove their own review; a librarian can remove any (moderation).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id);
        if (review == null) return NotFound();

        var userId = _users.GetUserId(User);
        if (review.UserId != userId && !User.IsInRole(Roles.Librarian)) return Forbid();

        var bookId = review.BookId;
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Review deleted.";
        return RedirectToAction("Details", "Books", new { id = bookId });
    }
}
