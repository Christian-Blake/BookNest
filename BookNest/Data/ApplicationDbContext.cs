using BookNest.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Book> Books => Set<Book>();
    public DbSet<Copy> Copies => Set<Copy>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Indexes that keep catalogue search fast (non-functional requirement).
        builder.Entity<Book>(e =>
        {
            e.HasIndex(b => b.Isbn).IsUnique();
            e.HasIndex(b => b.Title);
            e.HasIndex(b => b.Author);
        });

        builder.Entity<Copy>().HasIndex(c => c.Barcode).IsUnique();

        // Loan history is kept: deleting a copy or user with loans is blocked.
        builder.Entity<Loan>(e =>
        {
            e.HasOne(l => l.Copy).WithMany(c => c.Loans)
                .HasForeignKey(l => l.CopyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(l => l.User).WithMany()
                .HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Reservation>()
            .HasOne(r => r.User).WithMany()
            .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Review>()
            .HasOne(r => r.User).WithMany()
            .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
