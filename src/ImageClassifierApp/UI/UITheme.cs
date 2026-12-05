namespace ImageClassifierApp.UI;

/// <summary>
/// Uygulama genelinde kullanılan modern renk paleti, yazı tipleri ve bileşen biçimlendiricileri.
/// </summary>
public static class UITheme
{
    public static readonly Color AppBackground = Color.FromArgb(241, 245, 249);
    public static readonly Color CardBackground = Color.White;
    public static readonly Color HeaderBackground = Color.FromArgb(15, 23, 42);
    public static readonly Color BorderColor = Color.FromArgb(226, 232, 240);

    public static readonly Color PrimaryAccent = Color.FromArgb(37, 99, 235);
    public static readonly Color SuccessAccent = Color.FromArgb(22, 163, 74);
    public static readonly Color WarningAccent = Color.FromArgb(217, 119, 6);
    public static readonly Color DangerAccent = Color.FromArgb(220, 38, 38);
    public static readonly Color NeutralSlate = Color.FromArgb(71, 85, 105);

    public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
    public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139);

    public static readonly Font TitleFont = new("Segoe UI Semibold", 14f, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI Semibold", 10.5f, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font SmallFont = new("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font MonoFont = new("Consolas", 9.2f, FontStyle.Regular);

    public static Button CreateStyledButton(string text, Color backColor, int width = 155, int height = 38)
    {
        var btn = new Button
        {
            Text = text,
            BackColor = backColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9.2f, FontStyle.Bold),
            Size = new Size(width, height),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    public static void StyleDataGridView(DataGridView grid)
    {
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Color.FromArgb(241, 245, 249);
        grid.EnableHeadersVisualStyles = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 30;

        grid.ColumnHeadersHeight = 34;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = TextPrimary;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(248, 250, 252);

        grid.DefaultCellStyle.BackColor = Color.White;
        grid.DefaultCellStyle.ForeColor = TextPrimary;
        grid.DefaultCellStyle.Font = BodyFont;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 58, 138);
    }
}
