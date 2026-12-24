using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;

namespace Service_center.Client.Ui;

public class ProductCard : Control
{
    private readonly CatalogItem _item;
    private Image? _photo;
    private bool _hover;

    public CatalogItem Item => _item;
    public event Action<CatalogItem>? Opened;

    public ProductCard(CatalogItem item)
    {
        _item = item;
        Size = new Size(262, 292);
        Margin = new Padding(0, 0, 14, 16);
        BackColor = UiTheme.Background;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        MouseEnter += (s, e) => { _hover = true; Invalidate(); };
        MouseLeave += (s, e) => { _hover = false; Invalidate(); };
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Opened?.Invoke(_item);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            Focus();
        base.OnMouseDown(e);
    }

    protected override bool IsInputKey(Keys keyData)
    {
        if (keyData == Keys.Enter || keyData == Keys.Space)
            return true;
        return base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
        {
            e.Handled = true;
            Opened?.Invoke(_item);
        }
    }

    public async Task LoadPhotoAsync()
    {
        var photo = await PhotoLoader.LoadAsync(_item.PhotoUrl);
        if (IsDisposed)
            return;
        _photo = photo;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var cardRect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var cardPath = UiTheme.RoundRect(cardRect, 16))
        using (var cardBrush = new SolidBrush(Color.White))
        using (var cardPen = new Pen(_hover ? UiTheme.Primary : UiTheme.Border, _hover ? 1.6F : 1F))
        {
            g.FillPath(cardBrush, cardPath);
            g.DrawPath(cardPen, cardPath);
        }

        var photoRect = new Rectangle(10, 10, Width - 20, 126);
        using (var photoPath = UiTheme.RoundRect(photoRect, 12))
        {
            g.SetClip(photoPath);
            if (_photo != null)
                DrawImageCover(g, _photo, photoRect);
            else
            {
                using var bg = new SolidBrush(Color.FromArgb(238, 242, 250));
                g.FillRectangle(bg, photoRect);
            }
            g.ResetClip();
            using var border = new Pen(Color.FromArgb(238, 241, 246), 1);
            g.DrawPath(border, photoPath);
        }

        bool isService = _item.ItemType == "service";
        string badgeText = isService ? "Услуга" : "Запчасть";
        Color badgeColor = isService ? UiTheme.Primary : Color.FromArgb(4, 120, 87);
        using (var badgeFont = UiTheme.Bold(8.25F))
        {
            Size badgeSize = TextRenderer.MeasureText(badgeText, badgeFont);
            var badgeRect = new Rectangle(18, 18, badgeSize.Width + 18, 24);
            using var bp = UiTheme.RoundRect(badgeRect, 12);
            using var bb = new SolidBrush(Color.White);
            g.FillPath(bb, bp);
            TextRenderer.DrawText(g, badgeText, badgeFont, badgeRect, badgeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        using (var ratingFont = UiTheme.Bold(8.5F))
        {
            var rateRect = new Rectangle(Width - 62, 18, 44, 24);
            using (var rp = UiTheme.RoundRect(rateRect, 12))
            using (var rb = new SolidBrush(Color.White))
                g.FillPath(rb, rp);
            DrawStar(g, rateRect.X + 14, rateRect.Y + 12, 5F, Color.FromArgb(245, 158, 11));
            string rating = (_item.AverageRating ?? 0).ToString("0.0", CultureInfo.InvariantCulture);
            TextRenderer.DrawText(g, rating, ratingFont, new Rectangle(rateRect.X + 22, rateRect.Y, 20, rateRect.Height), UiTheme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        using var categoryFont = UiTheme.Regular(8.25F);
        TextRenderer.DrawText(g, _item.CategoryName, categoryFont, new Rectangle(16, 146, Width - 32, 16), UiTheme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        using var nameFont = UiTheme.Bold(9.75F);
        TextRenderer.DrawText(g, _item.Name, nameFont, new Rectangle(16, 164, Width - 32, 38), UiTheme.Text, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        using var metaFont = UiTheme.Regular(8.5F);
        if (isService)
        {
            using var pen = new Pen(UiTheme.Muted2, 1.3F);
            g.DrawEllipse(pen, 17, 211, 10, 10);
            g.DrawLine(pen, 22, 216, 22, 213);
            g.DrawLine(pen, 22, 216, 25, 217);
            TextRenderer.DrawText(g, "Срок: " + _item.LeadTime, metaFont, new Rectangle(34, 207, Width - 50, 20), UiTheme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        else
        {
            int stock = _item.StockQty ?? 0;
            if (stock > 0)
            {
                using var sb = new SolidBrush(UiTheme.SuccessSoft);
                g.FillEllipse(sb, 16, 210, 13, 13);
                using var pen = new Pen(UiTheme.Success, 1.4F);
                g.DrawLines(pen, new[] { new Point(19, 216), new Point(22, 219), new Point(26, 214) });
                TextRenderer.DrawText(g, $"В наличии · {stock} шт.", metaFont, new Rectangle(34, 207, Width - 50, 20), Color.FromArgb(4, 120, 87), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            else
            {
                using var sb = new SolidBrush(Color.FromArgb(254, 242, 242));
                g.FillEllipse(sb, 16, 210, 13, 13);
                using var pen = new Pen(UiTheme.Danger, 1.4F);
                g.DrawLine(pen, 20, 214, 25, 219);
                g.DrawLine(pen, 25, 214, 20, 219);
                TextRenderer.DrawText(g, "Нет в наличии", metaFont, new Rectangle(34, 207, Width - 50, 20), UiTheme.Danger, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        using var priceFont = UiTheme.Bold(14F);
        string price = _item.Price.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") + " ₽";
        TextRenderer.DrawText(g, price, priceFont, new Rectangle(16, 238, Width - 32, 30), UiTheme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    private static void DrawImageCover(Graphics g, Image image, Rectangle bounds)
    {
        float scale = Math.Max((float)bounds.Width / image.Width, (float)bounds.Height / image.Height);
        float srcW = bounds.Width / scale;
        float srcH = bounds.Height / scale;
        var src = new RectangleF((image.Width - srcW) / 2, (image.Height - srcH) / 2, srcW, srcH);
        g.DrawImage(image, bounds, src, GraphicsUnit.Pixel);
    }

    private static void DrawStar(Graphics g, float cx, float cy, float radius, Color color)
    {
        var points = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double angle = -Math.PI / 2 + i * Math.PI / 5;
            float r = i % 2 == 0 ? radius : radius * 0.45F;
            points[i] = new PointF((float)(cx + r * Math.Cos(angle)), (float)(cy + r * Math.Sin(angle)));
        }
        using var brush = new SolidBrush(color);
        g.FillPolygon(brush, points);
    }
}