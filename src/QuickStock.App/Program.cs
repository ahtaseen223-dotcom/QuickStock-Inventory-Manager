using QuickStock.App.Forms;
using QuickStock.Core.Data;
using QuickStock.Core.Services;

namespace QuickStock.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        string baseDir = AppContext.BaseDirectory;
        string configPath = Path.Combine(baseDir, "appsettings.json");
        string fallbackFile = Path.Combine(baseDir, "local_inventory.json");

        DatabaseConfig config = DatabaseConfig.Load(configPath);
        IProductRepository repository = InitializeRepository(config, fallbackFile, out string? connectionNotice);
        var service = new InventoryService(repository);

        Application.Run(new MainForm(service, config, configPath, fallbackFile, connectionNotice));
    }

    internal static IProductRepository InitializeRepository(
        DatabaseConfig config,
        string fallbackFile,
        out string? notice)
    {
        try
        {
            var helper = new DatabaseHelper(config.ConnectionString, config.ConnectionTimeoutSeconds);
            if (config.AutoInitializeSchema)
            {
                helper.EnsureDatabaseAndTablesExist();
            }

            if (helper.TryTestConnection(out _))
            {
                notice = null;
                return new SqlProductRepository(helper);
            }
        }
        catch (Exception ex)
        {
            notice = $"SQL Server unreachable ({ex.Message}). Running with Local JSON Fallback so you can test all features offline. Click 'DB Settings' anytime to connect to SQL Server.";
            return new LocalJsonProductRepository(fallbackFile, seedDefaultsIfEmpty: true);
        }

        notice = "SQL Server unreachable. Running with Local JSON Fallback. Click 'DB Settings' anytime to connect to SQL Server.";
        return new LocalJsonProductRepository(fallbackFile, seedDefaultsIfEmpty: true);
    }
}
