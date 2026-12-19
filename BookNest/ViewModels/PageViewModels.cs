using System.ComponentModel.DataAnnotations;
using BookNest.Models;

namespace BookNest.ViewModels;

public class HomeViewModel
{
    public List<Book> Recent { get; set; } = new();
    public int TitleCount { get; set; }
    public int AvailableCopies { get; set; }
    public DateTime DueDate { get; set; }
}

public class BookListViewModel
{
    public List<Book> Books { get; set; } = new();
    public List<string> Genres { get; set; } = new();
    public string? Query { get; set; }
    public string? Genre { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalResults { get; set; }
}

public class BookDetailsViewModel
{
    public Book Book { get; set; } = new();
    public bool HasActiveLoan { get; set; }
    public Reservation? MyReservation { get; set; }
    public bool CanReview { get; set; }
    public Review? MyReview { get; set; }
    public double AverageRating { get; set; }
}

public class MemberHomeViewModel
{
    public List<Loan> Current { get; set; } = new();
    public List<Reservation> Reservations { get; set; } = new();
    public List<Loan> History { get; set; } = new();
    public decimal FeesOwed => Current.Sum(l => l.LateFee);
}

public class ProfileViewModel
{
    [Required, StringLength(80), Display(Name = "Your name")]
    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password), Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password), Display(Name = "Confirm new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "The two passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class PopularTitle
{
    public string Title { get; set; } = string.Empty;
    public int Loans { get; set; }
}

public class LibrarianDashboardViewModel
{
    public int Titles { get; set; }
    public int Copies { get; set; }
    public int ActiveLoans { get; set; }
    public int Members { get; set; }
    public List<Loan> Overdue { get; set; } = new();
    public List<PopularTitle> Popular { get; set; } = new();
}

public class MemberRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsLibrarian { get; set; }
    public bool IsSuspended { get; set; }
    public bool IsSelf { get; set; }
    public int ActiveLoans { get; set; }
}
