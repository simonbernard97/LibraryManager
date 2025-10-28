using Microsoft.EntityFrameworkCore;
using LibraryManager.Models;

namespace LibraryManager.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Book> Books => Set<Book>();
    public DbSet<LoanHistory> LoanHistories => Set<LoanHistory>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Book>().HasIndex(x => new { x.Title, x.Author });
        b.Entity<Book>().HasIndex(x => x.Isbn).IsUnique();
        b.Entity<Book>().Property(x => x.RowVersion).IsRowVersion();

        b.Entity<LoanHistory>()
            .HasOne(h => h.Book).WithMany()
            .HasForeignKey(h => h.BookId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        if (!await db.Books.AnyAsync())
        {
            db.Books.AddRange(
                new Book { Title = "Farma zvířat", Author = "George Orwell", PublishedYear = 1945, Isbn = "9780141036137", AvailableCopies = 3 },
                new Book { Title = "Kniha džunglí", Author = "Rudyard Kipling", PublishedYear = 1894, Isbn = "9780192737441", AvailableCopies = 2 }
            );
            await db.SaveChangesAsync();
        }
    }
}
