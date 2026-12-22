using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Pages;

public class TrackOrderPage : PageBase
{
    private readonly OrderService _orderService;
    private InputBox _txtNumber = null!;
    private RoundedButton _btnCheck = null!;
    private Label _lblStatus = null!;
    private Label _lblNumber = null!;
    private Label _lblCurrent = null!;
    private ListBox _lstHistory = null!;
    private RoundedPanel _searchCard = null!;
    private RoundedPanel _resultCard = null!;
    private bool _busy;

    public TrackOrderPage(OrderService orderService)
    {
        _orderService = orderService;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        BackColor = UiTheme.Background;
        DoubleBuffered = true;

        _searchCard = new RoundedPanel
        {
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        var searchCard = _searchCard;
        searchCard.Controls.Add(new Label
        {
            Text = "Проверка статуса заявки",
            Font = UiTheme.Bold(15F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(4, 4)
        });
        searchCard.Controls.Add(new Label
        {
            Text = "Введите номер заявки, например REQ-2026-001",
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(4, 38)
        });
        _txtNumber = new InputBox
        {
            Location = new Point(4, 74),
            Size = new Size(300, 42),
            PlaceholderText = "REQ-2026-001"
        };
        _txtNumber.Inner.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await CheckAsync();
            }
        };
        _btnCheck = AdminUi.CreateButton("Проверить", 140, "primary");
        _btnCheck.Location = new Point(316, 76);
        _btnCheck.Size = new Size(140, 38);
        _btnCheck.Click += async (s, e) => await CheckAsync();

        _lblStatus = new Label
        {
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(4, 104),
            Size = new Size(460, 70)
        };
        searchCard.Controls.Add(_txtNumber);
        searchCard.Controls.Add(_btnCheck);
        searchCard.Controls.Add(_lblStatus);

        _resultCard = new RoundedPanel
        {
            CornerRadius = 18,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        var resultCard = _resultCard;
        _lblNumber = new Label
        {
            Font = UiTheme.Bold(13F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(4, 6)
        };
        _lblCurrent = new Label
        {
            Font = UiTheme.Bold(10.5F),
            ForeColor = UiTheme.Primary,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(4, 38)
        };
        resultCard.Controls.Add(_lblNumber);
        resultCard.Controls.Add(_lblCurrent);
        resultCard.Controls.Add(new Label
        {
            Text = "История статусов",
            Font = UiTheme.Bold(10F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(4, 76)
        });
        _lstHistory = new ListBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = UiTheme.Text,
            Font = UiTheme.Regular(10F),
            IntegralHeight = false
        };
        resultCard.Controls.Add(_lstHistory);

        Controls.Add(_searchCard);
        Controls.Add(_resultCard);

        Resize += (s, e) => LayoutContent();
    }

    private void LayoutContent()
    {
        int width = Math.Max(500, ClientSize.Width);
        int height = Math.Max(300, ClientSize.Height);
        _searchCard.SetBounds(0, 0, width, 190);
        _resultCard.SetBounds(0, 206, width, Math.Max(160, height - 206));
        _lstHistory.SetBounds(4, 104, width - 16, Math.Max(60, _resultCard.Height - 128));
    }

    public override void OnActivated()
    {
        LayoutContent();
    }

    private async Task CheckAsync()
    {
        if (_busy)
            return;
        string number = _txtNumber.Text.Trim();
        if (number.Length == 0)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Введите номер заявки";
            return;
        }
        _busy = true;
        _btnCheck.Enabled = false;
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Поиск заявки...";
        _lblNumber.Text = "";
        _lblCurrent.Text = "";
        _lstHistory.Items.Clear();
        try
        {
            var order = await _orderService.TrackOrder(number);
            if (IsDisposed)
                return;
            if (order == null)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Заявка не найдена";
                return;
            }
            _lblNumber.Text = "Заявка " + order.OrderNumber;
            _lblCurrent.Text = "Текущий статус: " + order.StatusName;
            _lstHistory.Items.Clear();
            foreach (var record in order.History)
                _lstHistory.Items.Add($"{AdminUi.FormatDateTime(record.ChangedAt)}    {record.StatusName}");
            if (order.History.Count == 0)
                _lstHistory.Items.Add("История статусов пуста");
            _lblStatus.ForeColor = UiTheme.Success;
            _lblStatus.Text = "Заявка найдена";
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
            _busy = false;
            if (!IsDisposed)
                _btnCheck.Enabled = true;
        }
    }
}
