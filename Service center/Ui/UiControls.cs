using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Service_center.Client.Ui;

public class RoundedPanel : Panel
{
    public int CornerRadius { get; set; } = 18;
    public Color FillColor { get; set; } = Color.White;
    public Color BorderColor { get; set; } = UiTheme.Border;
    public int BorderWidth { get; set; } = 1;

    public RoundedPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = UiTheme.Background;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width > 0 && rect.Height > 0)
        {
            using var path = UiTheme.RoundRect(rect, CornerRadius);
            using var brush = new SolidBrush(FillColor);
            g.FillPath(brush, path);
            if (BorderWidth > 0)
            {
                using var pen = new Pen(BorderColor, BorderWidth);
                g.DrawPath(pen, path);
            }
        }
        base.OnPaint(e);
    }
}

public class RoundedButton : Button
{
    public int CornerRadius { get; set; } = 11;
    public Color FillColor { get; set; } = UiTheme.Primary;
    public Color BorderColor { get; set; } = Color.Transparent;
    public Color ButtonTextColor { get; set; } = Color.White;
    public int BorderWidth { get; set; } = 0;
    private bool _hover;

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = UiTheme.Regular(9.5F);
        Cursor = Cursors.Hand;
        MouseEnter += (s, e) => { _hover = true; Invalidate(); };
        MouseLeave += (s, e) => { _hover = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 0 || rect.Height <= 0)
            return;
        using var path = UiTheme.RoundRect(rect, CornerRadius);
        Color fill = FillColor;
        if (!Enabled)
            fill = Color.FromArgb(203, 213, 225);
        else if (_hover)
            fill = ControlPaint.Dark(FillColor, 0.04F);
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
        if (BorderWidth > 0 && BorderColor != Color.Transparent)
        {
            using var pen = new Pen(BorderColor, BorderWidth);
            g.DrawPath(pen, path);
        }
        Color textColor = Enabled ? ButtonTextColor : Color.White;
        TextRenderer.DrawText(g, Text, Font, rect, textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

public class InputBox : UserControl
{
    private readonly TextBox _inner = new TextBox();

    public InputBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
        Height = 42;
        _inner.BorderStyle = BorderStyle.None;
        _inner.BackColor = UiTheme.InputBack;
        _inner.ForeColor = UiTheme.Text;
        _inner.Font = UiTheme.Regular(10F);
        Controls.Add(_inner);
    }

    public new string Text
    {
        get => _inner.Text;
        set => _inner.Text = value;
    }

    public string PlaceholderText
    {
        get => _inner.PlaceholderText;
        set => _inner.PlaceholderText = value;
    }

    public bool UseSystemPasswordChar
    {
        get => _inner.UseSystemPasswordChar;
        set => _inner.UseSystemPasswordChar = value;
    }

    public TextBox Inner => _inner;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _inner.SetBounds(12, Math.Max(2, (Height - _inner.Height) / 2), Math.Max(10, Width - 24), _inner.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 0 || rect.Height <= 0)
            return;
        using var path = UiTheme.RoundRect(rect, 11);
        using var brush = new SolidBrush(UiTheme.InputBack);
        using var pen = new Pen(UiTheme.Border, 1);
        g.FillPath(brush, path);
        g.DrawPath(pen, path);
    }
}

public class AvatarBox : Control
{
    private string _initials = "";
    private Color _circleColor = UiTheme.Primary;

    public string Initials
    {
        get => _initials;
        set { _initials = value; Invalidate(); }
    }

    public Color CircleColor
    {
        get => _circleColor;
        set { _circleColor = value; Invalidate(); }
    }

    public AvatarBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(CircleColor);
        g.FillEllipse(brush, 0, 0, Width - 1, Height - 1);
        float fontSize = Math.Max(8F, Height * 0.31F);
        using var font = UiTheme.Bold(fontSize);
        TextRenderer.DrawText(g, _initials, font, new Rectangle(0, 0, Width, Height), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

public class SidebarButton : Button
{
    public bool Active { get; set; }
    public bool Locked { get; set; }
    public string IconKind { get; set; } = "";
    private bool _hover;

    public SidebarButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.White;
        Size = new Size(212, 42);
        Font = UiTheme.Regular(10F);
        Cursor = Cursors.Hand;
        MouseEnter += (s, e) => { _hover = true; Invalidate(); };
        MouseLeave += (s, e) => { _hover = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        if (Active)
        {
            using var path = UiTheme.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 11);
            using var brush = new SolidBrush(UiTheme.PrimarySoft);
            g.FillPath(brush, path);
        }
        else if (_hover)
        {
            using var path = UiTheme.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 11);
            using var brush = new SolidBrush(Color.FromArgb(247, 249, 252));
            g.FillPath(brush, path);
        }

        Color color = Active ? UiTheme.Primary : Color.FromArgb(75, 85, 99);
        DrawIcon(g, color);
        var textRect = new Rectangle(42, 0, Width - 70, Height);
        TextRenderer.DrawText(g, Text, Font, textRect, Active ? UiTheme.Primary : UiTheme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (Locked)
            DrawLock(g, Width - 22, Height / 2);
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
            case "grid":
                using (var brush = new SolidBrush(color))
                {
                    g.FillRectangle(brush, cx - 8, cy - 8, 7, 7);
                    g.FillRectangle(brush, cx + 1, cy - 8, 7, 7);
                    g.FillRectangle(brush, cx - 8, cy + 1, 7, 7);
                    g.FillRectangle(brush, cx + 1, cy + 1, 7, 7);
                }
                break;
            case "profile":
                g.DrawEllipse(pen, cx - 4, cy - 8, 8, 8);
                g.DrawArc(pen, cx - 8, cy - 1, 16, 13, 195, 150);
                break;
            case "orders":
                g.DrawRectangle(pen, cx - 7, cy - 9, 14, 18);
                g.DrawLine(pen, cx - 3, cy - 4, cx + 4, cy - 4);
                g.DrawLine(pen, cx - 3, cy, cx + 4, cy);
                g.DrawLine(pen, cx - 3, cy + 4, cx + 4, cy + 4);
                break;
            case "devices":
                g.DrawRectangle(pen, cx - 8, cy - 6, 16, 11);
                g.DrawLine(pen, cx - 4, cy + 8, cx + 4, cy + 8);
                g.DrawLine(pen, cx, cy + 5, cx, cy + 8);
                break;
            case "admin":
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
            case "track":
                g.DrawEllipse(pen, cx - 8, cy - 8, 16, 16);
                g.DrawLine(pen, cx, cy, cx, cy - 5);
                g.DrawLine(pen, cx, cy, cx + 4, cy + 2);
                break;
            case "star":
                using (var brush = new SolidBrush(color))
                {
                    var points = new PointF[10];
                    for (int i = 0; i < 10; i++)
                    {
                        double angle = -Math.PI / 2 + i * Math.PI / 5;
                        float r = i % 2 == 0 ? 8F : 3.6F;
                        points[i] = new PointF((float)(cx + r * Math.Cos(angle)), (float)(cy + r * Math.Sin(angle)));
                    }
                    g.FillPolygon(brush, points);
                }
                break;
        }
    }

    private void DrawLock(Graphics g, int cx, int cy)
    {
        using var pen = new Pen(UiTheme.Muted2, 1.3F);
        g.DrawRectangle(pen, cx - 5, cy - 2, 10, 8);
        g.DrawArc(pen, cx - 3, cy - 7, 6, 8, 180, 180);
    }
}