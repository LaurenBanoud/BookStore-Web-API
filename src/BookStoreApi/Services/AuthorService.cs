using BookStoreApi.Common.Exceptions;
using BookStoreApi.Data;
using BookStoreApi.Dtos.Authors;
using BookStoreApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApi.Services;

public interface IAuthorService
{
    Task<IReadOnlyList<AuthorDto>> GetAllAsync();
    Task<AuthorDto> GetByIdAsync(Guid id);
    Task<AuthorDto> CreateAsync(AuthorRequest request);
    Task<AuthorDto> UpdateAsync(Guid id, AuthorRequest request);
    Task DeleteAsync(Guid id);
}

public class AuthorService : IAuthorService
{
    private readonly AppDbContext _db;
    private readonly ILogger<AuthorService> _logger;

    public AuthorService(AppDbContext db, ILogger<AuthorService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AuthorDto>> GetAllAsync()
    {
        var authors = await _db.Authors.OrderBy(a => a.Name).ToListAsync();
        return authors.Select(ToDto).ToList();
    }

    public async Task<AuthorDto> GetByIdAsync(Guid id)
    {
        var author = await _db.Authors.FindAsync(id) ?? throw NotFoundException.For("Author", id);
        return ToDto(author);
    }

    public async Task<AuthorDto> CreateAsync(AuthorRequest request)
    {
        var name = request.Name.Trim();
        if (await _db.Authors.AnyAsync(a => a.Name == name))
            throw new ConflictException($"An author named '{name}' already exists.");

        var author = new Author { Id = Guid.NewGuid(), Name = name, Bio = request.Bio?.Trim() };
        _db.Authors.Add(author);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Author created: {Name}", name);
        return ToDto(author);
    }

    public async Task<AuthorDto> UpdateAsync(Guid id, AuthorRequest request)
    {
        var author = await _db.Authors.FindAsync(id) ?? throw NotFoundException.For("Author", id);

        var name = request.Name.Trim();
        if (await _db.Authors.AnyAsync(a => a.Name == name && a.Id != id))
            throw new ConflictException($"An author named '{name}' already exists.");

        author.Name = name;
        author.Bio = request.Bio?.Trim();
        await _db.SaveChangesAsync();

        _logger.LogInformation("Author updated: {AuthorId}", id);
        return ToDto(author);
    }

    public async Task DeleteAsync(Guid id)
    {
        var author = await _db.Authors.FindAsync(id) ?? throw NotFoundException.For("Author", id);

        var inUse = await _db.Books.AnyAsync(b => b.AuthorId == id);
        if (inUse)
            throw new ConflictException("This author cannot be deleted because they still have books assigned to them.");

        _db.Authors.Remove(author);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Author deleted: {AuthorId}", id);
    }

    private static AuthorDto ToDto(Author author) => new() { Id = author.Id, Name = author.Name, Bio = author.Bio };
}
