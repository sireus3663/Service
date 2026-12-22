using System;
using System.Drawing;
using System.Windows.Forms;
using Service_center.Client.Pages;
using Service_center.Client.Services;

namespace Service_center.Client.Forms;

public class MainForm : Form
{
    private readonly ApiClient _api;
    private readonly SessionContext _session;
    private readonly AuthService _authService;
    private readonly DeviceService _deviceService;
    private readonly CatalogService _catalogService;
    private readonly OrderService _orderService;

    private Panel _panelMenu = null!;
    private Panel _panelContent = null!;
    private Label _lblUser = null!;
    private Button _btnCatalog = null!;
    private Button _btnProfile = null!;
    private Button _btnOrders = null!;
    private Button _btnDevices = null!;
    private Button _btnLogout = null!;
    private CatalogPage _catalogPage = null!;
    private ProfilePage _profilePage = null!;
    private OrdersPage _ordersPage = null!;
    private DevicesPage _devicesPage = null!;

    public bool LogoutRequested { get; private set; }

    public MainForm(ApiClient api, SessionContext session, AuthService authService, DeviceService deviceService, CatalogService catalogService, OrderService orderService)
    {
        _api = api;
        _session = session;
        _authService = authService;
        _deviceService = deviceService;
        _catalogService = catalogService;
        _orderService = orderService;

        InitializeComponents();

        _catalogPage = new CatalogPage(_catalogService);
        _profilePage = new ProfilePage(_session);
        _ordersPage = new OrdersPage(_orderService, _session);
        _devicesPage = new DevicesPage(_deviceService);

        ShowPage(_catalogPage);
    }

    private void InitializeComponents()
    {
        Text = "Сервисный центр";
        Size = new Size(1000, 650);
        MinimumSize = new Size(850, 550);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;

        _panelMenu = new Panel
        {
            Dock = DockStyle.Left,
            Width = 180,
            BackColor = Color.FromArgb(242, 242, 242)
        };

        _lblUser = new Label
        {
            Text = _session.CurrentUser != null ? _session.CurrentUser.Login : "Гость",
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Location = new Point(10, 15),
            Size = new Size(160, 24)
        };

        _btnCatalog = CreateMenuButton("Каталог", 55, BtnCatalog_Click);
        _btnProfile = CreateMenuButton("Профиль", 100, BtnProfile_Click);
        _btnOrders = CreateMenuButton("Мои заявки", 145, BtnOrders_Click);
        _btnDevices = CreateMenuButton("Устройства", 190, BtnDevices_Click);
        _btnLogout = CreateMenuButton("Выйти", 245, BtnLogout_Click);

        _panelMenu.Controls.Add(_lblUser);
        _panelMenu.Controls.Add(_btnCatalog);
        _panelMenu.Controls.Add(_btnProfile);
        _panelMenu.Controls.Add(_btnOrders);
        _panelMenu.Controls.Add(_btnDevices);
        _panelMenu.Controls.Add(_btnLogout);

        _panelContent = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };

        Controls.Add(_panelContent);
        Controls.Add(_panelMenu);
    }

    private Button CreateMenuButton(string text, int y, EventHandler handler)
    {
        var button = new Button
        {
            Text = text,
            Location = new Point(0, y),
            Size = new Size(180, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(242, 242, 242),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(15, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += handler;
        return button;
    }

    private void ShowPage(PageBase page)
    {
        _panelContent.Controls.Clear();
        page.Dock = DockStyle.Fill;
        _panelContent.Controls.Add(page);
        page.OnActivated();
    }

    private void BtnCatalog_Click(object? sender, EventArgs e)
    {
        ShowPage(_catalogPage);
    }

    private void BtnProfile_Click(object? sender, EventArgs e)
    {
        ShowPage(_profilePage);
    }

    private void BtnOrders_Click(object? sender, EventArgs e)
    {
        ShowPage(_ordersPage);
    }

    private void BtnDevices_Click(object? sender, EventArgs e)
    {
        ShowPage(_devicesPage);
    }

    private async void BtnLogout_Click(object? sender, EventArgs e)
    {
        _btnLogout.Enabled = false;
        try
        {
            await _authService.Logout();
            LogoutRequested = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось выйти: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed)
                _btnLogout.Enabled = true;
        }
    }
}