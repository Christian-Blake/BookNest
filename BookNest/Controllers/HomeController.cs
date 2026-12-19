using System.Diagnostics;
using BookNest.Data;
using BookNest.Models;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    // Landing page: open to everyone.
    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            Recent = await _db.Books.Include(b => b.Copies)
                .OrderByDescending(b => b.Id).Take(4).ToListAsync(),
            TitleCount = await _db.Books.CountAsync(),
            AvailableCopies = await _db.Copies.CountAsync(c => c.Status == CopyStatus.Available),
            DueDate = DateTime.Today.AddDays(14)
        };
        return View(vm);
    }

    public IActionResult About() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
