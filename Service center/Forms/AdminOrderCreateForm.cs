using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Forms;

public class AdminOrderCreateForm : Form
{
    private readonly AuthService _authService;
    private readonly DeviceService _deviceService;
    private readonly OrderService _orderService;

    private ComboBox _cmbClient = null!;
    private ComboBox _cmbDevice = null!;
    private TextBox _txtMalfunction = null!;
    private Label _lblStatus = null!;
    private RoundedButton _btnCreate = null!;
    private RoundedButton _btnCancel = null!;
    private List<User> _clients = new List<User>();
    private List<Device> _devices = new List<Device>();
    private bool _busy;
    private bool _loadingDevices;

    public Order? CreatedOrder { get; private set; }

    public AdminOrderCreateForm(AuthService authService, DeviceService deviceService, OrderService orderService)
    {
        _authService = authService;
        _deviceService = deviceService;
        _orderService = orderService;
        Text = "Новая заявка";
        ClientSize = new Size(620, 520);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = UiTheme.Background;
        Font = UiTheme.Regular(9F);

        var card = new RoundedPanel
        {
            Location = new Point(20, 20),
            Size = new Size(580, 430),
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        card.Controls.Add(new Label
        {
            Text = "Новая заявка для клиента",
            Font = UiTheme.Bold(14F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        });

        card.Controls.Add(Caption("Клиент", 20, 58));
        _cmbClient = new ComboBox
        {
            Location = new Point(20, 80),
            Size = new Size(540, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F)
        };
        _cmbClient.SelectedIndexChanged += async (s, e) => await LoadDevicesAsync();
        card.Controls.Add(_cmbClient);

        card.Controls.Add(Caption("Устройство клиента", 20, 124));
        _cmbDevice = new ComboBox
        {
            Location = new Point(20, 146),
            Size = new Size(540, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F)
        };
        card.Controls.Add(_cmbDevice);

        card.Controls.Add(Caption("Описание неисправности", 20, 192));
        _txtMalfunction = new TextBox
        {
            Location = new Point(20, 214),
            Size = new Size(540, 140),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UiTheme.InputBack,
            ForeColor = UiTheme.Text,
            Font = UiTheme.Regular(10F)
        };
        card.Controls.Add(_txtMalfunction);

        _lblStatus = new Label
        {
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(20, 366),
            Size = new Size(540, 48)
        };
        card.Controls.Add(_lblStatus);

        _btnCreate = AdminUi.CreateButton("Создать заявку", 160, "primary");
        _btnCreate.Location = new Point(288, 466);
        _btnCreate.Size = new Size(160, 38);
        _btnCreate.Click += async (s, e) => await CreateAsync();

        _btnCancel = AdminUi.CreateButton("Отмена", 120);
        _btnCancel.Location = new Point(460, 466);
        _btnCancel.Size = new Size(120, 38);
        _btnCancel.DialogResult = DialogResult.Cancel;

        Controls.Add(card);
        Controls.Add(_btnCreate);
        Controls.Add(_btnCancel);
        AcceptButton = _btnCreate;
        CancelButton = _btnCancel;
        Shown += async (s, e) => await LoadClientsAsync();
    }

    private Label Caption(string text, int x, int y)
    {
        return new Label
        {
            Text = text,
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(x, y)
        };
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _btnCreate.Enabled = !busy;
        _cmbClient.Enabled = !busy;
        _cmbDevice.Enabled = !busy && !_loadingDevices;
    }

    private async Task LoadClientsAsync()
    {
        SetBusy(true);
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Загрузка клиентов...";
        try
        {
            var users = await _authService.GetUsers();
            if (IsDisposed)
                return;
            _clients = users.Where(u => u.Role == "client").ToList();
            _cmbClient.Items.Clear();
            foreach (var client in _clients)
            {
                string name = string.IsNullOrWhiteSpace(client.FullName) ? client.Login : client.FullName;
                _cmbClient.Items.Add($"{name} (@{client.Login})");
            }
            if (_cmbClient.Items.Count > 0)
            {
                _cmbClient.SelectedIndex = 0;
                await LoadDevicesAsync();
            }
            else
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "В системе нет клиентов";
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Ошибка: " + ex.Message;
            }
        }
        finally
        {
            if (!IsDisposed)
                SetBusy(false);
        }
    }

    private async Task LoadDevicesAsync()
    {
        if (_busy && !_loadingDevices)
        {
        }
        if (_loadingDevices || _cmbClient.SelectedIndex < 0 || _cmbClient.SelectedIndex >= _clients.Count)
            return;
        _loadingDevices = true;
        _cmbDevice.Items.Clear();
        _devices.Clear();
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Загрузка устройств клиента...";
        try
        {
            var client = _clients[_cmbClient.SelectedIndex];
            _devices = await _deviceService.GetUserDevices(client.Id);
            if (IsDisposed)
                return;
            foreach (var device in _devices)
                _cmbDevice.Items.Add($"{device.DeviceType} — {device.Model} (SN: {device.SerialNumber})");
            if (_cmbDevice.Items.Count > 0)
                _cmbDevice.SelectedIndex = 0;
            _lblStatus.Text = _devices.Count == 0 ? "У клиента нет устройств" : "";
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Ошибка: " + ex.Message;
            }
        }
        finally
        {
            _loadingDevices = false;
            if (!IsDisposed)
                _cmbDevice.Enabled = !_busy && _devices.Count > 0;
        }
    }

    private async Task CreateAsync()
    {
        if (_busy)
            return;
        if (_cmbDevice.SelectedIndex < 0 || _cmbDevice.SelectedIndex >= _devices.Count)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Выберите устройство";
            return;
        }
        string malfunction = _txtMalfunction.Text.Trim();
        if (malfunction.Length == 0)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Опишите неисправность";
            return;
        }
        var device = _devices[_cmbDevice.SelectedIndex];
        SetBusy(true);
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Создание заявки...";
        try
        {
            var order = await _orderService.CreateOrder(device.Id, malfunction);
            if (IsDisposed)
                return;
            if (order == null)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Сервер не вернул заявку";
                return;
            }
            CreatedOrder = order;
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Ошибка: " + ex.Message;
            }
        }
        finally
        {
            if (!IsDisposed)
                SetBusy(false);
        }
    }
}
