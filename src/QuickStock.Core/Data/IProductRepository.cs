using QuickStock.Core.Models;

namespace QuickStock.Core.Data;

/// <summary>
/// Data access contract implemented by both Microsoft SQL Server (ADO.NET) and the local JSON fallback store.
/// </summary>
public interface IProductRepository
{
    string ProviderName { get; }

    IReadOnlyList<Product> GetAll();
    Product? GetById(int productId);
    Product? GetBySku(string sku);
    IReadOnlyList<Product> Search(string? searchTerm, string? category, bool lowStockOnly);
    IReadOnlyList<Product> GetLowStockProducts();
    IReadOnlyList<string> GetCategories();

    Product Add(Product product);
    Product Update(Product product);
    bool Delete(int productId);

    Product AdjustStock(int productId, int changeAmount, StockTransactionType transactionType, string? notes);
    IReadOnlyList<StockTransaction> GetRecentTransactions(int maxCount = 100);
}
