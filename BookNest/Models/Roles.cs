namespace BookNest.Models;

/// <summary>Role names used by [Authorize(Roles = ...)] and the seeder.</summary>
public static class Roles
{
    public const string Member = "Member";
    public const string Librarian = "Librarian";
    public static readonly string[] All = { Member, Librarian };
}
