using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Pages;

public class CatalogPage : PageBase
{
    private readonly CatalogService _catalogService;
    private readonly SessionContext _session;
    private readonly AuthService _authService;
    private readonly OrderService _orderService;
    private readonly DeviceService _deviceService;
    private readonly List<Category> _categories = new List<Category>();

    private Panel _topHost = null!;
    private Label _lblTitle = null!;
    private Label _lblCount = null!;
    private ComboBox _cmbSort = null!;
    private FlowLayoutPanel _filterFlow = null!;
    private RoundedButton _btnAll = null!;
    private RoundedButton _btnServices = null!;
    private RoundedButton _btnParts = null!;
    private ComboBox _cmbCategory = null!;
    private InputBox _txtMinPrice = null!;
    private InputBox _txtMaxPrice = null!;
    private CheckBox _chkInStock = null!;
    private LinkLabel _lnkReset = null!;
    private Label _lblStatus = null!;
    private FlowLayoutPanel _flowCards = null!;

    private string? _searchText;
    private string? _itemType;
    private bool _suppressEvents;
    private bool _loading;
    private bool _categoriesTried;

    public event Action? SearchResetRequested;

    public CatalogPage(CatalogService catalogService, SessionContext session, AuthService authService, OrderService orderService, DeviceService deviceService)
    {
        _catalogService = catalogService;
        _session = session;
        _authService = authService;
        _orderService = orderService;
        _deviceService = deviceService;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        BackColor = UiTheme.Background;
        DoubleBuffered = true;

        _topHost = new Panel
        {
            Dock = DockStyle.Top,
            Height = 108,
            BackColor = UiTheme.Background
        };

        _lblTitle = new Label
        {
            Text = "Каталог",
            Font = UiTheme.Bold(20F),
            ForeColor = UiTheme.Text,
            BackColor = UiTheme.Background,
            AutoSize = true,
            Location = new Point(0, 2)
        };

        _lblCount = new Label
        {
            Text = "0 позиций",
            Font = UiTheme.Bold(8.5F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.FromArgb(233, 238, 248),
            AutoSize = true,
            Padding = new Padding(10, 5, 10, 5),
            Location = new Point(118, 8)
        };

        _cmbSort = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Width = 190,
            BackColor = Color.White
        };
        _cmbSort.Items.AddRange(new object[] { "По рейтингу", "Сначала дешевле", "Сначала дороже", "По названию", "Без сортировки" });
        _cmbSort.SelectedIndex = 0;
        _cmbSort.SelectedIndexChanged += Sort_Changed;

        _topHost.Controls.Add(_lblTitle);
        _topHost.Controls.Add(_lblCount);
        _topHost.Controls.Add(_cmbSort);

        _filterFlow = new FlowLayoutPanel
        {
            Location = new Point(0, 54),
            Size = new Size(1000, 48),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = UiTheme.Background,
            WrapContents = false,
            AutoScroll = false,
            Padding = new Padding(0, 2, 0, 2)
        };

        _btnAll = CreateFilterButton("Все", 58);
        _btnAll.Click += (s, e) => ChangeType(null, _btnAll);
        _btnServices = CreateFilterButton("Услуги", 78);
        _btnServices.Click += (s, e) => ChangeType("service", _btnServices);
        _btnParts = CreateFilterButton("Запчасти", 88);
        _btnParts.Click += (s, e) => ChangeType("part", _btnParts);
        SetTypeButtonStyle(_btnAll, true);
        SetTypeButtonStyle(_btnServices, false);
        SetTypeButtonStyle(_btnParts, false);

        _cmbCategory = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Width = 190,
            Margin = new Padding(10, 7, 8, 4),
            BackColor = Color.White
        };
        _cmbCategory.Items.Add("Все категории");
        _cmbCategory.SelectedIndex = 0;
        _cmbCategory.SelectedIndexChanged += Category_Changed;

        _txtMinPrice = new InputBox
        {
            Width = 112,
            Height = 36,
            BackColor = UiTheme.Background,
            PlaceholderText = "Цена от, ₽",
            Margin = new Padding(8, 5, 0, 3)
        };
        _txtMinPrice.Inner.KeyDown += Price_KeyDown;

        _txtMaxPrice = new InputBox
        {
            Width = 112,
            Height = 36,
            BackColor = UiTheme.Background,
            PlaceholderText = "до, ₽",
            Margin = new Padding(8, 5, 0, 3)
        };
        _txtMaxPrice.Inner.KeyDown += Price_KeyDown;

        _chkInStock = new CheckBox
        {
            Text = "В наличии",
            Font = UiTheme.Regular(9.5F),
            ForeColor = UiTheme.Text,
            BackColor = UiTheme.Background,
            AutoSize = true,
            Margin = new Padding(12, 12, 8, 4)
        };
        _chkInStock.CheckedChanged += (s, e) => { if (!_suppressEvents) _ = LoadDataAsync(); };

        _lnkReset = new LinkLabel
        {
            Text = "Сбросить",
            Font = UiTheme.Bold(9.5F),
            LinkColor = UiTheme.Primary,
            ActiveLinkColor = UiTheme.Primary,
            VisitedLinkColor = UiTheme.Primary,
            LinkBehavior = LinkBehavior.NeverUnderline,
            AutoSize = true,
            BackColor = UiTheme.Background,
            Margin = new Padding(8, 12, 0, 4)
        };
        _lnkReset.Click += BtnReset_Click;

        _filterFlow.Controls.Add(_btnAll);
        _filterFlow.Controls.Add(_btnServices);
        _filterFlow.Controls.Add(_btnParts);
        _filterFlow.Controls.Add(_cmbCategory);
        _filterFlow.Controls.Add(_txtMinPrice);
        _filterFlow.Controls.Add(_txtMaxPrice);
        _filterFlow.Controls.Add(_chkInStock);
        _filterFlow.Controls.Add(_lnkReset);

        _topHost.Controls.Add(_filterFlow);
        _topHost.Resize += (s, e) => LayoutTop();

        _lblStatus = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 22,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = UiTheme.Muted,
            BackColor = UiTheme.Background,
            Font = UiTheme.Regular(9F)
        };

        _flowCards = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Background,
            AutoScroll = true,
            WrapContents = true,
            Padding = new Padding(0, 4, 0, 0)
        };

        Controls.Add(_flowCards);
        Controls.Add(_lblStatus);
        Controls.Add(_topHost);
    }

    private RoundedButton CreateFilterButton(string text, int width)
    {
        return new RoundedButton
        {
            Text = text,
            Size = new Size(width, 36),
            CornerRadius = 10,
            Margin = new Padding(0, 4, 6, 4)
        };
    }

    private void SetTypeButtonStyle(RoundedButton button, bool active)
    {
        button.FillColor = active ? UiTheme.Primary : Color.White;
        button.BorderColor = active ? UiTheme.Primary : UiTheme.Border;
        button.BorderWidth = active ? 0 : 1;
        button.ButtonTextColor = active ? Color.White : UiTheme.Text;
        button.Font = active ? UiTheme.Bold(9.25F) : UiTheme.Regular(9.25F);
        button.Invalidate();
    }

    private void LayoutTop()
    {
        _cmbSort.Location = new Point(Math.Max(0, _topHost.Width - _cmbSort.Width), 8);
        _filterFlow.Width = _topHost.Width;
    }

    public override void OnActivated()
    {
        _ = ActivateAsync();
    }

    private async Task ActivateAsync()
    {
        if (!_categoriesTried)
        {
            _categoriesTried = true;
            try
            {
                var categories = await _catalogService.GetCategories();
                _categories.Clear();
                _categories.AddRange(categories);
                _suppressEvents = true;
                int selected = _cmbCategory.SelectedIndex;
                _cmbCategory.Items.Clear();
                _cmbCategory.Items.Add("Все категории");
                foreach (var category in _categories)
                    _cmbCategory.Items.Add(category.Name);
                _cmbCategory.SelectedIndex = Math.Min(Math.Max(selected, 0), _cmbCategory.Items.Count - 1);
                _suppressEvents = false;
            }
            catch (Exception)
            {
                _categoriesTried = false;
            }
        }
        await LoadDataAsync();
    }

    public void ApplySearch(string? text)
    {
        _searchText = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        if (IsHandleCreated)
            _ = LoadDataAsync();
    }

    private void ChangeType(string? type, RoundedButton activeButton)
    {
        _itemType = type;
        SetTypeButtonStyle(_btnAll, activeButton == _btnAll);
        SetTypeButtonStyle(_btnServices, activeButton == _btnServices);
        SetTypeButtonStyle(_btnParts, activeButton == _btnParts);
        _ = LoadDataAsync();
    }

    private void Category_Changed(object? sender, EventArgs e)
    {
        if (!_suppressEvents)
            _ = LoadDataAsync();
    }

    private void Sort_Changed(object? sender, EventArgs e)
    {
        if (!_suppressEvents)
            _ = LoadDataAsync();
    }

    private async void Price_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            await LoadDataAsync();
        }
    }

    private void BtnReset_Click(object? sender, EventArgs e)
    {
        _suppressEvents = true;
        _txtMinPrice.Text = "";
        _txtMaxPrice.Text = "";
        _chkInStock.Checked = false;
        if (_cmbCategory.Items.Count > 0)
            _cmbCategory.SelectedIndex = 0;
        if (_cmbSort.Items.Count > 0)
            _cmbSort.SelectedIndex = 0;
        _itemType = null;
        _searchText = null;
        SetTypeButtonStyle(_btnAll, true);
        SetTypeButtonStyle(_btnServices, false);
        SetTypeButtonStyle(_btnParts, false);
        _suppressEvents = false;
        SearchResetRequested?.Invoke();
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        if (_loading)
            return;

        if (!TryParsePrice(_txtMinPrice.Text, out var minPrice, out var minValid))
        {
            if (!minValid)
            {
                _lblStatus.Text = "Проверьте цену «от»";
                return;
            }
        }
        if (!TryParsePrice(_txtMaxPrice.Text, out var maxPrice, out var maxValid))
        {
            if (!maxValid)
            {
                _lblStatus.Text = "Проверьте цену «до»";
                return;
            }
        }

        int? categoryId = null;
        int index = _cmbCategory.SelectedIndex;
        if (index > 0 && index - 1 < _categories.Count)
            categoryId = _categories[index - 1].Id;

        string? sortBy = null;
        switch (_cmbSort.SelectedIndex)
        {
            case 0: sortBy = "rating_desc"; break;
            case 1: sortBy = "price_asc"; break;
            case 2: sortBy = "price_desc"; break;
            case 3: sortBy = "name_asc"; break;
        }

        bool? inStock = _chkInStock.Checked ? true : null;

        _loading = true;
        _lblCount.Text = "Загрузка...";
        _lblStatus.Text = "";
        try
        {
            var items = await _catalogService.GetCatalog(
                search: _searchText,
                categoryId: categoryId,
                itemType: _itemType,
                minPrice: minPrice,
                maxPrice: maxPrice,
                inStock: inStock,
                sortBy: sortBy);

            if (IsDisposed)
                return;

            _lblCount.Text = $"{items.Count} позиций";
            _flowCards.SuspendLayout();
            ClearCards();
            foreach (var item in items)
            {
                var card = new ProductCard(item);
                card.Opened += OpenItemDetails;
                _flowCards.Controls.Add(card);
                _ = card.LoadPhotoAsync();
            }
            if (items.Count == 0)
            {
                var empty = new Label
                {
                    Text = "Ничего не найдено",
                    Font = UiTheme.Regular(11F),
                    ForeColor = UiTheme.Muted,
                    BackColor = UiTheme.Background,
                    AutoSize = true,
                    Margin = new Padding(4, 24, 0, 0)
                };
                _flowCards.Controls.Add(empty);
            }
            _flowCards.ResumeLayout();
        }
        catch (Exception ex)
        {
            _lblCount.Text = "0 позиций";
            _lblStatus.Text = "Ошибка загрузки: " + ex.Message;
        }
        finally
        {
            _loading = false;
        }
    }

    private void OpenItemDetails(CatalogItem item)
    {
        var category = _categories.FirstOrDefault(c => c.Id == item.CategoryId);
        using var dialog = new ItemDetailForm(_catalogService, item, _session, _orderService, _deviceService, _authService, category);
        dialog.ShowDialog(FindForm());
    }

    private void ClearCards()
    {
        while (_flowCards.Controls.Count > 0)
        {
            var control = _flowCards.Controls[0];
            _flowCards.Controls.RemoveAt(0);
            control.Dispose();
        }
    }

    private static bool TryParsePrice(string text, out decimal? value, out bool valid)
    {
        string raw = text.Trim().Replace(" ", "").Replace(",", ".");
        if (raw.Length == 0)
        {
            value = null;
            valid = true;
            return true;
        }
        if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) && parsed >= 0)
        {
            value = parsed;
            valid = true;
            return true;
        }
        value = null;
        valid = false;
        return false;
    }
}