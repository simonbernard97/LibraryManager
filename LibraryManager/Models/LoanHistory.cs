using System.ComponentModel.DataAnnotations;

namespace LibraryManager.Models;

public class LoanHistory
{
    [Key] public Guid Id { get; set; } = Guid.NewGuid();
    [Required] public Guid BookId { get; set; }
    public Book? Book { get; set; }
    [Required] public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    [Required] public string Action { get; set; } = ""; // Borrow / Return
}
