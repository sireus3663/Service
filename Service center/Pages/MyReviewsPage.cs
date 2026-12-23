using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Pages;

public class MyReviewsPage : PageBase
{
    private readonly CatalogService _catalogService;
    private readonly SessionContext _session;
    private DataGridView _grid = null!;
    private Label _lblInfo = null!;
    private RoundedButton _btnRefresh = null!;
    private RoundedButton _btnEdit = null!;
    private RoundedButton _btnDelete = null!;
    private bool _busy;

    public MyReviewsPage(CatalogService catalogService, SessionContext session)
    {
        _catalogService = catalogService;
        _session = session;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        BackColor = UiTheme.Background;
        DoubleBuffered = true;
        var card = AdminUi.CreateCard();
        var header = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.White };
        header.Controls.Add(new Label
        {
            Text = "Мои отзывы",
            Font = UiTheme.Bold(15F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(0, 6)
        });
        var actions = AdminUi.CreateRightActions();
        _btnEdit = AdminUi.CreateButton("Изменить", 110);
        _btnEdit.Click += (s, e) => OpenEdit();
        _btnDelete = AdminUi.CreateButton("Удалить", 100, "danger");
        _btnDelete.Click += async (s, e) => await DeleteAsync();
        _btnRefresh = AdminUi.CreateButton("Обновить", 100);
        _btnRefresh.Click += async (s, e) => await LoadAsync();
        actions.Controls.Add(_btnRefresh);
        actions.Controls.Add(_btnEdit);
        actions.Controls.Add(_btnDelete);
        header.Controls.Add(actions);

        _grid = AdminUi.CreateGrid();
        AdminUi.AddFillColumn(_grid, "Item", "Позиция", 220);
        AdminUi.AddFillColumn(_grid, "Master", "Мастер", 130);
        AdminUi.AddFillColumn(_grid, "Rating", "Оценка", 70);
        AdminUi.AddFillColumn(_grid, "Text", "Текст", 320);
        AdminUi.AddFillColumn(_grid, "Date", "Дата", 110);
        _grid.SelectionChanged += (s, e) => UpdateButtons();

        _lblInfo = AdminUi.CreateInfoLabel();
        card.Controls.Add(_grid);
        card.Controls.Add(_lblInfo);
        card.Controls.Add(header);
        Controls.Add(card);
    }

    public override void OnActivated()
    {
        _ = LoadAsync();
    }

    private void UpdateButtons()
    {
        bool has = _grid.CurrentRow?.Tag != null && !_busy;
        _btnEdit.Enabled = has;
        _btnDelete.Enabled = has && _session.CurrentUser != null;
    }

    private async Task LoadAsync()
    {
        if (_busy)
            return;
        _busy = true;
        UpdateButtons();
        _lblInfo.Text = "Загрузка...";
        try
        {
            var reviews = await _catalogService.GetMyReviews();
            if (IsDisposed)
                return;
            _grid.Rows.Clear();
            foreach (var review in reviews)
            {
                int index = _grid.Rows.Add(
                    review.ItemName,
                    string.IsNullOrWhiteSpace(review.MasterName) ? "—" : review.MasterName,
                    review.Rating + " ★",
                    review.ReviewText,
                    AdminUi.FormatDateTime(review.CreatedAt));
                _grid.Rows[index].Tag = review;
            }
            _lblInfo.Text = $"Отзывов: {reviews.Count}";
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                _lblInfo.Text = "Ошибка: " + ex.Message;
        }
        finally
        {
            _busy = false;
            if (!IsDisposed)
            {
                UpdateButtons();
                _btnRefresh.Enabled = true;
            }
        }
    }

    private async void OpenEdit()
    {
        var review = _grid.CurrentRow?.Tag as Service_center.Client.Models.Review;
        if (review == null)
            return;
        var item = new Service_center.Client.Models.CatalogItem
        {
            Id = review.CatalogItemId,
            Name = review.ItemName
        };
        using var dialog = new Service_center.Client.Forms.ReviewEditForm(_catalogService, item, review);
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task DeleteAsync()
    {
        var review = _grid.CurrentRow?.Tag as Service_center.Client.Models.Review;
        if (review == null || _busy)
            return;
        if (MessageBox.Show(FindForm(), "Удалить отзыв?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        _busy = true;
        UpdateButtons();
        try
        {
            await _catalogService.DeleteReview(review.Id);
            if (IsDisposed)
                return;
            _busy = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                _lblInfo.Text = "Ошибка: " + ex.Message;
        }
        finally
        {
            _busy = false;
            if (!IsDisposed)
                UpdateButtons();
        }
    }
}
