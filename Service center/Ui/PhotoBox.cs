using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Service_center.Client.Ui;

public class PhotoBox : Control
{
    private Image? _image;

    public Image? Image
    {
        get => _image;
        set
        {
            _image = value;
            Invalidate();
        }
    }

    public string PlaceholderText { get; set; } = "Фото отсутствует";
    public int CornerRadius { get; set; } = 14;

    public PhotoBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 0 || rect.Height <= 0)
            return;

        using (var path = UiTheme.RoundRect(rect, CornerRadius))
        using (var brush = new SolidBrush(Color.FromArgb(238, 242, 250)))
        {
            g.FillPath(brush, path);
            if (_image != null)
            {
                g.SetClip(path);
                DrawImageCover(g, _image, rect);
                g.ResetClip();
            }
        }

        if (_image == null && !string.IsNullOrWhiteSpace(PlaceholderText))
        {
            using var font = UiTheme.Regular(10F);
            TextRenderer.DrawText(g, PlaceholderText, font, rect, UiTheme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        using var border = new Pen(Color.FromArgb(238, 241, 246), 1);
        using (var path = UiTheme.RoundRect(rect, CornerRadius))
            g.DrawPath(border, path);
    }

    private static void DrawImageCover(Graphics g, Image image, Rectangle bounds)
    {
        float scale = Math.Max((float)bounds.Width / image.Width, (float)bounds.Height / image.Height);
        float srcW = bounds.Width / scale;
        float srcH = bounds.Height / scale;
        var src = new RectangleF((image.Width - srcW) / 2, (image.Height - srcH) / 2, srcW, srcH);
        g.DrawImage(image, bounds, src, GraphicsUnit.Pixel);
    }
}
