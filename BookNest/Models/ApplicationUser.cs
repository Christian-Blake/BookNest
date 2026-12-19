using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BookNest.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(80)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Librarians can suspend a member (user story L4).</summary>
    public bool IsSuspended { get; set; }
}
