using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Forms;

public class ItemDetailForm : Form
{
    private readonly CatalogService _catalogService;
    private readonly SessionContext? _session;
    private readonly OrderService? _orderService;
    private readonly DeviceService? _deviceService;
    private readonly AuthService? _authService;
    private readonly Category? _category;
    private string _categoryDescription = "";
    private CatalogItem _item;
    private readonly List<string> _photoUrls = new List<string>();
    private readonly List<Panel> _thumbHosts = new List<Panel>();
    private int _selectedPhotoIndex = -1;
    private int _photoVersion;

    private PhotoBox _photoBox = null!;
    private FlowLayoutPanel _thumbFlow = null!;
    private Label _lblCategory = null!;
    private Label _lblName = null!;
    private Label _lblType = null!;
    private Label _lblRating = null!;
    private Label _lblPrice = null!;
    private Label _lblMeta = null!;
    private TextBox _txtDescription = null!;
    private Label _lblReviewsTitle = null!;
    private FlowLayoutPanel _reviewsPanel = null!;
    private Label _lblStatus = null!;
    private RoundedButton _btnClose = null!;
    private RoundedButton _btnOrder = null!;
    private RoundedButton _btnReview = null!;
    private Label _lblExtra = null!;

    public ItemDetailForm(CatalogService catalogService, CatalogItem item, SessionContext? session = null, OrderService? orderService = null, DeviceService? deviceService = null, AuthService? authService = null, Category? category = null)
    {
        _catalogService = catalogService;
        _item = item;
        _session = session;
        _orderService = orderService;
        _deviceService = deviceService;
        _authService = authService;
        _category = category;
        _categoryDescription = category?.Description ?? "";
        InitializeComponents();
        ApplyItem(item);
        Shown += async (s, e) => await LoadDetailsAsync();
    }

    private void InitializeComponents()
    {
        Text = "Карточка позиции";
        ClientSize = new Size(940, 680);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = UiTheme.Background;
        Font = UiTheme.Regular(9F);
        KeyPreview = true;

        var leftCard = new RoundedPanel
        {
            Location = new Point(20, 20),
            Size = new Size(340, 600),
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };

        _photoBox = new PhotoBox
        {
            Location = new Point(16, 16),
            Size = new Size(308, 220),
            CornerRadius = 14
        };

        _thumbFlow = new FlowLayoutPanel
        {
            Location = new Point(16, 244),
            Size = new Size(308, 50),
            BackColor = Color.White,
            WrapContents = false,
            AutoScroll = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0),
            Visible = false
        };

        _lblCategory = new Label
        {
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(16, 302),
            Size = new Size(308, 18),
            AutoEllipsis = true
        };

        _lblName = new Label
        {
            Font = UiTheme.Bold(13.5F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            Location = new Point(16, 322),
            Size = new Size(308, 54)
        };

        _lblRating = new Label
        {
            Font = UiTheme.Bold(9.5F),
            ForeColor = Color.FromArgb(217, 119, 6),
            BackColor = Color.White,
            Location = new Point(16, 380),
            Size = new Size(308, 20)
        };

        _lblPrice = new Label
        {
            Font = UiTheme.Bold(21F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            Location = new Point(16, 404),
            Size = new Size(308, 36)
        };

        _lblMeta = new Label
        {
            Font = UiTheme.Regular(9.25F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(16, 446),
            Size = new Size(308, 46)
        };

        _lblType = new Label
        {
            Font = UiTheme.Bold(8.75F),
            AutoSize = true,
            Padding = new Padding(10, 5, 10, 5),
            BackColor = UiTheme.PrimarySoft,
            ForeColor = UiTheme.Primary,
            Location = new Point(16, 504)
        };

        leftCard.Controls.Add(_photoBox);
        leftCard.Controls.Add(_thumbFlow);
        leftCard.Controls.Add(_lblCategory);
        leftCard.Controls.Add(_lblName);
        leftCard.Controls.Add(_lblRating);
        leftCard.Controls.Add(_lblPrice);
        leftCard.Controls.Add(_lblMeta);
        leftCard.Controls.Add(_lblType);

        var descCard = new RoundedPanel
        {
            Location = new Point(376, 20),
            Size = new Size(544, 248),
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        descCard.Controls.Add(new Label
        {
            Text = "Описание",
            Font = UiTheme.Bold(11F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        });
        _txtDescription = new TextBox
        {
            Location = new Point(20, 42),
            Size = new Size(504, 106),
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White,
            ForeColor = UiTheme.Text,
            Font = UiTheme.Regular(10F)
        };
        descCard.Controls.Add(_txtDescription);
        _lblExtra = new Label
        {
            Font = UiTheme.Regular(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(20, 158),
            Size = new Size(504, 76)
        };
        descCard.Controls.Add(_lblExtra);

        var reviewsCard = new RoundedPanel
        {
            Location = new Point(376, 280),
            Size = new Size(544, 340),
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        _lblReviewsTitle = new Label
        {
            Text = "Отзывы",
            Font = UiTheme.Bold(11F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        };
        _reviewsPanel = new FlowLayoutPanel
        {
            Location = new Point(16, 44),
            Size = new Size(512, 282),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(0)
        };
        reviewsCard.Controls.Add(_lblReviewsTitle);
        reviewsCard.Controls.Add(_reviewsPanel);

        _lblStatus = new Label
        {
            Location = new Point(20, 630),
            Size = new Size(340, 38),
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = UiTheme.Background,
            AutoEllipsis = true
        };

        _btnReview = new RoundedButton
        {
            Text = "Оставить отзыв",
            Location = new Point(376, 632),
            Size = new Size(150, 36),
            CornerRadius = 11,
            Font = UiTheme.Bold(9.5F),
            FillColor = Color.White,
            BorderColor = UiTheme.Border,
            BorderWidth = 1,
            ButtonTextColor = UiTheme.Text
        };
        _btnReview.Click += async (s, e) => await AddReviewAsync();

        _btnOrder = new RoundedButton
        {
            Text = "Оформить заявку",
            Location = new Point(536, 632),
            Size = new Size(160, 36),
            CornerRadius = 11,
            Font = UiTheme.Bold(9.5F),
            FillColor = UiTheme.Primary,
            ButtonTextColor = Color.White
        };
        _btnOrder.Click += (s, e) => OrderAsync();

        _btnClose = new RoundedButton
        {
            Text = "Закрыть",
            Location = new Point(704, 632),
            Size = new Size(128, 36),
            CornerRadius = 11,
            Font = UiTheme.Bold(9.5F),
            FillColor = UiTheme.Primary,
            ButtonTextColor = Color.White,
            DialogResult = DialogResult.Cancel
        };

        Controls.Add(leftCard);
        Controls.Add(descCard);
        Controls.Add(reviewsCard);
        bool isClient = _session != null && _session.IsAuthenticated && _session.CurrentUser?.Role == "client";
        bool isGuest = _session == null || !_session.IsAuthenticated;
        _btnReview.Visible = isClient;
        _btnOrder.Visible = isClient || isGuest;
        Controls.Add(_lblStatus);
        Controls.Add(_btnReview);
        Controls.Add(_btnOrder);
        Controls.Add(_btnClose);
        _btnReview.BringToFront();
        _btnOrder.BringToFront();
        _btnClose.BringToFront();
        CancelButton = _btnClose;
    }

    private void ApplyItem(CatalogItem item)
    {
        _item = item;
        Text = "Карточка позиции — " + item.Name;

        bool isService = AdminUi.IsService(item.ItemType);
        _lblCategory.Text = string.IsNullOrWhiteSpace(item.CategoryName) ? "Без категории" : item.CategoryName;
        _lblName.Text = item.Name;
        _lblType.Text = isService ? "Услуга" : "Запчасть";
        _lblType.BackColor = isService ? UiTheme.PrimarySoft : UiTheme.SuccessSoft;
        _lblType.ForeColor = isService ? UiTheme.Primary : Color.FromArgb(4, 120, 87);

        if (item.AverageRating.HasValue && item.AverageRating.Value > 0)
            _lblRating.Text = "★ " + item.AverageRating.Value.ToString("0.0", CultureInfo.InvariantCulture);
        else
            _lblRating.Text = "Оценок пока нет";

        _lblPrice.Text = item.Price.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") + " ₽";

        if (isService)
        {
            string leadTime = string.IsNullOrWhiteSpace(item.LeadTime) ? "не указан" : item.LeadTime;
            _lblMeta.Text = "Срок выполнения: " + leadTime;
            _lblMeta.ForeColor = UiTheme.Muted;
        }
        else
        {
            int stock = item.StockQty ?? 0;
            _lblMeta.Text = stock > 0 ? $"В наличии: {stock} шт." : "Нет в наличии";
            _lblMeta.ForeColor = stock > 0 ? Color.FromArgb(4, 120, 87) : UiTheme.Danger;
        }

        _txtDescription.Text = string.IsNullOrWhiteSpace(item.Description) ? "Описание не заполнено." : item.Description;
        var extra = new List<string>();
        if (!string.IsNullOrWhiteSpace(_categoryDescription))
            extra.Add("Категория: " + _categoryDescription);
        if (!string.IsNullOrWhiteSpace(item.CompatibleModels))
            extra.Add("Совместимость: " + item.CompatibleModels);
        extra.Add("ID: " + item.Id);
        _lblExtra.Text = string.Join("  ·  ", extra);
        BuildPhotos(item);
        BuildReviews(item.Reviews);
    }

    private void OrderAsync()
    {
        if (_session == null || !_session.IsAuthenticated)
        {
            if (_authService == null)
                return;
            using var auth = new AuthDialog(_authService, false);
            if (auth.ShowDialog(this) != DialogResult.OK || _session == null || !_session.IsAuthenticated)
                return;
        }
        if (_session.CurrentUser?.Role != "client")
        {
            MessageBox.Show(this, "Оформление заявки доступно клиенту.", "Оформление заявки", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_orderService == null || _deviceService == null)
            return;
        using var dialog = new OrderCreateForm(_orderService, _deviceService, _item);
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.CreatedOrder != null)
            MessageBox.Show(this, $"Заявка {dialog.CreatedOrder.OrderNumber} создана. Статус: {dialog.CreatedOrder.StatusName}", "Заявка создана", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task AddReviewAsync()
    {
        if (_session == null || !_session.IsAuthenticated || _session.CurrentUser?.Role != "client")
        {
            MessageBox.Show(this, "Оставлять отзывы могут авторизованные клиенты.", "Отзыв", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dialog = new ReviewEditForm(_catalogService, _item, null);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            await LoadDetailsAsync();
            if (!IsDisposed)
            {
                _lblStatus.ForeColor = UiTheme.Success;
                _lblStatus.Text = "Отзыв сохранён";
            }
        }
    }

    private async Task LoadDetailsAsync()
    {
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Загрузка полной информации...";
        try
        {
            var itemTask = _catalogService.GetCatalogItem(_item.Id);
            var categoriesTask = _catalogService.GetCategories();
            await Task.WhenAll(new Task[] { itemTask, categoriesTask });
            if (IsDisposed)
                return;
            var full = itemTask.Result;
            if (full == null)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Позиция не найдена";
                return;
            }
            var category = categoriesTask.Result.FirstOrDefault(c => c.Id == full.CategoryId);
            if (category != null)
                _categoryDescription = category.Description ?? "";
            ApplyItem(full);
            _lblStatus.Text = "";
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Не удалось загрузить полные данные: " + ex.Message;
            }
        }
    }

    private void ClearThumbs()
    {
        while (_thumbFlow.Controls.Count > 0)
        {
            var control = _thumbFlow.Controls[0];
            _thumbFlow.Controls.RemoveAt(0);
            control.Dispose();
        }
        _thumbHosts.Clear();
    }

    private void BuildPhotos(CatalogItem item)
    {
        _photoVersion++;
        ClearThumbs();
        _photoUrls.Clear();
        foreach (var photo in item.Photos)
        {
            if (!string.IsNullOrWhiteSpace(photo.Url))
                _photoUrls.Add(photo.Url);
        }
        if (_photoUrls.Count == 0 && !string.IsNullOrWhiteSpace(item.PhotoUrl))
            _photoUrls.Add(item.PhotoUrl);

        if (_photoUrls.Count == 0)
        {
            _selectedPhotoIndex = -1;
            _photoBox.Image = null;
            _photoBox.PlaceholderText = "Фото отсутствует";
            _thumbFlow.Visible = false;
            return;
        }

        for (int i = 0; i < _photoUrls.Count; i++)
        {
            int index = i;
            string url = _photoUrls[i];
            var host = new Panel
            {
                Size = new Size(62, 48),
                Padding = new Padding(2),
                Margin = new Padding(0, 0, 8, 0),
                BackColor = UiTheme.Border,
                Cursor = Cursors.Hand
            };
            var picture = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(238, 242, 250),
                Cursor = Cursors.Hand
            };
            host.Controls.Add(picture);
            host.Click += (s, e) => _ = SelectPhotoAsync(index);
            picture.Click += (s, e) => _ = SelectPhotoAsync(index);
            _thumbFlow.Controls.Add(host);
            _thumbHosts.Add(host);
            _ = LoadThumbAsync(picture, url);
        }
        _thumbFlow.Visible = _photoUrls.Count > 1;
        _ = SelectPhotoAsync(0);
    }

    private async Task LoadThumbAsync(PictureBox picture, string url)
    {
        var image = await PhotoLoader.LoadAsync(url);
        if (IsDisposed || picture.IsDisposed)
            return;
        picture.Image = image;
    }

    private async Task SelectPhotoAsync(int index)
    {
        if (index < 0 || index >= _photoUrls.Count)
            return;
        int version = _photoVersion;
        string url = _photoUrls[index];
        _selectedPhotoIndex = index;
        UpdateThumbSelection();
        _photoBox.Image = null;
        _photoBox.PlaceholderText = "Загрузка фото...";
        _photoBox.Invalidate();
        var image = await PhotoLoader.LoadAsync(url);
        if (IsDisposed || _photoVersion != version || _selectedPhotoIndex != index)
            return;
        _photoBox.Image = image;
        _photoBox.PlaceholderText = image == null ? "Фото недоступно" : "Фото отсутствует";
        _photoBox.Invalidate();
    }

    private void UpdateThumbSelection()
    {
        for (int i = 0; i < _thumbHosts.Count; i++)
        {
            _thumbHosts[i].BackColor = i == _selectedPhotoIndex ? UiTheme.Primary : UiTheme.Border;
            _thumbHosts[i].Invalidate();
        }
    }

    private void BuildReviews(List<Review> reviews)
    {
        _reviewsPanel.SuspendLayout();
        while (_reviewsPanel.Controls.Count > 0)
        {
            var control = _reviewsPanel.Controls[0];
            _reviewsPanel.Controls.RemoveAt(0);
            control.Dispose();
        }

        _lblReviewsTitle.Text = $"Отзывы ({reviews.Count})";
        if (reviews.Count == 0)
        {
            _reviewsPanel.Controls.Add(new Label
            {
                Text = "Отзывов пока нет. Будьте первым!",
                Font = UiTheme.Regular(10F),
                ForeColor = UiTheme.Muted,
                BackColor = Color.White,
                AutoSize = true,
                Margin = new Padding(4, 12, 0, 0)
            });
            _reviewsPanel.ResumeLayout();
            return;
        }

        var textFont = UiTheme.Regular(9.25F);
        foreach (var review in reviews.OrderByDescending(x => x.CreatedAt))
        {
            Color fill = Color.FromArgb(247, 249, 252);
            string author = string.IsNullOrWhiteSpace(review.ClientName) ? "Клиент" : review.ClientName;
            string text = string.IsNullOrWhiteSpace(review.ReviewText) ? "Без комментария" : review.ReviewText.Trim();
            Size textSize = TextRenderer.MeasureText(text, textFont, new Size(446, 0), TextFormatFlags.WordBreak);
            int cardHeight = Math.Max(92, 66 + textSize.Height);
            string date = review.CreatedAt == DateTime.MinValue ? "" : review.CreatedAt.ToString("dd.MM.yyyy");
            string rating = review.Rating > 0 ? $"★ {review.Rating} / 5" : "Без оценки";
            if (!string.IsNullOrWhiteSpace(review.MasterName))
                rating += "  ·  Мастер: " + review.MasterName;

            var card = new RoundedPanel
            {
                Location = new Point(0, 0),
                Size = new Size(476, cardHeight),
                Margin = new Padding(0, 0, 0, 10),
                CornerRadius = 12,
                FillColor = fill,
                BorderColor = Color.FromArgb(237, 241, 247),
                BorderWidth = 1,
                BackColor = Color.White
            };
            card.Controls.Add(new Label
            {
                Text = author,
                Font = UiTheme.Bold(9.5F),
                ForeColor = UiTheme.Text,
                BackColor = fill,
                Location = new Point(14, 10),
                Size = new Size(300, 20),
                AutoEllipsis = true
            });
            card.Controls.Add(new Label
            {
                Text = date,
                Font = UiTheme.Regular(8.25F),
                ForeColor = UiTheme.Muted,
                BackColor = fill,
                Location = new Point(320, 11),
                Size = new Size(142, 18),
                TextAlign = ContentAlignment.MiddleRight
            });
            card.Controls.Add(new Label
            {
                Text = rating,
                Font = UiTheme.Bold(8.75F),
                ForeColor = Color.FromArgb(217, 119, 6),
                BackColor = fill,
                Location = new Point(14, 32),
                Size = new Size(200, 18)
            });
            card.Controls.Add(new Label
            {
                Text = text,
                Font = textFont,
                ForeColor = UiTheme.Text,
                BackColor = fill,
                Location = new Point(14, 54),
                Size = new Size(446, cardHeight - 64)
            });
            _reviewsPanel.Controls.Add(card);
        }
        _reviewsPanel.ResumeLayout();
    }
}
