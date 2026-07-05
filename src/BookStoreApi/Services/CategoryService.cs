using BookStoreApi.Common.Exceptions;
using BookStoreApi.Data;
using BookStoreApi.Dtos.Categories;
using BookStoreApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApi.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync();
    Task<CategoryDto> GetByIdAsync(Guid id);
    Task<CategoryDto> CreateAsync(CategoryRequest request);
    Task<CategoryDto> UpdateAsync(Guid id, CategoryRequest request);
    Task DeleteAsync(Guid id);
}

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(AppDbContext db, ILogger<CategoryService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync()
    {
        var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
        return categories.Select(ToDto).ToList();
    }

    public async Task<CategoryDto> GetByIdAsync(Guid id)
    {
        var category = await _db.Categories.FindAsync(id) ?? throw NotFoundException.For("Category", id);
        return ToDto(category);
    }

    public async Task<CategoryDto> CreateAsync(CategoryRequest request)
    {
        var name = request.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Name == name))
            throw new ConflictException($"A category named '{name}' already exists.");

        var category = new Category { Id = Guid.NewGuid(), Name = name };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Category created: {Name}", name);
        return ToDto(category);
    }

    public async Task<CategoryDto> UpdateAsync(Guid id, CategoryRequest request)
    {
        var category = await _db.Categories.FindAsync(id) ?? throw NotFoundException.For("Category", id);

        var name = request.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != id))
            throw new ConflictException($"A category named '{name}' already exists.");

        category.Name = name;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Category updated: {CategoryId}", id);
        return ToDto(category);
    }

    public async Task DeleteAsync(Guid id)
    {
        var category = await _db.Categories.FindAsync(id) ?? throw NotFoundException.For("Category", id);

        var inUse = await _db.Books.AnyAsync(b => b.CategoryId == id);
        if (inUse)
            throw new ConflictException("This category cannot be deleted because it still has books assigned to it.");

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Category deleted: {CategoryId}", id);
    }

    private static CategoryDto ToDto(Category category) => new() { Id = category.Id, Name = category.Name };
}
