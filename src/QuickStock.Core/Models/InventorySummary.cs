namespace QuickStock.Core.Models;

/// <summary>
/// Aggregate KPI metrics displayed on the QuickStock main dashboard.
/// </summary>
public sealed class InventorySummary
{
    public int TotalProducts { get; init; }
    public int TotalUnitsInStock { get; init; }
    public decimal TotalInventoryValue { get; init; }
    public int LowStockCount { get; init; }
    public int OutOfStockCount { get; init; }
}
