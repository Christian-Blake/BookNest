using System.ComponentModel.DataAnnotations.Schema;

namespace BookNest.Models;

public class Reservation
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public Book? Book { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime ReservedOn { get; set; } = DateTime.UtcNow;

    /// <summary>Set when a copy has been returned and is being held for this member.</summary>
    public DateTime? ReadyOn { get; set; }

    /// <summary>Set when the member borrows the book.</summary>
    public DateTime? FulfilledOn { get; set; }

    [NotMapped]
    public bool IsReady => ReadyOn != null && FulfilledOn == null;
}
