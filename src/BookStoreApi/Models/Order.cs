namespace BookStoreApi.Models;

public class Order
{
    public Guid Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public ApplicationUser Customer { get; set; } = null!;
    public DateTime PlacedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid BookId { get; set; }
    public Book Book { get; set; } = null!;

    /// <summary>Snapshot of the title at order time, kept even if the book is later renamed or deleted.</summary>
    public string BookTitleSnapshot { get; set; } = string.Empty;

    public int Quantity { get; set; }

    /// <summary>Snapshot of the unit price at the moment of purchase.</summary>
    public decimal UnitPriceAtOrder { get; set; }
}
