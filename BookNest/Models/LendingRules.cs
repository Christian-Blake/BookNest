namespace BookNest.Models;

/// <summary>Library policy in one place so views, services and tests agree.</summary>
public static class LendingRules
{
    public const int LoanDays = 14;
    public const int MaxActiveLoans = 5;
    public const decimal LateFeePerDay = 0.25m;
}
