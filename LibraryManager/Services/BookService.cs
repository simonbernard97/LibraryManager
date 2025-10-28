using LibraryManager.Data;
using LibraryManager.Dtos;
using LibraryManager.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManager.Services;

public class BookService(AppDbContext db) : IBookService
{
    public async Task<PagedResultDto<Book>> GetAllAsync(string? q = null, int page = 1, int pageSize = 50, string? sort = null, string? field = null)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 200) pageSize = 50;

        var queryable = db.Books.AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            var qNorm = q.Replace("-", "").Replace(" ", ""); // pro ISBN s pomlčkami
            bool isYear = int.TryParse(q, out var year) && year is >= 1 and <= 3000;

            switch (field?.Trim().ToLowerInvariant())
            {
                case "title":
                    queryable = queryable.Where(b => EF.Functions.Like(b.Title, $"%{q}%"));
                    break;
                case "author":
                    queryable = queryable.Where(b => EF.Functions.Like(b.Author, $"%{q}%"));
                    break;
                case "isbn":
                    queryable = queryable.Where(b =>
                        b.Isbn.Contains(q) ||
                        b.Isbn.Replace("-", "").Replace(" ", "").Contains(qNorm));
                    break;
                case "year":
                    queryable = isYear
                        ? queryable.Where(b => b.PublishedYear == year)
                        : queryable.Where(b => false); // nečíselný rok → nic
                    break;
                default:
                    // „cokoliv“ – široké hledání (název/autor/ISBN/rok)
                    queryable = queryable.Where(b =>
                        EF.Functions.Like(b.Title, $"%{q}%") ||
                        EF.Functions.Like(b.Author, $"%{q}%") ||
                        b.Isbn.Contains(q) ||
                        b.Isbn.Replace("-", "").Replace(" ", "").Contains(qNorm) ||
                        (isYear && b.PublishedYear == year));
                    break;
            }
        }

        queryable = sort?.ToLowerInvariant() switch
        {
            "author" => queryable.OrderBy(b => b.Author).ThenBy(b => b.Title),
            "year" => queryable.OrderBy(b => b.PublishedYear).ThenBy(b => b.Title),
            _ => queryable.OrderBy(b => b.Title)
        };

        var total = await queryable.CountAsync();
        var items = await queryable.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResultDto<Book>(items, page, pageSize, total);
    }

    public Task<Book?> GetByIdAsync(Guid id) => db.Books.FirstOrDefaultAsync(b => b.Id == id);

    public async Task<Book> CreateAsync(Book book)
    {
        if (await db.Books.AnyAsync(x => x.Isbn == book.Isbn))
            throw new InvalidOperationException("Kniha s tímto ISBN již existuje.");
        db.Books.Add(book);
        await db.SaveChangesAsync();
        return book;
    }

    public async Task<BorrowReturnResultDto> BorrowAsync(Guid id, byte[]? expectedRowVersion)
    {
        var book = await db.Books.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException("Kniha nenalezena.");
        if (book.AvailableCopies <= 0)
            throw new InvalidOperationException("Žádné dostupné kusy k zapůjčení.");

        if (expectedRowVersion is not null)
            db.Entry(book).Property(b => b.RowVersion).OriginalValue = expectedRowVersion;

        book.AvailableCopies -= 1;
        db.LoanHistories.Add(new LoanHistory { BookId = book.Id, Action = "Borrow" });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new InvalidOperationException("Současně došlo ke změně záznamu. Obnovte data a zkuste to znovu."); }
        return new BorrowReturnResultDto(book.Id, book.AvailableCopies, "Půjčeno");
    }

    public async Task<BorrowReturnResultDto> ReturnAsync(Guid id, byte[]? expectedRowVersion)
    {
        var book = await db.Books.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException("Kniha nenalezena.");

        if (expectedRowVersion is not null)
            db.Entry(book).Property(b => b.RowVersion).OriginalValue = expectedRowVersion;

        book.AvailableCopies += 1;
        db.LoanHistories.Add(new LoanHistory { BookId = book.Id, Action = "Return" });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new InvalidOperationException("Současně došlo ke změně záznamu. Obnovte data a zkuste to znovu."); }
        return new BorrowReturnResultDto(book.Id, book.AvailableCopies, "Vráceno");
    }

    public async Task<IReadOnlyList<LoanHistory>> GetHistoryAsync(Guid bookId)
        => await db.LoanHistories.Where(h => h.BookId == bookId).OrderByDescending(h => h.Timestamp).ToListAsync();
}
