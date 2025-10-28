namespace LibraryManager.Dtos;

public record BorrowReturnResultDto(
Guid BookId,
int AvailableCopies,
string Message
);