using System.Globalization;
using QuickStock.Core.Data;
using QuickStock.Core.Models;
using QuickStock.Core.Services;

namespace QuickStock.App.Forms;

public sealed class MainForm : Form
{
    private InventoryService _service;
    private readonly DatabaseConfig _config;
    private readonly string _configPath;
    private readonly string _fallbackFile;
    private readonly string? _startupNotice;

    // Header & status controls
    private Panel _headerPanel = null!;
    private Button _btnDbSettings = null!;
    private Label _lblProviderBadge = null!;
    private Label _lblStatusText = null!;

    // KPI card value labels
    private Label _lblKpiProducts = null!;
    private Label _lblKpiUnits = null!;
    private Label _lblKpiValue = null!;
    private Label _lblKpiAlerts = null!;

    // Alert banner
    private Panel _alertBanner = null!;
    private Label _lblAlertBannerText = null!;

    // Filters
    private TextBox _txtSearch = null!;
    private ComboBox _cboCategory = null!;
    private CheckBox _chkLowStockOnly = null!;

    // Grid
    private DataGridView _grid = null!;

    // Action buttons requiring row selection
    private Button _btnEdit = null!;
    private Button _btnAdjustStock = null!;
    private Button _btnDelete = null!;

    private IReadOnlyList<Product> _currentView = [];

    private static readonly Color BgCanvas = Color.FromArgb(244, 247, 251);
    private static readonly Color HeaderDark = Color.FromArgb(15, 23, 42);
    private static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
    private static readonly Color AccentGreen = Color.FromArgb(22, 163, 74);
    private static readonly Color AccentAmber = Color.FromArgb(217, 119, 6);
    private static readonly Color AccentRed = Color.FromArgb(220, 38, 38);

    public MainForm(
        InventoryService service,
        DatabaseConfig config,
        string configPath,
        string fallbackFile,
        string? startupNotice = null)
    {
        _service = service;
        _config = config;
        _configPath = configPath;
        _fallbackFile = fallbackFile;
        _startupNotice = startupNotice;

        _service.LowStockDetected += OnLowStockDetected;

        InitializeUi();
        Shown += OnFormShown;
    }

    private void InitializeUi()
    {
        Text = "QuickStock — Inventory Management System";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1080, 680);
        Size = new Size(1240, 760);
        BackColor = BgCanvas;
        Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

        // 1. Top Header Bar
        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = HeaderDark,
            Padding = new Padding(20, 12, 20, 12)
        };

        var titleLabel = new Label
        {
            Text = "QuickStock",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 10)
        };

        var subtitleLabel = new Label
        {
            Text = "Inventory Management & Automated Low-Stock Alert System",
            ForeColor = Color.FromArgb(148, 163, 184),
            Font = new Font("Segoe UI", 9F),
            AutoSize = true,
            Location = new Point(22, 38)
        };

        _lblProviderBadge = new Label
        {
            AutoSize = true,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(30, 64, 175),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Padding = new Padding(10, 5, 10, 5),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        _btnDbSettings = new Button
        {
            Text = "DB Settings",
            Size = new Size(104, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(30, 41, 59),
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        _btnDbSettings.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
        _btnDbSettings.Click += (_, _) => OpenConnectionSettings();

        _headerPanel.Controls.Add(titleLabel);
        _headerPanel.Controls.Add(subtitleLabel);
        _headerPanel.Controls.Add(_lblProviderBadge);
        _headerPanel.Controls.Add(_btnDbSettings);
        _headerPanel.Resize += (_, _) => PositionHeaderRightControls();

        // 2. KPI Summary Cards Row
        var kpiTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 104,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(16, 14, 16, 6),
            BackColor = BgCanvas
        };
        for (int i = 0; i < 4; i++)
        {
            kpiTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        }

        kpiTable.Controls.Add(CreateKpiCard("TOTAL PRODUCTS", AccentBlue, out _lblKpiProducts), 0, 0);
        kpiTable.Controls.Add(CreateKpiCard("TOTAL UNITS IN STOCK", AccentGreen, out _lblKpiUnits), 1, 0);
        kpiTable.Controls.Add(CreateKpiCard("INVENTORY VALUE (BDT)", Color.FromArgb(124, 58, 237), out _lblKpiValue), 2, 0);
        kpiTable.Controls.Add(CreateKpiCard("LOW-STOCK ALERTS", AccentRed, out _lblKpiAlerts), 3, 0);

        // 3. Automated Low-Stock Alert Banner (visible whenever alerts exist)
        _alertBanner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = Color.FromArgb(254, 242, 242),
            Padding = new Padding(20, 0, 20, 0),
            Visible = false
        };

        _lblAlertBannerText = new Label
        {
            AutoSize = true,
            ForeColor = Color.FromArgb(153, 27, 27),
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Location = new Point(20, 11)
        };

        var btnViewAlertsBanner = new Button
        {
            Text = "Review Low-Stock Alerts",
            Size = new Size(176, 28),
            FlatStyle = FlatStyle.Flat,
            BackColor = AccentRed,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        btnViewAlertsBanner.FlatAppearance.BorderSize = 0;
        btnViewAlertsBanner.Click += (_, _) => OpenLowStockAlerts();

        _alertBanner.Controls.Add(_lblAlertBannerText);
        _alertBanner.Controls.Add(btnViewAlertsBanner);
        _alertBanner.Resize += (_, _) =>
        {
            btnViewAlertsBanner.Location = new Point(_alertBanner.Width - btnViewAlertsBanner.Width - 20, 7);
        };

        // 4. Filter & Action Toolbar
        var toolbarPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 96,
            BackColor = BgCanvas,
            Padding = new Padding(16, 8, 16, 8)
        };

        // Row 1: Search + Filters
        var lblSearch = new Label
        {
            Text = "Search:",
            AutoSize = true,
            Location = new Point(18, 15),
            ForeColor = Color.FromArgb(51, 65, 85),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };

        _txtSearch = new TextBox
        {
            PlaceholderText = "Filter by SKU, product name, or supplier...",
            Location = new Point(76, 11),
            Width = 300
        };
        _txtSearch.TextChanged += (_, _) => ApplyFilters();

        var lblCategory = new Label
        {
            Text = "Category:",
            AutoSize = true,
            Location = new Point(392, 15),
            ForeColor = Color.FromArgb(51, 65, 85),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };

        _cboCategory = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(464, 11),
            Width = 170
        };
        _cboCategory.SelectedIndexChanged += OnCategoryChanged;

        _chkLowStockOnly = new CheckBox
        {
            Text = "Show Low-Stock Only",
            AutoSize = true,
            Location = new Point(650, 14),
            ForeColor = AccentRed,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };
        _chkLowStockOnly.CheckedChanged += (_, _) => ApplyFilters();

        var btnClearFilters = new Button
        {
            Text = "Reset Filters",
            Location = new Point(822, 10),
            Size = new Size(96, 27),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            Cursor = Cursors.Hand
        };
        btnClearFilters.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnClearFilters.Click += (_, _) =>
        {
            _txtSearch.Clear();
            if (_cboCategory.Items.Count > 0) _cboCategory.SelectedIndex = 0;
            _chkLowStockOnly.Checked = false;
        };

        // Row 2: Action buttons
        var actionFlow = new FlowLayoutPanel
        {
            Location = new Point(16, 50),
            Size = new Size(1180, 40),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            WrapContents = false
        };

        Button btnAdd = CreateActionButton("+ Add Product", AccentBlue, Color.White, (_, _) => AddNewProduct());
        _btnEdit = CreateActionButton("Edit Selected", Color.White, HeaderDark, (_, _) => EditSelectedProduct());
        _btnAdjustStock = CreateActionButton("Restock / Deduct", AccentGreen, Color.White, (_, _) => AdjustSelectedStock());
        _btnDelete = CreateActionButton("Delete", AccentRed, Color.White, (_, _) => DeleteSelectedProduct());
        Button btnAlerts = CreateActionButton("Low-Stock Monitor", AccentAmber, Color.White, (_, _) => OpenLowStockAlerts());
        Button btnHistory = CreateActionButton("Stock History", Color.White, HeaderDark, (_, _) => OpenTransactionHistory());
        Button btnExport = CreateActionButton("Export CSV", Color.White, HeaderDark, (_, _) => ExportCurrentViewCsv());
        Button btnRefresh = CreateActionButton("Refresh", Color.White, HeaderDark, (_, _) => RefreshDashboard());

        actionFlow.Controls.AddRange(
        [
            btnAdd, _btnEdit, _btnAdjustStock, _btnDelete, btnAlerts, btnHistory, btnExport, btnRefresh
        ]);

        toolbarPanel.Controls.AddRange(
        [
            lblSearch, _txtSearch, lblCategory, _cboCategory, _chkLowStockOnly, btnClearFilters, actionFlow
        ]);

        // 5. Inventory DataGridView Container
        var gridContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 4, 16, 12),
            BackColor = BgCanvas
        };

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            EnableHeadersVisualStyles = false,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowTemplate = { Height = 34 }
        };

        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(30, 41, 59),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Padding = new Padding(6, 8, 6, 8)
        };
        _grid.ColumnHeadersHeight = 38;
        _grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            SelectionBackColor = Color.FromArgb(219, 234, 254),
            SelectionForeColor = HeaderDark,
            Padding = new Padding(6, 4, 6, 4)
        };

        ConfigureGridColumns();
        _grid.CellFormatting += OnGridCellFormatting;
        _grid.SelectionChanged += (_, _) => UpdateSelectionButtons();
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0) EditSelectedProduct();
        };

        gridContainer.Controls.Add(_grid);

        // 6. Status Strip
        var statusPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            BackColor = Color.FromArgb(226, 232, 240),
            Padding = new Padding(16, 5, 16, 5)
        };

        _lblStatusText = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(51, 65, 85),
            Font = new Font("Segoe UI", 8.5F),
            Text = "Ready."
        };
        statusPanel.Controls.Add(_lblStatusText);

        // Dock order matters: Fill first, then Bottom, then Top from inner to outer
        Controls.Add(gridContainer);
        Controls.Add(statusPanel);
        Controls.Add(toolbarPanel);
        Controls.Add(_alertBanner);
        Controls.Add(kpiTable);
        Controls.Add(_headerPanel);
    }

    private void PositionHeaderRightControls()
    {
        _btnDbSettings.Location = new Point(_headerPanel.Width - _btnDbSettings.Width - 20, 16);
        _lblProviderBadge.Location = new Point(_btnDbSettings.Left - _lblProviderBadge.Width - 12, 19);
    }

    private void ConfigureGridColumns()
    {
        _grid.Columns.AddRange(
        [
            new DataGridViewTextBoxColumn { Name = "SKU", HeaderText = "SKU", DataPropertyName = "SKU", FillWeight = 11 },
            new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Product Name", DataPropertyName = "Name", FillWeight = 24 },
            new DataGridViewTextBoxColumn { Name = "Category", HeaderText = "Category", DataPropertyName = "Category", FillWeight = 12 },
            new DataGridViewTextBoxColumn { Name = "Supplier", HeaderText = "Supplier", DataPropertyName = "Supplier", FillWeight = 15 },
            new DataGridViewTextBoxColumn
            {
                Name = "UnitPrice",
                HeaderText = "Unit Price",
                DataPropertyName = "UnitPrice",
                FillWeight = 10,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "Quantity",
                HeaderText = "In Stock",
                DataPropertyName = "Quantity",
                FillWeight = 8,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "ReorderThreshold",
                HeaderText = "Threshold",
                DataPropertyName = "ReorderThreshold",
                FillWeight = 8,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            },
            new DataGridViewTextBoxColumn
            {
                Name = "Status",
                HeaderText = "Status",
                DataPropertyName = "Status",
                FillWeight = 12,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) }
            }
        ]);
    }

    private void OnFormShown(object? sender, EventArgs e)
    {
        UpdateProviderBadge();
        RefreshDashboard();

        if (!string.IsNullOrWhiteSpace(_startupNotice))
        {
            SetStatus(_startupNotice);
        }
    }

    private void RefreshDashboard()
    {
        try
        {
            string? selectedCategory = _cboCategory.SelectedItem as string;
            var categories = new List<string> { "All Categories" };
            categories.AddRange(_service.GetCategories());

            _cboCategory.SelectedIndexChanged -= OnCategoryChanged;
            _cboCategory.DataSource = categories;
            if (!string.IsNullOrEmpty(selectedCategory) && categories.Contains(selectedCategory))
            {
                _cboCategory.SelectedItem = selectedCategory;
            }
            _cboCategory.SelectedIndexChanged += OnCategoryChanged;

            ApplyFilters();
            UpdateKpiAndAlerts();
            SetStatus($"Loaded {_currentView.Count} product(s) from {_service.ActiveProviderName} at {DateTime.Now:HH:mm:ss}.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Failed to load inventory data:\n{ex.Message}", "QuickStock Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnCategoryChanged(object? sender, EventArgs e) => ApplyFilters();

    private void ApplyFilters()
    {
        try
        {
            string? category = _cboCategory.SelectedItem as string;
            _currentView = _service.SearchProducts(_txtSearch.Text, category, _chkLowStockOnly.Checked);
            _grid.DataSource = _currentView.ToList();
            UpdateSelectionButtons();
        }
        catch (Exception ex)
        {
            SetStatus($"Filter error: {ex.Message}");
        }
    }

    private void UpdateKpiAndAlerts()
    {
        InventorySummary summary = _service.GetSummary();
        _lblKpiProducts.Text = summary.TotalProducts.ToString("N0", CultureInfo.InvariantCulture);
        _lblKpiUnits.Text = summary.TotalUnitsInStock.ToString("N0", CultureInfo.InvariantCulture);
        _lblKpiValue.Text = $"৳ {summary.TotalInventoryValue:N0}";
        _lblKpiAlerts.Text = summary.LowStockCount.ToString("N0", CultureInfo.InvariantCulture);

        if (summary.LowStockCount > 0)
        {
            _alertBanner.Visible = true;
            _lblAlertBannerText.Text =
                $"⚠ Automated Low-Stock Alert: {summary.LowStockCount} product(s) at or below reorder threshold ({summary.OutOfStockCount} out of stock).";
        }
        else
        {
            _alertBanner.Visible = false;
        }
    }

    private void UpdateProviderBadge()
    {
        bool isSql = _service.ActiveProviderName.Contains("SQL Server", StringComparison.OrdinalIgnoreCase);
        _lblProviderBadge.Text = isSql ? "● SQL Server Connected" : "● Local JSON Fallback";
        _lblProviderBadge.BackColor = isSql ? Color.FromArgb(21, 128, 61) : Color.FromArgb(180, 83, 9);
        PositionHeaderRightControls();
    }

    private Product? GetSelectedProduct() =>
        _grid.CurrentRow?.DataBoundItem as Product;

    private void UpdateSelectionButtons()
    {
        bool hasSelection = GetSelectedProduct() is not null;
        _btnEdit.Enabled = hasSelection;
        _btnAdjustStock.Enabled = hasSelection;
        _btnDelete.Enabled = hasSelection;
    }

    private void AddNewProduct()
    {
        using var dialog = new ProductEditorForm(_service.GetCategories());
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            Product created = _service.AddProduct(dialog.ProductResult);
            RefreshDashboard();
            SetStatus($"Added '{created.Name}' ({created.SKU}).");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could Not Add Product", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void EditSelectedProduct()
    {
        Product? selected = GetSelectedProduct();
        if (selected is null) return;

        using var dialog = new ProductEditorForm(_service.GetCategories(), selected);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            Product updated = _service.UpdateProduct(dialog.ProductResult);
            RefreshDashboard();
            SetStatus($"Updated '{updated.Name}' ({updated.SKU}).");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could Not Update Product", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void AdjustSelectedStock()
    {
        Product? selected = GetSelectedProduct();
        if (selected is null) return;

        using var dialog = new StockAdjustmentForm(selected);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            Product updated = dialog.IsRestock
                ? _service.RestockProduct(selected.ProductId, dialog.AdjustmentQuantity, dialog.Notes)
                : _service.DeductStock(selected.ProductId, dialog.AdjustmentQuantity, dialog.Notes);

            RefreshDashboard();
            string verb = dialog.IsRestock ? "Restocked" : "Deducted";
            SetStatus($"{verb} {dialog.AdjustmentQuantity} unit(s) for '{updated.Name}'. New quantity: {updated.Quantity}.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Stock Adjustment Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void DeleteSelectedProduct()
    {
        Product? selected = GetSelectedProduct();
        if (selected is null) return;

        DialogResult confirm = MessageBox.Show(
            this,
            $"Delete '{selected.Name}' ({selected.SKU}) permanently?\nThis also removes its stock movement history.",
            "Confirm Product Deletion",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes) return;

        try
        {
            _service.DeleteProduct(selected.ProductId);
            RefreshDashboard();
            SetStatus($"Deleted '{selected.Name}' ({selected.SKU}).");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Delete Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OpenLowStockAlerts()
    {
        using var dialog = new LowStockAlertsForm(_service);
        dialog.ShowDialog(this);
        RefreshDashboard();
    }

    private void OpenTransactionHistory()
    {
        using var dialog = new TransactionHistoryForm(_service.GetRecentTransactions(150));
        dialog.ShowDialog(this);
    }

    private void OpenConnectionSettings()
    {
        using var dialog = new ConnectionSettingsForm(_config);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _config.ConnectionString = dialog.ConnectionString;
        _config.AutoInitializeSchema = dialog.AutoInitializeSchema;
        _config.Save(_configPath);

        IProductRepository newRepo = Program.InitializeRepository(_config, _fallbackFile, out string? notice);
        _service.LowStockDetected -= OnLowStockDetected;
        _service = new InventoryService(newRepo);
        _service.LowStockDetected += OnLowStockDetected;

        UpdateProviderBadge();
        RefreshDashboard();
        SetStatus(notice ?? $"Connected to {_service.ActiveProviderName}.");
    }

    private void ExportCurrentViewCsv()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Export Inventory Snapshot to CSV",
            Filter = "CSV Files (*.csv)|*.csv",
            FileName = $"QuickStock_Inventory_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            InventoryService.ExportToCsv(_currentView, dialog.FileName);
            SetStatus($"Exported {_currentView.Count} product(s) to {dialog.FileName}.");
            MessageBox.Show(this, $"Exported {_currentView.Count} product(s) successfully.", "Export Complete",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Export Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnLowStockDetected(object? sender, StockAlert alert)
    {
        MessageBoxIcon icon = alert.Severity == StockStatus.OutOfStock
            ? MessageBoxIcon.Error
            : MessageBoxIcon.Warning;

        MessageBox.Show(
            this,
            $"{alert.Message}\n\nSupplier: {alert.Supplier}\nRecommended Restock: +{alert.RecommendedRestockUnits} units",
            "QuickStock — Automated Low-Stock Alert",
            MessageBoxButtons.OK,
            icon);
    }

    private void OnGridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) return;
        if (_grid.Rows[e.RowIndex].DataBoundItem is not Product product) return;

        DataGridViewRow row = _grid.Rows[e.RowIndex];
        switch (product.Status)
        {
            case StockStatus.OutOfStock:
                row.DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(153, 27, 27);
                break;
            case StockStatus.Critical:
                row.DefaultCellStyle.BackColor = Color.FromArgb(255, 237, 213);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(154, 52, 18);
                break;
            case StockStatus.LowStock:
                row.DefaultCellStyle.BackColor = Color.FromArgb(254, 249, 195);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(133, 77, 14);
                break;
            default:
                row.DefaultCellStyle.BackColor = e.RowIndex % 2 == 0 ? Color.White : Color.FromArgb(248, 250, 252);
                row.DefaultCellStyle.ForeColor = HeaderDark;
                break;
        }

        if (_grid.Columns[e.ColumnIndex].Name == "Status")
        {
            e.Value = product.Status switch
            {
                StockStatus.OutOfStock => "OUT OF STOCK",
                StockStatus.Critical => "CRITICAL",
                StockStatus.LowStock => "LOW STOCK",
                _ => "IN STOCK"
            };
            e.FormattingApplied = true;
        }
    }

    private void SetStatus(string text) => _lblStatusText.Text = text;

    private static Panel CreateKpiCard(string title, Color accentColor, out Label valueLabel)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(6, 0, 6, 0),
            BackColor = Color.White,
            Padding = new Padding(14, 10, 14, 10)
        };

        var accentBar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 5,
            BackColor = accentColor
        };

        var lblTitle = new Label
        {
            Text = title,
            ForeColor = Color.FromArgb(100, 116, 139),
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(18, 12)
        };

        valueLabel = new Label
        {
            Text = "0",
            ForeColor = HeaderDark,
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 34)
        };

        card.Controls.Add(lblTitle);
        card.Controls.Add(valueLabel);
        card.Controls.Add(accentBar);
        return card;
    }

    private static Button CreateActionButton(string text, Color backColor, Color foreColor, EventHandler onClick)
    {
        var btn = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(106, 34),
            Padding = new Padding(10, 0, 10, 0),
            Margin = new Padding(0, 0, 8, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = foreColor,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };

        btn.FlatAppearance.BorderColor = backColor == Color.White
            ? Color.FromArgb(203, 213, 225)
            : backColor;
        btn.Click += onClick;
        return btn;
    }
}
