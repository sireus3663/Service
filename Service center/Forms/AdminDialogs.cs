using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Forms;

public class TextPromptForm : Form
{
    private readonly InputBox _txtValue = null!;
    private readonly Label _lblError = null!;
    private readonly RoundedButton _btnSave = null!;

    public string Value => _txtValue.Text.Trim();

    public TextPromptForm(string title, string label, string initialValue = "", string placeholder = "")
    {
        Text = title;
        ClientSize = new Size(420, 210);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        Controls.Add(new Label
        {
            Text = label,
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 20)
        });

        _txtValue = new InputBox
        {
            Location = new Point(24, 44),
            Size = new Size(372, 42),
            PlaceholderText = placeholder,
            Text = initialValue
        };
        _txtValue.Inner.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SaveValue();
            }
        };

        _lblError = new Label
        {
            ForeColor = UiTheme.Danger,
            BackColor = Color.White,
            Font = UiTheme.Regular(8.75F),
            Location = new Point(24, 94),
            Size = new Size(372, 24)
        };

        var btnCancel = AdminUi.CreateButton("Отмена", 108);
        btnCancel.Location = new Point(288, 136);
        btnCancel.DialogResult = DialogResult.Cancel;

        _btnSave = AdminUi.CreateButton("Сохранить", 108, "primary");
        _btnSave.Location = new Point(172, 136);
        _btnSave.Click += (s, e) => SaveValue();

        Controls.Add(_txtValue);
        Controls.Add(_lblError);
        Controls.Add(_btnSave);
        Controls.Add(btnCancel);
        AcceptButton = _btnSave;
        CancelButton = btnCancel;
        Shown += (s, e) => { _txtValue.Focus(); _txtValue.Inner.SelectAll(); };
    }

    private void SaveValue()
    {
        if (string.IsNullOrWhiteSpace(_txtValue.Text))
        {
            _lblError.Text = "Введите значение";
            return;
        }
        DialogResult = DialogResult.OK;
    }
}

public class IntPromptForm : Form
{
    private readonly NumericUpDown _numValue = null!;

    public int Value => (int)_numValue.Value;

    public IntPromptForm(string title, string label, int initialValue, int minValue = 0, int maxValue = 100000)
    {
        Text = title;
        ClientSize = new Size(420, 230);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        Controls.Add(new Label
        {
            Text = label,
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 20)
        });

        _numValue = new NumericUpDown
        {
            Location = new Point(24, 46),
            Size = new Size(372, 30),
            Minimum = minValue,
            Maximum = maxValue,
            Value = Math.Max(minValue, Math.Min(maxValue, initialValue)),
            Font = UiTheme.Regular(10F)
        };

        var btnCancel = AdminUi.CreateButton("Отмена", 108);
        btnCancel.Location = new Point(288, 164);
        btnCancel.DialogResult = DialogResult.Cancel;

        var btnSave = AdminUi.CreateButton("Сохранить", 108, "primary");
        btnSave.Location = new Point(172, 164);
        btnSave.Click += (s, e) => DialogResult = DialogResult.OK;

        Controls.Add(_numValue);
        Controls.Add(btnSave);
        Controls.Add(btnCancel);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Shown += (s, e) => _numValue.Focus();
    }
}

public class CategoryEditForm : Form
{
    private readonly CatalogService _catalogService;
    private readonly Category? _category;
    private readonly InputBox _txtName = null!;
    private readonly TextBox _txtDescription = null!;
    private readonly Label _lblError = null!;
    private readonly RoundedButton _btnSave = null!;

    public CategoryEditForm(CatalogService catalogService, Category? category)
    {
        _catalogService = catalogService;
        _category = category;
        Text = category == null ? "Новая категория" : "Редактирование категории";
        ClientSize = new Size(520, 360);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        Controls.Add(new Label
        {
            Text = "Название",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 18)
        });
        _txtName = new InputBox
        {
            Location = new Point(24, 42),
            Size = new Size(472, 42),
            PlaceholderText = "Например, ремонт ноутбуков",
            Text = category?.Name ?? ""
        };

        Controls.Add(new Label
        {
            Text = "Описание",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 96)
        });
        _txtDescription = new TextBox
        {
            Location = new Point(24, 120),
            Size = new Size(472, 116),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UiTheme.InputBack,
            ForeColor = UiTheme.Text,
            Font = UiTheme.Regular(10F),
            Text = category?.Description ?? ""
        };

        _lblError = new Label
        {
            ForeColor = UiTheme.Danger,
            BackColor = Color.White,
            Font = UiTheme.Regular(8.75F),
            Location = new Point(24, 244),
            Size = new Size(472, 24)
        };

        var btnCancel = AdminUi.CreateButton("Отмена", 108);
        btnCancel.Location = new Point(388, 286);
        btnCancel.DialogResult = DialogResult.Cancel;

        _btnSave = AdminUi.CreateButton("Сохранить", 108, "primary");
        _btnSave.Location = new Point(272, 286);
        _btnSave.Click += async (s, e) => await SaveAsync();

        Controls.Add(_txtName);
        Controls.Add(_txtDescription);
        Controls.Add(_lblError);
        Controls.Add(_btnSave);
        Controls.Add(btnCancel);
        AcceptButton = _btnSave;
        CancelButton = btnCancel;
    }

    private async Task SaveAsync()
    {
        string name = _txtName.Text.Trim();
        if (name.Length == 0)
        {
            _lblError.Text = "Введите название категории";
            return;
        }
        _btnSave.Enabled = false;
        _lblError.Text = "";
        try
        {
            Category? result;
            if (_category == null)
                result = await _catalogService.CreateCategory(name, _txtDescription.Text.Trim());
            else
                result = await _catalogService.UpdateCategory(_category.Id, name, _txtDescription.Text.Trim());

            if (result == null)
            {
                _lblError.Text = "Сервер не вернул категорию";
                return;
            }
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

public class CatalogItemEditForm : Form
{
    private readonly CatalogService _catalogService;
    private readonly List<Category> _categories;
    private readonly CatalogItem? _item;
    private readonly InputBox _txtName = null!;
    private readonly ComboBox _cmbType = null!;
    private readonly ComboBox _cmbCategory = null!;
    private readonly InputBox _txtPrice = null!;
    private readonly InputBox _txtLeadTime = null!;
    private readonly InputBox _txtStock = null!;
    private readonly InputBox _txtCompatible = null!;
    private readonly TextBox _txtDescription = null!;
    private readonly Label _lblError = null!;
    private readonly RoundedButton _btnSave = null!;

    public CatalogItemEditForm(CatalogService catalogService, List<Category> categories, CatalogItem? item)
    {
        _catalogService = catalogService;
        _categories = categories;
        _item = item;
        Text = item == null ? "Новая позиция каталога" : "Редактирование позиции";
        ClientSize = new Size(560, 650);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        Controls.Add(CreateFieldLabel("Название", 24, 16));
        _txtName = new InputBox
        {
            Location = new Point(24, 38),
            Size = new Size(512, 42),
            PlaceholderText = "Название услуги или запчасти",
            Text = item?.Name ?? ""
        };

        Controls.Add(CreateFieldLabel("Тип", 24, 90));
        _cmbType = new ComboBox
        {
            Location = new Point(24, 112),
            Size = new Size(246, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(10F)
        };
        _cmbType.Items.AddRange(new object[] { "Услуга", "Запчасть" });
        _cmbType.SelectedIndexChanged += (s, e) => ApplyTypeState();

        Controls.Add(CreateFieldLabel("Категория", 286, 90));
        _cmbCategory = new ComboBox
        {
            Location = new Point(286, 112),
            Size = new Size(250, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(10F)
        };
        _cmbCategory.Items.Add("— выберите категорию —");
        foreach (var category in categories)
            _cmbCategory.Items.Add(category.Name);
        _cmbCategory.SelectedIndex = 0;

        Controls.Add(CreateFieldLabel("Цена, ₽", 24, 164));
        _txtPrice = new InputBox
        {
            Location = new Point(24, 186),
            Size = new Size(160, 42),
            PlaceholderText = "0",
            Text = item == null ? "" : item.Price.ToString("0.##", CultureInfo.InvariantCulture)
        };

        Controls.Add(CreateFieldLabel("Срок выполнения", 200, 164));
        _txtLeadTime = new InputBox
        {
            Location = new Point(200, 186),
            Size = new Size(160, 42),
            PlaceholderText = "Например, 1 день",
            Text = item?.LeadTime ?? ""
        };

        Controls.Add(CreateFieldLabel("Остаток, шт.", 376, 164));
        _txtStock = new InputBox
        {
            Location = new Point(376, 186),
            Size = new Size(160, 42),
            PlaceholderText = "0",
            Text = item == null ? "0" : (item.StockQty ?? 0).ToString()
        };

        Controls.Add(CreateFieldLabel("Совместимые модели (через ;)", 24, 238));
        _txtCompatible = new InputBox
        {
            Location = new Point(24, 260),
            Size = new Size(512, 42),
            PlaceholderText = "iPhone 14 Pro; MacBook Pro 14",
            Text = item?.CompatibleModels ?? ""
        };

        Controls.Add(CreateFieldLabel("Описание", 24, 314));
        _txtDescription = new TextBox
        {
            Location = new Point(24, 336),
            Size = new Size(512, 168),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UiTheme.InputBack,
            ForeColor = UiTheme.Text,
            Font = UiTheme.Regular(10F),
            Text = item?.Description ?? ""
        };

        _lblError = new Label
        {
            ForeColor = UiTheme.Danger,
            BackColor = Color.White,
            Font = UiTheme.Regular(8.75F),
            Location = new Point(24, 518),
            Size = new Size(512, 40)
        };

        var btnCancel = AdminUi.CreateButton("Отмена", 108);
        btnCancel.Location = new Point(428, 580);
        btnCancel.DialogResult = DialogResult.Cancel;

        _btnSave = AdminUi.CreateButton("Сохранить", 108, "primary");
        _btnSave.Location = new Point(312, 580);
        _btnSave.Click += async (s, e) => await SaveAsync();

        Controls.Add(_txtName);
        Controls.Add(_cmbType);
        Controls.Add(_cmbCategory);
        Controls.Add(_txtPrice);
        Controls.Add(_txtLeadTime);
        Controls.Add(_txtStock);
        Controls.Add(_txtCompatible);
        Controls.Add(_txtDescription);
        Controls.Add(_lblError);
        Controls.Add(_btnSave);
        Controls.Add(btnCancel);
        AcceptButton = _btnSave;
        CancelButton = btnCancel;

        if (item == null)
        {
            _cmbType.SelectedIndex = 0;
        }
        else
        {
            _cmbType.SelectedIndex = AdminUi.IsService(item.ItemType) ? 0 : 1;
            for (int i = 0; i < categories.Count; i++)
            {
                if (categories[i].Id == item.CategoryId)
                {
                    _cmbCategory.SelectedIndex = i + 1;
                    break;
                }
            }
        }
        ApplyTypeState();
    }

    private Label CreateFieldLabel(string text, int x, int y)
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

    private void ApplyTypeState()
    {
        bool isPart = _cmbType.SelectedIndex == 1;
        _txtStock.Enabled = isPart;
        if (!isPart)
            _txtStock.Text = "0";
    }

    private async Task SaveAsync()
    {
        string name = _txtName.Text.Trim();
        if (name.Length == 0)
        {
            _lblError.Text = "Введите название позиции";
            return;
        }
        if (_cmbCategory.SelectedIndex <= 0)
        {
            _lblError.Text = "Выберите категорию";
            return;
        }
        if (!AdminUi.TryParseMoney(_txtPrice.Text, out decimal price))
        {
            _lblError.Text = "Цена должна быть числом не меньше 0";
            return;
        }

        string itemType = _cmbType.SelectedIndex == 0 ? "service" : "part";
        int stockQty = 0;
        if (itemType == "part")
        {
            if (!int.TryParse(_txtStock.Text.Trim(), out stockQty) || stockQty < 0)
            {
                _lblError.Text = "Остаток должен быть целым числом не меньше 0";
                return;
            }
        }

        int categoryId = _categories[_cmbCategory.SelectedIndex - 1].Id;
        string description = _txtDescription.Text.Trim();
        string leadTime = _txtLeadTime.Text.Trim();

        _btnSave.Enabled = false;
        _lblError.Text = "";
        try
        {
            CatalogItem? result;
            if (_item == null)
                result = await _catalogService.CreateCatalogItem(name, itemType, categoryId, price, description, leadTime, stockQty);
            else
                result = await _catalogService.UpdateCatalogItem(_item.Id, name, itemType, categoryId, description, price, leadTime, stockQty);

            if (result == null)
            {
                _lblError.Text = "Сервер не вернул позицию";
                return;
            }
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

public class StatusEditForm : Form
{
    private readonly OrderService _orderService;
    private readonly Status? _status;
    private readonly InputBox _txtName = null!;
    private readonly NumericUpDown _numSort = null!;
    private readonly Label _lblError = null!;
    private readonly RoundedButton _btnSave = null!;

    public StatusEditForm(OrderService orderService, Status? status)
    {
        _orderService = orderService;
        _status = status;
        Text = status == null ? "Новый статус" : "Редактирование статуса";
        ClientSize = new Size(440, 310);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        Controls.Add(new Label
        {
            Text = "Название",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 18)
        });
        _txtName = new InputBox
        {
            Location = new Point(24, 42),
            Size = new Size(392, 42),
            PlaceholderText = "Например, В ремонте",
            Text = status?.Name ?? ""
        };

        Controls.Add(new Label
        {
            Text = "Порядок сортировки",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 98)
        });
        _numSort = new NumericUpDown
        {
            Location = new Point(24, 122),
            Size = new Size(160, 30),
            Minimum = 0,
            Maximum = 9999,
            Value = status == null ? 0 : Math.Max(0, Math.Min(9999, status.SortOrder)),
            Font = UiTheme.Regular(10F)
        };
        Controls.Add(new Label
        {
            Text = "Чем меньше число, тем выше статус в списке",
            Font = UiTheme.Regular(8.5F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(200, 128)
        });

        _lblError = new Label
        {
            ForeColor = UiTheme.Danger,
            BackColor = Color.White,
            Font = UiTheme.Regular(8.75F),
            Location = new Point(24, 176),
            Size = new Size(392, 30)
        };

        var btnCancel = AdminUi.CreateButton("Отмена", 108);
        btnCancel.Location = new Point(308, 238);
        btnCancel.DialogResult = DialogResult.Cancel;

        _btnSave = AdminUi.CreateButton("Сохранить", 108, "primary");
        _btnSave.Location = new Point(192, 238);
        _btnSave.Click += async (s, e) => await SaveAsync();

        Controls.Add(_txtName);
        Controls.Add(_numSort);
        Controls.Add(_lblError);
        Controls.Add(_btnSave);
        Controls.Add(btnCancel);
        AcceptButton = _btnSave;
        CancelButton = btnCancel;
    }

    private async Task SaveAsync()
    {
        string name = _txtName.Text.Trim();
        if (name.Length == 0)
        {
            _lblError.Text = "Введите название статуса";
            return;
        }
        _btnSave.Enabled = false;
        _lblError.Text = "";
        try
        {
            int sortOrder = (int)_numSort.Value;
            Status? result;
            if (_status == null)
                result = await _orderService.CreateStatus(name, sortOrder);
            else
                result = await _orderService.UpdateStatus(_status.Id, name, sortOrder);

            if (result == null)
            {
                _lblError.Text = "Сервер не вернул статус";
                return;
            }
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

public class PhotosDialog : Form
{
    private readonly CatalogService _catalogService;
    private readonly CatalogItem _item;
    private readonly DataGridView _grid = null!;
    private readonly Label _lblInfo = null!;
    private readonly RoundedButton _btnAdd = null!;
    private readonly RoundedButton _btnDelete = null!;

    public PhotosDialog(CatalogService catalogService, CatalogItem item)
    {
        _catalogService = catalogService;
        _item = item;
        Text = "Фото позиции";
        ClientSize = new Size(760, 590);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        Controls.Add(new Label
        {
            Text = "Фото: " + item.Name,
            Font = UiTheme.Bold(12F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        });

        _lblInfo = new Label
        {
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(20, 44),
            Size = new Size(720, 22)
        };
        Controls.Add(_lblInfo);

        _grid = AdminUi.CreateGrid();
        _grid.Dock = DockStyle.None;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.Location = new Point(20, 74);
        _grid.Size = new Size(720, 400);
        _grid.RowTemplate.Height = 92;
        _grid.Columns.Add(new DataGridViewImageColumn
        {
            Name = "Preview",
            HeaderText = "Превью",
            ImageLayout = DataGridViewImageCellLayout.Zoom,
            Width = 140,
            Resizable = DataGridViewTriState.False
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Id",
            HeaderText = "ID",
            Width = 60,
            Resizable = DataGridViewTriState.False
        });
        var urlColumn = new DataGridViewTextBoxColumn
        {
            Name = "Url",
            HeaderText = "URL",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        };
        _grid.Columns.Add(urlColumn);
        foreach (DataGridViewColumn column in _grid.Columns)
            column.SortMode = DataGridViewColumnSortMode.NotSortable;

        _btnAdd = AdminUi.CreateButton("Добавить фото", 150, "primary");
        _btnAdd.Location = new Point(20, 490);
        _btnAdd.Size = new Size(150, 38);
        _btnAdd.Click += async (s, e) => await AddPhotoAsync();

        _btnDelete = AdminUi.CreateButton("Удалить фото", 140, "danger");
        _btnDelete.Location = new Point(180, 490);
        _btnDelete.Size = new Size(140, 38);
        _btnDelete.Click += async (s, e) => await DeletePhotoAsync();

        var btnClose = AdminUi.CreateButton("Закрыть", 120);
        btnClose.Location = new Point(620, 490);
        btnClose.Size = new Size(120, 38);
        btnClose.DialogResult = DialogResult.Cancel;

        Controls.Add(_grid);
        Controls.Add(_btnAdd);
        Controls.Add(_btnDelete);
        Controls.Add(btnClose);
        CancelButton = btnClose;
        _grid.SelectionChanged += (s, e) => { _btnDelete.Enabled = _grid.CurrentRow != null; };
        Shown += async (s, e) => await LoadPhotosAsync();
    }

    private async Task LoadPhotosAsync()
    {
        _lblInfo.ForeColor = UiTheme.Muted;
        _lblInfo.Text = "Загрузка...";
        _btnAdd.Enabled = false;
        _btnDelete.Enabled = false;
        try
        {
            var photos = await _catalogService.GetItemPhotos(_item.Id);
            if (IsDisposed)
                return;
            _grid.Rows.Clear();
            foreach (var photo in photos)
            {
                int rowIndex = _grid.Rows.Add(null, photo.Id, photo.Url);
                var row = _grid.Rows[rowIndex];
                row.Tag = photo;
                _ = LoadPreviewAsync(row, photo.Url);
            }
            _lblInfo.Text = $"Фото: {photos.Count}";
            _btnDelete.Enabled = _grid.Rows.Count > 0;
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblInfo.ForeColor = UiTheme.Danger;
                _lblInfo.Text = "Ошибка: " + ex.Message;
            }
        }
        finally
        {
            if (!IsDisposed)
                _btnAdd.Enabled = true;
        }
    }

    private async Task LoadPreviewAsync(DataGridViewRow row, string url)
    {
        var image = await PhotoLoader.LoadAsync(url);
        if (IsDisposed || image == null || row.DataGridView == null)
            return;
        row.Cells["Preview"].Value = image;
    }

    private async Task AddPhotoAsync()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Выберите изображение",
            Filter = "Изображения|*.jpg;*.jpeg;*.png;*.webp;*.avif|Все файлы|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _btnAdd.Enabled = false;
        _btnDelete.Enabled = false;
        _lblInfo.ForeColor = UiTheme.Muted;
        _lblInfo.Text = "Загрузка фото...";
        try
        {
            var result = await _catalogService.UploadItemPhoto(_item.Id, dialog.FileName);
            if (IsDisposed)
                return;
            await LoadPhotosAsync();
            if (result != null)
                _lblInfo.Text = $"Фото загружено · всего: {_grid.Rows.Count}";
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblInfo.ForeColor = UiTheme.Danger;
                _lblInfo.Text = "Ошибка: " + ex.Message;
                _btnAdd.Enabled = true;
                _btnDelete.Enabled = _grid.Rows.Count > 0;
            }
        }
    }

    private async Task DeletePhotoAsync()
    {
        var row = _grid.CurrentRow;
        var photo = row?.Tag as CatalogPhoto;
        if (photo == null)
        {
            _lblInfo.ForeColor = UiTheme.Danger;
            _lblInfo.Text = "Выберите фото";
            return;
        }
        if (MessageBox.Show(this, $"Удалить фото №{photo.Id}?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        _btnAdd.Enabled = false;
        _btnDelete.Enabled = false;
        _lblInfo.ForeColor = UiTheme.Muted;
        _lblInfo.Text = "Удаление...";
        try
        {
            await _catalogService.DeleteItemPhoto(_item.Id, photo.Id);
            if (IsDisposed)
                return;
            await LoadPhotosAsync();
            if (!IsDisposed)
                _lblInfo.Text = $"Фото удалено · всего: {_grid.Rows.Count}";
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblInfo.ForeColor = UiTheme.Danger;
                _lblInfo.Text = "Ошибка: " + ex.Message;
                _btnAdd.Enabled = true;
                _btnDelete.Enabled = _grid.Rows.Count > 0;
            }
        }
    }
}

public class SpecializationsDirectoryForm : Form
{
    private readonly RoleService _roleService;
    private readonly ListBox _list = null!;
    private readonly Label _lblStatus = null!;
    private readonly RoundedButton _btnAdd = null!;
    private readonly RoundedButton _btnRename = null!;
    private readonly RoundedButton _btnDelete = null!;
    private List<Specialization> _items = new List<Specialization>();
    private bool _busy;

    public SpecializationsDirectoryForm(RoleService roleService)
    {
        _roleService = roleService;
        Text = "Справочник специализаций";
        ClientSize = new Size(520, 500);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        Controls.Add(new Label
        {
            Text = "Справочник специализаций",
            Font = UiTheme.Bold(12F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        });

        _list = new ListBox
        {
            Location = new Point(20, 50),
            Size = new Size(480, 312),
            Font = UiTheme.Regular(10F),
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false,
            BackColor = UiTheme.InputBack,
            ForeColor = UiTheme.Text
        };
        _list.SelectedIndexChanged += (s, e) => UpdateButtons();
        _list.DoubleClick += async (s, e) => await RenameAsync();

        _lblStatus = new Label
        {
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(20, 374),
            Size = new Size(480, 36)
        };

        _btnAdd = AdminUi.CreateButton("Добавить", 112, "primary");
        _btnAdd.Location = new Point(20, 422);
        _btnAdd.Size = new Size(112, 38);
        _btnAdd.Click += async (s, e) => await AddAsync();

        _btnRename = AdminUi.CreateButton("Изменить", 116);
        _btnRename.Location = new Point(142, 422);
        _btnRename.Size = new Size(116, 38);
        _btnRename.Click += async (s, e) => await RenameAsync();

        _btnDelete = AdminUi.CreateButton("Удалить", 104, "danger");
        _btnDelete.Location = new Point(268, 422);
        _btnDelete.Size = new Size(104, 38);
        _btnDelete.Click += async (s, e) => await DeleteAsync();

        var btnClose = AdminUi.CreateButton("Закрыть", 112);
        btnClose.Location = new Point(388, 422);
        btnClose.Size = new Size(112, 38);
        btnClose.DialogResult = DialogResult.Cancel;

        Controls.Add(_list);
        Controls.Add(_lblStatus);
        Controls.Add(_btnAdd);
        Controls.Add(_btnRename);
        Controls.Add(_btnDelete);
        Controls.Add(btnClose);
        CancelButton = btnClose;
        Shown += async (s, e) => await LoadAsync();
    }

    private void UpdateButtons()
    {
        bool hasSelection = _list.SelectedItem != null && !_busy;
        _btnAdd.Enabled = !_busy;
        _btnRename.Enabled = hasSelection;
        _btnDelete.Enabled = hasSelection;
    }

    private async Task LoadAsync()
    {
        _busy = true;
        UpdateButtons();
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Загрузка...";
        try
        {
            _items = await _roleService.GetSpecializations();
            if (IsDisposed)
                return;
            _list.Items.Clear();
            foreach (var item in _items)
                _list.Items.Add(item.Name);
            _lblStatus.Text = $"Специализаций: {_items.Count}";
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
            {
                _busy = false;
                UpdateButtons();
            }
        }
    }

    private async Task AddAsync()
    {
        if (_busy)
            return;
        using var prompt = new TextPromptForm("Новая специализация", "Название", "", "Например, ремонт ноутбуков");
        if (prompt.ShowDialog(this) != DialogResult.OK)
            return;
        _busy = true;
        UpdateButtons();
        try
        {
            await _roleService.CreateSpecialization(prompt.Value);
            if (IsDisposed)
                return;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Ошибка: " + ex.Message;
                _busy = false;
                UpdateButtons();
            }
        }
    }

    private async Task RenameAsync()
    {
        if (_busy || _list.SelectedIndex < 0 || _list.SelectedIndex >= _items.Count)
            return;
        var current = _items[_list.SelectedIndex];
        using var prompt = new TextPromptForm("Редактирование специализации", "Название", current.Name);
        if (prompt.ShowDialog(this) != DialogResult.OK)
            return;
        _busy = true;
        UpdateButtons();
        try
        {
            await _roleService.UpdateSpecialization(current.Id, prompt.Value);
            if (IsDisposed)
                return;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Ошибка: " + ex.Message;
                _busy = false;
                UpdateButtons();
            }
        }
    }

    private async Task DeleteAsync()
    {
        if (_busy || _list.SelectedIndex < 0 || _list.SelectedIndex >= _items.Count)
            return;
        var current = _items[_list.SelectedIndex];
        if (MessageBox.Show(this, $"Удалить специализацию «{current.Name}»?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        _busy = true;
        UpdateButtons();
        try
        {
            await _roleService.DeleteSpecialization(current.Id);
            if (IsDisposed)
                return;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Ошибка: " + ex.Message;
                _busy = false;
                UpdateButtons();
            }
        }
    }
}

public class MasterSpecsForm : Form
{
    private readonly RoleService _roleService;
    private readonly Master _master;
    private readonly List<Specialization> _allSpecs;
    private readonly HashSet<int> _currentIds = new HashSet<int>();
    private readonly CheckedListBox _list = null!;
    private readonly Label _lblStatus = null!;
    private readonly RoundedButton _btnSave = null!;

    public MasterSpecsForm(RoleService roleService, Master master, List<Specialization> allSpecs, List<Specialization> currentSpecs)
    {
        _roleService = roleService;
        _master = master;
        _allSpecs = allSpecs;
        foreach (var spec in currentSpecs)
            _currentIds.Add(spec.Id);

        Text = "Специализации мастера";
        ClientSize = new Size(520, 490);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        string name = string.IsNullOrWhiteSpace(master.FullName) ? master.Login : master.FullName;
        Controls.Add(new Label
        {
            Text = name,
            Font = UiTheme.Bold(12F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        });
        Controls.Add(new Label
        {
            Text = "Отметьте специализации, которые нужно назначить мастеру",
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 44)
        });

        _list = new CheckedListBox
        {
            Location = new Point(20, 74),
            Size = new Size(480, 320),
            Font = UiTheme.Regular(10F),
            CheckOnClick = true,
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false,
            BackColor = UiTheme.InputBack,
            ForeColor = UiTheme.Text
        };
        foreach (var spec in allSpecs)
        {
            int index = _list.Items.Add(spec.Name);
            _list.SetItemChecked(index, _currentIds.Contains(spec.Id));
        }

        _lblStatus = new Label
        {
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(20, 402),
            Size = new Size(480, 34)
        };
        if (allSpecs.Count == 0)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Справочник специализаций пуст. Добавьте специализации в справочнике.";
        }

        var btnCancel = AdminUi.CreateButton("Отмена", 108);
        btnCancel.Location = new Point(392, 440);
        btnCancel.Size = new Size(108, 38);
        btnCancel.DialogResult = DialogResult.Cancel;

        _btnSave = AdminUi.CreateButton("Сохранить", 112, "primary");
        _btnSave.Location = new Point(270, 440);
        _btnSave.Size = new Size(112, 38);
        _btnSave.Enabled = allSpecs.Count > 0;
        _btnSave.Click += async (s, e) => await SaveAsync();

        Controls.Add(_list);
        Controls.Add(_lblStatus);
        Controls.Add(_btnSave);
        Controls.Add(btnCancel);
        CancelButton = btnCancel;
    }

    private async Task SaveAsync()
    {
        var desiredIds = new HashSet<int>();
        for (int i = 0; i < _allSpecs.Count; i++)
        {
            if (_list.GetItemChecked(i))
                desiredIds.Add(_allSpecs[i].Id);
        }

        _btnSave.Enabled = false;
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Сохранение...";
        try
        {
            foreach (var spec in _allSpecs)
            {
                if (desiredIds.Contains(spec.Id) && !_currentIds.Contains(spec.Id))
                {
                    await _roleService.AddMasterSpecialization(_master.Id, spec.Id);
                    _currentIds.Add(spec.Id);
                }
            }
            foreach (var spec in _allSpecs)
            {
                if (!desiredIds.Contains(spec.Id) && _currentIds.Contains(spec.Id))
                {
                    await _roleService.RemoveMasterSpecialization(_master.Id, spec.Id);
                    _currentIds.Remove(spec.Id);
                }
            }
            if (!IsDisposed)
                DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Ошибка: " + ex.Message;
                _btnSave.Enabled = true;
            }
        }
    }
}

public class AddOrderItemForm : Form
{
    private class ItemOption
    {
        public CatalogItem Item { get; }
        public ItemOption(CatalogItem item)
        {
            Item = item;
        }
        public override string ToString()
        {
            return $"{Item.Name} — {AdminUi.FormatMoney(Item.Price)}";
        }
    }

    private readonly ComboBox _cmbItems = null!;
    private readonly NumericUpDown _numQty = null!;
    private readonly Label _lblError = null!;

    public CatalogItem? SelectedItem { get; private set; }
    public int Quantity { get; private set; } = 1;

    public AddOrderItemForm(List<CatalogItem> items, string title)
    {
        Text = title;
        ClientSize = new Size(500, 260);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = UiTheme.Regular(9F);

        Controls.Add(new Label
        {
            Text = "Позиция",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 16)
        });
        _cmbItems = new ComboBox
        {
            Location = new Point(20, 40),
            Size = new Size(460, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(10F)
        };
        foreach (var item in items)
            _cmbItems.Items.Add(new ItemOption(item));
        if (_cmbItems.Items.Count > 0)
            _cmbItems.SelectedIndex = 0;

        Controls.Add(new Label
        {
            Text = "Количество",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 92)
        });
        _numQty = new NumericUpDown
        {
            Location = new Point(20, 116),
            Size = new Size(120, 30),
            Minimum = 1,
            Maximum = 99,
            Value = 1,
            Font = UiTheme.Regular(10F)
        };

        _lblError = new Label
        {
            ForeColor = UiTheme.Danger,
            BackColor = Color.White,
            Font = UiTheme.Regular(8.75F),
            Location = new Point(20, 152),
            Size = new Size(460, 22)
        };

        var btnCancel = AdminUi.CreateButton("Отмена", 108);
        btnCancel.Location = new Point(372, 192);
        btnCancel.Size = new Size(108, 38);
        btnCancel.DialogResult = DialogResult.Cancel;

        var btnAdd = AdminUi.CreateButton("Добавить", 108, "primary");
        btnAdd.Location = new Point(256, 192);
        btnAdd.Size = new Size(108, 38);
        btnAdd.Click += (s, e) =>
        {
            if (_cmbItems.SelectedItem is not ItemOption option)
            {
                _lblError.Text = "Выберите позицию";
                return;
            }
            SelectedItem = option.Item;
            Quantity = (int)_numQty.Value;
            DialogResult = DialogResult.OK;
        };

        Controls.Add(_cmbItems);
        Controls.Add(_numQty);
        Controls.Add(_lblError);
        Controls.Add(btnAdd);
        Controls.Add(btnCancel);
        AcceptButton = btnAdd;
        CancelButton = btnCancel;
    }
}

public class OrderEditForm : Form
{
    private readonly int _orderId;
    private readonly OrderService _orderService;
    private readonly CatalogService _catalogService;
    private readonly RoleService _roleService;

    private Order? _order;
    private List<Status> _statuses = new List<Status>();
    private List<Master> _masters = new List<Master>();
    private List<CatalogItem> _catalog = new List<CatalogItem>();

    private readonly Label _lblTitle = null!;
    private readonly Label _lblInfo = null!;
    private readonly ComboBox _cmbStatus = null!;
    private readonly ComboBox _cmbMaster = null!;
    private readonly RoundedButton _btnApply = null!;
    private readonly DataGridView _gridItems = null!;
    private readonly RoundedButton _btnAddService = null!;
    private readonly RoundedButton _btnAddPart = null!;
    private readonly RoundedButton _btnRemoveItem = null!;
    private readonly ListBox _lstHistory = null!;
    private readonly Label _lblStatus = null!;
    private readonly RoundedButton _btnClose = null!;

    public OrderEditForm(int orderId, OrderService orderService, CatalogService catalogService, RoleService roleService)
    {
        _orderId = orderId;
        _orderService = orderService;
        _catalogService = catalogService;
        _roleService = roleService;

        Text = "Заявка";
        ClientSize = new Size(860, 750);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = UiTheme.Background;
        Font = UiTheme.Regular(9F);

        var cardTop = new RoundedPanel
        {
            Location = new Point(16, 16),
            Size = new Size(828, 104),
            CornerRadius = 16,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        _lblTitle = new Label
        {
            Font = UiTheme.Bold(12F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(18, 12)
        };
        _lblInfo = new Label
        {
            Font = UiTheme.Regular(9.25F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            Location = new Point(18, 38),
            Size = new Size(790, 54)
        };
        cardTop.Controls.Add(_lblTitle);
        cardTop.Controls.Add(_lblInfo);

        var cardStatus = new RoundedPanel
        {
            Location = new Point(16, 132),
            Size = new Size(828, 98),
            CornerRadius = 16,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        cardStatus.Controls.Add(CreateCaption("Статус", 18, 14));
        _cmbStatus = new ComboBox
        {
            Location = new Point(18, 36),
            Size = new Size(240, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F)
        };
        cardStatus.Controls.Add(_cmbStatus);
        cardStatus.Controls.Add(CreateCaption("Мастер", 278, 14));
        _cmbMaster = new ComboBox
        {
            Location = new Point(278, 36),
            Size = new Size(320, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F)
        };
        cardStatus.Controls.Add(_cmbMaster);
        _btnApply = AdminUi.CreateButton("Применить", 110, "primary");
        _btnApply.Location = new Point(700, 32);
        _btnApply.Size = new Size(110, 36);
        _btnApply.Click += async (s, e) => await ApplyStatusAsync();
        cardStatus.Controls.Add(_btnApply);

        var cardItems = new RoundedPanel
        {
            Location = new Point(16, 242),
            Size = new Size(828, 282),
            CornerRadius = 16,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        cardItems.Controls.Add(new Label
        {
            Text = "Состав заявки",
            Font = UiTheme.Bold(11F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(18, 14)
        });
        _btnAddService = AdminUi.CreateButton("Добавить услугу", 150);
        _btnAddService.Location = new Point(18, 44);
        _btnAddService.Size = new Size(150, 34);
        _btnAddService.Click += async (s, e) => await AddItemAsync(true);
        _btnAddPart = AdminUi.CreateButton("Добавить запчасть", 156);
        _btnAddPart.Location = new Point(176, 44);
        _btnAddPart.Size = new Size(156, 34);
        _btnAddPart.Click += async (s, e) => await AddItemAsync(false);
        _btnRemoveItem = AdminUi.CreateButton("Удалить позицию", 144, "danger");
        _btnRemoveItem.Location = new Point(340, 44);
        _btnRemoveItem.Size = new Size(144, 34);
        _btnRemoveItem.Click += async (s, e) => await RemoveItemAsync();

        _gridItems = AdminUi.CreateGrid();
        _gridItems.Dock = DockStyle.None;
        _gridItems.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _gridItems.Location = new Point(18, 88);
        _gridItems.Size = new Size(792, 180);
        _gridItems.RowTemplate.Height = 34;
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Название", Width = 465 });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Type", HeaderText = "Тип", Width = 75 });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Qty", HeaderText = "Кол-во", Width = 55 });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Price", HeaderText = "Цена", Width = 92 });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Sum", HeaderText = "Сумма", Width = 95 });
        foreach (DataGridViewColumn column in _gridItems.Columns)
            column.SortMode = DataGridViewColumnSortMode.NotSortable;

        cardItems.Controls.Add(_btnAddService);
        cardItems.Controls.Add(_btnAddPart);
        cardItems.Controls.Add(_btnRemoveItem);
        cardItems.Controls.Add(_gridItems);

        var cardHistory = new RoundedPanel
        {
            Location = new Point(16, 536),
            Size = new Size(828, 140),
            CornerRadius = 16,
            FillColor = Color.White,
            BackColor = UiTheme.Background
        };
        cardHistory.Controls.Add(new Label
        {
            Text = "История статусов",
            Font = UiTheme.Bold(11F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(18, 12)
        });
        _lstHistory = new ListBox
        {
            Location = new Point(18, 38),
            Size = new Size(792, 88),
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = UiTheme.Text,
            Font = UiTheme.Regular(9.25F),
            IntegralHeight = false
        };
        cardHistory.Controls.Add(_lstHistory);

        _lblStatus = new Label
        {
            Font = UiTheme.Regular(9F),
            ForeColor = UiTheme.Muted,
            BackColor = UiTheme.Background,
            Location = new Point(16, 686),
            Size = new Size(680, 44)
        };
        _btnClose = AdminUi.CreateButton("Закрыть", 128);
        _btnClose.Location = new Point(716, 692);
        _btnClose.Size = new Size(128, 38);
        _btnClose.DialogResult = DialogResult.Cancel;
        CancelButton = _btnClose;

        Controls.Add(cardTop);
        Controls.Add(cardStatus);
        Controls.Add(cardItems);
        Controls.Add(cardHistory);
        Controls.Add(_lblStatus);
        Controls.Add(_btnClose);
        Shown += async (s, e) => await LoadAsync();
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

    private async Task LoadAsync()
    {
        SetBusy(true);
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Загрузка данных...";
        try
        {
            var orderTask = _orderService.GetOrder(_orderId);
            var statusesTask = _orderService.GetStatuses();
            var mastersTask = _roleService.GetMasters();
            var catalogTask = _catalogService.GetCatalog();
            await Task.WhenAll(new Task[] { orderTask, statusesTask, mastersTask, catalogTask });
            if (IsDisposed)
                return;

            _order = orderTask.Result;
            _statuses = statusesTask.Result;
            _masters = mastersTask.Result;
            _catalog = catalogTask.Result;

            if (_order == null)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Заявка не найдена";
                return;
            }
            FillOrder();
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
                SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _btnApply.Enabled = !busy;
        _btnAddService.Enabled = !busy;
        _btnAddPart.Enabled = !busy;
        _btnRemoveItem.Enabled = !busy;
        _cmbStatus.Enabled = !busy;
        _cmbMaster.Enabled = !busy;
    }

    private void FillOrder()
    {
        if (_order == null)
            return;

        Text = "Заявка " + _order.OrderNumber;
        _lblTitle.Text = "Заявка " + _order.OrderNumber;
        string device = (_order.DeviceType + " " + _order.DeviceModel).Trim();
        string serial = string.IsNullOrWhiteSpace(_order.SerialNumber) ? "" : $"  ·  S/N: {_order.SerialNumber}";
        _lblInfo.Text = $"Клиент: {_order.ClientName}  ·  Создана: {AdminUi.FormatDateTime(_order.CreatedAt)}  ·  Стоимость: {AdminUi.FormatMoney(_order.TotalCost)}{Environment.NewLine}" +
                        $"Устройство: {device}{serial}{Environment.NewLine}" +
                        $"Неисправность: {_order.Malfunction}";

        _cmbStatus.Items.Clear();
        int statusIndex = -1;
        for (int i = 0; i < _statuses.Count; i++)
        {
            _cmbStatus.Items.Add(_statuses[i].Name);
            if (_statuses[i].Id == _order.StatusId)
                statusIndex = i;
        }
        _cmbStatus.SelectedIndex = statusIndex;

        _cmbMaster.Items.Clear();
        string currentMaster = string.IsNullOrWhiteSpace(_order.MasterName) ? "не назначен" : _order.MasterName;
        _cmbMaster.Items.Add($"Не менять (текущий: {currentMaster})");
        foreach (var master in _masters)
        {
            string name = string.IsNullOrWhiteSpace(master.FullName) ? master.Login : master.FullName;
            _cmbMaster.Items.Add($"{name} (@{master.Login})");
        }
        _cmbMaster.SelectedIndex = 0;

        _gridItems.Rows.Clear();
        foreach (var item in _order.Items)
        {
            int index = _gridItems.Rows.Add(
                item.Name,
                AdminUi.ItemTypeTitle(item.ItemType),
                item.Quantity,
                AdminUi.FormatMoney(item.Price),
                AdminUi.FormatMoney(item.Sum));
            _gridItems.Rows[index].Tag = item;
        }

        _lstHistory.Items.Clear();
        if (_order.History.Count == 0)
            _lstHistory.Items.Add("История статусов пуста");
        else
        {
            foreach (var record in _order.History)
                _lstHistory.Items.Add($"{AdminUi.FormatDateTime(record.ChangedAt)}    {record.StatusName}");
        }
    }

    private async Task ApplyStatusAsync()
    {
        if (_order == null)
            return;
        if (_cmbStatus.SelectedIndex < 0 || _cmbStatus.SelectedIndex >= _statuses.Count)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Выберите статус";
            return;
        }

        var status = _statuses[_cmbStatus.SelectedIndex];
        int? masterId = null;
        if (_cmbMaster.SelectedIndex > 0 && _cmbMaster.SelectedIndex <= _masters.Count)
            masterId = _masters[_cmbMaster.SelectedIndex - 1].Id;

        SetBusy(true);
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Сохранение...";
        try
        {
            var updated = await _orderService.UpdateOrderStatus(_order.Id, status.Id, masterId);
            if (IsDisposed)
                return;
            if (updated == null)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Сервер не вернул заявку";
                return;
            }
            var fresh = await _orderService.GetOrder(_order.Id);
            if (IsDisposed)
                return;
            _order = fresh ?? updated;
            FillOrder();
            _lblStatus.ForeColor = UiTheme.Success;
            _lblStatus.Text = "Статус обновлён";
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

    private async Task AddItemAsync(bool service)
    {
        if (_order == null)
            return;
        var items = _catalog.Where(i => AdminUi.IsService(i.ItemType) == service).ToList();
        if (items.Count == 0)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = service ? "В каталоге нет услуг" : "В каталоге нет запчастей";
            return;
        }

        using var dialog = new AddOrderItemForm(items, service ? "Добавить услугу" : "Добавить запчасть");
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedItem == null)
            return;

        SetBusy(true);
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Добавление позиции...";
        try
        {
            Order? updated;
            if (service)
                updated = await _orderService.AddService(_order.Id, dialog.SelectedItem.Id, dialog.Quantity);
            else
                updated = await _orderService.AddPart(_order.Id, dialog.SelectedItem.Id, dialog.Quantity);

            if (IsDisposed)
                return;
            if (updated == null)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Сервер не вернул заявку";
                return;
            }
            var fresh = await _orderService.GetOrder(_order.Id);
            if (IsDisposed)
                return;
            _order = fresh ?? updated;
            FillOrder();
            _lblStatus.ForeColor = UiTheme.Success;
            _lblStatus.Text = "Позиция добавлена";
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

    private async Task RemoveItemAsync()
    {
        if (_order == null)
            return;
        var item = _gridItems.CurrentRow?.Tag as OrderItem;
        if (item == null)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Выберите позицию в составе заявки";
            return;
        }
        if (MessageBox.Show(this, $"Удалить позицию «{item.Name}» из заявки?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        SetBusy(true);
        _lblStatus.ForeColor = UiTheme.Muted;
        _lblStatus.Text = "Удаление позиции...";
        try
        {
            var updated = await _orderService.DeleteOrderItem(_order.Id, item.Id);
            if (IsDisposed)
                return;
            if (updated == null)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Сервер не вернул заявку";
                return;
            }
            var fresh = await _orderService.GetOrder(_order.Id);
            if (IsDisposed)
                return;
            _order = fresh ?? updated;
            FillOrder();
            _lblStatus.ForeColor = UiTheme.Success;
            _lblStatus.Text = "Позиция удалена";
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
