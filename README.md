# BookNest: Community Library Lending System

A dynamic ASP.NET Core MVC web application for small libraries: members browse and borrow books, librarians run the desk.
Built with **ASP.NET Core MVC (.NET 8), Entity Framework Core, SQL Server and ASP.NET Core Identity**, with book data pulled from the **Open Library public API**.


- **Live site:** not deployed. Run it locally (see below); Azure steps are in `docs/DEPLOYMENT.md`
- **Repository:** https://github.com/Christian-Blake/BookNest
- **Demo logins (when running locally):** `librarian@booknest.local` or `member@booknest.local`, password `BookNest!2026`

## Features

| Who | What they can do |
| --- | --- |
| Visitor (not logged in) | Browse and search the catalogue (paged, genre filter), see availability and reviews, register, log in |
| Member | Borrow (14 days, max 5), reserve, renew once, see due dates and late fees, write and delete reviews, edit profile, change password |
| Librarian | Dashboard (overdue, most borrowed), lending desk (issue and return), manage members (suspend, promote), add / edit / delete books and copies, export CSV |

### CRUD map

| Data | Create | Retrieve | Update | Delete |
| --- | --- | --- | --- | --- |
| Books | Add a book (can be filled from Open Library) | Browse, search, details | Edit book, add copies | Delete book (blocked if it has loan history) |
| Loans | Borrow, or librarian issues at the desk | My loans, desk, dashboard | Renew, record return | Kept as history by design |
| Reservations | Reserve a book that is out | My loans | Becomes "ready" when a copy is returned | Cancel reservation |
| Reviews | Rate and review a book | Book details page | Edit your review | Delete your review (librarians can delete any) |
| Accounts | Register | Librarian > Members | Profile, password, suspend, role | Not implemented |

### Third-party web service
`Services/OpenLibraryService.cs` calls the free Open Library Books API. On **Add a book**, enter an ISBN and press *Look up on Open Library* to fill in title, author, year, genre and cover. If the API is down the form still works by hand. Book covers on the site are also loaded from Open Library.

### Responsive design
Bootstrap 5 grid and navbar plus custom CSS with breakpoints at 767px and 575px. The menu collapses on phones, tables scroll inside their own container, and the hero, book grid and forms reflow. Test with the browser's device toolbar (F12, then Ctrl+Shift+M).

## Run it locally

1. Install **Visual Studio 2022 or newer** (ASP.NET and web development workload, which includes LocalDB) and the **.NET 8 SDK**.
2. Open `BookNest.sln` and press **F5**. NuGet packages restore automatically (internet needed the first time).
3. The database is created and seeded on first run.

Demo accounts exist only in Development, or when the setting `Seed:DemoData` is `true`:

| Role | Email | Password |
| --- | --- | --- |
| Librarian | librarian@booknest.local | BookNest!2026 |
| Member | member@booknest.local | BookNest!2026 |
| Member with an overdue loan | alex@booknest.local | BookNest!2026 |

**Troubleshooting:** if the app closes immediately with "You must install or update .NET", install both the **.NET 8 Runtime** and the **ASP.NET Core 8 Runtime** (x64) from dotnet.microsoft.com/download/dotnet/8.0, then restart Visual Studio. Run `dotnet --list-runtimes` to confirm that `Microsoft.NETCore.App 8.0.x` and `Microsoft.AspNetCore.App 8.0.x` are listed.

## Deploy

See [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) for step-by-step Azure App Service + Azure SQL instructions.

## Five-minute tour
1. As a visitor, search "dune", open it, and see **Log in to borrow**.
2. Log in as the member. Borrow *Dune*, open **My loans**, renew it. Open *Pride and Prejudice* and edit, then delete, the review.
3. Log in as the librarian. On **Desk**, issue `9780141439471-1` (the only copy of *Frankenstein*) to `alex@booknest.local`.
4. Back as the member, open *Frankenstein* and press **Reserve this book**.
5. As the librarian, record the return of *Frankenstein*. The member's **My loans** now shows the reservation as ready.
6. On the dashboard, see Alex's overdue loan and late fee. On **Members**, suspend Alex.
7. **Add a book** with ISBN `9780743273565`, use the Open Library lookup, save, then edit it and delete it.

## Project layout
```
BookNest/
  Controllers/   Home, Books, Account, Member, Loans, Reservations, Reviews, Librarian
  Models/        Book, Copy, Loan, Reservation, Review, ApplicationUser, Roles, LendingRules
  ViewModels/    Login/Register, profile, page view models
  Data/          ApplicationDbContext, DbSeeder
  Services/      LendingService (business rules, transactions), OpenLibraryService (public API)
  Views/         Razor views and shared partials
  wwwroot/css/   site.css
docs/            Deployment guide
```

## Design notes
- **Business rules live in `LendingService`**, not in controllers. Borrow and return run in Serializable transactions so a copy is never lent twice.
- **Security:** hashed passwords, anti-forgery tokens on every POST, role-based `[Authorize]`, account lockout, suspended accounts blocked at login, CSV export guards against spreadsheet formula injection.
- **Known limits:** no CSV import, no cover upload, no email notifications, no automated tests, and the schema is created with `EnsureCreated` rather than EF migrations.
