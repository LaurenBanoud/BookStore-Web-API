using BookStoreApi.Common.Exceptions;
using BookStoreApi.Data;
using BookStoreApi.Dtos.Orders;
using BookStoreApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStoreApi.Services;

public class OrderService : IOrderService
{
    private readonly AppDbContext _db;
    private readonly ILogger<OrderService> _logger;

    public OrderService(AppDbContext db, ILogger<OrderService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<OrderDto> CreateOrderAsync(string customerId, CreateOrderRequest request)
    {
        if (request.Items.Count == 0)
            throw new BadRequestAppException("An order must contain at least one book.");

        // Merge duplicate book IDs in the same request into a single line.
        var requestedQuantities = request.Items
            .GroupBy(i => i.BookId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            PlacedAtUtc = DateTime.UtcNow,
        };

        foreach (var (bookId, quantity) in requestedQuantities)
        {
            var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId)
                       ?? throw new BadRequestAppException($"Book with id '{bookId}' does not exist.");

            if (book.Stock < quantity)
                throw new BadRequestAppException(
                    $"Not enough stock for '{book.Title}'. Requested {quantity}, only {book.Stock} available.");

            book.Stock -= quantity;

            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                BookId = book.Id,
                BookTitleSnapshot = book.Title,
                Quantity = quantity,
                UnitPriceAtOrder = book.Price,
            });
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation("Order {OrderId} created by user {CustomerId} with {ItemCount} line item(s).",
            order.Id, customerId, order.Items.Count);

        return await LoadOrderDtoAsync(order.Id);
    }

    public async Task<IReadOnlyList<OrderDto>> GetOrdersForCustomerAsync(string customerId)
    {
        var orders = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.PlacedAtUtc)
            .ToListAsync();

        return orders.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<OrderDto>> GetAllOrdersAsync()
    {
        var orders = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .OrderByDescending(o => o.PlacedAtUtc)
            .ToListAsync();

        return orders.Select(ToDto).ToList();
    }

    public async Task<OrderDto> GetByIdAsync(Guid orderId, string requestingUserId, bool isAdmin)
    {
        var order = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId)
            ?? throw NotFoundException.For("Order", orderId);

        if (!isAdmin && order.CustomerId != requestingUserId)
            throw new ForbiddenAccessException("You can only view your own orders.");

        return ToDto(order);
    }

    private async Task<OrderDto> LoadOrderDtoAsync(Guid orderId)
    {
        var order = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .FirstAsync(o => o.Id == orderId);

        return ToDto(order);
    }

    private static OrderDto ToDto(Order order) => new()
    {
        Id = order.Id,
        PlacedAtUtc = order.PlacedAtUtc,
        CustomerEmail = order.Customer.Email ?? string.Empty,
        Items = order.Items.Select(i => new OrderItemDto
        {
            BookId = i.BookId,
            BookTitle = i.BookTitleSnapshot,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPriceAtOrder,
        }).ToList(),
    };
}
