using LibraryManager.Dtos;
using LibraryManager.Models;

namespace LibraryManager.Services;

public interface IBookService
{
    Task<PagedResultDto<Book>> GetAllAsync(string? q = null, int page = 1, int pageSize = 50, string? sort = null, string? field = null);
    Task<Book?> GetByIdAsync(Guid id);
    Task<Book> CreateAsync(Book book);
    Task<BorrowReturnResultDto> BorrowAsync(Guid id, byte[]? expectedRowVersion);
    Task<BorrowReturnResultDto> ReturnAsync(Guid id, byte[]? expectedRowVersion);
    Task<IReadOnlyList<LoanHistory>> GetHistoryAsync(Guid bookId);
}
