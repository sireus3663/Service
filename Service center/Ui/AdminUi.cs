using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace Service_center.Client.Ui;

public class AdminSectionButton : Control
{
    public bool Active { get; set; }
    public string IconKind { get; set; } = "";
    public int Count { get; set; } = -1;
    private bool _hover;

    public AdminSectionButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(170, 42);
        Font = UiTheme.Regular(9.5F);
        Cursor = Cursors.Hand;
        BackColor = Color.White;
        MouseEnter += (s, e) => { _hover = true; Invalidate(); };
        MouseLeave += (s, e) => { _hover = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (Active)
        {
            using var path = UiTheme.RoundRect(rect, 11);
            using var brush = new SolidBrush(UiTheme.VioletSoft);
            g.FillPath(brush, path);
        }
        else if (_hover)
        {
            using var path = UiTheme.RoundRect(rect, 11);
            using var brush = new SolidBrush(Color.FromArgb(248, 249, 253));
            g.FillPath(brush, path);
        }

        Color color = Active ? UiTheme.Violet : Color.FromArgb(107, 114, 128);
        DrawIcon(g, color);
        int rightSpace = Count >= 0 ? 38 : 8;
        var textRect = new Rectangle(42, 0, Math.Max(10, Width - 42 - rightSpace), Height);
        TextRenderer.DrawText(g, Text, Font, textRect, Active ? UiTheme.Violet : UiTheme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (Count >= 0)
        {
            using var countFont = UiTheme.Bold(8.5F);
            var countRect = new Rectangle(Width - 42, 0, 32, Height);
            TextRenderer.DrawText(g, Count.ToString(), countFont, countRect, Active ? UiTheme.Violet : UiTheme.Muted2, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    private void DrawIcon(Graphics g, Color color)
    {
        using var pen = new Pen(color, 1.6F);
        pen.StartCap = LineCap.Round;
        pen.EndCap = LineCap.Round;
        int cx = 22;
        int cy = Height / 2;
        switch (IconKind)
        {
            case "users":
                g.DrawEllipse(pen, cx - 4, cy - 9, 8, 8);
                g.DrawArc(pen, cx - 8, cy - 1, 16, 13, 195, 150);
                break;
            case "shield":
                using (var brush = new SolidBrush(color))
                {
                    var points = new[]
                    {
                        new PointF(cx, cy - 9),
                        new PointF(cx + 8, cy - 5),
                        new PointF(cx + 7, cy + 2),
                        new PointF(cx, cy + 9),
                        new PointF(cx - 7, cy + 2),
                        new PointF(cx - 8, cy - 5)
                    };
                    g.FillPolygon(brush, points);
                }
                break;
            case "layers":
                g.DrawPolygon(pen, new[]
                {
                    new Point(cx, cy - 9),
                    new Point(cx + 9, cy - 4),
                    new Point(cx, cy + 1),
                    new Point(cx - 9, cy - 4)
                });
                g.DrawLines(pen, new[]
                {
                    new Point(cx - 9, cy + 2),
                    new Point(cx, cy + 7),
                    new Point(cx + 9, cy + 2)
                });
                break;
            case "box":
                g.DrawRectangle(pen, cx - 8, cy - 7, 16, 14);
                g.DrawLine(pen, cx - 8, cy - 2, cx + 8, cy - 2);
                g.DrawLine(pen, cx, cy - 2, cx, cy + 7);
                break;
            case "clock":
                g.DrawEllipse(pen, cx - 8, cy - 8, 16, 16);
                g.DrawLine(pen, cx, cy, cx, cy - 5);
                g.DrawLine(pen, cx, cy, cx + 4, cy + 2);
                break;
            case "orders":
                g.DrawRectangle(pen, cx - 7, cy - 9, 14, 18);
                g.DrawLine(pen, cx - 3, cy - 4, cx + 4, cy - 4);
                g.DrawLine(pen, cx - 3, cy, cx + 4, cy);
                g.DrawLine(pen, cx - 3, cy + 4, cx + 4, cy + 4);
                break;
        }
    }
}

public static class AdminUi
{
    public static RoundedPanel CreateCard()
    {
        return new RoundedPanel
        {
            Dock = DockStyle.Fill,
            CornerRadius = 18,
            FillColor = Color.White,
            BorderColor = UiTheme.Border,
            BackColor = UiTheme.Background,
            Padding = new Padding(18, 12, 18, 10)
        };
    }

    public static RoundedButton CreateButton(string text, int width = 110, string kind = "outline")
    {
        bool primary = kind == "primary";
        bool danger = kind == "danger";
        return new RoundedButton
        {
            Text = text,
            Size = new Size(width, 34),
            CornerRadius = 10,
            Font = primary || danger ? UiTheme.Bold(9.25F) : UiTheme.Regular(9.25F),
            FillColor = primary ? UiTheme.Primary : danger ? Color.FromArgb(254, 226, 226) : Color.White,
            BorderColor = kind == "outline" ? UiTheme.Border : Color.Transparent,
            BorderWidth = kind == "outline" ? 1 : 0,
            ButtonTextColor = primary ? Color.White : danger ? UiTheme.Danger : UiTheme.Text,
            Margin = new Padding(8, 0, 0, 0)
        };
    }

    public static FlowLayoutPanel CreateRightActions()
    {
        return new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 4)
        };
    }

    public static DataGridView CreateGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Color.FromArgb(238, 241, 246),
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        };
        grid.ColumnHeadersHeight = 38;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(247, 249, 252);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.Muted;
        grid.ColumnHeadersDefaultCellStyle.Font = UiTheme.Bold(9F);
        grid.DefaultCellStyle.BackColor = Color.White;
        grid.DefaultCellStyle.ForeColor = UiTheme.Text;
        grid.DefaultCellStyle.Font = UiTheme.Regular(9.5F);
        grid.DefaultCellStyle.SelectionBackColor = UiTheme.PrimarySoft;
        grid.DefaultCellStyle.SelectionForeColor = UiTheme.Text;
        grid.RowTemplate.Height = 36;
        return grid;
    }

    public static Label CreateInfoLabel()
    {
        return new Label
        {
            Dock = DockStyle.Bottom,
            Height = 26,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Font = UiTheme.Regular(9F)
        };
    }

    public static void AddFillColumn(DataGridView grid, string name, string header, float weight = 100)
    {
        var column = new DataGridViewTextBoxColumn
        {
            Name = name,
            HeaderText = header,
            FillWeight = weight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        grid.Columns.Add(column);
    }

    public static void AddFixedColumn(DataGridView grid, string name, string header, int width)
    {
        var column = new DataGridViewTextBoxColumn
        {
            Name = name,
            HeaderText = header,
            Width = width,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        grid.Columns.Add(column);
    }

    public static void SetStatus(Label label, string text, bool error = false)
    {
        label.ForeColor = error ? UiTheme.Danger : UiTheme.Muted;
        label.Text = text;
    }

    public static bool IsService(string? itemType)
    {
        if (string.IsNullOrWhiteSpace(itemType))
            return false;
        string value = itemType.Trim().ToLowerInvariant();
        return value == "service" || value.StartsWith("услуг");
    }

    public static string ItemTypeTitle(string? itemType)
    {
        return IsService(itemType) ? "Услуга" : "Запчасть";
    }

    public static string FormatMoney(decimal value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") + " ₽";
    }

    public static string FormatDateTime(DateTime value)
    {
        return value.ToString("dd.MM.yyyy HH:mm");
    }

    public static bool TryParseMoney(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        string normalized = text.Trim().Replace(" ", "").Replace(",", ".");
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value) && value >= 0;
    }
}
