using Microsoft.Data.SqlClient;

namespace QuickStock.Core.Data;

/// <summary>
/// Manages Microsoft SQL Server connections, connectivity diagnostics, and idempotent schema initialization.
/// </summary>
public sealed class DatabaseHelper
{
    public string ConnectionString { get; }
    private readonly int _timeoutSeconds;

    public DatabaseHelper(string connectionString, int timeoutSeconds = 4)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string cannot be empty.", nameof(connectionString));
        }

        ConnectionString = connectionString;
        _timeoutSeconds = Math.Max(1, timeoutSeconds);
    }

    public SqlConnection CreateConnection()
    {
        var builder = new SqlConnectionStringBuilder(ConnectionString);
        if (builder.ConnectTimeout == 15)
        {
            builder.ConnectTimeout = _timeoutSeconds;
        }

        return new SqlConnection(builder.ConnectionString);
    }

    /// <summary>
    /// Tests whether the configured SQL Server instance and database are reachable.
    /// </summary>
    public bool TryTestConnection(out string? errorMessage)
    {
        try
        {
            using SqlConnection connection = CreateConnection();
            connection.Open();
            using var cmd = new SqlCommand("SELECT 1", connection);
            cmd.ExecuteScalar();
            errorMessage = null;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Ensures the QuickStock database and core tables exist when connecting to a fresh SQL Server instance.
    /// </summary>
    public void EnsureDatabaseAndTablesExist()
    {
        var builder = new SqlConnectionStringBuilder(ConnectionString);
        string targetDatabase = string.IsNullOrWhiteSpace(builder.InitialCatalog)
            ? "QuickStockDB"
            : builder.InitialCatalog;

        // Validate database identifier to prevent malformed SQL
        if (!targetDatabase.All(c => char.IsLetterOrDigit(c) || c == '_'))
        {
            throw new InvalidOperationException("Database name must contain only letters, digits, or underscores.");
        }

        // Step 1: Connect to master and create the database if needed
        var masterBuilder = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = "master",
            ConnectTimeout = _timeoutSeconds
        };

        using (var masterConn = new SqlConnection(masterBuilder.ConnectionString))
        {
            masterConn.Open();
            string createDbSql = $"""
                IF DB_ID(N'{targetDatabase}') IS NULL
                BEGIN
                    CREATE DATABASE [{targetDatabase}];
                END
                """;
            using var cmd = new SqlCommand(createDbSql, masterConn);
            cmd.ExecuteNonQuery();
        }

        // Step 2: Create tables inside the target database if they do not exist
        using SqlConnection appConn = CreateConnection();
        appConn.Open();

        const string createTablesSql = """
            IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Products (
                    ProductId         INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    SKU               NVARCHAR(40)      NOT NULL,
                    Name              NVARCHAR(150)     NOT NULL,
                    Category          NVARCHAR(80)      NOT NULL,
                    Supplier          NVARCHAR(120)     NOT NULL DEFAULT (N'General Supplier'),
                    UnitPrice         DECIMAL(12, 2)    NOT NULL,
                    Quantity          INT               NOT NULL DEFAULT (0),
                    ReorderThreshold  INT               NOT NULL DEFAULT (10),
                    CreatedAt         DATETIME2(0)      NOT NULL DEFAULT (SYSUTCDATETIME()),
                    UpdatedAt         DATETIME2(0)      NOT NULL DEFAULT (SYSUTCDATETIME()),
                    CONSTRAINT UQ_Products_SKU              UNIQUE (SKU),
                    CONSTRAINT CK_Products_UnitPrice        CHECK (UnitPrice >= 0),
                    CONSTRAINT CK_Products_Quantity         CHECK (Quantity >= 0),
                    CONSTRAINT CK_Products_ReorderThreshold CHECK (ReorderThreshold >= 0)
                );
                CREATE INDEX IX_Products_Category ON dbo.Products (Category);
                CREATE INDEX IX_Products_LowStock ON dbo.Products (Quantity, ReorderThreshold);
            END

            IF OBJECT_ID(N'dbo.StockTransactions', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.StockTransactions (
                    TransactionId     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    ProductId         INT               NOT NULL,
                    ChangeAmount      INT               NOT NULL,
                    QuantityAfter     INT               NOT NULL,
                    TransactionType   NVARCHAR(20)      NOT NULL,
                    Notes             NVARCHAR(300)     NULL,
                    OccurredAt        DATETIME2(0)      NOT NULL DEFAULT (SYSUTCDATETIME()),
                    CONSTRAINT FK_StockTransactions_Products
                        FOREIGN KEY (ProductId) REFERENCES dbo.Products(ProductId) ON DELETE CASCADE,
                    CONSTRAINT CK_StockTransactions_Type
                        CHECK (TransactionType IN (N'INITIAL', N'RESTOCK', N'DEDUCT', N'ADJUSTMENT')),
                    CONSTRAINT CK_StockTransactions_QtyAfter
                        CHECK (QuantityAfter >= 0)
                );
                CREATE INDEX IX_StockTransactions_ProductId ON dbo.StockTransactions (ProductId, OccurredAt DESC);
            END
            """;

        using var tableCmd = new SqlCommand(createTablesSql, appConn);
        tableCmd.ExecuteNonQuery();
    }
}
