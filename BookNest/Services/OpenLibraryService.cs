using System.Text.Json;
using System.Text.RegularExpressions;

namespace BookNest.Services;

public record OpenLibraryBook(string Title, string Author, string? CoverUrl, int? PublishedYear, string? Genre);

public interface IOpenLibraryService
{
    /// <summary>Looks a book up by ISBN. Returns null when not found or when the API is unavailable.</summary>
    Task<OpenLibraryBook?> LookupByIsbnAsync(string isbn, CancellationToken ct = default);
}

/// <summary>
/// Wraps the free Open Library public API (https://openlibrary.org/dev/docs/api/books).
/// Failures return null so the librarian can fall back to manual entry (reliability requirement).
/// </summary>
public class OpenLibraryService : IOpenLibraryService
{
    private readonly HttpClient _http;
    private readonly ILogger<OpenLibraryService> _logger;

    public OpenLibraryService(HttpClient http, ILogger<OpenLibraryService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<OpenLibraryBook?> LookupByIsbnAsync(string isbn, CancellationToken ct = default)
    {
        var clean = new string((isbn ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());
        if (clean.Length != 10 && clean.Length != 13) return null;

        try
        {
            var key = $"ISBN:{clean}";
            using var response = await _http.GetAsync($"api/books?bibkeys={key}&format=json&jscmd=data", ct);
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty(key, out var item)) return null;

            var title = item.TryGetProperty("title", out var titleEl) ? titleEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(title)) return null;

            var author = "Unknown";
            if (item.TryGetProperty("authors", out var authors)
                && authors.ValueKind == JsonValueKind.Array
                && authors.GetArrayLength() > 0
                && authors[0].TryGetProperty("name", out var nameEl))
            {
                author = nameEl.GetString() ?? "Unknown";
            }

            string? cover = null;
            if (item.TryGetProperty("cover", out var coverEl) && coverEl.TryGetProperty("medium", out var mediumEl))
                cover = mediumEl.GetString();
            cover ??= $"https://covers.openlibrary.org/b/isbn/{clean}-M.jpg";

            int? year = null;
            if (item.TryGetProperty("publish_date", out var dateEl))
            {
                var match = Regex.Match(dateEl.GetString() ?? string.Empty, @"\d{4}");
                if (match.Success) year = int.Parse(match.Value);
            }

            string? genre = null;
            if (item.TryGetProperty("subjects", out var subjects)
                && subjects.ValueKind == JsonValueKind.Array
                && subjects.GetArrayLength() > 0
                && subjects[0].TryGetProperty("name", out var subjectEl))
            {
                genre = subjectEl.GetString();
                if (genre != null && genre.Length > 60) genre = genre[..60];
            }

            return new OpenLibraryBook(title!, author, cover, year, genre);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Open Library lookup failed for ISBN {Isbn}", clean);
            return null;
        }
    }
}
