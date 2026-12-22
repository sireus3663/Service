using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Forms;

public class OrderCreateForm : Form
{
    private readonly OrderService _orderService;
    private readonly DeviceService _deviceService;
    private readonly CatalogItem? _catalogItem;

    private ComboBox _cmbDevice = null!;
    private InputBox _txtType = null!;
    private InputBox _txtModel = null!;
    private InputBox _txtSerial = null!;
    private TextBox _txtMalfunction = null!;
    private Label _lblAttached = null!;
    private Label _lblStatus = null!;
    private RoundedButton _btnCreate = null!;
    private RoundedButton _btnAddDevice = null!;
    private RoundedButton _btnCancel = null!;
    private List<Device> _devices = new List<Device>();
    private bool _busy;

    public Order? CreatedOrder { get; private set; }

    public OrderCreateForm(OrderService orderService, DeviceService deviceService, CatalogItem? catalogItem)
    {
        _orderService = orderService;
        _deviceService = deviceService;
        _catalogItem = catalogItem;
        Text = "Оформление заявки";
        ClientSize = new Size(660, 610);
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
            Size = new Size(620, 514),
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };

        card.Controls.Add(new Label
        {
            Text = "Новая заявка на ремонт",
            Font = UiTheme.Bold(15F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(22, 18)
        });

        if (_catalogItem != null)
        {
            _lblAttached = new Label
            {
                Text = $"Выбранная позиция: {_catalogItem.Name} — {AdminUi.FormatMoney(_catalogItem.Price)}",
                Font = UiTheme.Bold(9.25F),
                ForeColor = UiTheme.Primary,
                BackColor = UiTheme.PrimarySoft,
                AutoSize = true,
                Padding = new Padding(10, 6, 10, 6),
                Location = new Point(22, 54)
            };
            card.Controls.Add(_lblAttached);
        }

        card.Controls.Add(CreateCaption("Устройство", 22, 104));
        _cmbDevice = new ComboBox
        {
            Location = new Point(22, 126),
            Size = new Size(410, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F)
        };
        card.Controls.Add(_cmbDevice);

        _btnAddDevice = AdminUi.CreateButton("Добавить устройство", 164, "primary");
        _btnAddDevice.Location = new Point(440, 122);
        _btnAddDevice.Size = new Size(164, 38);
        _btnAddDevice.Click += async (s, e) => await AddDeviceInlineAsync();
        card.Controls.Add(_btnAddDevice);

        card.Controls.Add(CreateCaption("Тип устройства (для нового)", 22, 174));
        _txtType = new InputBox
        {
            Location = new Point(22, 196),
            Size = new Size(184, 40),
            PlaceholderText = "Например, Смартфон"
        };
        card.Controls.Add(_txtType);

        card.Controls.Add(CreateCaption("Модель", 218, 174));
        _txtModel = new InputBox
        {
            Location = new Point(218, 196),
            Size = new Size(184, 40),
            PlaceholderText = "Например, iPhone 14 Pro"
        };
        card.Controls.Add(_txtModel);

        card.Controls.Add(CreateCaption("Серийный номер", 414, 174));
        _txtSerial = new InputBox
        {
            Location = new Point(414, 196),
            Size = new Size(184, 40),
            PlaceholderText = "SN"
        };
        card.Controls.Add(_txtSerial);

        card.Controls.Add(CreateCaption("Описание неисправности", 22, 254));
        card.Controls.Add(new Label
        {
            Text = "Опишите, что случилось с устройством",
            Font = UiTheme.Regular(8.5F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(196, 256)
        });
        _txtMalfunction = new TextBox
        {
            Location = new Point(22, 282),
            Size = new Size(576, 170),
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
            Location = new Point(22, 464),
            Size = new Size(576, 38)
        };
        card.Controls.Add(_lblStatus);

        _btnCreate = AdminUi.CreateButton("Оформить заявку", 164, "primary");
        _btnCreate.Location = new Point(294, 556);
        _btnCreate.Size = new Size(164, 40);
        _btnCreate.Click += async (s, e) => await CreateAsync();

        _btnCancel = AdminUi.CreateButton("Отмена", 130);
        _btnCancel.Location = new Point(470, 556);
        _btnCancel.Size = new Size(130, 40);
        _btnCancel.DialogResult = DialogResult.Cancel;

        Controls.Add(card);
        Controls.Add(_btnCreate);
        Controls.Add(_btnCancel);
        AcceptButton = _btnCreate;
        CancelButton = _btnCancel;
        Shown += async (s, e) => await LoadDevicesAsync();
    }

    private Label CreateCaption(string text, int x, int y)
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
        _btnAddDevice.Enabled = !busy;
        _cmbDevice.Enabled = !busy;
    }

    private async Task LoadDevicesAsync()
    {
        SetBusy(true);
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Загрузка устройств...";
        try
        {
            _devices = await _deviceService.GetDevices();
            if (IsDisposed)
                return;
            FillDevices();
            _lblStatus.Text = _devices.Count == 0 ? "У вас пока нет устройств. Добавьте устройство." : "";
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

    private void FillDevices()
    {
        _cmbDevice.Items.Clear();
        foreach (var device in _devices)
            _cmbDevice.Items.Add($"{device.DeviceType} — {device.Model} (SN: {device.SerialNumber})");
        if (_cmbDevice.Items.Count > 0)
            _cmbDevice.SelectedIndex = 0;
    }

    private async Task AddDeviceInlineAsync()
    {
        if (_busy)
            return;
        string type = _txtType.Text.Trim();
        string model = _txtModel.Text.Trim();
        string serial = _txtSerial.Text.Trim();
        if (type.Length == 0 || model.Length == 0 || serial.Length == 0)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Заполните тип, модель и серийный номер устройства";
            return;
        }
        SetBusy(true);
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Добавление устройства...";
        try
        {
            var device = await _deviceService.CreateDevice(type, model, serial);
            if (IsDisposed)
                return;
            if (device == null)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Сервер не вернул устройство";
                return;
            }
            _devices.Add(device);
            FillDevices();
            _cmbDevice.SelectedIndex = _devices.Count - 1;
            _txtType.Text = "";
            _txtModel.Text = "";
            _txtSerial.Text = "";
            _lblStatus.ForeColor = UiTheme.Success;
            _lblStatus.Text = "Устройство добавлено и выбрано";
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

    private async Task CreateAsync()
    {
        if (_busy)
            return;
        if (_cmbDevice.SelectedIndex < 0 || _cmbDevice.SelectedIndex >= _devices.Count)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Выберите устройство или добавьте новое";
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
            var order = await _orderService.CreateOrder(device.Id, malfunction, _catalogItem?.Id, 1);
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
