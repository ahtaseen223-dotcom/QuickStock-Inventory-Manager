namespace QuickStock.Core.Models;

/// <summary>
/// Represents an inventory product record persisted in Microsoft SQL Server (or local fallback store).
/// </summary>
public sealed class Product
{
    public int ProductId { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Supplier { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int ReorderThreshold { get; set; } = 10;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Computed stock valuation for this product line.
    /// </summary>
    public decimal TotalValue => UnitPrice * Quantity;

    /// <summary>
    /// True when the current quantity has dropped to or below the configured reorder threshold.
    /// </summary>
    public bool IsLowStock => Quantity <= ReorderThreshold;

    /// <summary>
    /// Human-readable stock status derived from quantity vs. reorder threshold.
    /// </summary>
    public StockStatus Status
    {
        get
        {
            if (Quantity == 0)
            {
                return StockStatus.OutOfStock;
            }

            if (Quantity <= ReorderThreshold / 2 && ReorderThreshold > 0)
            {
                return StockStatus.Critical;
            }

            if (Quantity <= ReorderThreshold)
            {
                return StockStatus.LowStock;
            }

            return StockStatus.InStock;
        }
    }

    public Product Clone() => new()
    {
        ProductId = ProductId,
        SKU = SKU,
        Name = Name,
        Category = Category,
        Supplier = Supplier,
        UnitPrice = UnitPrice,
        Quantity = Quantity,
        ReorderThreshold = ReorderThreshold,
        CreatedAt = CreatedAt,
        UpdatedAt = UpdatedAt
    };
}

public enum StockStatus
{
    InStock,
    LowStock,
    Critical,
    OutOfStock
}
