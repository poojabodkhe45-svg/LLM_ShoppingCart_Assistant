namespace CartGenie.Domain.Entities;

/// <summary>
/// A shopping cart tied to a session (no auth yet, so we key carts by an
/// anonymous session id stored in a cookie/localStorage on the client).
/// </summary>
public class Cart
{
    public int Id { get; set; }
    public string SessionId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<CartItem> Items { get; set; } = new();
}

public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; }
    public Cart? Cart { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int Quantity { get; set; }

    /// <summary>
    /// Price captured at the time the item was added, so cart totals don't
    /// silently change if the catalog price changes later.
    /// </summary>
    public decimal UnitPriceSnapshot { get; set; }

    /// <summary>
    /// If this item arrived via an AI recommendation, keep the reason for
    /// display in the cart ("Recommended for: video meetings").
    /// </summary>
    public string? RecommendationReason { get; set; }
}
