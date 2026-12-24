using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Pages;

public class OrdersPage : PageBase
{
    private readonly OrderService _orderService;
    private readonly DeviceService _deviceService;
    private readonly CatalogService _catalogService;
    private readonly RoleService _roleService;
    private readonly SessionContext _session;

    private Label _lblTitle = null!;
    private Label _lblInfo = null!;
    private RoundedButton _btnRefresh = null!;
    private RoundedButton _btnOpen = null!;
    private RoundedButton _btnCreate = null!;
    private RoundedButton _btnSearch = null!;
    private InputBox _txtSearch = null!;
    private ComboBox _cmbStatus = null!;
    private ComboBox _cmbSort = null!;
    private DataGridView _grid = null!;
    private List<Order> _orders = new List<Order>();
    private List<Status> _statuses = new List<Status>();
    private bool _suppress;
    private bool _loading;

    public OrdersPage(OrderService orderService, DeviceService deviceService, CatalogService catalogService, RoleService roleService, SessionContext session)
    {
        _orderService = orderService;
        _deviceService = deviceService;
        _catalogService = catalogService;
        _roleService = roleService;
        _session = session;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        BackColor = UiTheme.Background;
        DoubleBuffered = true;

        var card = AdminUi.CreateCard();

        var titlePanel = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = Color.White };
        _lblTitle = new Label
        {
            Text = "Мои заявки",
            Font = UiTheme.Bold(15F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(0, 4)
        };
        var actions = AdminUi.CreateRightActions();
        _btnCreate = AdminUi.CreateButton("Создать заявку", 140, "primary");
        _btnCreate.Click += async (s, e) => await CreateOrderAsync();
        _btnOpen = AdminUi.CreateButton("Открыть", 100);
        _btnOpen.Click += (s, e) => OpenSelected();
        _btnRefresh = AdminUi.CreateButton("Обновить", 100);
        _btnRefresh.Click += async (s, e) => await LoadDataAsync();
        actions.Controls.Add(_btnRefresh);
        actions.Controls.Add(_btnOpen);
        actions.Controls.Add(_btnCreate);
        titlePanel.Controls.Add(_lblTitle);
        titlePanel.Controls.Add(actions);

        var filterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = Color.White,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };
        _txtSearch = new InputBox
        {
            Size = new Size(240, 36),
            PlaceholderText = "Поиск по номеру, устройству...",
            Margin = new Padding(0, 2, 8, 0)
        };
        _txtSearch.Inner.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplyFilter();
            }
        };
        _btnSearch = AdminUi.CreateButton("Найти", 80);
        _btnSearch.Size = new Size(80, 34);
        _btnSearch.Click += (s, e) => ApplyFilter();

        _cmbStatus = new ComboBox
        {
            Width = 190,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(8, 3, 0, 0),
            BackColor = Color.White
        };
        _cmbStatus.SelectedIndexChanged += (s, e) => { if (!_suppress) ApplyFilter(); };

        _cmbSort = new ComboBox
        {
            Width = 170,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(8, 3, 0, 0),
            BackColor = Color.White
        };
        _cmbSort.Items.AddRange(new object[] { "Сначала новые", "Сначала старые", "Сначала дороже", "Сначала дешевле" });
        _cmbSort.SelectedIndex = 0;
        _cmbSort.SelectedIndexChanged += (s, e) => { if (!_suppress) ApplyFilter(); };

        filterPanel.Controls.Add(_txtSearch);
        filterPanel.Controls.Add(_btnSearch);
        filterPanel.Controls.Add(_cmbStatus);
        filterPanel.Controls.Add(_cmbSort);

        _lblInfo = AdminUi.CreateInfoLabel();

        _grid = AdminUi.CreateGrid();
        AdminUi.AddFillColumn(_grid, "Number", "Номер", 95);
        AdminUi.AddFillColumn(_grid, "Client", "Клиент", 140);
        AdminUi.AddFillColumn(_grid, "Status", "Статус", 110);
        AdminUi.AddFillColumn(_grid, "Device", "Устройство", 135);
        AdminUi.AddFillColumn(_grid, "Master", "Мастер", 120);
        AdminUi.AddFillColumn(_grid, "CreatedAt", "Создана", 110);
        AdminUi.AddFillColumn(_grid, "Cost", "Стоимость", 100);
        _grid.SelectionChanged += (s, e) => UpdateButtons();
        _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenSelected(); };

        card.Controls.Add(_grid);
        card.Controls.Add(_lblInfo);
        card.Controls.Add(filterPanel);
        card.Controls.Add(titlePanel);
        Controls.Add(card);
    }

    public override void OnActivated()
    {
        _ = LoadDataAsync();
    }

    private void UpdateButtons()
    {
        bool has = _grid.CurrentRow?.Tag as Order != null && !_loading;
        _btnOpen.Enabled = has;
        _btnRefresh.Enabled = !_loading;
    }

    private async Task LoadDataAsync()
    {
        if (_loading)
            return;
        if (_session.CurrentUser == null)
        {
            _lblInfo.Text = "Сначала войдите в аккаунт";
            _grid.Rows.Clear();
            return;
        }

        bool staff = _session.CurrentUser.Role == "master" || _session.CurrentUser.Role == "admin";
        _lblTitle.Text = staff ? (_session.CurrentUser.Role == "admin" ? "Все заявки" : "Заявки клиентов") : "Мои заявки";
        _grid.Columns["Client"]!.Visible = staff;
        _grid.Columns["Master"]!.Visible = staff;
        _btnCreate.Visible = _session.CurrentUser.Role == "client";

        _loading = true;
        UpdateButtons();
        _lblInfo.Text = "Загрузка...";
        bool old = _suppress;
        _suppress = true;
        try
        {
            var statusesTask = _orderService.GetStatuses();
            var ordersTask = staff ? _orderService.GetOrders() : _orderService.GetMyOrders(_session.CurrentUser.Id);
            await Task.WhenAll(new Task[] { statusesTask, ordersTask });
            if (IsDisposed)
                return;

            int selectedStatus = _cmbStatus.SelectedIndex;
            _statuses = statusesTask.Result;
            _orders = ordersTask.Result;
            _cmbStatus.Items.Clear();
            _cmbStatus.Items.Add("Все статусы");
            foreach (var status in _statuses)
                _cmbStatus.Items.Add(status.Name);
            _cmbStatus.SelectedIndex = Math.Min(Math.Max(selectedStatus, 0), _cmbStatus.Items.Count - 1);
            ApplyFilter();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                _lblInfo.Text = "Ошибка: " + ex.Message;
        }
        finally
        {
            _suppress = old;
            _loading = false;
            if (!IsDisposed)
                UpdateButtons();
        }
    }

    private void ApplyFilter()
    {
        var filtered = _orders.AsEnumerable();
        string query = _txtSearch.Text.Trim();
        if (query.Length > 0)
        {
            filtered = filtered.Where(o =>
                (o.OrderNumber ?? "").Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (o.ClientName ?? "").Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (o.DeviceType ?? "").Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (o.DeviceModel ?? "").Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (o.SerialNumber ?? "").Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (o.Malfunction ?? "").Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (o.MasterName ?? "").Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (o.StatusName ?? "").Contains(query, StringComparison.OrdinalIgnoreCase));
        }
        if (_cmbStatus.SelectedIndex > 0 && _cmbStatus.SelectedIndex - 1 < _statuses.Count)
        {
            int statusId = _statuses[_cmbStatus.SelectedIndex - 1].Id;
            filtered = filtered.Where(o => o.StatusId == statusId);
        }

        switch (_cmbSort.SelectedIndex)
        {
            case 1:
                filtered = filtered.OrderBy(o => o.CreatedAt);
                break;
            case 2:
                filtered = filtered.OrderByDescending(o => o.TotalCost);
                break;
            case 3:
                filtered = filtered.OrderBy(o => o.TotalCost);
                break;
            default:
                filtered = filtered.OrderByDescending(o => o.CreatedAt);
                break;
        }

        _grid.Rows.Clear();
        int count = 0;
        foreach (var order in filtered)
        {
            string device = (order.DeviceType + " " + order.DeviceModel).Trim();
            int index = _grid.Rows.Add(
                order.OrderNumber,
                order.ClientName,
                order.StatusName,
                device,
                string.IsNullOrWhiteSpace(order.MasterName) ? "—" : order.MasterName,
                AdminUi.FormatDateTime(order.CreatedAt),
                AdminUi.FormatMoney(order.TotalCost));
            _grid.Rows[index].Tag = order;
            count++;
        }
        _lblInfo.Text = count == _orders.Count ? $"Заявок: {count}" : $"Показано: {count} из {_orders.Count}";
        UpdateButtons();
    }

    private async Task CreateOrderAsync()
    {
        if (_session.CurrentUser == null || _session.CurrentUser.Role != "client")
            return;
        using var dialog = new OrderCreateForm(_orderService, _deviceService, null);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK && dialog.CreatedOrder != null)
        {
            MessageBox.Show(FindForm(), $"Заявка {dialog.CreatedOrder.OrderNumber} создана. Статус: {dialog.CreatedOrder.StatusName}", "Заявка создана", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadDataAsync();
        }
    }

    private void OpenSelected()
    {
        var order = _grid.CurrentRow?.Tag as Order;
        if (order == null)
            return;
        string role = _session.CurrentUser?.Role ?? "";
        if (role == "master" || role == "admin")
        {
            using var dialog = new OrderEditForm(order.Id, _orderService, _catalogService, _roleService);
            dialog.ShowDialog(FindForm());
        }
        else
        {
            using var dialog = new OrderDetailsForm(order.Id, _orderService, _catalogService, _session.CurrentUser?.Role == "client");
            dialog.ShowDialog(FindForm());
        }
        if (!IsDisposed)
            _ = LoadDataAsync();
    }
}
