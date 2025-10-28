using LibraryManager.Dtos;
using LibraryManager.Models;
using LibraryManager.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManager.Controllers.Api;

[ApiController]
[Route("api/books")]
[Produces("application/json")]
public class BooksApiController(IBookService svc) : ControllerBase
{
    private static string ToETag(byte[]? rowVersion) => rowVersion is null ? "\"0\"" : $"\"{Convert.ToBase64String(rowVersion)}\"";
    private static byte[]? FromETag(string? etag)
    {
        if (string.IsNullOrWhiteSpace(etag)) return null;
        var token = etag.Trim().Trim('\"');
        if (token == "0") return null;
        try { return Convert.FromBase64String(token); } catch { return null; }
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<BookDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<BookDto>>> GetAll([FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? sort = null)
    {
        var result = await svc.GetAllAsync(q, page, pageSize, sort);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        return Ok(new PagedResultDto<BookDto>(
            result.Items.Select(b => new BookDto(b.Id, b.Title, b.Author, b.PublishedYear, b.Isbn, b.AvailableCopies)).ToList(),
            result.Page,
            result.PageSize,
            result.TotalCount
        ));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDto>> Get(Guid id)
    {
        var b = await svc.GetByIdAsync(id);
        if (b is null) return NotFound();
        Response.Headers["ETag"] = ToETag(b.RowVersion);
        return Ok(new BookDto(b.Id, b.Title, b.Author, b.PublishedYear, b.Isbn, b.AvailableCopies));
    }

    [HttpPost]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<BookDto>> Create([FromBody] Book model)
    {
        var created = await svc.CreateAsync(model);
        var dto = new BookDto(created.Id, created.Title, created.Author, created.PublishedYear, created.Isbn, created.AvailableCopies);
        Response.Headers["ETag"] = ToETag(created.RowVersion);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, dto);
    }

    [HttpPost("{id:guid}/borrow")]
    [ProducesResponseType(typeof(BorrowReturnResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status428PreconditionRequired)]
    [ProducesResponseType(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<BorrowReturnResultDto>> Borrow(Guid id)
    {
        var etag = Request.Headers["If-Match"].FirstOrDefault();
        if (etag is null) return StatusCode(StatusCodes.Status428PreconditionRequired, new { error = "If-Match header je povinný" });
        try { return Ok(await svc.BorrowAsync(id, FromETag(etag))); }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Současně"))
        { return StatusCode(StatusCodes.Status412PreconditionFailed, new { error = ex.Message }); }
    }

    [HttpPost("{id:guid}/return")]
    [ProducesResponseType(typeof(BorrowReturnResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status428PreconditionRequired)]
    [ProducesResponseType(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<BorrowReturnResultDto>> Return(Guid id)
    {
        var etag = Request.Headers["If-Match"].FirstOrDefault();
        if (etag is null) return StatusCode(StatusCodes.Status428PreconditionRequired, new { error = "If-Match header je povinný" });
        try { return Ok(await svc.ReturnAsync(id, FromETag(etag))); }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Současně"))
        { return StatusCode(StatusCodes.Status412PreconditionFailed, new { error = ex.Message }); }
    }

    [HttpGet("{id:guid}/history")]
    [ProducesResponseType(typeof(IEnumerable<LoanHistory>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<LoanHistory>>> History(Guid id)
        => Ok(await svc.GetHistoryAsync(id));
}
