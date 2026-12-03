using QuickStock.Core.Data;

namespace QuickStock.App.Forms;

public sealed class ConnectionSettingsForm : Form
{
    private readonly TextBox _txtConnectionString;
    private readonly CheckBox _chkAutoInit;
    private readonly Label _lblTestStatus;

    public string ConnectionString => _txtConnectionString.Text.Trim();
    public bool AutoInitializeSchema => _chkAutoInit.Checked;

    public ConnectionSettingsForm(DatabaseConfig currentConfig)
    {
        Text = "SQL Server Connection Settings — QuickStock";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 260);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5F);

        var lblTitle = new Label
        {
            Text = "Microsoft SQL Server Connection String",
            Location = new Point(20, 18),
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        };

        _txtConnectionString = new TextBox
        {
            Location = new Point(20, 46),
            Size = new Size(520, 62),
            Multiline = true,
            Text = currentConfig.ConnectionString
        };

        _chkAutoInit = new CheckBox
        {
            Text = "Automatically create QuickStockDB and core tables if missing",
            Location = new Point(20, 118),
            AutoSize = true,
            Checked = currentConfig.AutoInitializeSchema
        };

        _lblTestStatus = new Label
        {
            Location = new Point(20, 150),
            Size = new Size(520, 38),
            ForeColor = Color.FromArgb(71, 85, 105),
            Text = "Tip: Use Server=(localdb)\\MSSQLLocalDB or Server=.\\SQLEXPRESS for local SQL Server."
        };

        var btnTest = new Button
        {
            Text = "Test Connection",
            Location = new Point(20, 204),
            Size = new Size(134, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(241, 245, 249),
            Cursor = Cursors.Hand
        };
        btnTest.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnTest.Click += (_, _) => TestConnection();

        var btnSave = new Button
        {
            Text = "Save & Reconnect",
            Location = new Point(296, 204),
            Size = new Size(144, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            DialogResult = DialogResult.OK,
            Cursor = Cursors.Hand
        };
        btnSave.FlatAppearance.BorderSize = 0;

        var btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(450, 204),
            Size = new Size(90, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

        Controls.AddRange([lblTitle, _txtConnectionString, _chkAutoInit, _lblTestStatus, btnTest, btnSave, btnCancel]);
    }

    private void TestConnection()
    {
        try
        {
            var helper = new DatabaseHelper(ConnectionString, timeoutSeconds: 3);
            if (helper.TryTestConnection(out string? err))
            {
                _lblTestStatus.ForeColor = Color.FromArgb(22, 163, 74);
                _lblTestStatus.Text = "✓ Connection succeeded! Click 'Save & Reconnect' to activate SQL Server.";
            }
            else
            {
                _lblTestStatus.ForeColor = Color.FromArgb(220, 38, 38);
                _lblTestStatus.Text = $"✗ Connection failed: {err}";
            }
        }
        catch (Exception ex)
        {
            _lblTestStatus.ForeColor = Color.FromArgb(220, 38, 38);
            _lblTestStatus.Text = $"✗ Invalid connection string: {ex.Message}";
        }
    }
}
