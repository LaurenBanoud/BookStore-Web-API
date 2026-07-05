using System.ComponentModel.DataAnnotations;

namespace BookStoreApi.Dtos.Orders;

public class CreateOrderItemRequest
{
    [Required]
    public Guid BookId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; }
}

public class CreateOrderRequest
{
    [Required, MinLength(1, ErrorMessage = "An order must contain at least one book.")]
    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

public class OrderItemDto
{
    public Guid BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
}

public class OrderDto
{
    public Guid Id { get; set; }
    public DateTime PlacedAtUtc { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public IReadOnlyList<OrderItemDto> Items { get; set; } = Array.Empty<OrderItemDto>();
    public decimal Total => Items.Sum(i => i.LineTotal);
}
