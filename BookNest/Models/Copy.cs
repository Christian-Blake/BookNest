using System.ComponentModel.DataAnnotations;

namespace BookNest.Models;

public enum CopyStatus { Available, OnLoan, Lost }

/// <summary>One physical copy of a book. A book can have many copies.</summary>
public class Copy
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public Book? Book { get; set; }

    [Required, StringLength(40)]
    public string Barcode { get; set; } = string.Empty;

    public CopyStatus Status { get; set; } = CopyStatus.Available;

    public List<Loan> Loans { get; set; } = new();
}
