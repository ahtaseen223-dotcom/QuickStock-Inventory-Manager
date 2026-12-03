using QuickStock.Core.Models;

namespace QuickStock.App.Forms;

public sealed class ProductEditorForm : Form
{
    private readonly int _editingProductId;

    private readonly TextBox _txtSku;
    private readonly TextBox _txtName;
    private readonly ComboBox _cboCategory;
    private readonly TextBox _txtSupplier;
    private readonly NumericUpDown _numPrice;
    private readonly NumericUpDown _numQuantity;
    private readonly NumericUpDown _numThreshold;

    public Product ProductResult { get; private set; } = new();

    public ProductEditorForm(IReadOnlyList<string> existingCategories, Product? existing = null)
    {
        _editingProductId = existing?.ProductId ?? 0;

        Text = existing is null ? "Add New Product — QuickStock" : $"Edit Product ({existing.SKU}) — QuickStock";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 400);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5F);

        int y = 20;
        _txtSku = AddTextField("SKU *", ref y, existing?.SKU ?? string.Empty, "e.g. EL-1009");
        _txtName = AddTextField("Product Name *", ref y, existing?.Name ?? string.Empty, "e.g. Logitech C920 Webcam");

        var lblCategory = new Label { Text = "Category *", Location = new Point(24, y + 4), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        _cboCategory = new ComboBox
        {
            Location = new Point(160, y),
            Width = 272,
            DropDownStyle = ComboBoxStyle.DropDown
        };
        string[] defaults = ["Peripherals", "Monitors", "Storage", "Components", "Networking", "Accessories", "Office"];
        foreach (string cat in existingCategories.Concat(defaults).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c))
        {
            _cboCategory.Items.Add(cat);
        }
        _cboCategory.Text = existing?.Category ?? "Peripherals";
        Controls.Add(lblCategory);
        Controls.Add(_cboCategory);
        y += 42;

        _txtSupplier = AddTextField("Supplier", ref y, existing?.Supplier ?? "General Supplier", "Supplier name");
        _numPrice = AddNumericField("Unit Price (BDT)", ref y, existing?.UnitPrice ?? 0m, 0m, 10_000_000m, decimalPlaces: 2);
        _numQuantity = AddNumericField("Quantity in Stock", ref y, existing?.Quantity ?? 0, 0, 1_000_000, decimalPlaces: 0);
        _numThreshold = AddNumericField("Low-Stock Threshold", ref y, existing?.ReorderThreshold ?? 10, 0, 1_000_000, decimalPlaces: 0);

        var btnSave = new Button
        {
            Text = existing is null ? "Create Product" : "Save Changes",
            Location = new Point(204, y + 18),
            Size = new Size(124, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += OnSaveClick;

        var btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(338, y + 18),
            Size = new Size(94, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(241, 245, 249),
            ForeColor = Color.FromArgb(15, 23, 42),
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

        Controls.Add(btnSave);
        Controls.Add(btnCancel);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }

    private TextBox AddTextField(string label, ref int y, string initialValue, string placeholder)
    {
        var lbl = new Label { Text = label, Location = new Point(24, y + 4), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        var txt = new TextBox { Location = new Point(160, y), Width = 272, Text = initialValue, PlaceholderText = placeholder };
        Controls.Add(lbl);
        Controls.Add(txt);
        y += 42;
        return txt;
    }

    private NumericUpDown AddNumericField(string label, ref int y, decimal initialValue, decimal min, decimal max, int decimalPlaces)
    {
        var lbl = new Label { Text = label, Location = new Point(24, y + 4), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        var num = new NumericUpDown
        {
            Location = new Point(160, y),
            Width = 272,
            Minimum = min,
            Maximum = max,
            DecimalPlaces = decimalPlaces,
            ThousandsSeparator = true,
            Value = Math.Clamp(initialValue, min, max)
        };
        Controls.Add(lbl);
        Controls.Add(num);
        y += 42;
        return num;
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtSku.Text))
        {
            MessageBox.Show(this, "SKU is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _txtSku.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(_txtName.Text))
        {
            MessageBox.Show(this, "Product Name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _txtName.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(_cboCategory.Text))
        {
            MessageBox.Show(this, "Category is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _cboCategory.Focus();
            return;
        }

        ProductResult = new Product
        {
            ProductId = _editingProductId,
            SKU = _txtSku.Text.Trim().ToUpperInvariant(),
            Name = _txtName.Text.Trim(),
            Category = _cboCategory.Text.Trim(),
            Supplier = string.IsNullOrWhiteSpace(_txtSupplier.Text) ? "General Supplier" : _txtSupplier.Text.Trim(),
            UnitPrice = _numPrice.Value,
            Quantity = (int)_numQuantity.Value,
            ReorderThreshold = (int)_numThreshold.Value
        };

        DialogResult = DialogResult.OK;
        Close();
    }
}
