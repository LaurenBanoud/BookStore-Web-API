using BookStoreApi.Common;
using BookStoreApi.Common.Exceptions;
using BookStoreApi.Data;
using BookStoreApi.Dtos.Books;
using BookStoreApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApi.Services;

public class BookService : IBookService
{
    private readonly AppDbContext _db;
    private readonly ILogger<BookService> _logger;

    public BookService(AppDbContext db, ILogger<BookService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<BookDto>> GetPagedAsync(BookQueryParameters query)
    {
        var books = _db.Books.Include(b => b.Author).Include(b => b.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            books = books.Where(b =>
                EF.Functions.Like(b.Title, $"%{term}%") ||
                (b.Description != null && EF.Functions.Like(b.Description, $"%{term}%")));
        }

        if (query.CategoryId.HasValue)
            books = books.Where(b => b.CategoryId == query.CategoryId.Value);

        if (query.AuthorId.HasValue)
            books = books.Where(b => b.AuthorId == query.AuthorId.Value);

        if (query.MinPrice.HasValue)
            books = books.Where(b => b.Price >= query.MinPrice.Value);

        if (query.MaxPrice.HasValue)
            books = books.Where(b => b.Price <= query.MaxPrice.Value);

        books = query.SortBy?.ToLowerInvariant() switch
        {
            "price_asc" => books.OrderBy(b => b.Price),
            "price_desc" => books.OrderByDescending(b => b.Price),
            _ => books.OrderBy(b => b.Title),
        };

        var totalCount = await books.CountAsync();

        var entities = await books
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        var items = entities.Select(ToDto).ToList();

        return new PagedResult<BookDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<BookDto> GetByIdAsync(Guid id)
    {
        var book = await _db.Books.Include(b => b.Author).Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == id);

        return book is null ? throw NotFoundException.For("Book", id) : ToDto(book);
    }

    public async Task<BookDto> CreateAsync(CreateBookRequest request)
    {
        await EnsureAuthorAndCategoryExistAsync(request.AuthorId, request.CategoryId);

        var book = new Book
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Price = request.Price,
            Stock = request.Stock,
            AuthorId = request.AuthorId,
            CategoryId = request.CategoryId,
        };

        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Book created: {Title} ({BookId})", book.Title, book.Id);

        return await GetByIdAsync(book.Id);
    }

    public async Task<BookDto> UpdateAsync(Guid id, UpdateBookRequest request)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id)
                   ?? throw NotFoundException.For("Book", id);

        await EnsureAuthorAndCategoryExistAsync(request.AuthorId, request.CategoryId);

        book.Title = request.Title.Trim();
        book.Description = request.Description?.Trim();
        book.Price = request.Price;
        book.Stock = request.Stock;
        book.AuthorId = request.AuthorId;
        book.CategoryId = request.CategoryId;

        await _db.SaveChangesAsync();
        _logger.LogInformation("Book updated: {Title} ({BookId})", book.Title, book.Id);

        return await GetByIdAsync(book.Id);
    }

    public async Task DeleteAsync(Guid id)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id)
                   ?? throw NotFoundException.For("Book", id);

        var hasOrders = await _db.OrderItems.AnyAsync(i => i.BookId == id);
        if (hasOrders)
            throw new ConflictException("This book cannot be deleted because it appears in existing orders.");

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Book deleted: {BookId}", id);
    }

    private async Task EnsureAuthorAndCategoryExistAsync(Guid authorId, Guid categoryId)
    {
        if (!await _db.Authors.AnyAsync(a => a.Id == authorId))
            throw new BadRequestAppException($"Author with id '{authorId}' does not exist.");

        if (!await _db.Categories.AnyAsync(c => c.Id == categoryId))
            throw new BadRequestAppException($"Category with id '{categoryId}' does not exist.");
    }

    private static BookDto ToDto(Book book) => new()
    {
        Id = book.Id,
        Title = book.Title,
        Description = book.Description,
        Price = book.Price,
        Stock = book.Stock,
        AuthorId = book.AuthorId,
        AuthorName = book.Author.Name,
        CategoryId = book.CategoryId,
        CategoryName = book.Category.Name,
    };
}
