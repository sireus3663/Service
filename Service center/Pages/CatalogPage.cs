using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Services;

namespace Service_center.Client.Pages;

public class CatalogPage : PageBase
{
    private readonly CatalogService _catalogService;
    private Label _lblTitle = null!;
    private Label _lblSearch = null!;
    private Label _lblType = null!;
    private Label _lblInfo = null!;
    private TextBox _txtSearch = null!;
    private ComboBox _cmbType = null!;
    private Button _btnSearch = null!;
    private DataGridView _grid = null!;

    public CatalogPage(CatalogService catalogService)
    {
        _catalogService = catalogService;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        BackColor = Color.White;

        _lblTitle = new Label
        {
            Text = "Каталог",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            Location = new Point(15, 12),
            AutoSize = true
        };

        _lblSearch = new Label
        {
            Text = "Поиск:",
            Location = new Point(15, 55),
            AutoSize = true
        };
        _txtSearch = new TextBox
        {
            Location = new Point(75, 51),
            Size = new Size(220, 24)
        };

        _lblType = new Label
        {
            Text = "Тип:",
            Location = new Point(315, 55),
            AutoSize = true
        };
        _cmbType = new ComboBox
        {
            Location = new Point(360, 51),
            Size = new Size(130, 24),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbType.Items.AddRange(new object[] { "Все", "Услуга", "Запчасть" });
        _cmbType.SelectedIndex = 0;

        _btnSearch = new Button
        {
            Text = "Найти",
            Location = new Point(510, 49),
            Size = new Size(90, 28)
        };
        _btnSearch.Click += BtnSearch_Click;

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
        _grid.Columns.Add("Name", "Название");
        _grid.Columns.Add("Type", "Тип");
        _grid.Columns.Add("Category", "Категория");
        _grid.Columns.Add("Price", "Цена");
        _grid.Columns.Add("Stock", "Остаток");
        _grid.Columns["Price"]!.Width = 90;
        _grid.Columns["Stock"]!.Width = 80;

        _lblInfo = new Label
        {
            Location = new Point(15, 540),
            AutoSize = true,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        Controls.Add(_lblTitle);
        Controls.Add(_lblSearch);
        Controls.Add(_txtSearch);
        Controls.Add(_lblType);
        Controls.Add(_cmbType);
        Controls.Add(_btnSearch);
        Controls.Add(_grid);
        Controls.Add(_lblInfo);
    }

    public override void OnActivated()
    {
        _ = LoadDataAsync();
    }

    private async void BtnSearch_Click(object? sender, EventArgs e)
    {
        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        _btnSearch.Enabled = false;
        _lblInfo.Text = "Загрузка...";
        try
        {
            string? search = _txtSearch.Text.Trim();
            if (search.Length == 0)
                search = null;

            string? itemType = null;
            if (_cmbType.SelectedIndex == 1)
                itemType = "service";
            else if (_cmbType.SelectedIndex == 2)
                itemType = "part";

            var items = await _catalogService.GetCatalog(search: search, itemType: itemType);
            _grid.Rows.Clear();
            foreach (var item in items)
                _grid.Rows.Add(item.Id, item.Name, item.ItemType, item.CategoryName, item.Price, item.StockQty);

            _lblInfo.Text = $"Найдено позиций: {items.Count}";
        }
        catch (Exception ex)
        {
            _lblInfo.Text = "Ошибка: " + ex.Message;
        }
        finally
        {
            _btnSearch.Enabled = true;
        }
    }
}