using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Service_center.Client.Pages;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Forms;

public class MainForm : Form
{
    private readonly SessionContext _session;
    private readonly AuthService _authService;
    private readonly DeviceService _deviceService;
    private readonly CatalogService _catalogService;
    private readonly OrderService _orderService;
    private readonly RoleService _roleService;

    private Panel _header = null!;
    private Panel _body = null!;
    private RoundedPanel _sidebar = null!;
    private Panel _content = null!;
    private Label _lblTitle = null!;
    private Label _lblSubtitle = null!;
    private RoundedPanel _searchPanel = null!;
    private TextBox _txtSearch = null!;
    private RoundedButton _btnSearch = null!;
    private Panel _guestPanel = null!;
    private RoundedButton _btnLogin = null!;
    private RoundedButton _btnRegister = null!;
    private Panel _userPanel = null!;
    private AvatarBox _avatar = null!;
    private Label _lblUserName = null!;
    private Label _lblUserRole = null!;
    private RoundedButton _btnLogout = null!;
    private readonly List<SidebarButton> _navButtons = new List<SidebarButton>();

    private CatalogPage _catalogPage = null!;
    private ProfilePage _profilePage = null!;
    private OrdersPage _ordersPage = null!;
    private DevicesPage _devicesPage = null!;
    private AdminPage _adminPage = null!;
    private TrackOrderPage _trackPage = null!;
    private MyReviewsPage _myReviewsPage = null!;
    private string _currentPageKey = "";
    private Action? _pendingAfterAuth;

    public MainForm(ApiClient api, SessionContext session, AuthService authService, DeviceService deviceService, CatalogService catalogService, OrderService orderService, RoleService roleService)
    {
        _session = session;
        _session.UserChanged += ApplySessionState;
        _authService = authService;
        _deviceService = deviceService;
        _catalogService = catalogService;
        _orderService = orderService;
        _roleService = roleService;

        InitializeComponents();
        InitializePages();
        ApplySessionState();
        OpenPage("catalog");
    }

    private void InitializeComponents()
    {
        Text = "Сервисный центр";
        Size = new Size(1440, 900);
        MinimumSize = new Size(1200, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = UiTheme.Background;
        Font = UiTheme.Regular(9F);
        DoubleBuffered = true;

        _header = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Color.White };
        _header.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(232, 236, 244) });

        var logo = new RoundedButton
        {
            Text = "СЦ",
            Location = new Point(24, 17),
            Size = new Size(42, 42),
            CornerRadius = 13,
            Font = UiTheme.Bold(11F),
            TabStop = false,
            Cursor = Cursors.Default
        };
        _lblTitle = new Label
        {
            Text = "Сервисный центр",
            Font = UiTheme.Bold(14.5F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(78, 14)
        };
        _lblSubtitle = new Label
        {
            Text = "ремонт электроники",
            Font = UiTheme.Regular(8.5F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(78, 40)
        };

        _searchPanel = new RoundedPanel
        {
            Location = new Point(296, 17),
            Size = new Size(660, 42),
            CornerRadius = 13,
            FillColor = Color.FromArgb(242, 244, 248),
            BorderColor = Color.FromArgb(242, 244, 248),
            BorderWidth = 0,
            BackColor = Color.White
        };
        _searchPanel.Paint += SearchPanel_Paint;
        _txtSearch = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = Color.FromArgb(242, 244, 248),
            ForeColor = UiTheme.Text,
            Font = UiTheme.Regular(10F),
            PlaceholderText = "Поиск услуг и запчастей...",
            Location = new Point(38, 10),
            Width = 540
        };
        _txtSearch.KeyDown += TxtSearch_KeyDown;
        _btnSearch = new RoundedButton
        {
            Text = "Найти",
            Size = new Size(80, 32),
            CornerRadius = 10,
            Font = UiTheme.Bold(9F),
            Location = new Point(570, 5)
        };
        _btnSearch.Click += (s, e) => SearchFromHeader();
        _searchPanel.Controls.Add(_txtSearch);
        _searchPanel.Controls.Add(_btnSearch);

        _guestPanel = new Panel { Size = new Size(230, 42), BackColor = Color.White };
        _btnLogin = new RoundedButton
        {
            Text = "Войти",
            Location = new Point(0, 2),
            Size = new Size(92, 38),
            CornerRadius = 11,
            Font = UiTheme.Bold(9.5F)
        };
        _btnLogin.Click += (s, e) => ShowAuthDialog(false, null);
        _btnRegister = new RoundedButton
        {
            Text = "Регистрация",
            Location = new Point(102, 2),
            Size = new Size(128, 38),
            CornerRadius = 11,
            Font = UiTheme.Regular(9.5F),
            FillColor = Color.White,
            BorderColor = Color.FromArgb(215, 223, 236),
            BorderWidth = 1,
            ButtonTextColor = UiTheme.Text
        };
        _btnRegister.Click += (s, e) => ShowAuthDialog(true, null);
        _guestPanel.Controls.Add(_btnLogin);
        _guestPanel.Controls.Add(_btnRegister);

        _userPanel = new Panel { Size = new Size(360, 42), BackColor = Color.White, Visible = false };
        _btnLogout = new RoundedButton
        {
            Text = "Выйти",
            Location = new Point(276, 4),
            Size = new Size(84, 34),
            CornerRadius = 10,
            Font = UiTheme.Regular(9F),
            FillColor = Color.White,
            BorderColor = Color.FromArgb(215, 223, 236),
            BorderWidth = 1,
            ButtonTextColor = UiTheme.Text
        };
        _btnLogout.Click += BtnLogout_Click;
        _avatar = new AvatarBox { Location = new Point(226, 2), Size = new Size(38, 38), BackColor = Color.White };
        _lblUserName = new Label
        {
            Location = new Point(0, 2),
            Size = new Size(216, 20),
            TextAlign = ContentAlignment.MiddleRight,
            Font = UiTheme.Bold(9.25F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoEllipsis = true
        };
        _lblUserRole = new Label
        {
            Location = new Point(0, 22),
            Size = new Size(216, 18),
            TextAlign = ContentAlignment.MiddleRight,
            Font = UiTheme.Bold(8.25F),
            ForeColor = UiTheme.Primary,
            BackColor = Color.White
        };
        _userPanel.Controls.Add(_btnLogout);
        _userPanel.Controls.Add(_avatar);
        _userPanel.Controls.Add(_lblUserName);
        _userPanel.Controls.Add(_lblUserRole);

        _header.Controls.Add(logo);
        _header.Controls.Add(_lblTitle);
        _header.Controls.Add(_lblSubtitle);
        _header.Controls.Add(_searchPanel);
        _header.Controls.Add(_guestPanel);
        _header.Controls.Add(_userPanel);
        _header.Resize += (s, e) => LayoutHeader();

        _body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Background,
            Padding = new Padding(20, 16, 20, 20)
        };
        _sidebar = new RoundedPanel
        {
            Dock = DockStyle.Left,
            Width = 232,
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        var spacer = new Panel { Dock = DockStyle.Left, Width = 16, BackColor = UiTheme.Background };
        _content = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Background };
        _body.Controls.Add(_content);
        _body.Controls.Add(spacer);
        _body.Controls.Add(_sidebar);

        Controls.Add(_body);
        Controls.Add(_header);
    }

    private void InitializePages()
    {
        _catalogPage = new CatalogPage(_catalogService, _session, _authService, _orderService, _deviceService);
        _catalogPage.SearchResetRequested += () => { _txtSearch.Text = ""; };
        _profilePage = new ProfilePage(_session, _authService, _catalogService, _orderService, _deviceService, _roleService);
        _ordersPage = new OrdersPage(_orderService, _deviceService, _catalogService, _roleService, _session);
        _devicesPage = new DevicesPage(_deviceService);
        _adminPage = new AdminPage(_authService, _catalogService, _orderService, _roleService, _deviceService, _session);
        _trackPage = new TrackOrderPage(_orderService);
        _myReviewsPage = new MyReviewsPage(_catalogService, _session);
    }

    private void SearchPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(UiTheme.Muted2, 1.5F);
        g.DrawEllipse(pen, 18, 14, 10, 10);
        g.DrawLine(pen, 26, 22, 32, 28);
    }

    private void LayoutHeader()
    {
        int width = ClientSize.Width;
        int rightWidth = _session.IsAuthenticated ? 360 : 230;
        int rightLeft = Math.Max(0, width - 24 - rightWidth);
        int searchWidth = Math.Min(680, Math.Max(240, rightLeft - 16 - 296));
        _searchPanel.SetBounds(296, 17, searchWidth, 42);
        _txtSearch.Width = Math.Max(60, searchWidth - 38 - 96);
        _btnSearch.Left = Math.Max(0, searchWidth - 88);
        if (_session.IsAuthenticated)
            _userPanel.Location = new Point(rightLeft, 17);
        else
            _guestPanel.Location = new Point(rightLeft, 17);
    }

    private void ApplySessionState()
    {
        bool auth = _session.IsAuthenticated;
        _guestPanel.Visible = !auth;
        _userPanel.Visible = auth;
        if (auth)
        {
            var user = _session.CurrentUser!;
            string full = string.IsNullOrWhiteSpace(user.FullName) ? user.Login : user.FullName;
            _avatar.Initials = UiTheme.Initials(full);
            _avatar.CircleColor = UiTheme.RoleColor(user.Role);
            _lblUserName.Text = full;
            _lblUserRole.Text = UiTheme.RoleTitle(user.Role);
            _lblUserRole.ForeColor = UiTheme.RoleColor(user.Role);
        }
        BuildSidebar();
        LayoutHeader();
        UpdateNavActive();
    }

    private void BuildSidebar()
    {
        _sidebar.Controls.Clear();
        _navButtons.Clear();

        bool auth = _session.IsAuthenticated;
        string? role = _session.CurrentUser?.Role;
        var items = new List<(string Key, string Label, string Icon, bool Locked)>();
        items.Add(("catalog", "Каталог", "grid", false));
        items.Add(("track", "Статус заявки", "track", false));
        if (!auth)
        {
            items.Add(("profile", "Профиль", "profile", true));
            items.Add(("orders", "Мои заявки", "orders", true));
            items.Add(("devices", "Устройства", "devices", true));
        }
        else if (role == "client")
        {
            items.Add(("profile", "Профиль", "profile", false));
            items.Add(("orders", "Мои заявки", "orders", false));
            items.Add(("devices", "Устройства", "devices", false));
            items.Add(("reviews", "Мои отзывы", "star", false));
        }
        else if (role == "master")
        {
            items.Add(("profile", "Профиль", "profile", false));
            items.Add(("orders", "Заявки клиентов", "orders", false));
        }
        else
        {
            items.Add(("profile", "Профиль", "profile", false));
            items.Add(("orders", "Все заявки", "orders", false));
            items.Add(("admin", "Админ-панель", "admin", false));
        }

        int y = 14;
        foreach (var item in items)
        {
            var button = new SidebarButton
            {
                Text = item.Label,
                IconKind = item.Icon,
                Locked = item.Locked,
                Location = new Point(10, y),
                Size = new Size(212, 42),
                Tag = item.Key
            };
            string key = item.Key;
            button.Click += (s, e) => OnNavClick(key);
            _sidebar.Controls.Add(button);
            _navButtons.Add(button);
            y += 46;
        }

        var bottomHost = new Panel { Dock = DockStyle.Bottom, Height = 162, BackColor = Color.White };
        _sidebar.Controls.Add(bottomHost);

        if (!auth)
        {
            Color bg = Color.FromArgb(238, 244, 255);
            var card = new RoundedPanel
            {
                Location = new Point(10, 8),
                Size = new Size(212, 136),
                CornerRadius = 15,
                FillColor = bg,
                BorderWidth = 0,
                BackColor = Color.White
            };
            card.Controls.Add(new Label
            {
                Text = "Гостевой режим",
                Font = UiTheme.Bold(9.5F),
                ForeColor = UiTheme.Text,
                BackColor = bg,
                AutoSize = true,
                Location = new Point(14, 14)
            });
            card.Controls.Add(new Label
            {
                Text = "Войдите, чтобы открыть профиль, заявки и устройства.",
                Font = UiTheme.Regular(8.5F),
                ForeColor = UiTheme.Muted,
                BackColor = bg,
                Location = new Point(14, 40),
                Size = new Size(184, 48)
            });
            var btn = new RoundedButton
            {
                Text = "Войти",
                Location = new Point(14, 96),
                Size = new Size(184, 30),
                CornerRadius = 9,
                Font = UiTheme.Bold(9F)
            };
            btn.Click += (s, e) => ShowAuthDialog(false, null);
            card.Controls.Add(btn);
            bottomHost.Controls.Add(card);
        }
        else
        {
            string roleName = role ?? "client";
            Color soft = UiTheme.RoleSoft(roleName);
            Color color = UiTheme.RoleColor(roleName);
            var card = new RoundedPanel
            {
                Location = new Point(10, 8),
                Size = new Size(212, 136),
                CornerRadius = 15,
                FillColor = soft,
                BorderWidth = 0,
                BackColor = Color.White
            };
            card.Controls.Add(new Label
            {
                Text = "Ваша роль",
                Font = UiTheme.Regular(8.5F),
                ForeColor = UiTheme.Muted,
                BackColor = soft,
                AutoSize = true,
                Location = new Point(16, 16)
            });
            card.Controls.Add(new Label
            {
                Text = UiTheme.RoleTitle(roleName),
                Font = UiTheme.Bold(10F),
                ForeColor = color,
                BackColor = soft,
                AutoSize = true,
                Location = new Point(16, 38)
            });
            card.Controls.Add(new Label
            {
                Text = "Права определяет сервер",
                Font = UiTheme.Regular(8F),
                ForeColor = UiTheme.Muted,
                BackColor = soft,
                AutoSize = true,
                Location = new Point(16, 68)
            });
            bottomHost.Controls.Add(card);
        }
    }

    private void UpdateNavActive()
    {
        foreach (var button in _navButtons)
        {
            button.Active = (button.Tag as string) == _currentPageKey;
            button.Invalidate();
        }
    }

    private void OnNavClick(string key)
    {
        if (key == "catalog" || key == "track")
        {
            OpenPage(key);
            return;
        }
        if (!_session.IsAuthenticated)
        {
            ShowAuthDialog(false, () => OpenPage(key));
            return;
        }
        OpenPage(key);
    }

    private void OpenPage(string key)
    {
        if (key != "catalog" && key != "track" && !_session.IsAuthenticated)
        {
            ShowAuthDialog(false, () => OpenPage(key));
            return;
        }

        PageBase page;
        if (key == "profile")
            page = _profilePage;
        else if (key == "orders")
            page = _ordersPage;
        else if (key == "track")
            page = _trackPage;
        else if (key == "reviews" && _session.CurrentUser?.Role == "client")
            page = _myReviewsPage;
        else if (key == "admin" && _session.IsAdmin)
            page = _adminPage;
        else if (key == "devices" && _session.CurrentUser?.Role == "client")
            page = _devicesPage;
        else
        {
            key = "catalog";
            page = _catalogPage;
        }

        _content.Controls.Clear();
        page.Dock = DockStyle.Fill;
        _content.Controls.Add(page);
        _currentPageKey = key;
        UpdateNavActive();
        page.OnActivated();
    }

    private void ShowAuthDialog(bool startWithRegister, Action? afterAuth)
    {
        _pendingAfterAuth = afterAuth;
        using var dialog = new AuthDialog(_authService, startWithRegister);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            ApplySessionState();
            var action = _pendingAfterAuth;
            _pendingAfterAuth = null;
            action?.Invoke();
        }
        else
        {
            _pendingAfterAuth = null;
        }
    }

    private async void BtnLogout_Click(object? sender, EventArgs e)
    {
        _btnLogout.Enabled = false;
        try
        {
            await _authService.Logout();
        }
        finally
        {
            if (!IsDisposed)
                _btnLogout.Enabled = true;
        }
        ApplySessionState();
        _txtSearch.Text = "";
        OpenPage("catalog");
    }

    private void TxtSearch_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            SearchFromHeader();
        }
    }

    private void SearchFromHeader()
    {
        _catalogPage.ApplySearch(_txtSearch.Text);
        if (_currentPageKey != "catalog")
            OpenPage("catalog");
    }
}