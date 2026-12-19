using System.ComponentModel.DataAnnotations.Schema;

namespace BookNest.Models;

public class Loan
{
    public int Id { get; set; }

    public int CopyId { get; set; }
    public Copy? Copy { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime LoanedOn { get; set; } = DateTime.Today;
    public DateTime DueOn { get; set; } = DateTime.Today.AddDays(LendingRules.LoanDays);
    public DateTime? ReturnedOn { get; set; }
    public bool Renewed { get; set; }

    [NotMapped]
    public bool IsOverdue => ReturnedOn == null && DueOn.Date < DateTime.Today;

    /// <summary>Whole days late (as of today, or as of the return date once returned).</summary>
    [NotMapped]
    public int DaysOverdue
    {
        get
        {
            var end = (ReturnedOn ?? DateTime.Today).Date;
            return Math.Max(0, (end - DueOn.Date).Days);
        }
    }

    [NotMapped]
    public decimal LateFee => DaysOverdue * LendingRules.LateFeePerDay;
}
