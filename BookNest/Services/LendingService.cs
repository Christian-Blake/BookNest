using System.Data;
using BookNest.Data;
using BookNest.Models;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Services;

public record LendingResult(bool Success, string Message);

public interface ILendingService
{
    Task<LendingResult> BorrowAsync(string userId, int bookId);
    Task<LendingResult> IssueAsync(string memberEmail, string barcode);
    Task<LendingResult> RenewAsync(string userId, int loanId);
    Task<LendingResult> ReturnAsync(int loanId);
    Task<LendingResult> ReserveAsync(string userId, int bookId);
    Task<LendingResult> CancelReservationAsync(string userId, int reservationId);
}

/// <summary>
/// All lending rules live here, not in controllers (service layer, per the maintainability requirement).
/// Borrow and return run in Serializable transactions so a copy can never be loaned twice.
/// </summary>
public class LendingService : ILendingService
{
    private readonly ApplicationDbContext _db;

    public LendingService(ApplicationDbContext db) => _db = db;

    private static LendingResult Fail(string message) => new(false, message);
    private static LendingResult Ok(string message) => new(true, message);

    public async Task<LendingResult> BorrowAsync(string userId, int bookId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var result = await CreateLoanAsync(userId, bookId, null);
        if (result.Success) await tx.CommitAsync();
        return result;
    }

    /// <summary>Librarian desk: lend a specific copy (by barcode) to a member (by email).</summary>
    public async Task<LendingResult> IssueAsync(string memberEmail, string barcode)
    {
        memberEmail = (memberEmail ?? string.Empty).Trim();
        barcode = (barcode ?? string.Empty).Trim();
        if (memberEmail.Length == 0 || barcode.Length == 0)
            return Fail("Enter both the member's email and the copy's barcode.");

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var normalized = memberEmail.ToUpperInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized);
        if (user == null) return Fail($"No member found with email {memberEmail}.");

        var copy = await _db.Copies.FirstOrDefaultAsync(c => c.Barcode == barcode);
        if (copy == null) return Fail($"No copy found with barcode {barcode}.");
        if (copy.Status != CopyStatus.Available) return Fail("That copy is not on the shelf (it is on loan or marked lost).");

        var result = await CreateLoanAsync(user.Id, copy.BookId, barcode);
        if (result.Success) await tx.CommitAsync();
        return result;
    }

    private async Task<LendingResult> CreateLoanAsync(string userId, int bookId, string? barcode)
    {
        var today = DateTime.Today;

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Fail("Member not found.");
        if (user.IsSuspended) return Fail("This account is suspended. Please see a librarian.");

        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null) return Fail("Book not found.");

        var activeLoans = await _db.Loans.CountAsync(l => l.UserId == userId && l.ReturnedOn == null);
        if (activeLoans >= LendingRules.MaxActiveLoans)
            return Fail($"The limit is {LendingRules.MaxActiveLoans} books on loan at once.");

        if (await _db.Loans.AnyAsync(l => l.UserId == userId && l.ReturnedOn == null && l.DueOn < today))
            return Fail("Overdue books must be returned before borrowing more.");

        if (await _db.Loans.AnyAsync(l => l.UserId == userId && l.ReturnedOn == null && l.Copy!.BookId == bookId))
            return Fail("You already have a copy of this book on loan.");

        var availableQuery = _db.Copies.Where(c => c.BookId == bookId && c.Status == CopyStatus.Available);
        var availableCount = await availableQuery.CountAsync();

        // Copies being held for other members who reserved the book cannot be taken.
        var heldForOthers = await _db.Reservations.CountAsync(r =>
            r.BookId == bookId && r.ReadyOn != null && r.FulfilledOn == null && r.UserId != userId);
        if (availableCount - heldForOthers <= 0)
        {
            return Fail(availableCount == 0
                ? "No copy is on the shelf right now. You can reserve it."
                : "The copies on the shelf are being held for members who reserved them.");
        }

        if (barcode != null) availableQuery = availableQuery.Where(c => c.Barcode == barcode);
        var copy = await availableQuery.OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (copy == null) return Fail("That copy is not available.");

        copy.Status = CopyStatus.OnLoan;
        var due = today.AddDays(LendingRules.LoanDays);
        _db.Loans.Add(new Loan { CopyId = copy.Id, UserId = userId, LoanedOn = today, DueOn = due });

        var myReservation = await _db.Reservations.FirstOrDefaultAsync(r =>
            r.BookId == bookId && r.UserId == userId && r.FulfilledOn == null);
        if (myReservation != null) myReservation.FulfilledOn = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok($"\"{book.Title}\" is on loan until {due:d MMM yyyy}.");
    }

    public async Task<LendingResult> RenewAsync(string userId, int loanId)
    {
        var loan = await _db.Loans.Include(l => l.Copy).ThenInclude(c => c!.Book)
            .FirstOrDefaultAsync(l => l.Id == loanId && l.UserId == userId);
        if (loan == null) return Fail("Loan not found.");
        if (loan.ReturnedOn != null) return Fail("That book has already been returned.");
        if (loan.Renewed) return Fail("A loan can only be renewed once.");
        if (loan.IsOverdue) return Fail("Overdue books cannot be renewed. Please return it.");

        var bookId = loan.Copy!.BookId;
        var someoneWaiting = await _db.Reservations.AnyAsync(r =>
            r.BookId == bookId && r.FulfilledOn == null && r.UserId != userId);
        if (someoneWaiting) return Fail("Another member has reserved this book, so it cannot be renewed.");

        loan.DueOn = loan.DueOn.AddDays(LendingRules.LoanDays);
        loan.Renewed = true;
        await _db.SaveChangesAsync();
        return Ok($"Renewed. \"{loan.Copy.Book!.Title}\" is now due {loan.DueOn:d MMM yyyy}.");
    }

    public async Task<LendingResult> ReturnAsync(int loanId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var loan = await _db.Loans.Include(l => l.Copy).ThenInclude(c => c!.Book)
            .FirstOrDefaultAsync(l => l.Id == loanId);
        if (loan == null) return Fail("Loan not found.");
        if (loan.ReturnedOn != null) return Fail("That loan was already returned.");

        loan.ReturnedOn = DateTime.Today;
        loan.Copy!.Status = CopyStatus.Available;

        // Hold the copy for the member who has waited longest.
        var bookId = loan.Copy.BookId;
        var next = await _db.Reservations
            .Where(r => r.BookId == bookId && r.ReadyOn == null && r.FulfilledOn == null)
            .OrderBy(r => r.ReservedOn)
            .FirstOrDefaultAsync();
        if (next != null) next.ReadyOn = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var message = $"\"{loan.Copy.Book!.Title}\" returned.";
        if (loan.LateFee > 0) message += $" Late fee: ${loan.LateFee:0.00} ({loan.DaysOverdue} days).";
        if (next != null) message += " A reservation is waiting, so the copy is being held.";
        return Ok(message);
    }

    public async Task<LendingResult> ReserveAsync(string userId, int bookId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return Fail("Member not found.");
        if (user.IsSuspended) return Fail("This account is suspended. Please see a librarian.");

        var book = await _db.Books.Include(b => b.Copies).FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null) return Fail("Book not found.");
        if (book.AvailableCopies > 0) return Fail("A copy is on the shelf, so you can borrow it instead.");

        if (await _db.Loans.AnyAsync(l => l.UserId == userId && l.ReturnedOn == null && l.Copy!.BookId == bookId))
            return Fail("You already have this book on loan.");
        if (await _db.Reservations.AnyAsync(r => r.UserId == userId && r.BookId == bookId && r.FulfilledOn == null))
            return Fail("You have already reserved this book.");

        _db.Reservations.Add(new Reservation { BookId = bookId, UserId = userId });
        await _db.SaveChangesAsync();
        return Ok($"Reserved \"{book.Title}\". It will be held for you when it is returned.");
    }

    public async Task<LendingResult> CancelReservationAsync(string userId, int reservationId)
    {
        var reservation = await _db.Reservations.Include(r => r.Book)
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.UserId == userId && r.FulfilledOn == null);
        if (reservation == null) return Fail("Reservation not found.");

        var wasReady = reservation.ReadyOn != null;
        var bookId = reservation.BookId;
        var title = reservation.Book?.Title ?? "the book";
        _db.Reservations.Remove(reservation);

        // If a held copy is released, pass it to the next member in line.
        if (wasReady)
        {
            var next = await _db.Reservations
                .Where(r => r.BookId == bookId && r.ReadyOn == null && r.FulfilledOn == null && r.Id != reservationId)
                .OrderBy(r => r.ReservedOn)
                .FirstOrDefaultAsync();
            if (next != null) next.ReadyOn = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return Ok($"Reservation for \"{title}\" cancelled.");
    }
}
