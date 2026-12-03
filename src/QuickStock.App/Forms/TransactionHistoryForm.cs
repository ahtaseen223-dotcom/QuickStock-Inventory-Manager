using QuickStock.Core.Models;

namespace QuickStock.App.Forms;

public sealed class TransactionHistoryForm : Form
{
    public TransactionHistoryForm(IReadOnlyList<StockTransaction> transactions)
    {
        Text = "QuickStock — Stock Movement Audit Trail";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(880, 480);
        MinimumSize = new Size(720, 360);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5F);

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AutoGenerateColumns = false,
            ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowTemplate = { Height = 30 }
        };

        grid.Columns.AddRange(
        [
            new DataGridViewTextBoxColumn
            {
                HeaderText = "Timestamp (UTC)",
                DataPropertyName = "OccurredAt",
                FillWeight = 17,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd HH:mm" }
            },
            new DataGridViewTextBoxColumn { HeaderText = "SKU", DataPropertyName = "SKU", FillWeight = 11 },
            new DataGridViewTextBoxColumn { HeaderText = "Product", DataPropertyName = "ProductName", FillWeight = 24 },
            new DataGridViewTextBoxColumn { HeaderText = "Type", DataPropertyName = "TransactionType", FillWeight = 11 },
            new DataGridViewTextBoxColumn { HeaderText = "Change", DataPropertyName = "ChangeAmount", FillWeight = 9 },
            new DataGridViewTextBoxColumn { HeaderText = "Qty After", DataPropertyName = "QuantityAfter", FillWeight = 9 },
            new DataGridViewTextBoxColumn { HeaderText = "Notes", DataPropertyName = "Notes", FillWeight = 22 }
        ]);

        grid.DataSource = transactions.ToList();

        var bottomBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            BackColor = Color.FromArgb(248, 250, 252)
        };

        var lblCount = new Label
        {
            Text = $"Showing {transactions.Count} recent stock movement(s).",
            Location = new Point(16, 15),
            AutoSize = true,
            ForeColor = Color.FromArgb(71, 85, 105)
        };

        var btnClose = new Button
        {
            Text = "Close",
            Size = new Size(88, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            DialogResult = DialogResult.OK,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Cursor = Cursors.Hand
        };
        btnClose.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        bottomBar.Controls.Add(lblCount);
        bottomBar.Controls.Add(btnClose);
        bottomBar.Resize += (_, _) => btnClose.Location = new Point(bottomBar.Width - btnClose.Width - 16, 9);

        Controls.Add(grid);
        Controls.Add(bottomBar);
    }
}
