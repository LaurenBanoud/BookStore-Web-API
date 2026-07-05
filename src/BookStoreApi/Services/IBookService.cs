using BookStoreApi.Common;
using BookStoreApi.Dtos.Books;

namespace BookStoreApi.Services;

public interface IBookService
{
    Task<PagedResult<BookDto>> GetPagedAsync(BookQueryParameters query);
    Task<BookDto> GetByIdAsync(Guid id);
    Task<BookDto> CreateAsync(CreateBookRequest request);
    Task<BookDto> UpdateAsync(Guid id, UpdateBookRequest request);
    Task DeleteAsync(Guid id);
}
