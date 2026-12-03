using QuickStock.Core.Models;

namespace QuickStock.App.Forms;

public sealed class StockAdjustmentForm : Form
{
    private readonly Product _product;
    private readonly RadioButton _rbRestock;
    private readonly RadioButton _rbDeduct;
    private readonly NumericUpDown _numUnits;
    private readonly TextBox _txtNotes;
    private readonly Label _lblPreview;

    public bool IsRestock => _rbRestock.Checked;
    public int AdjustmentQuantity => (int)_numUnits.Value;
    public string Notes => _txtNotes.Text.Trim();

    public StockAdjustmentForm(Product product)
    {
        _product = product;

        Text = $"Adjust Stock — {product.SKU}";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(440, 310);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5F);

        var lblHeader = new Label
        {
            Text = $"{product.Name} ({product.SKU})",
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            Location = new Point(22, 18),
            Size = new Size(396, 26)
        };

        var lblCurrent = new Label
        {
            Text = $"Current Stock: {product.Quantity} unit(s)   |   Reorder Threshold: {product.ReorderThreshold}",
            ForeColor = Color.FromArgb(71, 85, 105),
            Location = new Point(22, 46),
            AutoSize = true
        };

        _rbRestock = new RadioButton
        {
            Text = "Restock (+ Add Units)",
            Location = new Point(24, 82),
            AutoSize = true,
            Checked = true,
            ForeColor = Color.FromArgb(22, 163, 74),
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };
        _rbRestock.CheckedChanged += (_, _) => UpdatePreview();

        _rbDeduct = new RadioButton
        {
            Text = "Deduct (- Issue / Sale)",
            Location = new Point(216, 82),
            AutoSize = true,
            ForeColor = Color.FromArgb(220, 38, 38),
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };
        _rbDeduct.CheckedChanged += (_, _) => UpdatePreview();

        var lblUnits = new Label
        {
            Text = "Quantity:",
            Location = new Point(22, 122),
            AutoSize = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };

        _numUnits = new NumericUpDown
        {
            Location = new Point(120, 118),
            Width = 294,
            Minimum = 1,
            Maximum = 1_000_000,
            Value = 1
        };
        _numUnits.ValueChanged += (_, _) => UpdatePreview();

        var lblNotes = new Label
        {
            Text = "Notes:",
            Location = new Point(22, 162),
            AutoSize = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };

        _txtNotes = new TextBox
        {
            Location = new Point(120, 158),
            Width = 294,
            PlaceholderText = "e.g. Supplier delivery #42 or customer order"
        };

        _lblPreview = new Label
        {
            Location = new Point(22, 200),
            Size = new Size(392, 42),
            BackColor = Color.FromArgb(241, 245, 249),
            Padding = new Padding(10, 8, 10, 8),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };

        var btnApply = new Button
        {
            Text = "Apply Stock Update",
            Location = new Point(176, 256),
            Size = new Size(144, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnApply.FlatAppearance.BorderSize = 0;
        btnApply.Click += OnApplyClick;

        var btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(328, 256),
            Size = new Size(86, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(241, 245, 249),
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

        Controls.AddRange(
        [
            lblHeader, lblCurrent, _rbRestock, _rbDeduct, lblUnits, _numUnits, lblNotes, _txtNotes, _lblPreview, btnApply, btnCancel
        ]);

        AcceptButton = btnApply;
        CancelButton = btnCancel;
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        int units = (int)_numUnits.Value;
        int projected = IsRestock ? _product.Quantity + units : _product.Quantity - units;

        if (projected < 0)
        {
            _lblPreview.BackColor = Color.FromArgb(254, 226, 226);
            _lblPreview.ForeColor = Color.FromArgb(153, 27, 27);
            _lblPreview.Text = $"Invalid: Cannot deduct {units} unit(s) when only {_product.Quantity} are in stock.";
        }
        else if (projected <= _product.ReorderThreshold)
        {
            _lblPreview.BackColor = Color.FromArgb(255, 237, 213);
            _lblPreview.ForeColor = Color.FromArgb(154, 52, 18);
            _lblPreview.Text = $"Projected Stock: {projected} unit(s) — ⚠ Will trigger Low-Stock Alert (≤ {_product.ReorderThreshold})";
        }
        else
        {
            _lblPreview.BackColor = Color.FromArgb(220, 252, 231);
            _lblPreview.ForeColor = Color.FromArgb(22, 101, 52);
            _lblPreview.Text = $"Projected Stock: {projected} unit(s) — Healthy stock level.";
        }
    }

    private void OnApplyClick(object? sender, EventArgs e)
    {
        int units = (int)_numUnits.Value;
        if (!IsRestock && units > _product.Quantity)
        {
            MessageBox.Show(this,
                $"Cannot deduct {units} unit(s). Only {_product.Quantity} unit(s) available.",
                "Insufficient Stock",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
