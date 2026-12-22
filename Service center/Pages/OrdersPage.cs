using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Services;

namespace Service_center.Client.Pages;

public class OrdersPage : PageBase
{
    private readonly OrderService _orderService;
    private readonly SessionContext _session;
    private Label _lblTitle = null!;
    private Label _lblInfo = null!;
    private Button _btnRefresh = null!;
    private DataGridView _grid = null!;

    public OrdersPage(OrderService orderService, SessionContext session)
    {
        _orderService = orderService;
        _session = session;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        BackColor = Color.White;

        _lblTitle = new Label
        {
            Text = "Мои заявки",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            Location = new Point(15, 12),
            AutoSize = true
        };

        _btnRefresh = new Button
        {
            Text = "Обновить",
            Location = new Point(15, 50),
            Size = new Size(100, 28)
        };
        _btnRefresh.Click += BtnRefresh_Click;

        _grid = new DataGridView
        {
            Location = new Point(15, 90),
            Size = new Size(760, 440),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        _grid.Columns.Add("Number", "Номер");
        _grid.Columns.Add("Status", "Статус");
        _grid.Columns.Add("Device", "Устройство");
        _grid.Columns.Add("Cost", "Стоимость");

        _lblInfo = new Label
        {
            Location = new Point(15, 540),
            AutoSize = true,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        Controls.Add(_lblTitle);
        Controls.Add(_btnRefresh);
        Controls.Add(_grid);
        Controls.Add(_lblInfo);
    }

    public override void OnActivated()
    {
        _ = LoadDataAsync();
    }

    private async void BtnRefresh_Click(object? sender, EventArgs e)
    {
        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        if (_session.CurrentUser == null)
        {
            _lblInfo.Text = "Сначала войдите в аккаунт";
            _grid.Rows.Clear();
            return;
        }

        _btnRefresh.Enabled = false;
        _lblInfo.Text = "Загрузка...";
        try
        {
            var orders = await _orderService.GetMyOrders(_session.CurrentUser.Id);
            _grid.Rows.Clear();
            foreach (var order in orders)
            {
                string device = (order.DeviceType + " " + order.DeviceModel).Trim();
                _grid.Rows.Add(order.OrderNumber, order.StatusName, device, order.TotalCost);
            }
            _lblInfo.Text = $"Заявок: {orders.Count}";
        }
        catch (Exception ex)
        {
            _lblInfo.Text = "Ошибка: " + ex.Message;
        }
        finally
        {
            _btnRefresh.Enabled = true;
        }
    }
}