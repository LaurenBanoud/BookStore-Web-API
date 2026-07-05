using System.ComponentModel.DataAnnotations;

namespace BookStoreApi.Dtos.Authors;

public class AuthorDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Bio { get; set; }
}

public class AuthorRequest
{
    [Required, StringLength(150, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Bio { get; set; }
}
