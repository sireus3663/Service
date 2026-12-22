using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Services;

namespace Service_center.Client.Pages;

public class DevicesPage : PageBase
{
    private readonly DeviceService _deviceService;
    private Label _lblTitle = null!;
    private Label _lblInfo = null!;
    private TextBox _txtType = null!;
    private TextBox _txtModel = null!;
    private TextBox _txtSerial = null!;
    private Button _btnAdd = null!;
    private Button _btnEdit = null!;
    private Button _btnDelete = null!;
    private Button _btnRefresh = null!;
    private DataGridView _grid = null!;
    private int? _editingId;

    public DevicesPage(DeviceService deviceService)
    {
        _deviceService = deviceService;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        BackColor = Color.White;

        _lblTitle = new Label
        {
            Text = "Устройства",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            Location = new Point(15, 12),
            AutoSize = true
        };

        _txtType = new TextBox
        {
            Location = new Point(15, 52),
            Size = new Size(135, 24),
            PlaceholderText = "Тип"
        };
        _txtModel = new TextBox
        {
            Location = new Point(160, 52),
            Size = new Size(135, 24),
            PlaceholderText = "Модель"
        };
        _txtSerial = new TextBox
        {
            Location = new Point(305, 52),
            Size = new Size(150, 24),
            PlaceholderText = "Серийный номер"
        };

        _btnAdd = new Button
        {
            Text = "Добавить",
            Location = new Point(465, 50),
            Size = new Size(95, 28)
        };
        _btnAdd.Click += BtnAdd_Click;

        _btnEdit = new Button
        {
            Text = "Изменить",
            Location = new Point(568, 50),
            Size = new Size(95, 28)
        };
        _btnEdit.Click += BtnEdit_Click;

        _btnDelete = new Button
        {
            Text = "Удалить",
            Location = new Point(671, 50),
            Size = new Size(95, 28)
        };
        _btnDelete.Click += BtnDelete_Click;

        _btnRefresh = new Button
        {
            Text = "Обновить",
            Location = new Point(774, 50),
            Size = new Size(95, 28)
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
        _grid.Columns.Add("Id", "ID");
        _grid.Columns[0].Width = 50;
        _grid.Columns.Add("Type", "Тип");
        _grid.Columns.Add("Model", "Модель");
        _grid.Columns.Add("Serial", "Серийный номер");
        _grid.Columns.Add("CreatedAt", "Добавлено");

        _lblInfo = new Label
        {
            Location = new Point(15, 540),
            AutoSize = true,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        Controls.Add(_lblTitle);
        Controls.Add(_txtType);
        Controls.Add(_txtModel);
        Controls.Add(_txtSerial);
        Controls.Add(_btnAdd);
        Controls.Add(_btnEdit);
        Controls.Add(_btnDelete);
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

    private async void BtnAdd_Click(object? sender, EventArgs e)
    {
        string deviceType = _txtType.Text.Trim();
        string model = _txtModel.Text.Trim();
        string serial = _txtSerial.Text.Trim();
        if (deviceType.Length == 0 || model.Length == 0 || serial.Length == 0)
        {
            _lblInfo.Text = "Заполните тип, модель и серийный номер";
            return;
        }

        _btnAdd.Enabled = false;
        try
        {
            if (_editingId.HasValue)
            {
                await _deviceService.UpdateDevice(_editingId.Value, deviceType, model, serial);
                ResetEditState();
            }
            else
            {
                await _deviceService.CreateDevice(deviceType, model, serial);
            }
            _txtType.Text = "";
            _txtModel.Text = "";
            _txtSerial.Text = "";
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            _lblInfo.Text = "Ошибка: " + ex.Message;
        }
        finally
        {
            _btnAdd.Enabled = true;
        }
    }

    private void BtnEdit_Click(object? sender, EventArgs e)
    {
        if (_editingId.HasValue)
        {
            ResetEditState();
            _txtType.Text = "";
            _txtModel.Text = "";
            _txtSerial.Text = "";
            return;
        }
        if (_grid.SelectedRows.Count == 0)
        {
            _lblInfo.Text = "Выберите устройство в таблице";
            return;
        }
        var row = _grid.SelectedRows[0];
        _editingId = Convert.ToInt32(row.Cells["Id"].Value);
        _txtType.Text = Convert.ToString(row.Cells["Type"].Value) ?? "";
        _txtModel.Text = Convert.ToString(row.Cells["Model"].Value) ?? "";
        _txtSerial.Text = Convert.ToString(row.Cells["Serial"].Value) ?? "";
        _btnAdd.Text = "Сохранить";
        _btnEdit.Text = "Отмена";
        _lblInfo.Text = "Измените данные и нажмите «Сохранить»";
    }

    private void ResetEditState()
    {
        _editingId = null;
        _btnAdd.Text = "Добавить";
        _btnEdit.Text = "Изменить";
    }

    private async void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_grid.SelectedRows.Count == 0)
        {
            _lblInfo.Text = "Выберите устройство в таблице";
            return;
        }

        int deviceId = Convert.ToInt32(_grid.SelectedRows[0].Cells["Id"].Value);
        _btnDelete.Enabled = false;
        try
        {
            await _deviceService.DeleteDevice(deviceId);
            ResetEditState();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            _lblInfo.Text = "Ошибка: " + ex.Message;
        }
        finally
        {
            _btnDelete.Enabled = true;
        }
    }

    private async Task LoadDataAsync()
    {
        _btnRefresh.Enabled = false;
        _lblInfo.Text = "Загрузка...";
        try
        {
            var devices = await _deviceService.GetDevices();
            _grid.Rows.Clear();
            foreach (var device in devices)
                _grid.Rows.Add(device.Id, device.DeviceType, device.Model, device.SerialNumber, device.CreatedAt.ToString("dd.MM.yyyy HH:mm"));
            _lblInfo.Text = $"Устройств: {devices.Count}";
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