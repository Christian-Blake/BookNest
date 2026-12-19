using BookNest.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Data;

public static class DbSeeder
{
    // Demo accounts are created ONLY in the Development environment.
    private const string DemoPassword = "BookNest!2026";
    public const string DemoLibrarianEmail = "librarian@booknest.local";
    public const string DemoMemberEmail = "member@booknest.local";
    public const string DemoLateMemberEmail = "alex@booknest.local";

    /// <summary>
    /// Demo accounts are created in Development, or anywhere when the setting Seed:DemoData is true
    /// (used for the course demo site). A real librarian account can be created from the settings
    /// Seed:LibrarianEmail and Seed:LibrarianPassword, so no password is stored in the code.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, bool isDevelopment)
    {
        var createDemoAccounts = isDevelopment || config.GetValue<bool>("Seed:DemoData");
        var db = services.GetRequiredService<ApplicationDbContext>();

        // Use migrations once you have added them (dotnet ef migrations add Initial);
        // until then create the schema straight from the model.
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        ApplicationUser? member = null;
        ApplicationUser? lateMember = null;
        var adminEmail = config["Seed:LibrarianEmail"];
        var adminPassword = config["Seed:LibrarianPassword"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            await EnsureUserAsync(services, adminEmail, "Librarian", Roles.Librarian, adminPassword);
        }

        if (createDemoAccounts)
        {
            await EnsureUserAsync(services, DemoLibrarianEmail, "Demo Librarian", Roles.Librarian);
            member = await EnsureUserAsync(services, DemoMemberEmail, "Demo Member", Roles.Member);
            lateMember = await EnsureUserAsync(services, DemoLateMemberEmail, "Alex Rivera", Roles.Member);
        }

        if (!await db.Books.AnyAsync())
        {
            var books = new[]
            {
                NewBook("9780141439518", "Pride and Prejudice", "Jane Austen", "Classic", 1813, 2,
                    "Elizabeth Bennet navigates manners, money and misjudgement in Regency England."),
                NewBook("9780141439471", "Frankenstein", "Mary Shelley", "Gothic", 1818, 1,
                    "A young scientist builds a living creature and cannot face what he has made."),
                NewBook("9780141439846", "Dracula", "Bram Stoker", "Gothic", 1897, 2,
                    "A solicitor's trip to Transylvania sets a centuries-old count loose on London."),
                NewBook("9780141441146", "Jane Eyre", "Charlotte Bronte", "Classic", 1847, 1,
                    "An orphaned governess finds love and a secret at Thornfield Hall."),
                NewBook("9780547928227", "The Hobbit", "J.R.R. Tolkien", "Fantasy", 1937, 3,
                    "Bilbo Baggins is swept into a dragon-hunting expedition he never planned."),
                NewBook("9780441172719", "Dune", "Frank Herbert", "Science fiction", 1965, 2,
                    "A noble family takes charge of the desert planet that produces the galaxy's most valuable resource."),
                NewBook("9780451524935", "1984", "George Orwell", "Dystopia", 1949, 2,
                    "Winston Smith tries to think freely under total surveillance."),
                NewBook("9780147514011", "Little Women", "Louisa May Alcott", "Classic", 1868, 2,
                    "Four sisters grow up in Civil War-era New England.")
            };
            db.Books.AddRange(books);
            await db.SaveChangesAsync();

            // One demo loan so the member and librarian screens have something to show.
            if (member != null)
            {
                var copy = books[0].Copies.First();
                copy.Status = CopyStatus.OnLoan;
                db.Loans.Add(new Loan
                {
                    CopyId = copy.Id,
                    UserId = member.Id,
                    LoanedOn = DateTime.Today.AddDays(-10),
                    DueOn = DateTime.Today.AddDays(4)
                });

                // Review from the member for the book they currently have.
                db.Reviews.Add(new Review
                {
                    BookId = books[0].Id,
                    UserId = member.Id,
                    Rating = 5,
                    Comment = "Sharp, funny and still readable two hundred years on."
                });
            }

            // A different member holds an overdue loan, so the librarian dashboard has something to show
            // while the demo member can still borrow.
            if (lateMember != null)
            {
                var overdueCopy = books[4].Copies.First();
                overdueCopy.Status = CopyStatus.OnLoan;
                db.Loans.Add(new Loan
                {
                    CopyId = overdueCopy.Id,
                    UserId = lateMember.Id,
                    LoanedOn = DateTime.Today.AddDays(-20),
                    DueOn = DateTime.Today.AddDays(-6)
                });
            }

            if (member != null || lateMember != null)
            {
                await db.SaveChangesAsync();
            }
        }
    }

    private static Book NewBook(string isbn, string title, string author, string genre, int year, int copies, string description)
    {
        var book = new Book
        {
            Isbn = isbn,
            Title = title,
            Author = author,
            Genre = genre,
            PublishedYear = year,
            Description = description,
            CoverUrl = $"https://covers.openlibrary.org/b/isbn/{isbn}-M.jpg"
        };
        for (var i = 1; i <= copies; i++)
            book.Copies.Add(new Copy { Barcode = $"{isbn}-{i}" });
        return book;
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        IServiceProvider services, string email, string name, string role, string password = DemoPassword)
    {
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = name
            };
            await users.CreateAsync(user, password);
            await users.AddToRoleAsync(user, role);
        }
        return user;
    }
}
