using System;
using System.Drawing;
using System.Windows.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Forms;

public class ReviewEditForm : Form
{
    private readonly CatalogService _catalogService;
    private readonly CatalogItem _item;
    private readonly Review? _review;
    private readonly int? _orderId;
    private readonly int? _masterId;

    private ComboBox _cmbRating = null!;
    private TextBox _txtText = null!;
    private Label _lblError = null!;
    private RoundedButton _btnSave = null!;

    public Review? SavedReview { get; private set; }

    public ReviewEditForm(CatalogService catalogService, CatalogItem item, Review? review, int? orderId = null, int? masterId = null)
    {
        _catalogService = catalogService;
        _item = item;
        _review = review;
        _orderId = orderId;
        _masterId = masterId;
        Text = review == null ? "Новый отзыв" : "Редактирование отзыва";
        ClientSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        Controls.Add(new Label
        {
            Text = "Позиция: " + item.Name,
            Font = UiTheme.Bold(12F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        });

        Controls.Add(new Label
        {
            Text = "Оценка",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 56)
        });
        _cmbRating = new ComboBox
        {
            Location = new Point(20, 78),
            Size = new Size(120, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(10F)
        };
        for (int rating = 1; rating <= 5; rating++)
            _cmbRating.Items.Add(rating + " ★");
        _cmbRating.SelectedIndex = review == null ? 4 : Math.Max(0, Math.Min(4, review.Rating - 1));

        Controls.Add(new Label
        {
            Text = "Текст отзыва",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 122)
        });
        _txtText = new TextBox
        {
            Location = new Point(20, 144),
            Size = new Size(520, 160),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UiTheme.InputBack,
            ForeColor = UiTheme.Text,
            Font = UiTheme.Regular(10F),
            Text = review?.ReviewText ?? ""
        };

        _lblError = new Label
        {
            Font = UiTheme.Regular(8.75F),
            ForeColor = UiTheme.Danger,
            BackColor = Color.White,
            Location = new Point(20, 316),
            Size = new Size(520, 30)
        };

        var btnCancel = AdminUi.CreateButton("Отмена", 110);
        btnCancel.Location = new Point(430, 360);
        btnCancel.Size = new Size(110, 38);
        btnCancel.DialogResult = DialogResult.Cancel;

        _btnSave = AdminUi.CreateButton("Сохранить", 120, "primary");
        _btnSave.Location = new Point(300, 360);
        _btnSave.Size = new Size(120, 38);
        _btnSave.Click += async (s, e) => await SaveAsync();

        Controls.Add(_cmbRating);
        Controls.Add(_txtText);
        Controls.Add(_lblError);
        Controls.Add(_btnSave);
        Controls.Add(btnCancel);
        AcceptButton = _btnSave;
        CancelButton = btnCancel;
    }

    private async System.Threading.Tasks.Task SaveAsync()
    {
        string text = _txtText.Text.Trim();
        if (text.Length == 0)
        {
            _lblError.Text = "Введите текст отзыва";
            return;
        }
        int rating = _cmbRating.SelectedIndex + 1;
        _btnSave.Enabled = false;
        _lblError.Text = "";
        try
        {
            Review? result;
            if (_review == null)
                result = await _catalogService.CreateReview(_item.Id, rating, text, _orderId, _masterId);
            else
                result = await _catalogService.UpdateReview(_review.Id, rating, text);
            if (result == null)
            {
                _lblError.Text = "Сервер не вернул отзыв";
                return;
            }
            SavedReview = result;
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            _lblError.Text = ex.Message;
        }
        finally
        {
            if (!IsDisposed)
                _btnSave.Enabled = true;
        }
    }
}
