using BookStoreApi.Dtos.Orders;

namespace BookStoreApi.Services;

public interface IOrderService
{
    Task<OrderDto> CreateOrderAsync(string customerId, CreateOrderRequest request);
    Task<IReadOnlyList<OrderDto>> GetOrdersForCustomerAsync(string customerId);
    Task<IReadOnlyList<OrderDto>> GetAllOrdersAsync();
    Task<OrderDto> GetByIdAsync(Guid orderId, string requestingUserId, bool isAdmin);
}
