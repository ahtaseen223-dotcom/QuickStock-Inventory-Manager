using System.Data;
using Microsoft.Data.SqlClient;
using QuickStock.Core.Models;

namespace QuickStock.Core.Data;

/// <summary>
/// Production Microsoft SQL Server repository built with parameterized ADO.NET queries and explicit transactions.
/// </summary>
public sealed class SqlProductRepository : IProductRepository
{
    private readonly DatabaseHelper _db;

    public SqlProductRepository(DatabaseHelper databaseHelper)
    {
        _db = databaseHelper ?? throw new ArgumentNullException(nameof(databaseHelper));
    }

    public string ProviderName => "Microsoft SQL Server";

    public IReadOnlyList<Product> GetAll()
    {
        const string sql = """
            SELECT ProductId, SKU, Name, Category, Supplier, UnitPrice, Quantity, ReorderThreshold, CreatedAt, UpdatedAt
            FROM dbo.Products
            ORDER BY Name ASC;
            """;

        var products = new List<Product>();
        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            products.Add(MapProduct(reader));
        }

        return products;
    }

    public Product? GetById(int productId)
    {
        const string sql = """
            SELECT ProductId, SKU, Name, Category, Supplier, UnitPrice, Quantity, ReorderThreshold, CreatedAt, UpdatedAt
            FROM dbo.Products
            WHERE ProductId = @ProductId;
            """;

        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

        using SqlDataReader reader = command.ExecuteReader();
        return reader.Read() ? MapProduct(reader) : null;
    }

    public Product? GetBySku(string sku)
    {
        const string sql = """
            SELECT ProductId, SKU, Name, Category, Supplier, UnitPrice, Quantity, ReorderThreshold, CreatedAt, UpdatedAt
            FROM dbo.Products
            WHERE UPPER(SKU) = UPPER(@SKU);
            """;

        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@SKU", SqlDbType.NVarChar, 40).Value = sku.Trim();

        using SqlDataReader reader = command.ExecuteReader();
        return reader.Read() ? MapProduct(reader) : null;
    }

    public IReadOnlyList<Product> Search(string? searchTerm, string? category, bool lowStockOnly)
    {
        const string sql = """
            SELECT ProductId, SKU, Name, Category, Supplier, UnitPrice, Quantity, ReorderThreshold, CreatedAt, UpdatedAt
            FROM dbo.Products
            WHERE (@SearchTerm IS NULL OR SKU LIKE @Pattern OR Name LIKE @Pattern OR Supplier LIKE @Pattern)
              AND (@Category IS NULL OR Category = @Category)
              AND (@LowStockOnly = 0 OR Quantity <= ReorderThreshold)
            ORDER BY
                CASE WHEN Quantity <= ReorderThreshold THEN 0 ELSE 1 END,
                Quantity ASC,
                Name ASC;
            """;

        string? normalizedTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
        string? normalizedCategory = string.IsNullOrWhiteSpace(category) ||
                                     category.Equals("All Categories", StringComparison.OrdinalIgnoreCase)
            ? null
            : category.Trim();

        var products = new List<Product>();
        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 150).Value = (object?)normalizedTerm ?? DBNull.Value;
        command.Parameters.Add("@Pattern", SqlDbType.NVarChar, 160).Value = normalizedTerm is null
            ? DBNull.Value
            : $"%{normalizedTerm}%";
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = (object?)normalizedCategory ?? DBNull.Value;
        command.Parameters.Add("@LowStockOnly", SqlDbType.Bit).Value = lowStockOnly;

        using SqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            products.Add(MapProduct(reader));
        }

        return products;
    }

    public IReadOnlyList<Product> GetLowStockProducts()
    {
        const string sql = """
            SELECT ProductId, SKU, Name, Category, Supplier, UnitPrice, Quantity, ReorderThreshold, CreatedAt, UpdatedAt
            FROM dbo.Products
            WHERE Quantity <= ReorderThreshold
            ORDER BY Quantity ASC, Name ASC;
            """;

        var products = new List<Product>();
        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            products.Add(MapProduct(reader));
        }

        return products;
    }

    public IReadOnlyList<string> GetCategories()
    {
        const string sql = "SELECT DISTINCT Category FROM dbo.Products ORDER BY Category ASC;";

        var categories = new List<string>();
        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        while (reader.Read())
        {
            categories.Add(reader.GetString(0));
        }

        return categories;
    }

    public Product Add(Product product)
    {
        const string insertProductSql = """
            INSERT INTO dbo.Products (SKU, Name, Category, Supplier, UnitPrice, Quantity, ReorderThreshold, CreatedAt, UpdatedAt)
            OUTPUT INSERTED.ProductId, INSERTED.CreatedAt, INSERTED.UpdatedAt
            VALUES (@SKU, @Name, @Category, @Supplier, @UnitPrice, @Quantity, @ReorderThreshold, SYSUTCDATETIME(), SYSUTCDATETIME());
            """;

        const string insertTxnSql = """
            INSERT INTO dbo.StockTransactions (ProductId, ChangeAmount, QuantityAfter, TransactionType, Notes)
            VALUES (@ProductId, @ChangeAmount, @QuantityAfter, N'INITIAL', N'Product created');
            """;

        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using SqlTransaction tx = connection.BeginTransaction();

        try
        {
            int newId;
            DateTime createdAt;
            DateTime updatedAt;

            using (var cmd = new SqlCommand(insertProductSql, connection, tx))
            {
                cmd.Parameters.Add("@SKU", SqlDbType.NVarChar, 40).Value = product.SKU.Trim().ToUpperInvariant();
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = product.Name.Trim();
                cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = product.Category.Trim();
                cmd.Parameters.Add("@Supplier", SqlDbType.NVarChar, 120).Value = product.Supplier.Trim();
                SqlParameter priceParam = cmd.Parameters.Add("@UnitPrice", SqlDbType.Decimal);
                priceParam.Precision = 12;
                priceParam.Scale = 2;
                priceParam.Value = product.UnitPrice;
                cmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = product.Quantity;
                cmd.Parameters.Add("@ReorderThreshold", SqlDbType.Int).Value = product.ReorderThreshold;

                using SqlDataReader reader = cmd.ExecuteReader();
                reader.Read();
                newId = reader.GetInt32(0);
                createdAt = reader.GetDateTime(1);
                updatedAt = reader.GetDateTime(2);
            }

            using (var txnCmd = new SqlCommand(insertTxnSql, connection, tx))
            {
                txnCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = newId;
                txnCmd.Parameters.Add("@ChangeAmount", SqlDbType.Int).Value = product.Quantity;
                txnCmd.Parameters.Add("@QuantityAfter", SqlDbType.Int).Value = product.Quantity;
                txnCmd.ExecuteNonQuery();
            }

            tx.Commit();

            Product saved = product.Clone();
            saved.ProductId = newId;
            saved.SKU = product.SKU.Trim().ToUpperInvariant();
            saved.CreatedAt = createdAt;
            saved.UpdatedAt = updatedAt;
            return saved;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public Product Update(Product product)
    {
        const string selectQtySql = "SELECT Quantity FROM dbo.Products WITH (UPDLOCK, ROWLOCK) WHERE ProductId = @ProductId;";
        const string updateSql = """
            UPDATE dbo.Products
            SET SKU              = @SKU,
                Name             = @Name,
                Category         = @Category,
                Supplier         = @Supplier,
                UnitPrice        = @UnitPrice,
                Quantity         = @Quantity,
                ReorderThreshold = @ReorderThreshold,
                UpdatedAt        = SYSUTCDATETIME()
            OUTPUT INSERTED.UpdatedAt
            WHERE ProductId = @ProductId;
            """;
        const string insertTxnSql = """
            INSERT INTO dbo.StockTransactions (ProductId, ChangeAmount, QuantityAfter, TransactionType, Notes)
            VALUES (@ProductId, @ChangeAmount, @QuantityAfter, N'ADJUSTMENT', N'Quantity updated during product edit');
            """;

        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using SqlTransaction tx = connection.BeginTransaction();

        try
        {
            int previousQty;
            using (var checkCmd = new SqlCommand(selectQtySql, connection, tx))
            {
                checkCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = product.ProductId;
                object? scalar = checkCmd.ExecuteScalar();
                if (scalar is null || scalar == DBNull.Value)
                {
                    throw new KeyNotFoundException($"Product ID {product.ProductId} was not found.");
                }

                previousQty = Convert.ToInt32(scalar);
            }

            DateTime updatedAt;
            using (var cmd = new SqlCommand(updateSql, connection, tx))
            {
                cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = product.ProductId;
                cmd.Parameters.Add("@SKU", SqlDbType.NVarChar, 40).Value = product.SKU.Trim().ToUpperInvariant();
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = product.Name.Trim();
                cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = product.Category.Trim();
                cmd.Parameters.Add("@Supplier", SqlDbType.NVarChar, 120).Value = product.Supplier.Trim();
                SqlParameter priceParam = cmd.Parameters.Add("@UnitPrice", SqlDbType.Decimal);
                priceParam.Precision = 12;
                priceParam.Scale = 2;
                priceParam.Value = product.UnitPrice;
                cmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = product.Quantity;
                cmd.Parameters.Add("@ReorderThreshold", SqlDbType.Int).Value = product.ReorderThreshold;

                updatedAt = Convert.ToDateTime(cmd.ExecuteScalar());
            }

            int delta = product.Quantity - previousQty;
            if (delta != 0)
            {
                using var txnCmd = new SqlCommand(insertTxnSql, connection, tx);
                txnCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = product.ProductId;
                txnCmd.Parameters.Add("@ChangeAmount", SqlDbType.Int).Value = delta;
                txnCmd.Parameters.Add("@QuantityAfter", SqlDbType.Int).Value = product.Quantity;
                txnCmd.ExecuteNonQuery();
            }

            tx.Commit();

            Product saved = product.Clone();
            saved.SKU = product.SKU.Trim().ToUpperInvariant();
            saved.UpdatedAt = updatedAt;
            return saved;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public bool Delete(int productId)
    {
        const string sql = "DELETE FROM dbo.Products WHERE ProductId = @ProductId;";

        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
        return command.ExecuteNonQuery() > 0;
    }

    public Product AdjustStock(int productId, int changeAmount, StockTransactionType transactionType, string? notes)
    {
        const string lockSql = """
            SELECT ProductId, SKU, Name, Category, Supplier, UnitPrice, Quantity, ReorderThreshold, CreatedAt, UpdatedAt
            FROM dbo.Products WITH (UPDLOCK, ROWLOCK)
            WHERE ProductId = @ProductId;
            """;

        const string updateQtySql = """
            UPDATE dbo.Products
            SET Quantity  = @NewQuantity,
                UpdatedAt = SYSUTCDATETIME()
            OUTPUT INSERTED.UpdatedAt
            WHERE ProductId = @ProductId;
            """;

        const string insertTxnSql = """
            INSERT INTO dbo.StockTransactions (ProductId, ChangeAmount, QuantityAfter, TransactionType, Notes)
            VALUES (@ProductId, @ChangeAmount, @QuantityAfter, @TransactionType, @Notes);
            """;

        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using SqlTransaction tx = connection.BeginTransaction();

        try
        {
            Product? current;
            using (var lockCmd = new SqlCommand(lockSql, connection, tx))
            {
                lockCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                using SqlDataReader reader = lockCmd.ExecuteReader();
                current = reader.Read() ? MapProduct(reader) : null;
            }

            if (current is null)
            {
                throw new KeyNotFoundException($"Product ID {productId} was not found.");
            }

            int newQuantity = current.Quantity + changeAmount;
            if (newQuantity < 0)
            {
                throw new InvalidOperationException(
                    $"Insufficient stock for {current.Name} ({current.SKU}). Available: {current.Quantity}, requested deduction: {Math.Abs(changeAmount)}.");
            }

            DateTime updatedAt;
            using (var updateCmd = new SqlCommand(updateQtySql, connection, tx))
            {
                updateCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                updateCmd.Parameters.Add("@NewQuantity", SqlDbType.Int).Value = newQuantity;
                updatedAt = Convert.ToDateTime(updateCmd.ExecuteScalar());
            }

            using (var txnCmd = new SqlCommand(insertTxnSql, connection, tx))
            {
                txnCmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                txnCmd.Parameters.Add("@ChangeAmount", SqlDbType.Int).Value = changeAmount;
                txnCmd.Parameters.Add("@QuantityAfter", SqlDbType.Int).Value = newQuantity;
                txnCmd.Parameters.Add("@TransactionType", SqlDbType.NVarChar, 20).Value = transactionType.ToString();
                txnCmd.Parameters.Add("@Notes", SqlDbType.NVarChar, 300).Value =
                    string.IsNullOrWhiteSpace(notes) ? DBNull.Value : notes.Trim();
                txnCmd.ExecuteNonQuery();
            }

            tx.Commit();

            current.Quantity = newQuantity;
            current.UpdatedAt = updatedAt;
            return current;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public IReadOnlyList<StockTransaction> GetRecentTransactions(int maxCount = 100)
    {
        const string sql = """
            SELECT TOP (@MaxCount)
                t.TransactionId,
                t.ProductId,
                p.SKU,
                p.Name AS ProductName,
                t.ChangeAmount,
                t.QuantityAfter,
                t.TransactionType,
                ISNULL(t.Notes, N'') AS Notes,
                t.OccurredAt
            FROM dbo.StockTransactions t
            INNER JOIN dbo.Products p ON p.ProductId = t.ProductId
            ORDER BY t.OccurredAt DESC, t.TransactionId DESC;
            """;

        var list = new List<StockTransaction>();
        using SqlConnection connection = _db.CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@MaxCount", SqlDbType.Int).Value = Math.Clamp(maxCount, 1, 500);

        using SqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            Enum.TryParse(reader.GetString(6), ignoreCase: true, out StockTransactionType txType);
            list.Add(new StockTransaction
            {
                TransactionId = reader.GetInt32(0),
                ProductId = reader.GetInt32(1),
                SKU = reader.GetString(2),
                ProductName = reader.GetString(3),
                ChangeAmount = reader.GetInt32(4),
                QuantityAfter = reader.GetInt32(5),
                TransactionType = txType,
                Notes = reader.GetString(7),
                OccurredAt = reader.GetDateTime(8)
            });
        }

        return list;
    }

    private static Product MapProduct(SqlDataReader reader) => new()
    {
        ProductId = reader.GetInt32(0),
        SKU = reader.GetString(1),
        Name = reader.GetString(2),
        Category = reader.GetString(3),
        Supplier = reader.GetString(4),
        UnitPrice = reader.GetDecimal(5),
        Quantity = reader.GetInt32(6),
        ReorderThreshold = reader.GetInt32(7),
        CreatedAt = reader.GetDateTime(8),
        UpdatedAt = reader.GetDateTime(9)
    };
}
