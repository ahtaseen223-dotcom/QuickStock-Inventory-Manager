using System.Text;
using QuickStock.Core.Data;
using QuickStock.Core.Models;

namespace QuickStock.Core.Services;

/// <summary>
/// Core business logic layer handling validation, CRUD orchestration, real-time stock adjustments,
/// and automated low-stock alert evaluation.
/// </summary>
public sealed class InventoryService
{
    private readonly IProductRepository _repository;

    /// <summary>
    /// Raised immediately whenever a product creation, edit, or stock deduction drops its quantity
    /// to or below its configured reorder threshold.
    /// </summary>
    public event EventHandler<StockAlert>? LowStockDetected;

    public InventoryService(IProductRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public string ActiveProviderName => _repository.ProviderName;

    public IReadOnlyList<Product> GetAllProducts() => _repository.GetAll();

    public Product? GetProductById(int productId) => _repository.GetById(productId);

    public IReadOnlyList<Product> SearchProducts(string? searchTerm, string? category, bool lowStockOnly) =>
        _repository.Search(searchTerm, category, lowStockOnly);

    public IReadOnlyList<string> GetCategories() => _repository.GetCategories();

    public IReadOnlyList<StockTransaction> GetRecentTransactions(int maxCount = 100) =>
        _repository.GetRecentTransactions(maxCount);

    public InventorySummary GetSummary()
    {
        IReadOnlyList<Product> products = _repository.GetAll();
        return new InventorySummary
        {
            TotalProducts = products.Count,
            TotalUnitsInStock = products.Sum(p => p.Quantity),
            TotalInventoryValue = products.Sum(p => p.TotalValue),
            LowStockCount = products.Count(p => p.IsLowStock),
            OutOfStockCount = products.Count(p => p.Quantity == 0)
        };
    }

    public IReadOnlyList<StockAlert> GetActiveAlerts()
    {
        return _repository.GetLowStockProducts()
            .Select(BuildAlert)
            .OrderByDescending(a => a.Severity == StockStatus.OutOfStock)
            .ThenByDescending(a => a.Severity == StockStatus.Critical)
            .ThenBy(a => a.CurrentQuantity)
            .ToList();
    }

    public Product AddProduct(Product product)
    {
        ValidateProduct(product);

        Product? duplicate = _repository.GetBySku(product.SKU);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"A product with SKU '{product.SKU.Trim().ToUpperInvariant()}' already exists.");
        }

        Product created = _repository.Add(product);
        EvaluateAndNotifyLowStock(created);
        return created;
    }

    public Product UpdateProduct(Product product)
    {
        if (product.ProductId <= 0)
        {
            throw new ArgumentException("A valid ProductId is required to update a product.", nameof(product));
        }

        ValidateProduct(product);

        Product? duplicate = _repository.GetBySku(product.SKU);
        if (duplicate is not null && duplicate.ProductId != product.ProductId)
        {
            throw new InvalidOperationException($"SKU '{product.SKU.Trim().ToUpperInvariant()}' is already assigned to '{duplicate.Name}'.");
        }

        Product updated = _repository.Update(product);
        EvaluateAndNotifyLowStock(updated);
        return updated;
    }

    public bool DeleteProduct(int productId)
    {
        if (productId <= 0)
        {
            throw new ArgumentException("A valid ProductId is required.", nameof(productId));
        }

        return _repository.Delete(productId);
    }

    /// <summary>
    /// Increases stock quantity for a product and records a RESTOCK transaction.
    /// </summary>
    public Product RestockProduct(int productId, int unitsToAdd, string? notes = null)
    {
        if (unitsToAdd <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitsToAdd), "Restock quantity must be greater than zero.");
        }

        Product updated = _repository.AdjustStock(
            productId,
            unitsToAdd,
            StockTransactionType.RESTOCK,
            string.IsNullOrWhiteSpace(notes) ? "Manual restock" : notes);

        EvaluateAndNotifyLowStock(updated);
        return updated;
    }

    /// <summary>
    /// Deducts stock quantity for sales/issuance, blocks negative stock, and automatically triggers
    /// a low-stock alert if the remaining quantity falls at or below the reorder threshold.
    /// </summary>
    public Product DeductStock(int productId, int unitsToRemove, string? notes = null)
    {
        if (unitsToRemove <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitsToRemove), "Deduction quantity must be greater than zero.");
        }

        Product updated = _repository.AdjustStock(
            productId,
            -unitsToRemove,
            StockTransactionType.DEDUCT,
            string.IsNullOrWhiteSpace(notes) ? "Stock issued / deducted" : notes);

        EvaluateAndNotifyLowStock(updated);
        return updated;
    }

    /// <summary>
    /// Exports the provided product list to a standards-compliant RFC 4180 CSV file.
    /// </summary>
    public static void ExportToCsv(IEnumerable<Product> products, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("ProductId,SKU,Name,Category,Supplier,UnitPrice,Quantity,ReorderThreshold,TotalValue,Status,UpdatedAtUtc");

        foreach (Product p in products)
        {
            sb.AppendLine(string.Join(",",
                p.ProductId,
                EscapeCsv(p.SKU),
                EscapeCsv(p.Name),
                EscapeCsv(p.Category),
                EscapeCsv(p.Supplier),
                p.UnitPrice.ToString("F2"),
                p.Quantity,
                p.ReorderThreshold,
                p.TotalValue.ToString("F2"),
                p.Status,
                p.UpdatedAt.ToString("O")));
        }

        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
    }

    private static void ValidateProduct(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (string.IsNullOrWhiteSpace(product.SKU) || product.SKU.Trim().Length > 40)
        {
            throw new ArgumentException("SKU is required and must be 40 characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(product.Name) || product.Name.Trim().Length > 150)
        {
            throw new ArgumentException("Product Name is required and must be 150 characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(product.Category) || product.Category.Trim().Length > 80)
        {
            throw new ArgumentException("Category is required and must be 80 characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(product.Supplier))
        {
            product.Supplier = "General Supplier";
        }

        if (product.UnitPrice < 0)
        {
            throw new ArgumentException("Unit Price cannot be negative.");
        }

        if (product.Quantity < 0)
        {
            throw new ArgumentException("Quantity cannot be negative.");
        }

        if (product.ReorderThreshold < 0)
        {
            throw new ArgumentException("Reorder Threshold cannot be negative.");
        }
    }

    private void EvaluateAndNotifyLowStock(Product product)
    {
        if (!product.IsLowStock)
        {
            return;
        }

        StockAlert alert = BuildAlert(product);
        LowStockDetected?.Invoke(this, alert);
    }

    private static StockAlert BuildAlert(Product product) => new()
    {
        ProductId = product.ProductId,
        SKU = product.SKU,
        ProductName = product.Name,
        Category = product.Category,
        Supplier = product.Supplier,
        CurrentQuantity = product.Quantity,
        ReorderThreshold = product.ReorderThreshold,
        Severity = product.Status,
        TriggeredAt = DateTime.UtcNow
    };

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
