using FluentAssertions;
using LibraryManager.Data;
using LibraryManager.Models;
using LibraryManager.Services;
using Microsoft.EntityFrameworkCore;

namespace LibraryManager.Tests;

public class BookService_SearchTests
{
    private static AppDbContext NewDbWithData()
    {
        var opt = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(opt);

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
    public async Task Query_ByTitle_Filters()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        var res = await svc.GetAllAsync("Farma", 1, 50, null, "title");

        res.TotalCount.Should().Be(1);
        res.Items.Single().Author.Should().Be("George Orwell");
    }

    [Fact]
    public async Task Query_ByAuthor_Filters()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        var res = await svc.GetAllAsync("Kipling", 1, 50, null, "author");

        res.TotalCount.Should().Be(1);
        res.Items.Single().Title.Should().Be("Kniha džunglí");
    }

    [Fact]
    public async Task Query_ByYear_Filters_WhenNumeric()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        var res = await svc.GetAllAsync("2019", 1, 50, null, "year");

        res.TotalCount.Should().Be(1);
        res.Items.Single().Title.Should().Contain("C#");
    }

    [Fact]
    public async Task Query_ByYear_NonNumeric_ReturnsEmpty()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        var res = await svc.GetAllAsync("dvatisíce", 1, 50, null, "year");

        res.TotalCount.Should().Be(0);
        res.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Query_ByIsbn_Works_WithHyphens_AndSpaces()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        var withHyphens = "978-0141036137";
        var withSpaces = "978 0141036137";

        var res1 = await svc.GetAllAsync(withHyphens, 1, 50, null, "isbn");
        res1.TotalCount.Should().Be(1);
        res1.Items.Single().Title.Should().Be("Farma zvířat");

        var res2 = await svc.GetAllAsync(withSpaces, 1, 50, null, "isbn");
        res2.TotalCount.Should().Be(1);
        res2.Items.Single().Title.Should().Be("Farma zvířat");
    }

    [Fact]
    public async Task Query_ByAuthor_Custom_Katka()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        var res = await svc.GetAllAsync("Refaktorová", 1, 50, null, "author");

        res.TotalCount.Should().Be(1);
        res.Items.Single().Title.Should().Be("Ticho před commitem");
    }

    [Fact]
    public async Task Query_ByAuthor_Custom_Zbynek()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        var res = await svc.GetAllAsync("Zbyněk Proměnný", 1, 50, null, "author");

        res.TotalCount.Should().Be(1);
        res.Items.Single().Title.Should().Be("Jak z bugu udělat fíčuru");
    }

    [Fact]
    public async Task Query_ByTitle_Custom_PiratesOfLegacyCode()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        var res = await svc.GetAllAsync("Legacy Code", 1, 50, null, "title");

        res.TotalCount.Should().Be(1);
        res.Items.Single().Author.Should().Be("Matěj Komitář");
    }

    [Fact]
    public async Task Query_ByIsbn_Custom_Normalized()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        // stejné ISBN v různých zápisech
        var raw = "9781234567897";
        var dashed = "978-1234567897";
        var spaced = "978 123 456 789 7";

        (await svc.GetAllAsync(raw, 1, 50, null, "isbn")).TotalCount.Should().Be(1);
        (await svc.GetAllAsync(dashed, 1, 50, null, "isbn")).TotalCount.Should().Be(1);
        (await svc.GetAllAsync(spaced, 1, 50, null, "isbn")).TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task Paging_Works_Consistently()
    {
        using var db = NewDbWithData();
        var svc = new BookService(db);

        // Seřazení default podle Title
        var page1 = await svc.GetAllAsync(q: null, page: 1, pageSize: 3, sort: null, field: null);
        var page2 = await svc.GetAllAsync(q: null, page: 2, pageSize: 3, sort: null, field: null);

        page1.Items.Should().HaveCount(3);
        page2.Items.Should().HaveCount(3);

        var allIds = page1.Items.Select(b => b.Id).Concat(page2.Items.Select(b => b.Id)).ToList();
        allIds.Distinct().Count().Should().Be(allIds.Count);
    }
}
