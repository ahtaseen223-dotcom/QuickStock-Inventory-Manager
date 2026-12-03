namespace QuickStock.Core.Models;

/// <summary>
/// Represents an automated low-stock alert raised when a product falls at or below its threshold.
/// </summary>
public sealed class StockAlert
{
    public int ProductId { get; init; }
    public string SKU { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Supplier { get; init; } = string.Empty;
    public int CurrentQuantity { get; init; }
    public int ReorderThreshold { get; init; }
    public StockStatus Severity { get; init; }
    public DateTime TriggeredAt { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Minimum units required to get strictly back above the reorder threshold.
    /// </summary>
    public int RecommendedRestockUnits => Math.Max(1, (ReorderThreshold - CurrentQuantity) + Math.Max(5, ReorderThreshold / 2));

    public string Message => Severity switch
    {
        StockStatus.OutOfStock => $"OUT OF STOCK: {ProductName} ({SKU}) has 0 units left (threshold: {ReorderThreshold}).",
        StockStatus.Critical => $"CRITICAL STOCK: {ProductName} ({SKU}) is down to {CurrentQuantity} unit(s) (threshold: {ReorderThreshold}).",
        _ => $"LOW STOCK: {ProductName} ({SKU}) has {CurrentQuantity} unit(s) remaining (threshold: {ReorderThreshold})."
    };
}
