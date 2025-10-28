namespace LibraryManager.Dtos;

public record BookDto(
Guid Id,
string Title,
string Author,
int PublishedYear,
string Isbn,
int AvailableCopies
);


public record PagedResultDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);