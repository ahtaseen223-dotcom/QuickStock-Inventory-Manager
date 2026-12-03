using QuickStock.Core.Data;
using QuickStock.Core.Models;
using QuickStock.Core.Services;
using Xunit;

namespace QuickStock.Tests;

public sealed class InventoryServiceTests
{
    private static InventoryService CreateCleanService() =>
        new(new LocalJsonProductRepository(filePath: null, seedDefaultsIfEmpty: false));

    [Fact]
    public void AddProduct_NormalizesSkuAndPersistsRecord()
    {
        InventoryService service = CreateCleanService();

        Product created = service.AddProduct(new Product
        {
            SKU = "  el-9001 ",
            Name = "USB-C Docking Station",
            Category = "Accessories",
            Supplier = "StarTech BD",
            UnitPrice = 4500m,
            Quantity = 25,
            ReorderThreshold = 10
        });

        Assert.True(created.ProductId > 0);
        Assert.Equal("EL-9001", created.SKU);
        Assert.Equal(StockStatus.InStock, created.Status);
        Assert.Single(service.GetAllProducts());
    }

    [Fact]
    public void AddProduct_RejectsDuplicateSkuCaseInsensitively()
    {
        InventoryService service = CreateCleanService();

        service.AddProduct(new Product
        {
            SKU = "KB-101",
            Name = "Mechanical Keyboard",
            Category = "Peripherals",
            UnitPrice = 7500m,
            Quantity = 12,
            ReorderThreshold = 5
        });

        Assert.Throws<InvalidOperationException>(() => service.AddProduct(new Product
        {
            SKU = "kb-101",
            Name = "Duplicate Keyboard",
            Category = "Peripherals",
            UnitPrice = 8000m,
            Quantity = 8,
            ReorderThreshold = 4
        }));
    }

    [Fact]
    public void DeductStock_RaisesAutomatedLowStockAlertWhenDroppingBelowThreshold()
    {
        InventoryService service = CreateCleanService();
        StockAlert? triggeredAlert = null;
        service.LowStockDetected += (_, alert) => triggeredAlert = alert;

        Product created = service.AddProduct(new Product
        {
            SKU = "SSD-500",
            Name = "Samsung 1TB NVMe SSD",
            Category = "Storage",
            UnitPrice = 13200m,
            Quantity = 12,
            ReorderThreshold = 8
        });

        Assert.Null(triggeredAlert);

        Product updated = service.DeductStock(created.ProductId, 6, "Fulfilled order #104");

        Assert.Equal(6, updated.Quantity);
        Assert.True(updated.IsLowStock);
        Assert.NotNull(triggeredAlert);
        Assert.Equal("SSD-500", triggeredAlert!.SKU);
        Assert.Equal(StockStatus.LowStock, triggeredAlert.Severity);
    }

    [Fact]
    public void DeductStock_ThrowsWhenDeductionExceedsAvailableQuantity()
    {
        InventoryService service = CreateCleanService();
        Product created = service.AddProduct(new Product
        {
            SKU = "MON-24",
            Name = "Dell 24-inch Monitor",
            Category = "Monitors",
            UnitPrice = 22500m,
            Quantity = 3,
            ReorderThreshold = 5
        });

        Assert.Throws<InvalidOperationException>(() => service.DeductStock(created.ProductId, 5));
        Assert.Equal(3, service.GetProductById(created.ProductId)!.Quantity);
    }

    [Fact]
    public void RestockProduct_ClearsLowStockStatusAndLogsTransaction()
    {
        InventoryService service = CreateCleanService();
        Product created = service.AddProduct(new Product
        {
            SKU = "RTR-06",
            Name = "Wi-Fi 6 Router",
            Category = "Networking",
            UnitPrice = 7600m,
            Quantity = 0,
            ReorderThreshold = 6
        });

        Assert.Equal(StockStatus.OutOfStock, created.Status);
        Assert.Single(service.GetActiveAlerts());

        Product restocked = service.RestockProduct(created.ProductId, 15, "Supplier shipment received");

        Assert.Equal(15, restocked.Quantity);
        Assert.False(restocked.IsLowStock);
        Assert.Empty(service.GetActiveAlerts());
        Assert.Equal(2, service.GetRecentTransactions().Count); // INITIAL + RESTOCK
    }

    [Fact]
    public void UpdateAndDeleteProduct_ModifyInventoryAccurately()
    {
        InventoryService service = CreateCleanService();
        Product created = service.AddProduct(new Product
        {
            SKU = "CHG-65",
            Name = "65W GaN Charger",
            Category = "Accessories",
            UnitPrice = 4000m,
            Quantity = 20,
            ReorderThreshold = 8
        });

        created.UnitPrice = 4200m;
        created.Quantity = 18;
        Product updated = service.UpdateProduct(created);

        Assert.Equal(4200m, updated.UnitPrice);
        Assert.Equal(18, updated.Quantity);

        bool deleted = service.DeleteProduct(created.ProductId);
        Assert.True(deleted);
        Assert.Empty(service.GetAllProducts());
    }

    [Fact]
    public void SearchAndSummary_ReturnAccurateFilteredResultsAndMetrics()
    {
        var repo = new LocalJsonProductRepository(filePath: null, seedDefaultsIfEmpty: true);
        var service = new InventoryService(repo);

        InventorySummary summary = service.GetSummary();
        Assert.Equal(10, summary.TotalProducts);
        Assert.True(summary.LowStockCount >= 4);
        Assert.Equal(1, summary.OutOfStockCount);

        IReadOnlyList<Product> lowOnly = service.SearchProducts(null, "All Categories", lowStockOnly: true);
        Assert.Equal(summary.LowStockCount, lowOnly.Count);
        Assert.All(lowOnly, p => Assert.True(p.IsLowStock));

        IReadOnlyList<Product> ssdMatches = service.SearchProducts("NVMe", null, lowStockOnly: false);
        Assert.Single(ssdMatches);
        Assert.Equal("EL-1004", ssdMatches[0].SKU);
    }
}
