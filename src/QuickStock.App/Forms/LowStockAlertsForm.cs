using QuickStock.Core.Models;
using QuickStock.Core.Services;

namespace QuickStock.App.Forms;

public sealed class LowStockAlertsForm : Form
{
    private readonly InventoryService _service;
    private readonly DataGridView _grid;
    private readonly Label _lblHeader;

    public LowStockAlertsForm(InventoryService service)
    {
        _service = service;

        Text = "QuickStock — Automated Low-Stock Alerts";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(860, 480);
        MinimumSize = new Size(740, 380);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5F);

        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = Color.FromArgb(153, 27, 27),
            Padding = new Padding(16, 14, 16, 14)
        };

        _lblHeader = new Label
        {
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 15)
        };
        topPanel.Controls.Add(_lblHeader);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AutoGenerateColumns = false,
            ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowTemplate = { Height = 32 }
        };

        _grid.Columns.AddRange(
        [
            new DataGridViewTextBoxColumn { HeaderText = "Severity", DataPropertyName = "Severity", FillWeight = 13 },
            new DataGridViewTextBoxColumn { HeaderText = "SKU", DataPropertyName = "SKU", FillWeight = 12 },
            new DataGridViewTextBoxColumn { HeaderText = "Product", DataPropertyName = "ProductName", FillWeight = 26 },
            new DataGridViewTextBoxColumn { HeaderText = "Supplier", DataPropertyName = "Supplier", FillWeight = 18 },
            new DataGridViewTextBoxColumn { HeaderText = "In Stock", DataPropertyName = "CurrentQuantity", FillWeight = 10 },
            new DataGridViewTextBoxColumn { HeaderText = "Threshold", DataPropertyName = "ReorderThreshold", FillWeight = 10 },
            new DataGridViewTextBoxColumn { HeaderText = "Suggested Restock", DataPropertyName = "RecommendedRestockUnits", FillWeight = 13 }
        ]);

        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(16, 10, 16, 10)
        };

        var btnQuickRestock = new Button
        {
            Text = "Quick Restock Selected (Suggested Qty)",
            Location = new Point(16, 10),
            Size = new Size(270, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(22, 163, 74),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnQuickRestock.FlatAppearance.BorderSize = 0;
        btnQuickRestock.Click += (_, _) => QuickRestockSelected();

        var btnClose = new Button
        {
            Text = "Close",
            Size = new Size(92, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            DialogResult = DialogResult.OK,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Cursor = Cursors.Hand
        };
        btnClose.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

        bottomPanel.Controls.Add(btnQuickRestock);
        bottomPanel.Controls.Add(btnClose);
        bottomPanel.Resize += (_, _) => btnClose.Location = new Point(bottomPanel.Width - btnClose.Width - 16, 10);

        Controls.Add(_grid);
        Controls.Add(bottomPanel);
        Controls.Add(topPanel);

        LoadAlerts();
    }

    private void LoadAlerts()
    {
        IReadOnlyList<StockAlert> alerts = _service.GetActiveAlerts();
        _lblHeader.Text = alerts.Count == 0
            ? "All Inventory Levels Healthy — 0 Active Alerts"
            : $"Active Low-Stock Alerts ({alerts.Count} Item(s) Need Attention)";
        _grid.DataSource = alerts.ToList();
    }

    private void QuickRestockSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not StockAlert alert)
        {
            MessageBox.Show(this, "Select an alert row first.", "QuickStock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _service.RestockProduct(
            alert.ProductId,
            alert.RecommendedRestockUnits,
            $"Quick restock from Low-Stock Alert Monitor (+{alert.RecommendedRestockUnits})");

        LoadAlerts();
    }
}
