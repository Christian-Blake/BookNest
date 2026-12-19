using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookNest.Models;

public class Book
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Isbn { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Author { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Genre { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(500), Display(Name = "Cover image URL")]
    public string? CoverUrl { get; set; }

    [Range(1000, 2100), Display(Name = "Year published")]
    public int? PublishedYear { get; set; }

    public List<Copy> Copies { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();

    /// <summary>Only valid when Copies has been loaded (Include).</summary>
    [NotMapped]
    public int AvailableCopies => Copies.Count(c => c.Status == CopyStatus.Available);
}
