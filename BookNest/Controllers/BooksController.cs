using System.Text;
using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Controllers;

public class BooksController : Controller
{
    private const int PageSize = 12;
    private readonly ApplicationDbContext _db;
    private readonly IOpenLibraryService _openLibrary;
    private readonly UserManager<ApplicationUser> _users;

    public BooksController(ApplicationDbContext db, IOpenLibraryService openLibrary, UserManager<ApplicationUser> users)
    {
        _db = db;
        _openLibrary = openLibrary;
        _users = users;
    }

    // Browse and search: open to visitors (user stories V1, V2).
    public async Task<IActionResult> Index(string? q, string? genre, int page = 1)
    {
        var query = _db.Books.Include(b => b.Copies).AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(b => b.Title.Contains(q) || b.Author.Contains(q) || b.Isbn.Contains(q));
        }
        if (!string.IsNullOrWhiteSpace(genre))
        {
            query = query.Where(b => b.Genre == genre);
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var vm = new BookListViewModel
        {
            Books = await query.OrderBy(b => b.Title)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Genres = await _db.Books.Where(b => b.Genre != null)
                .Select(b => b.Genre!).Distinct().OrderBy(g => g).ToListAsync(),
            Query = q,
            Genre = genre,
            Page = page,
            TotalPages = totalPages,
            TotalResults = total
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var book = await _db.Books
            .Include(b => b.Copies)
            .Include(b => b.Reviews).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (book == null) return NotFound();

        var vm = new BookDetailsViewModel
        {
            Book = book,
            AverageRating = book.Reviews.Any() ? book.Reviews.Average(r => r.Rating) : 0
        };

        // Extra state only for signed-in users, so the page shows the right buttons.
        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = _users.GetUserId(User);
            vm.HasActiveLoan = await _db.Loans.AnyAsync(l =>
                l.UserId == userId && l.ReturnedOn == null && l.Copy!.BookId == id);
            vm.MyReservation = await _db.Reservations.FirstOrDefaultAsync(r =>
                r.UserId == userId && r.BookId == id && r.FulfilledOn == null);
            vm.CanReview = await _db.Loans.AnyAsync(l => l.UserId == userId && l.Copy!.BookId == id);
            vm.MyReview = book.Reviews.FirstOrDefault(r => r.UserId == userId);
        }
        return View(vm);
    }

    // Add a book: librarians only (user story L1).
    [Authorize(Roles = Roles.Librarian)]
    public IActionResult Create()
    {
        ViewBag.Copies = 1;
        return View(new Book());
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Librarian)]
    public async Task<IActionResult> Create(
        [Bind("Isbn,Title,Author,Genre,Description,CoverUrl,PublishedYear")] Book book,
        int copies = 1,
        string? submitAction = null)
    {
        book.Isbn = (book.Isbn ?? string.Empty).Replace("-", "").Replace(" ", "");
        ViewBag.Copies = copies;

        // "Look up on Open Library" button: fill the form from the public API.
        if (submitAction == "lookup")
        {
            ModelState.Clear();
            if (string.IsNullOrWhiteSpace(book.Isbn))
            {
                ModelState.AddModelError(nameof(book.Isbn), "Enter an ISBN first.");
                return View(book);
            }

            var found = await _openLibrary.LookupByIsbnAsync(book.Isbn);
            if (found == null)
            {
                ViewBag.LookupOk = false;
                ViewBag.LookupMessage = "Open Library did not return that book, or it could not be reached. You can fill in the details by hand.";
                return View(book);
            }

            book.Title = found.Title;
            book.Author = found.Author;
            book.CoverUrl = found.CoverUrl;
            book.PublishedYear = found.PublishedYear;
            book.Genre = found.Genre;
            ViewBag.LookupOk = true;
            ViewBag.LookupMessage = "Details loaded from Open Library. Check them, then save.";
            return View(book);
        }

        if (await _db.Books.AnyAsync(b => b.Isbn == book.Isbn))
        {
            ModelState.AddModelError(nameof(book.Isbn), "A book with this ISBN is already in the catalogue.");
        }
        if (!ModelState.IsValid) return View(book);

        copies = Math.Clamp(copies, 1, 20);
        for (var i = 1; i <= copies; i++)
        {
            book.Copies.Add(new Copy { Barcode = $"{book.Isbn}-{i}" });
        }
        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{book.Title}\" was added with {copies} cop{(copies == 1 ? "y" : "ies")}.";
        return RedirectToAction(nameof(Details), new { id = book.Id });
    }

    // User story L2: edit a book and add copies.
    [Authorize(Roles = Roles.Librarian)]
    public async Task<IActionResult> Edit(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null) return NotFound();
        return View(book);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Librarian)]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Isbn,Title,Author,Genre,Description,CoverUrl,PublishedYear")] Book book,
        int addCopies = 0)
    {
        if (id != book.Id) return BadRequest();
        book.Isbn = (book.Isbn ?? string.Empty).Replace("-", "").Replace(" ", "");

        if (await _db.Books.AnyAsync(b => b.Isbn == book.Isbn && b.Id != id))
            ModelState.AddModelError(nameof(book.Isbn), "Another book already uses this ISBN.");
        if (!ModelState.IsValid) return View(book);

        var existing = await _db.Books.Include(b => b.Copies).FirstOrDefaultAsync(b => b.Id == id);
        if (existing == null) return NotFound();

        existing.Isbn = book.Isbn;
        existing.Title = book.Title;
        existing.Author = book.Author;
        existing.Genre = book.Genre;
        existing.Description = book.Description;
        existing.CoverUrl = book.CoverUrl;
        existing.PublishedYear = book.PublishedYear;

        addCopies = Math.Clamp(addCopies, 0, 20);
        var next = existing.Copies.Count + 1;
        for (var i = 0; i < addCopies; i++)
        {
            string barcode;
            do { barcode = $"{existing.Isbn}-{next++}"; }
            while (await _db.Copies.AnyAsync(c => c.Barcode == barcode));
            existing.Copies.Add(new Copy { Barcode = barcode });
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Book updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roles.Librarian)]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.Include(b => b.Copies).FirstOrDefaultAsync(b => b.Id == id);
        if (book == null) return NotFound();
        ViewBag.HasLoanHistory = await _db.Loans.AnyAsync(l => l.Copy!.BookId == id);
        return View(book);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roles.Librarian)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null) return NotFound();

        // Loan history is kept, so a book that has ever been lent cannot be deleted.
        if (await _db.Loans.AnyAsync(l => l.Copy!.BookId == id))
        {
            TempData["Error"] = "This book has loan history and cannot be deleted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"\"{book.Title}\" was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // Part of user story L5: export the catalogue as CSV (import comes in the next milestone).
    [Authorize(Roles = Roles.Librarian)]
    public async Task<IActionResult> ExportCsv()
    {
        var books = await _db.Books.Include(b => b.Copies).OrderBy(b => b.Title).ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Isbn,Title,Author,Genre,PublishedYear,Description,CoverUrl,Copies");
        foreach (var b in books)
        {
            sb.AppendLine(string.Join(",",
                Csv(b.Isbn), Csv(b.Title), Csv(b.Author), Csv(b.Genre), Csv(b.PublishedYear?.ToString()),
                Csv(b.Description), Csv(b.CoverUrl), Csv(b.Copies.Count.ToString())));
        }

        // BOM so Excel opens the file as UTF-8.
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", "booknest-catalogue.csv");
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // Stop spreadsheet formula injection: a cell that starts with = + - @ is shown as text.
        if ("=+-@".Contains(value[0])) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
