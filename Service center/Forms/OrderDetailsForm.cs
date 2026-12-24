using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Forms;

public class OrderDetailsForm : Form
{
    private readonly int _orderId;
    private readonly OrderService _orderService;
    private readonly CatalogService? _catalogService;
    private readonly bool _canReview;
    private Order? _order;

    private Label _lblTitle = null!;
    private Label _lblInfo = null!;
    private Label _lblStatus = null!;
    private DataGridView _gridItems = null!;
    private ListBox _lstHistory = null!;
    private Label _lblTotal = null!;
    private RoundedButton _btnReview = null!;
    private RoundedButton _btnRefresh = null!;
    private RoundedButton _btnClose = null!;

    public OrderDetailsForm(int orderId, OrderService orderService, CatalogService? catalogService = null, bool canReview = false)
    {
        _orderId = orderId;
        _orderService = orderService;
        _catalogService = catalogService;
        _canReview = canReview;
        Text = "Заявка";
        ClientSize = new Size(820, 700);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = UiTheme.Background;
        Font = UiTheme.Regular(9F);

        var topCard = new RoundedPanel
        {
            Location = new Point(16, 16),
            Size = new Size(788, 150),
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        _lblTitle = new Label
        {
            Font = UiTheme.Bold(14F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 14)
        };
        _lblInfo = new Label
        {
            Font = UiTheme.Regular(9.5F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(20, 46),
            Size = new Size(748, 94)
        };
        topCard.Controls.Add(_lblTitle);
        topCard.Controls.Add(_lblInfo);

        var itemsCard = new RoundedPanel
        {
            Location = new Point(16, 178),
            Size = new Size(788, 250),
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        itemsCard.Controls.Add(new Label
        {
            Text = "Состав заявки",
            Font = UiTheme.Bold(11F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 14)
        });
        _gridItems = AdminUi.CreateGrid();
        _gridItems.Dock = DockStyle.None;
        _gridItems.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _gridItems.Location = new Point(20, 44);
        _gridItems.Size = new Size(748, 142);
        _gridItems.RowTemplate.Height = 34;
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Название", Width = 390, SortMode = DataGridViewColumnSortMode.NotSortable });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Type", HeaderText = "Тип", Width = 90, SortMode = DataGridViewColumnSortMode.NotSortable });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Qty", HeaderText = "Кол-во", Width = 65, SortMode = DataGridViewColumnSortMode.NotSortable });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Price", HeaderText = "Цена", Width = 90, SortMode = DataGridViewColumnSortMode.NotSortable });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Sum", HeaderText = "Сумма", Width = 95, SortMode = DataGridViewColumnSortMode.NotSortable });
        _lblTotal = new Label
        {
            Font = UiTheme.Bold(12F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 202)
        };
        itemsCard.Controls.Add(_gridItems);
        itemsCard.Controls.Add(_lblTotal);

        var historyCard = new RoundedPanel
        {
            Location = new Point(16, 440),
            Size = new Size(788, 196),
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        historyCard.Controls.Add(new Label
        {
            Text = "История статусов",
            Font = UiTheme.Bold(11F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 14)
        });
        _lstHistory = new ListBox
        {
            Location = new Point(20, 44),
            Size = new Size(748, 136),
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = UiTheme.Text,
            Font = UiTheme.Regular(9.5F),
            IntegralHeight = false
        };
        historyCard.Controls.Add(_lstHistory);

        _lblStatus = new Label
        {
            Location = new Point(16, 644),
            Size = new Size(380, 40),
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = UiTheme.Background,
            AutoEllipsis = true
        };

        _btnReview = AdminUi.CreateButton("Оставить отзыв", 140, "primary");
        _btnReview.Location = new Point(408, 648);
        _btnReview.Size = new Size(140, 38);
        _btnReview.Visible = false;
        _btnReview.Click += (s, e) => LeaveReview();

        _btnRefresh = AdminUi.CreateButton("Обновить", 120);
        _btnRefresh.Location = new Point(556, 648);
        _btnRefresh.Size = new Size(120, 38);
        _btnRefresh.Click += async (s, e) => await LoadAsync();

        _btnClose = AdminUi.CreateButton("Закрыть", 120);
        _btnClose.Location = new Point(684, 648);
        _btnClose.Size = new Size(120, 38);
        _btnClose.DialogResult = DialogResult.Cancel;

        Controls.Add(topCard);
        Controls.Add(itemsCard);
        Controls.Add(historyCard);
        Controls.Add(_lblStatus);
        Controls.Add(_btnReview);
        Controls.Add(_btnRefresh);
        Controls.Add(_btnClose);
        _btnReview.BringToFront();
        _btnRefresh.BringToFront();
        _btnClose.BringToFront();
        CancelButton = _btnClose;
        Shown += async (s, e) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _btnRefresh.Enabled = false;
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Загрузка заявки...";
        try
        {
            var order = await _orderService.GetOrder(_orderId);
            if (IsDisposed)
                return;
            if (order == null)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Заявка не найдена";
                return;
            }
            Fill(order);
            _lblStatus.Text = "";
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
                _btnRefresh.Enabled = true;
        }
    }

    private void Fill(Order order)
    {
        _order = order;
        Text = "Заявка " + order.OrderNumber;
        _lblTitle.Text = "Заявка " + order.OrderNumber;
        string device = (order.DeviceType + " " + order.DeviceModel).Trim();
        string serial = string.IsNullOrWhiteSpace(order.SerialNumber) ? "" : $"  ·  SN: {order.SerialNumber}";
        string master = string.IsNullOrWhiteSpace(order.MasterName) ? "не назначен" : order.MasterName;
        _lblInfo.Text = $"Клиент: {order.ClientName}  ·  Статус: {order.StatusName}  ·  Мастер: {master}{Environment.NewLine}" +
                        $"Устройство: {device}{serial}{Environment.NewLine}" +
                        $"Создана: {AdminUi.FormatDateTime(order.CreatedAt)}{Environment.NewLine}" +
                        $"Неисправность: {order.Malfunction}";

        _gridItems.Rows.Clear();
        foreach (var item in order.Items)
        {
            int index = _gridItems.Rows.Add(
                item.Name,
                AdminUi.ItemTypeTitle(item.ItemType),
                item.Quantity,
                AdminUi.FormatMoney(item.Price),
                AdminUi.FormatMoney(item.Sum));
            _gridItems.Rows[index].Tag = item;
        }
        _lblTotal.Text = "Итоговая стоимость: " + AdminUi.FormatMoney(order.TotalCost);
        _btnReview.Visible = _canReview && _catalogService != null && order.Items.Count > 0;

        _lstHistory.Items.Clear();
        if (order.History.Count == 0)
            _lstHistory.Items.Add("История статусов пуста");
        else
        {
            foreach (var record in order.History)
                _lstHistory.Items.Add($"{AdminUi.FormatDateTime(record.ChangedAt)}    {record.StatusName}");
        }
    }

    private void LeaveReview()
    {
        if (!_canReview || _catalogService == null || _order == null)
            return;
        if (_order.Items.Count == 0)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "В заявке нет позиций для отзыва";
            return;
        }

        var selected = _gridItems.CurrentRow?.Tag as OrderItem ?? _order.Items[0];
        var item = new CatalogItem
        {
            Id = selected.CatalogItemId,
            Name = selected.Name,
            ItemType = selected.ItemType
        };
        using var dialog = new ReviewEditForm(_catalogService, item, null, _order.Id, _order.MasterId);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            _lblStatus.ForeColor = UiTheme.Success;
            _lblStatus.Text = "Отзыв сохранён";
        }
    }
}
