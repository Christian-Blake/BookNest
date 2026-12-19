# BookNest: Part 3 Project Update

Use this as your talking points for the start of class. Edit the "challenges" section so it reflects what you actually ran into.

## 1. What has been accomplished

**Core components are in place across all three layers of MVC.**

- **Models:** six entities (Book, Copy, Loan, Reservation, Review, ApplicationUser), plus Roles, LendingRules and view models. Relationships and indexes are defined in `ApplicationDbContext`.
- **Controllers (8):** Home, Books, Account, Member, Loans, Reservations, Reviews, Librarian.
- **Views (about 20):** landing page, catalogue, book details, add/edit/delete book, log in, register, My loans, profile, change password, librarian dashboard, lending desk, member management.
- **Service layer:** `LendingService` holds every lending rule; `OpenLibraryService` wraps the public API.

**User stories delivered** (from the Requirements Specification)

| Story | Status |
| --- | --- |
| V1, V2, V3 browse, details, register | Done |
| M1 log in | Done |
| M2 borrow | Done |
| M3 reserve | Done |
| M4 loans, due dates and fees on one page | Done |
| M5 renew once | Done |
| M6 rate and review | Done |
| M7 profile and password | Done |
| L1 add book by ISBN (Open Library) | Done |
| L2 edit / delete books and copies | Done (add copies; individual copy removal still to do) |
| L3 issue loans and record returns | Done |
| L4 manage members | Done (suspend, role change) |
| L5 CSV import / export | Export done, import still to do |
| L6 dashboard | Done (overdue, most borrowed) |

**Requirements being met in the code**
- Two logged-in roles plus visitors, enforced by `[Authorize(Roles=...)]`.
- Database-driven with Entity Framework Core and SQL Server; seeded demo data.
- Public API integration with graceful fallback to manual entry.
- Security: Identity password hashing, anti-forgery tokens, parameterised queries through EF, account lockout, suspended accounts blocked at login, CSV formula-injection guard.
- Data integrity: Serializable transactions on borrow and return; foreign keys; loan history protected from deletion.

## 2. Challenges and how they were handled

1. **Preventing a copy being lent twice.** Two people clicking Borrow at the same moment could both succeed. Borrow and return run inside Serializable transactions in `LendingService`, so the second request sees the first one's change.
2. **Making reservations fair.** A returned copy could be grabbed by anyone. Returning a book now marks the longest-waiting reservation as "ready", and borrowing checks that copies on the shelf are not being held for other members.
3. **Keeping business rules out of controllers.** Rules such as the 5-book limit, no renewing overdue books, and no renewing when someone is waiting are in one service, so views and controllers stay thin and the rules can be unit tested later.
4. **API reliability.** Open Library can be slow or down. The lookup has an 8-second timeout and returns "not found" on any failure, so librarians can always type the details.
5. **Environment limits.** Add your own here (for example Visual Studio setup, LocalDB, GitHub sign-in).

## 3. Known gaps

- CSV import and custom cover upload are not built.
- Reservation "ready" status shows on the member's page, but no email or notification is sent.
- Late fees are calculated and displayed, but not collected or stored as payments.
- No automated tests yet.
- The database uses `EnsureCreated`; switch to EF migrations before the final submission.

## 4. Plan for next steps

| Priority | Task |
| --- | --- |
| 1 | CSV import with validation and a preview of rows that will be added or skipped |
| 2 | Cover image upload (file validation: type, size) |
| 3 | EF Core migrations and a clean database script |
| 4 | Unit tests for `LendingService` (limits, renewals, reservation hold) |
| 5 | Accessibility and mobile pass, then final polish and documentation |
