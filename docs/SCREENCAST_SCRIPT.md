# Screencast script (target 8 to 9 minutes; the limit is 10)

Record with Xbox Game Bar (Windows key + G), OBS Studio, or Zoom's "record to computer". Speak while you click. Zoom the browser to 110% and Visual Studio's text size up so it is readable. Close other tabs and notifications. Open the live site a few minutes earlier so a free-tier host is awake.

Do one practice run. Your first recording rarely needs to be your last, but it should not be your tenth.

## Part 1: Visual Studio and code (about 3.5 minutes)

| Time | Show | Say |
| --- | --- | --- |
| 0:00 | Title: project name, your name, what BookNest is | "BookNest is a lending system for community libraries, built with ASP.NET Core MVC and Entity Framework." |
| 0:30 | Solution Explorer, expand every folder | "Models hold the data, Views are Razor pages, Controllers handle requests. I also have Services for business logic and Data for the database context." |
| 1:00 | **Models**: open `Book.cs`, then `Loan.cs` | Point out data annotations (`[Required]`, `[StringLength]`) and the relationships Book to Copy to Loan. |
| 1:30 | **Data**: `ApplicationDbContext.cs` | "Indexes on title and author for search, unique ISBN, restricted deletes so loan history is kept." Mention `DbSeeder`. |
| 2:00 | **Controllers**: `BooksController.cs` (Index query, Create with the lookup branch, Edit, Delete) | Show `[Authorize(Roles = Roles.Librarian)]` and `[ValidateAntiForgeryToken]`. |
| 2:45 | **Services**: `LendingService.cs`, the Serializable transaction in `BorrowAsync` and the rules in `CreateLoanAsync` | "This is the most complex part. The transaction stops two people borrowing the same copy." |
| 3:15 | **Services**: `OpenLibraryService.cs`; **Views**: `Books/Details.cshtml` and `_BookCard.cshtml`; `Program.cs` (Identity, HttpClient, service registration) | "This is my third-party web service. If it fails it returns null and the form falls back to manual entry." |

## Part 2: Working application (about 5 minutes)

Use the deployed URL for most of this, so the recording also proves the deployment.

| Time | Do | Covers |
| --- | --- | --- |
| 3:45 | As a **visitor**: landing page, search "dune", genre filter, open a book, point to "Log in to borrow" | Retrieve, non-logged-in access |
| 4:15 | **Register** a new account (or log in as the member) | Create (account) |
| 4:30 | Member: **Borrow** a book, go to My loans, **Renew** it, then **reserve** a book that is out | Create loan, Update loan, Create reservation |
| 5:15 | Open a book you borrowed: **save a review**, edit it, then **delete** it | Create, Update, Delete (review) |
| 5:45 | Log in as **librarian**: dashboard, then Desk: **issue** a loan, **record a return** | Retrieve, Create, Update |
| 6:30 | **Add a book**: type ISBN 9780743273565, press *Look up on Open Library*, show the filled form, save | Create, **third-party API** |
| 7:15 | **Edit** that book (change genre, add a copy), then **Delete** it | Update, Delete |
| 7:45 | **Members** page: suspend a member; mention the role difference (member cannot open /Librarian) | Roles, access control |
| 8:15 | **Responsive:** press F12, then Ctrl+Shift+M, switch to a phone size (iPhone / 375px), open the menu, scroll the home page and the catalogue; try a tablet size | Responsive design |
| 8:50 | Close: show the GitHub repo page and the live URL | GitHub, deployment |

## Tips
- Keep a text file with the demo logins and the ISBN open on a second monitor or phone.
- If something fails on camera, say what you expected, fix it, and move on. Do not restart for a small stumble.
- Upload the video as instructed (Canvas upload, or an unlisted YouTube link if the file is too large).
