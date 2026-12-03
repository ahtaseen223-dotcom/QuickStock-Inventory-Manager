using System.Text.Json;

namespace QuickStock.Core.Data;

/// <summary>
/// Configuration model loaded from appsettings.json for Microsoft SQL Server connectivity.
/// </summary>
public sealed class DatabaseConfig
{
    public string ConnectionString { get; set; } =
        "Server=(localdb)\\MSSQLLocalDB;Database=QuickStockDB;Trusted_Connection=True;TrustServerCertificate=True;";

    public bool AutoInitializeSchema { get; set; } = true;
    public int ConnectionTimeoutSeconds { get; set; } = 4;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static DatabaseConfig Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new DatabaseConfig();
        }

        try
        {
            string json = File.ReadAllText(filePath);
            using JsonDocument doc = JsonDocument.Parse(json);

            var config = new DatabaseConfig();
            if (doc.RootElement.TryGetProperty("Database", out JsonElement dbSection))
            {
                if (dbSection.TryGetProperty("ConnectionString", out JsonElement cs) &&
                    !string.IsNullOrWhiteSpace(cs.GetString()))
                {
                    config.ConnectionString = cs.GetString()!;
                }

                if (dbSection.TryGetProperty("AutoInitializeSchema", out JsonElement autoInit) &&
                    autoInit.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    config.AutoInitializeSchema = autoInit.GetBoolean();
                }

                if (dbSection.TryGetProperty("ConnectionTimeoutSeconds", out JsonElement timeout) &&
                    timeout.TryGetInt32(out int seconds) && seconds > 0)
                {
                    config.ConnectionTimeoutSeconds = seconds;
                }
            }

            return config;
        }
        catch
        {
            return new DatabaseConfig();
        }
    }

    public void Save(string filePath)
    {
        var payload = new
        {
            Database = new
            {
                ConnectionString,
                AutoInitializeSchema,
                ConnectionTimeoutSeconds
            }
        };

        string? directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(filePath, JsonSerializer.Serialize(payload, JsonOptions));
    }
}
