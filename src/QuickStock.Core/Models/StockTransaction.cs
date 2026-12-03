namespace QuickStock.Core.Models;

/// <summary>
/// Immutable stock movement record used to audit inventory adjustments.
/// </summary>
public sealed class StockTransaction
{
    public int TransactionId { get; set; }
    public int ProductId { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int ChangeAmount { get; set; }
    public int QuantityAfter { get; set; }
    public StockTransactionType TransactionType { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}

public enum StockTransactionType
{
    INITIAL,
    RESTOCK,
    DEDUCT,
    ADJUSTMENT
}
