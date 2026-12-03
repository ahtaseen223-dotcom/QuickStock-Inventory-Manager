using System.Text.Json;
using QuickStock.Core.Models;

namespace QuickStock.Core.Data;

/// <summary>
/// Zero-dependency local JSON repository used as an automatic offline fallback when SQL Server is unavailable,
/// and for fast isolated unit tests.
/// </summary>
public sealed class LocalJsonProductRepository : IProductRepository
{
    private readonly string? _filePath;
    private readonly List<Product> _products = [];
    private readonly List<StockTransaction> _transactions = [];
    private int _nextProductId = 1;
    private int _nextTransactionId = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public LocalJsonProductRepository(string? filePath = null, bool seedDefaultsIfEmpty = true)
    {
        _filePath = filePath;

        if (!string.IsNullOrWhiteSpace(_filePath) && File.Exists(_filePath))
        {
            LoadFromDisk();
        }
        else if (seedDefaultsIfEmpty)
        {
            SeedSampleInventory();
            SaveToDisk();
        }
    }

    public string ProviderName => string.IsNullOrWhiteSpace(_filePath)
        ? "In-Memory Demo Store"
        : "Local JSON Fallback";

    public IReadOnlyList<Product> GetAll() =>
        _products.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Select(p => p.Clone()).ToList();

    public Product? GetById(int productId) =>
        _products.FirstOrDefault(p => p.ProductId == productId)?.Clone();

    public Product? GetBySku(string sku) =>
        _products.FirstOrDefault(p => p.SKU.Equals(sku.Trim(), StringComparison.OrdinalIgnoreCase))?.Clone();

    public IReadOnlyList<Product> Search(string? searchTerm, string? category, bool lowStockOnly)
    {
        IEnumerable<Product> query = _products;

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string term = searchTerm.Trim();
            query = query.Where(p =>
                p.SKU.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Supplier.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(category) &&
            !category.Equals("All Categories", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(p => p.Category.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (lowStockOnly)
        {
            query = query.Where(p => p.IsLowStock);
        }

        return query
            .OrderBy(p => p.IsLowStock ? 0 : 1)
            .ThenBy(p => p.Quantity)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(p => p.Clone())
            .ToList();
    }

    public IReadOnlyList<Product> GetLowStockProducts() =>
        _products.Where(p => p.IsLowStock)
            .OrderBy(p => p.Quantity)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(p => p.Clone())
            .ToList();

    public IReadOnlyList<string> GetCategories() =>
        _products.Select(p => p.Category)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public Product Add(Product product)
    {
        DateTime now = DateTime.UtcNow;
        Product entity = product.Clone();
        entity.ProductId = _nextProductId++;
        entity.SKU = entity.SKU.Trim().ToUpperInvariant();
        entity.Name = entity.Name.Trim();
        entity.Category = entity.Category.Trim();
        entity.Supplier = entity.Supplier.Trim();
        entity.CreatedAt = now;
        entity.UpdatedAt = now;

        _products.Add(entity);
        _transactions.Add(new StockTransaction
        {
            TransactionId = _nextTransactionId++,
            ProductId = entity.ProductId,
            SKU = entity.SKU,
            ProductName = entity.Name,
            ChangeAmount = entity.Quantity,
            QuantityAfter = entity.Quantity,
            TransactionType = StockTransactionType.INITIAL,
            Notes = "Product created",
            OccurredAt = now
        });

        SaveToDisk();
        return entity.Clone();
    }

    public Product Update(Product product)
    {
        Product? existing = _products.FirstOrDefault(p => p.ProductId == product.ProductId)
            ?? throw new KeyNotFoundException($"Product ID {product.ProductId} was not found.");

        int previousQty = existing.Quantity;
        DateTime now = DateTime.UtcNow;

        existing.SKU = product.SKU.Trim().ToUpperInvariant();
        existing.Name = product.Name.Trim();
        existing.Category = product.Category.Trim();
        existing.Supplier = product.Supplier.Trim();
        existing.UnitPrice = product.UnitPrice;
        existing.Quantity = product.Quantity;
        existing.ReorderThreshold = product.ReorderThreshold;
        existing.UpdatedAt = now;

        int delta = existing.Quantity - previousQty;
        if (delta != 0)
        {
            _transactions.Add(new StockTransaction
            {
                TransactionId = _nextTransactionId++,
                ProductId = existing.ProductId,
                SKU = existing.SKU,
                ProductName = existing.Name,
                ChangeAmount = delta,
                QuantityAfter = existing.Quantity,
                TransactionType = StockTransactionType.ADJUSTMENT,
                Notes = "Quantity updated during product edit",
                OccurredAt = now
            });
        }

        SaveToDisk();
        return existing.Clone();
    }

    public bool Delete(int productId)
    {
        int removed = _products.RemoveAll(p => p.ProductId == productId);
        if (removed > 0)
        {
            _transactions.RemoveAll(t => t.ProductId == productId);
            SaveToDisk();
            return true;
        }

        return false;
    }

    public Product AdjustStock(int productId, int changeAmount, StockTransactionType transactionType, string? notes)
    {
        Product? existing = _products.FirstOrDefault(p => p.ProductId == productId)
            ?? throw new KeyNotFoundException($"Product ID {productId} was not found.");

        int newQty = existing.Quantity + changeAmount;
        if (newQty < 0)
        {
            throw new InvalidOperationException(
                $"Insufficient stock for {existing.Name} ({existing.SKU}). Available: {existing.Quantity}, requested deduction: {Math.Abs(changeAmount)}.");
        }

        DateTime now = DateTime.UtcNow;
        existing.Quantity = newQty;
        existing.UpdatedAt = now;

        _transactions.Add(new StockTransaction
        {
            TransactionId = _nextTransactionId++,
            ProductId = existing.ProductId,
            SKU = existing.SKU,
            ProductName = existing.Name,
            ChangeAmount = changeAmount,
            QuantityAfter = newQty,
            TransactionType = transactionType,
            Notes = notes?.Trim() ?? string.Empty,
            OccurredAt = now
        });

        SaveToDisk();
        return existing.Clone();
    }

    public IReadOnlyList<StockTransaction> GetRecentTransactions(int maxCount = 100) =>
        _transactions
            .OrderByDescending(t => t.OccurredAt)
            .ThenByDescending(t => t.TransactionId)
            .Take(Math.Clamp(maxCount, 1, 500))
            .ToList();

    private void SeedSampleInventory()
    {
        (string Sku, string Name, string Category, string Supplier, decimal Price, int Qty, int Threshold)[] samples =
        [
            ("EL-1001", "Logitech MX Master 3S Mouse",        "Peripherals", "StarTech BD",       11500m, 24, 10),
            ("EL-1002", "Keychron K2 Mechanical Keyboard",    "Peripherals", "TechLand Dhaka",     9800m,  6, 10),
            ("EL-1003", "Dell 24\" IPS Full HD Monitor",      "Monitors",    "Ryans Computers",   22500m, 14,  5),
            ("EL-1004", "Samsung 1TB NVMe SSD (980 PRO)",     "Storage",     "Global Brand Pvt",  13200m,  3,  8),
            ("EL-1005", "UGREEN USB-C 7-in-1 Hub",            "Accessories", "UCC Bangladesh",     3450m, 42, 15),
            ("EL-1006", "TP-Link Archer AX55 Wi-Fi 6 Router", "Networking",  "Smart Tech BD",      7600m,  0,  6),
            ("EL-1007", "Anker 65W GaN USB-C Charger",        "Accessories", "StarTech BD",        4200m, 18, 10),
            ("EL-1008", "Corsair Vengeance 16GB DDR5 RAM",    "Components",  "Ryans Computers",    6900m,  4, 10),
            ("OF-2001", "A4 Printing Paper Ream (500 Sheets)","Office",      "Bashundhara Paper",   620m, 65, 20),
            ("OF-2002", "Thermal Barcode Label Roll (1000)",  "Office",      "Dhaka Office Mart",   480m,  5, 12)
        ];

        DateTime baseTime = DateTime.UtcNow.AddDays(-2);
        foreach (var item in samples)
        {
            var product = new Product
            {
                ProductId = _nextProductId++,
                SKU = item.Sku,
                Name = item.Name,
                Category = item.Category,
                Supplier = item.Supplier,
                UnitPrice = item.Price,
                Quantity = item.Qty,
                ReorderThreshold = item.Threshold,
                CreatedAt = baseTime,
                UpdatedAt = baseTime
            };
            _products.Add(product);
            _transactions.Add(new StockTransaction
            {
                TransactionId = _nextTransactionId++,
                ProductId = product.ProductId,
                SKU = product.SKU,
                ProductName = product.Name,
                ChangeAmount = product.Quantity,
                QuantityAfter = product.Quantity,
                TransactionType = StockTransactionType.INITIAL,
                Notes = "Initial sample seed load",
                OccurredAt = baseTime
            });
        }
    }

    private void LoadFromDisk()
    {
        if (string.IsNullOrWhiteSpace(_filePath) || !File.Exists(_filePath))
        {
            return;
        }

        string json = File.ReadAllText(_filePath);
        PersistedStore? store = JsonSerializer.Deserialize<PersistedStore>(json, JsonOptions);
        if (store is null)
        {
            return;
        }

        _products.Clear();
        _products.AddRange(store.Products);
        _transactions.Clear();
        _transactions.AddRange(store.Transactions);
        _nextProductId = _products.Count > 0 ? _products.Max(p => p.ProductId) + 1 : 1;
        _nextTransactionId = _transactions.Count > 0 ? _transactions.Max(t => t.TransactionId) + 1 : 1;
    }

    private void SaveToDisk()
    {
        if (string.IsNullOrWhiteSpace(_filePath))
        {
            return;
        }

        string? dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var store = new PersistedStore
        {
            Products = _products,
            Transactions = _transactions
        };

        File.WriteAllText(_filePath, JsonSerializer.Serialize(store, JsonOptions));
    }

    private sealed class PersistedStore
    {
        public List<Product> Products { get; set; } = [];
        public List<StockTransaction> Transactions { get; set; } = [];
    }
}
