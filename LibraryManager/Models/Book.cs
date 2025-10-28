using System.ComponentModel.DataAnnotations;
using LibraryManager.Validation;

namespace LibraryManager.Models;

public class Book
{
    [Key] public Guid Id { get; set; } = Guid.NewGuid();

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Author { get; set; } = string.Empty;

    [Range(1, 3000)]
    public int PublishedYear { get; set; }

    [Required, Isbn]
    public string Isbn { get; set; } = string.Empty;

    [Range(0, 100000)]
    public int AvailableCopies { get; set; }

    [Timestamp]
    public byte[]? RowVersion { get; set; }
}
