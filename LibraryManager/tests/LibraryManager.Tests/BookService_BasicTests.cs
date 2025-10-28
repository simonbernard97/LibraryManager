using FluentAssertions;
using LibraryManager.Data;
using LibraryManager.Models;
using LibraryManager.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManager.Tests;

public class BookService_BasicTests
{
    private static AppDbContext NewDb()
    {
        var opt = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(opt);
    }

    private static AppDbContext NewDbWithSeed()
    {
        var db = NewDb();

        db.Books.AddRange(
            new Book { Title = "Farma zvířat", Author = "George Orwell", PublishedYear = 1945, Isbn = "9780141036137", AvailableCopies = 3 },
            new Book { Title = "Kniha džunglí", Author = "Rudyard Kipling", PublishedYear = 1894, Isbn = "9780192737441", AvailableCopies = 2 },
            new Book { Title = "C# in Depth", Author = "Jon Skeet", PublishedYear = 2019, Isbn = "9781617294532", AvailableCopies = 5 },

            new Book { Title = "Ticho před commitem", Author = "Katka Refaktorová", PublishedYear = 2023, Isbn = "9781234567897", AvailableCopies = 4 },
            new Book { Title = "Jak z bugu udělat fíčuru", Author = "Zbyněk Proměnný", PublishedYear = 2022, Isbn = "9789876543217", AvailableCopies = 2 },
            new Book { Title = "Pirates of the Caribbian: The Curse of the Legacy Code", Author = "Matěj Komitář", PublishedYear = 2021, Isbn = "9782468135791", AvailableCopies = 1 }
        );
        db.SaveChanges();
        return db;
    }

    [Fact]
    public async Task Create_AddsBook_AndAssignsId()
    {
        using var db = NewDb();
        var svc = new BookService(db);

        var book = new Book
        {
            Title = "Test",
            Author = "Autor",
            PublishedYear = 2024,
            Isbn = "9783161484100",
            AvailableCopies = 3
        };

        var created = await svc.CreateAsync(book);

        created.Id.Should().NotBeEmpty();
        (await db.Books.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Create_SameISBN_Throws_OnSeeded_Katka()
    {
        using var db = NewDbWithSeed();
        var svc = new BookService(db);

        Func<Task> act = async () => await svc.CreateAsync(new Book
        {
            Title = "Duplicitní výtisk",
            Author = "Někdo",
            PublishedYear = 2024,
            Isbn = "9781234567897", // Katka Refaktorová už v seedu
            AvailableCopies = 1
        });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*již existuje*");
    }

    [Fact]
    public async Task Borrow_Decrements_WhenAvailable_OnZbynek()
    {
        using var db = NewDbWithSeed();
        var zbynek = await db.Books.SingleAsync(b => b.Author == "Zbyněk Proměnný");
        zbynek.AvailableCopies.Should().Be(2);

        var svc = new BookService(db);
        var res = await svc.BorrowAsync(zbynek.Id, zbynek.RowVersion);

        res.AvailableCopies.Should().Be(1);
        (await db.Books.SingleAsync(b => b.Id == zbynek.Id)).AvailableCopies.Should().Be(1);
    }

    [Fact]
    public async Task Borrow_Zero_Throws()
    {
        using var db = NewDb();
        var book = new Book { Title = "A", Author = "B", PublishedYear = 2010, Isbn = "123456789X", AvailableCopies = 0 };
        db.Books.Add(book);
        await db.SaveChangesAsync();

        var svc = new BookService(db);
        Func<Task> act = () => svc.BorrowAsync(book.Id, book.RowVersion);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Žádné dostupné kusy*");
    }

    [Fact]
    public async Task Return_Increments_OnMatej()
    {
        using var db = NewDbWithSeed();
        var matej = await db.Books.SingleAsync(b => b.Author == "Matěj Komitář");

        // pro jistotu nasimulujeme, že je 0 (třeba po výpůjčce)
        matej.AvailableCopies = 0;
        await db.SaveChangesAsync();

        var svc = new BookService(db);
        var res = await svc.ReturnAsync(matej.Id, matej.RowVersion);

        res.AvailableCopies.Should().Be(1);
        (await db.Books.SingleAsync(b => b.Id == matej.Id)).AvailableCopies.Should().Be(1);
    }

    [Fact]
    public async Task Borrow_Then_Return_RestoresCount_OnKatka()
    {
        using var db = NewDbWithSeed();
        var katka = await db.Books.SingleAsync(b => b.Author == "Katka Refaktorová");
        var start = katka.AvailableCopies; // 4

        var svc = new BookService(db);
        await svc.BorrowAsync(katka.Id, katka.RowVersion);
        await svc.ReturnAsync(katka.Id, katka.RowVersion);

        (await db.Books.SingleAsync(b => b.Id == katka.Id)).AvailableCopies.Should().Be(start);
    }
}
