using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Pages;

public class AdminPage : PageBase
{
    private readonly AuthService _authService;
    private readonly CatalogService _catalogService;
    private readonly OrderService _orderService;
    private readonly RoleService _roleService;
    private readonly DeviceService _deviceService;
    private readonly SessionContext _session;

    private readonly List<AdminSectionButton> _sectionButtons = new List<AdminSectionButton>();
    private RoundedPanel _internalSidebar = null!;
    private RoundedPanel _cardsPanel = null!;
    private Label _lblSectionTitle = null!;

    private RoundedPanel _cardUsers = null!;
    private DataGridView _gridUsers = null!;
    private Label _infoUsers = null!;
    private RoundedButton _btnUsersRefresh = null!;
    private InputBox _txtUserSearch = null!;
    private ComboBox _cmbUserRole = null!;
    private ComboBox _cmbUserSort = null!;
    private RoundedButton _btnMakeMaster = null!;
    private RoundedButton _btnRemoveMaster = null!;

    private RoundedPanel _cardMasters = null!;
    private DataGridView _gridMasters = null!;
    private Label _infoMasters = null!;
    private RoundedButton _btnMastersRefresh = null!;
    private RoundedButton _btnMasterSpecs = null!;
    private RoundedButton _btnMasterDemote = null!;
    private RoundedButton _btnSpecsDictionary = null!;
    private InputBox _txtMasterSearch = null!;
    private ComboBox _cmbMasterSpec = null!;
    private ComboBox _cmbMasterSort = null!;

    private RoundedPanel _cardCategories = null!;
    private DataGridView _gridCategories = null!;
    private Label _infoCategories = null!;
    private RoundedButton _btnCatsRefresh = null!;
    private RoundedButton _btnCatAdd = null!;
    private RoundedButton _btnCatEdit = null!;
    private RoundedButton _btnCatDelete = null!;
    private InputBox _txtCategorySearch = null!;
    private ComboBox _cmbCategorySort = null!;

    private RoundedPanel _cardCatalog = null!;
    private DataGridView _gridCatalog = null!;
    private Label _infoCatalog = null!;
    private RoundedButton _btnCatalogRefresh = null!;
    private RoundedButton _btnCatalogAdd = null!;
    private RoundedButton _btnCatalogEdit = null!;
    private RoundedButton _btnCatalogDelete = null!;
    private RoundedButton _btnCatalogPhotos = null!;
    private RoundedButton _btnCatalogStock = null!;
    private InputBox _txtCatalogSearch = null!;
    private ComboBox _cmbCatalogType = null!;
    private ComboBox _cmbCatalogCategory = null!;
    private ComboBox _cmbCatalogSort = null!;

    private RoundedPanel _cardStatuses = null!;
    private DataGridView _gridStatuses = null!;
    private Label _infoStatuses = null!;
    private RoundedButton _btnStatusesRefresh = null!;
    private RoundedButton _btnStatusAdd = null!;
    private RoundedButton _btnStatusEdit = null!;
    private RoundedButton _btnStatusDelete = null!;
    private InputBox _txtStatusSearch = null!;
    private ComboBox _cmbStatusSort = null!;

    private RoundedPanel _cardOrders = null!;
    private DataGridView _gridOrders = null!;
    private Label _infoOrders = null!;
    private RoundedButton _btnOrdersRefresh = null!;
    private RoundedButton _btnOrderOpen = null!;
    private RoundedButton _btnOrderDelete = null!;
    private RoundedButton _btnOrderAdd = null!;
    private InputBox _txtOrdersSearch = null!;
    private ComboBox _cmbOrdersStatus = null!;
    private ComboBox _cmbOrdersSort = null!;
    private Label _lblUserDetails = null!;
    private Label _lblMasterDetails = null!;
    private Label _lblCatalogDetails = null!;
    private Label _lblOrderDetails = null!;

    private List<User> _users = new List<User>();
    private List<Master> _masters = new List<Master>();
    private List<Category> _categories = new List<Category>();
    private List<CatalogItem> _catalog = new List<CatalogItem>();
    private List<Status> _statuses = new List<Status>();
    private List<Order> _orders = new List<Order>();
    private List<Order> _masterOrders = new List<Order>();
    private List<Order> _statusOrders = new List<Order>();
    private List<Specialization> _masterSpecs = new List<Specialization>();
    private string _section = "catalog";
    private bool _busy;
    private bool _loadingUsers;
    private bool _loadingMasters;
    private bool _loadingCategories;
    private bool _loadingCatalog;
    private bool _loadingStatuses;
    private bool _loadingOrders;
    private bool _suppressFilter;

    public AdminPage(AuthService authService, CatalogService catalogService, OrderService orderService, RoleService roleService, DeviceService deviceService, SessionContext session)
    {
        _authService = authService;
        _catalogService = catalogService;
        _orderService = orderService;
        _roleService = roleService;
        _deviceService = deviceService;
        _session = session;
        InitializeComponents();
        LayoutContent();
    }

    private void InitializeComponents()
    {
        BackColor = UiTheme.Background;
        DoubleBuffered = true;

        _internalSidebar = new RoundedPanel
        {
            CornerRadius = 18,
            FillColor = Color.White,
            BorderColor = UiTheme.Border,
            BackColor = UiTheme.Background,
            Padding = new Padding(10, 12, 10, 10)
        };
        var lblSections = new Label
        {
            Text = "Разделы",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(12, 16)
        };
        _internalSidebar.Controls.Add(lblSections);

        var sections = new List<(string Key, string Label, string Icon)>
        {
            ("users", "Пользователи", "users"),
            ("masters", "Мастера и спец.", "shield"),
            ("categories", "Категории", "layers"),
            ("catalog", "Каталог", "box"),
            ("statuses", "Статусы заявок", "clock"),
            ("orders", "Заявки", "orders")
        };
        int y = 44;
        foreach (var item in sections)
        {
            var button = new AdminSectionButton
            {
                Text = item.Label,
                IconKind = item.Icon,
                Location = new Point(10, y),
                Size = new Size(156, 42),
                Tag = item.Key
            };
            string key = item.Key;
            button.Click += (s, e) => OpenSection(key);
            _internalSidebar.Controls.Add(button);
            _sectionButtons.Add(button);
            y += 48;
        }

        var hint = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 64,
            BackColor = Color.White
        };
        hint.Controls.Add(new Label
        {
            Text = "Админ-права",
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(4, 8)
        });
        hint.Controls.Add(new Label
        {
            Text = "Управление системой",
            Font = UiTheme.Regular(8.25F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(4, 28)
        });
        _internalSidebar.Controls.Add(hint);

        var rightHost = new Panel { BackColor = UiTheme.Background };
        _lblSectionTitle = new Label
        {
            Font = UiTheme.Bold(20F),
            ForeColor = UiTheme.Text,
            BackColor = UiTheme.Background,
            AutoSize = true,
            Location = new Point(0, 2)
        };
        rightHost.Controls.Add(_lblSectionTitle);

        _cardsPanel = new RoundedPanel { CornerRadius = 0, FillColor = UiTheme.Background, BorderWidth = 0, BackColor = UiTheme.Background };
        _cardUsers = CreateUsersCard();
        _cardMasters = CreateMastersCard();
        _cardCategories = CreateCategoriesCard();
        _cardCatalog = CreateCatalogCard();
        _cardStatuses = CreateStatusesCard();
        _cardOrders = CreateOrdersCard();

        _cardsPanel.Controls.Add(_cardUsers);
        _cardsPanel.Controls.Add(_cardMasters);
        _cardsPanel.Controls.Add(_cardCategories);
        _cardsPanel.Controls.Add(_cardCatalog);
        _cardsPanel.Controls.Add(_cardStatuses);
        _cardsPanel.Controls.Add(_cardOrders);
        rightHost.Controls.Add(_cardsPanel);

        Controls.Add(rightHost);
        Controls.Add(_internalSidebar);

        Resize += (s, e) => LayoutContent();
    }

    private void LayoutContent()
    {
        int height = Math.Max(200, ClientSize.Height);
        int sideWidth = 176;
        _internalSidebar.SetBounds(0, 0, sideWidth, height);
        int rightLeft = sideWidth + 18;
        int rightWidth = Math.Max(300, ClientSize.Width - rightLeft);
        if (_cardsPanel.Parent != null)
        {
            _cardsPanel.Parent.SetBounds(rightLeft, 0, rightWidth, height);
            _lblSectionTitle.Location = new Point(4, 2);
            _lblSectionTitle.MaximumSize = new Size(Math.Max(100, rightWidth - 8), 0);
            _cardsPanel.Location = new Point(0, 42);
            _cardsPanel.Size = new Size(rightWidth, Math.Max(100, height - 42));
        }
    }

    private RoundedPanel CreateCardShell(string title, DataGridView grid, Label info, FlowLayoutPanel actions, RoundedPanel? details = null, Control? extraTop = null)
    {
        var card = AdminUi.CreateCard();
        var header = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.White };
        header.Controls.Add(new Label
        {
            Text = title,
            Font = UiTheme.Bold(13F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(0, 8)
        });
        header.Controls.Add(actions);
        card.Controls.Add(grid);
        if (details != null)
            card.Controls.Add(details);
        if (extraTop != null)
            card.Controls.Add(extraTop);
        card.Controls.Add(info);
        card.Controls.Add(header);
        return card;
    }

    private RoundedPanel CreateDetailsPanel(string caption, out Label valueLabel)
    {
        Color fill = Color.FromArgb(247, 249, 252);
        var panel = new RoundedPanel
        {
            Dock = DockStyle.Bottom,
            Height = 84,
            Size = new Size(800, 84),
            CornerRadius = 14,
            FillColor = fill,
            BorderColor = Color.FromArgb(237, 241, 247),
            BorderWidth = 1,
            BackColor = Color.White
        };
        panel.Controls.Add(new Label
        {
            Text = caption,
            Font = UiTheme.Bold(8.5F),
            ForeColor = UiTheme.Muted,
            BackColor = fill,
            AutoSize = true,
            Location = new Point(14, 8)
        });
        valueLabel = new Label
        {
            Font = UiTheme.Regular(9.25F),
            ForeColor = UiTheme.Text,
            BackColor = fill,
            Location = new Point(14, 30),
            Size = new Size(772, 42),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            AutoEllipsis = true
        };
        panel.Controls.Add(valueLabel);
        return panel;
    }

    private FlowLayoutPanel CreateActions(params RoundedButton[] buttons)
    {
        var flow = AdminUi.CreateRightActions();
        foreach (var button in buttons)
            flow.Controls.Add(button);
        return flow;
    }

    private RoundedPanel CreateUsersCard()
    {
        _infoUsers = AdminUi.CreateInfoLabel();
        _btnMakeMaster = AdminUi.CreateButton("Сделать мастером", 150, "primary");
        _btnMakeMaster.Click += async (s, e) => await MakeMasterAsync();
        _btnRemoveMaster = AdminUi.CreateButton("Снять мастера", 125, "danger");
        _btnRemoveMaster.Click += async (s, e) => await RemoveMasterAsync();
        _btnUsersRefresh = AdminUi.CreateButton("Обновить", 100);
        _btnUsersRefresh.Click += async (s, e) => await LoadUsersAsync();
        var actions = CreateActions(_btnMakeMaster, _btnRemoveMaster, _btnUsersRefresh);

        var filter = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = Color.White,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0)
        };
        _txtUserSearch = new InputBox
        {
            Size = new Size(220, 36),
            PlaceholderText = "Поиск: ФИО, логин, email",
            Margin = new Padding(0, 2, 6, 0)
        };
        _txtUserSearch.Inner.TextChanged += (s, e) => { if (!_suppressFilter) ApplyUsersFilter(); };
        _cmbUserRole = new ComboBox
        {
            Width = 150,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 6, 0),
            BackColor = Color.White
        };
        _cmbUserRole.Items.AddRange(new object[] { "Все роли", "Клиенты", "Мастера", "Администраторы" });
        _cmbUserRole.SelectedIndex = 0;
        _cmbUserRole.SelectedIndexChanged += (s, e) => { if (!_suppressFilter) ApplyUsersFilter(); };
        _cmbUserSort = new ComboBox
        {
            Width = 160,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 0, 0),
            BackColor = Color.White
        };
        _cmbUserSort.Items.AddRange(new object[] { "По имени", "По логину", "По дате регистрации" });
        _cmbUserSort.SelectedIndex = 0;
        _cmbUserSort.SelectedIndexChanged += (s, e) => { if (!_suppressFilter) ApplyUsersFilter(); };
        filter.Controls.Add(_txtUserSearch);
        filter.Controls.Add(_cmbUserRole);
        filter.Controls.Add(_cmbUserSort);

        _gridUsers = AdminUi.CreateGrid();
        AdminUi.AddFixedColumn(_gridUsers, "Id", "ID", 45);
        AdminUi.AddFillColumn(_gridUsers, "FullName", "ФИО", 160);
        AdminUi.AddFillColumn(_gridUsers, "Login", "Логин", 100);
        AdminUi.AddFillColumn(_gridUsers, "Email", "Email", 170);
        AdminUi.AddFillColumn(_gridUsers, "Phone", "Телефон", 120);
        AdminUi.AddFillColumn(_gridUsers, "Role", "Роль", 90);
        AdminUi.AddFillColumn(_gridUsers, "CreatedAt", "Регистрация", 100);
        _gridUsers.CellFormatting += GridUsers_CellFormatting;
        _gridUsers.SelectionChanged += (s, e) => { UpdateUsersDetails(); UpdateUsersButtons(); };

        var details = CreateDetailsPanel("Выбранный пользователь", out _lblUserDetails);
        var card = CreateCardShell("Пользователи", _gridUsers, _infoUsers, actions, details, filter);
        return card;
    }

    private RoundedPanel CreateMastersCard()
    {
        _infoMasters = AdminUi.CreateInfoLabel();
        _btnMastersRefresh = AdminUi.CreateButton("Обновить", 100);
        _btnMastersRefresh.Click += async (s, e) => await LoadMastersAsync();
        _btnMasterSpecs = AdminUi.CreateButton("Специализации", 130);
        _btnMasterSpecs.Click += (s, e) => OpenMasterSpecs();
        _btnMasterDemote = AdminUi.CreateButton("Снять мастера", 125, "danger");
        _btnMasterDemote.Click += async (s, e) => await DemoteSelectedMasterAsync();
        _btnSpecsDictionary = AdminUi.CreateButton("Справочник специализаций", 180);
        _btnSpecsDictionary.Click += (s, e) => OpenSpecsDictionary();
        var actions = CreateActions(_btnMasterSpecs, _btnMasterDemote, _btnSpecsDictionary, _btnMastersRefresh);

        var filter = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = Color.White,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0)
        };
        _txtMasterSearch = new InputBox
        {
            Size = new Size(200, 36),
            PlaceholderText = "Поиск мастера",
            Margin = new Padding(0, 2, 6, 0)
        };
        _txtMasterSearch.Inner.TextChanged += (s, e) => { if (!_suppressFilter) ApplyMastersFilter(); };
        _cmbMasterSpec = new ComboBox
        {
            Width = 180,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 6, 0),
            BackColor = Color.White
        };
        _cmbMasterSpec.Items.Add("Все специализации");
        _cmbMasterSpec.SelectedIndex = 0;
        _cmbMasterSpec.SelectedIndexChanged += (s, e) => { if (!_suppressFilter) ApplyMastersFilter(); };
        _cmbMasterSort = new ComboBox
        {
            Width = 160,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 0, 0),
            BackColor = Color.White
        };
        _cmbMasterSort.Items.AddRange(new object[] { "По имени", "По логину" });
        _cmbMasterSort.SelectedIndex = 0;
        _cmbMasterSort.SelectedIndexChanged += (s, e) => { if (!_suppressFilter) ApplyMastersFilter(); };
        filter.Controls.Add(_txtMasterSearch);
        filter.Controls.Add(_cmbMasterSpec);
        filter.Controls.Add(_cmbMasterSort);

        _gridMasters = AdminUi.CreateGrid();
        AdminUi.AddFixedColumn(_gridMasters, "Id", "ID", 45);
        AdminUi.AddFillColumn(_gridMasters, "FullName", "ФИО", 180);
        AdminUi.AddFillColumn(_gridMasters, "Login", "Логин", 120);
        AdminUi.AddFillColumn(_gridMasters, "Phone", "Телефон", 120);
        AdminUi.AddFillColumn(_gridMasters, "Specs", "Специализации", 260);
        AdminUi.AddFillColumn(_gridMasters, "Orders", "Заявок", 70);
        _gridMasters.SelectionChanged += (s, e) => { UpdateMastersDetails(); UpdateMastersButtons(); };

        var details = CreateDetailsPanel("Выбранный мастер", out _lblMasterDetails);
        var card = CreateCardShell("Мастера и специализации", _gridMasters, _infoMasters, actions, details, filter);
        return card;
    }

    private RoundedPanel CreateCategoriesCard()
    {
        _infoCategories = AdminUi.CreateInfoLabel();
        _btnCatAdd = AdminUi.CreateButton("Добавить", 105, "primary");
        _btnCatAdd.Click += async (s, e) => await AddCategoryAsync();
        _btnCatEdit = AdminUi.CreateButton("Изменить", 105);
        _btnCatEdit.Click += async (s, e) => await EditCategoryAsync();
        _btnCatDelete = AdminUi.CreateButton("Удалить", 95, "danger");
        _btnCatDelete.Click += async (s, e) => await DeleteCategoryAsync();
        _btnCatsRefresh = AdminUi.CreateButton("Обновить", 100);
        _btnCatsRefresh.Click += async (s, e) => await LoadCategoriesAsync();
        var actions = CreateActions(_btnCatAdd, _btnCatEdit, _btnCatDelete, _btnCatsRefresh);

        var filter = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = Color.White,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0)
        };
        _txtCategorySearch = new InputBox
        {
            Size = new Size(220, 36),
            PlaceholderText = "Поиск категории",
            Margin = new Padding(0, 2, 6, 0)
        };
        _txtCategorySearch.Inner.TextChanged += (s, e) => { if (!_suppressFilter) ApplyCategoriesFilter(); };
        _cmbCategorySort = new ComboBox
        {
            Width = 180,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 0, 0),
            BackColor = Color.White
        };
        _cmbCategorySort.Items.AddRange(new object[] { "По названию", "По числу позиций" });
        _cmbCategorySort.SelectedIndex = 0;
        _cmbCategorySort.SelectedIndexChanged += (s, e) => { if (!_suppressFilter) ApplyCategoriesFilter(); };
        filter.Controls.Add(_txtCategorySearch);
        filter.Controls.Add(_cmbCategorySort);

        _gridCategories = AdminUi.CreateGrid();
        AdminUi.AddFixedColumn(_gridCategories, "Id", "ID", 50);
        AdminUi.AddFillColumn(_gridCategories, "Name", "Название", 220);
        AdminUi.AddFillColumn(_gridCategories, "Description", "Описание", 320);
        AdminUi.AddFixedColumn(_gridCategories, "Count", "Позиций", 90);
        _gridCategories.SelectionChanged += (s, e) => UpdateCategoriesButtons();
        _gridCategories.CellDoubleClick += async (s, e) => { if (e.RowIndex >= 0) await EditCategoryAsync(); };

        var card = CreateCardShell("Категории каталога", _gridCategories, _infoCategories, actions, null, filter);
        return card;
    }

    private RoundedPanel CreateCatalogCard()
    {
        _infoCatalog = AdminUi.CreateInfoLabel();
        _btnCatalogAdd = AdminUi.CreateButton("Добавить", 105, "primary");
        _btnCatalogAdd.Click += async (s, e) => await AddCatalogItemAsync();
        _btnCatalogEdit = AdminUi.CreateButton("Изменить", 105);
        _btnCatalogEdit.Click += async (s, e) => await EditCatalogItemAsync();
        _btnCatalogPhotos = AdminUi.CreateButton("Фото", 85);
        _btnCatalogPhotos.Click += (s, e) => OpenPhotos();
        _btnCatalogStock = AdminUi.CreateButton("Остаток", 95);
        _btnCatalogStock.Click += async (s, e) => await ChangeStockAsync();
        _btnCatalogDelete = AdminUi.CreateButton("Удалить", 95, "danger");
        _btnCatalogDelete.Click += async (s, e) => await DeleteCatalogItemAsync();
        _btnCatalogRefresh = AdminUi.CreateButton("Обновить", 100);
        _btnCatalogRefresh.Click += async (s, e) => await LoadCatalogAsync();
        var actions = CreateActions(_btnCatalogAdd, _btnCatalogEdit, _btnCatalogPhotos, _btnCatalogStock, _btnCatalogDelete, _btnCatalogRefresh);

        var filter = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = Color.White,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0)
        };
        _txtCatalogSearch = new InputBox
        {
            Size = new Size(180, 36),
            PlaceholderText = "Поиск (Enter)",
            Margin = new Padding(0, 2, 6, 0)
        };
        _txtCatalogSearch.Inner.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await LoadCatalogAsync();
            }
        };
        var btnFind = AdminUi.CreateButton("Найти", 68);
        btnFind.Size = new Size(68, 34);
        btnFind.Margin = new Padding(0, 2, 6, 0);
        btnFind.Click += async (s, e) => await LoadCatalogAsync();
        _cmbCatalogType = new ComboBox
        {
            Width = 100,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 6, 0),
            BackColor = Color.White
        };
        _cmbCatalogType.Items.AddRange(new object[] { "Все типы", "Услуги", "Запчасти" });
        _cmbCatalogType.SelectedIndex = 0;
        _cmbCatalogType.SelectedIndexChanged += async (s, e) => { if (!_suppressFilter) await LoadCatalogAsync(); };
        _cmbCatalogCategory = new ComboBox
        {
            Width = 140,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 6, 0),
            BackColor = Color.White
        };
        _cmbCatalogCategory.Items.Add("Все категории");
        _cmbCatalogCategory.SelectedIndex = 0;
        _cmbCatalogCategory.SelectedIndexChanged += async (s, e) => { if (!_suppressFilter) await LoadCatalogAsync(); };
        _cmbCatalogSort = new ComboBox
        {
            Width = 140,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 0, 0),
            BackColor = Color.White
        };
        _cmbCatalogSort.Items.AddRange(new object[] { "По умолчанию", "По названию", "Сначала дешевле", "Сначала дороже", "По рейтингу" });
        _cmbCatalogSort.SelectedIndex = 0;
        _cmbCatalogSort.SelectedIndexChanged += async (s, e) => { if (!_suppressFilter) await LoadCatalogAsync(); };
        filter.Controls.Add(_txtCatalogSearch);
        filter.Controls.Add(btnFind);
        filter.Controls.Add(_cmbCatalogType);
        filter.Controls.Add(_cmbCatalogCategory);
        filter.Controls.Add(_cmbCatalogSort);

        _gridCatalog = AdminUi.CreateGrid();
        AdminUi.AddFixedColumn(_gridCatalog, "Id", "ID", 75);
        AdminUi.AddFillColumn(_gridCatalog, "Type", "Тип", 80);
        AdminUi.AddFillColumn(_gridCatalog, "Name", "Название", 240);
        AdminUi.AddFillColumn(_gridCatalog, "Category", "Категория", 140);
        AdminUi.AddFillColumn(_gridCatalog, "Price", "Цена", 90);
        AdminUi.AddFillColumn(_gridCatalog, "LeadTime", "Срок", 80);
        AdminUi.AddFillColumn(_gridCatalog, "Stock", "Остаток", 70);
        AdminUi.AddFillColumn(_gridCatalog, "Photos", "Фото", 55);
        _gridCatalog.SelectionChanged += (s, e) => { UpdateCatalogDetails(); UpdateCatalogButtons(); };
        _gridCatalog.CellDoubleClick += async (s, e) => { if (e.RowIndex >= 0) await EditCatalogItemAsync(); };

        var details = CreateDetailsPanel("Выбранная позиция", out _lblCatalogDetails);
        var card = CreateCardShell("Каталог", _gridCatalog, _infoCatalog, actions, details, filter);
        return card;
    }

    private RoundedPanel CreateStatusesCard()
    {
        _infoStatuses = AdminUi.CreateInfoLabel();
        _btnStatusAdd = AdminUi.CreateButton("Добавить", 105, "primary");
        _btnStatusAdd.Click += async (s, e) => await AddStatusAsync();
        _btnStatusEdit = AdminUi.CreateButton("Изменить", 105);
        _btnStatusEdit.Click += async (s, e) => await EditStatusAsync();
        _btnStatusDelete = AdminUi.CreateButton("Удалить", 95, "danger");
        _btnStatusDelete.Click += async (s, e) => await DeleteStatusAsync();
        _btnStatusesRefresh = AdminUi.CreateButton("Обновить", 100);
        _btnStatusesRefresh.Click += async (s, e) => await LoadStatusesAsync();
        var actions = CreateActions(_btnStatusAdd, _btnStatusEdit, _btnStatusDelete, _btnStatusesRefresh);

        var filter = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = Color.White,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0)
        };
        _txtStatusSearch = new InputBox
        {
            Size = new Size(220, 36),
            PlaceholderText = "Поиск статуса",
            Margin = new Padding(0, 2, 6, 0)
        };
        _txtStatusSearch.Inner.TextChanged += (s, e) => { if (!_suppressFilter) ApplyStatusesFilter(); };
        _cmbStatusSort = new ComboBox
        {
            Width = 180,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 0, 0),
            BackColor = Color.White
        };
        _cmbStatusSort.Items.AddRange(new object[] { "По порядку", "По названию" });
        _cmbStatusSort.SelectedIndex = 0;
        _cmbStatusSort.SelectedIndexChanged += (s, e) => { if (!_suppressFilter) ApplyStatusesFilter(); };
        filter.Controls.Add(_txtStatusSearch);
        filter.Controls.Add(_cmbStatusSort);

        _gridStatuses = AdminUi.CreateGrid();
        AdminUi.AddFixedColumn(_gridStatuses, "Id", "ID", 60);
        AdminUi.AddFillColumn(_gridStatuses, "Name", "Название", 300);
        AdminUi.AddFixedColumn(_gridStatuses, "SortOrder", "Порядок", 120);
        AdminUi.AddFixedColumn(_gridStatuses, "Orders", "Заявок", 100);
        _gridStatuses.SelectionChanged += (s, e) => UpdateStatusesButtons();
        _gridStatuses.CellDoubleClick += async (s, e) => { if (e.RowIndex >= 0) await EditStatusAsync(); };

        var card = CreateCardShell("Статусы заявок", _gridStatuses, _infoStatuses, actions, null, filter);
        return card;
    }

    private RoundedPanel CreateOrdersCard()
    {
        _infoOrders = AdminUi.CreateInfoLabel();
        _btnOrderAdd = AdminUi.CreateButton("Добавить", 105, "primary");
        _btnOrderAdd.Click += async (s, e) => await OpenAddOrderAsync();
        _btnOrderOpen = AdminUi.CreateButton("Открыть", 100);
        _btnOrderOpen.Click += (s, e) => OpenOrder();
        _btnOrderDelete = AdminUi.CreateButton("Удалить", 95, "danger");
        _btnOrderDelete.Click += async (s, e) => await DeleteOrderAsync();
        _btnOrdersRefresh = AdminUi.CreateButton("Обновить", 100);
        _btnOrdersRefresh.Click += async (s, e) => await LoadOrdersAsync();
        var actions = CreateActions(_btnOrderAdd, _btnOrderOpen, _btnOrderDelete, _btnOrdersRefresh);

        var filter = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = Color.White,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0)
        };
        _txtOrdersSearch = new InputBox
        {
            Size = new Size(210, 36),
            PlaceholderText = "Поиск по номеру, клиенту...",
            Margin = new Padding(0, 2, 6, 0)
        };
        _txtOrdersSearch.Inner.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await LoadOrdersAsync();
            }
        };
        var btnFind = AdminUi.CreateButton("Найти", 68);
        btnFind.Size = new Size(68, 34);
        btnFind.Margin = new Padding(0, 2, 6, 0);
        btnFind.Click += async (s, e) => await LoadOrdersAsync();
        _cmbOrdersStatus = new ComboBox
        {
            Width = 170,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 6, 0),
            BackColor = Color.White
        };
        _cmbOrdersStatus.Items.Add("Все статусы");
        _cmbOrdersStatus.SelectedIndex = 0;
        _cmbOrdersStatus.SelectedIndexChanged += async (s, e) => { if (!_suppressFilter) await LoadOrdersAsync(); };
        _cmbOrdersSort = new ComboBox
        {
            Width = 150,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.Regular(9.5F),
            Margin = new Padding(0, 3, 0, 0),
            BackColor = Color.White
        };
        _cmbOrdersSort.Items.AddRange(new object[] { "Сначала новые", "Сначала старые", "Сначала дороже", "Сначала дешевле" });
        _cmbOrdersSort.SelectedIndex = 0;
        _cmbOrdersSort.SelectedIndexChanged += async (s, e) => { if (!_suppressFilter) await LoadOrdersAsync(); };
        filter.Controls.Add(_txtOrdersSearch);
        filter.Controls.Add(btnFind);
        filter.Controls.Add(_cmbOrdersStatus);
        filter.Controls.Add(_cmbOrdersSort);

        _gridOrders = AdminUi.CreateGrid();
        AdminUi.AddFillColumn(_gridOrders, "Number", "Номер", 95);
        AdminUi.AddFillColumn(_gridOrders, "Client", "Клиент", 140);
        AdminUi.AddFillColumn(_gridOrders, "Device", "Устройство", 135);
        AdminUi.AddFillColumn(_gridOrders, "Status", "Статус", 100);
        AdminUi.AddFillColumn(_gridOrders, "Master", "Мастер", 130);
        AdminUi.AddFillColumn(_gridOrders, "Cost", "Стоимость", 90);
        AdminUi.AddFillColumn(_gridOrders, "CreatedAt", "Создана", 100);
        _gridOrders.SelectionChanged += (s, e) => { UpdateOrdersDetails(); UpdateOrdersButtons(); };
        _gridOrders.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenOrder(); };

        var details = CreateDetailsPanel("Выбранная заявка", out _lblOrderDetails);
        var card = CreateCardShell("Заявки", _gridOrders, _infoOrders, actions, details, filter);
        return card;
    }

    public override void OnActivated()
    {
        if (!_session.IsAdmin)
            return;
        LayoutContent();
        OpenSection(_section);
    }

    private void SetSectionCount(string key, int count)
    {
        foreach (var button in _sectionButtons)
        {
            if ((button.Tag as string) == key)
            {
                button.Count = count;
                button.Invalidate();
                break;
            }
        }
    }

    private void OpenSection(string key)
    {
        _section = key;
        foreach (var button in _sectionButtons)
        {
            button.Active = (button.Tag as string) == key;
            button.Invalidate();
        }
        _lblSectionTitle.Text = key == "users" ? "Пользователи"
            : key == "masters" ? "Мастера и специализации"
            : key == "categories" ? "Категории каталога"
            : key == "catalog" ? "Каталог"
            : key == "statuses" ? "Статусы заявок"
            : "Заявки";

        _cardUsers.Visible = key == "users";
        _cardMasters.Visible = key == "masters";
        _cardCategories.Visible = key == "categories";
        _cardCatalog.Visible = key == "catalog";
        _cardStatuses.Visible = key == "statuses";
        _cardOrders.Visible = key == "orders";

        if (key == "users")
            _ = LoadUsersAsync();
        else if (key == "masters")
            _ = LoadMastersAsync();
        else if (key == "categories")
            _ = LoadCategoriesAsync();
        else if (key == "catalog")
            _ = LoadCatalogAsync();
        else if (key == "statuses")
            _ = LoadStatusesAsync();
        else if (key == "orders")
            _ = LoadOrdersAsync();
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        foreach (var button in new[]
        {
            _btnMakeMaster, _btnRemoveMaster, _btnMasterSpecs, _btnMasterDemote, _btnSpecsDictionary,
            _btnCatAdd, _btnCatEdit, _btnCatDelete,
            _btnCatalogAdd, _btnCatalogEdit, _btnCatalogPhotos, _btnCatalogStock, _btnCatalogDelete,
            _btnStatusAdd, _btnStatusEdit, _btnStatusDelete,
            _btnOrderAdd, _btnOrderOpen, _btnOrderDelete
        })
            button.Enabled = !busy;
        UpdateUsersButtons();
        UpdateMastersButtons();
        UpdateCategoriesButtons();
        UpdateCatalogButtons();
        UpdateStatusesButtons();
        UpdateOrdersButtons();
    }

    private async Task LoadUsersAsync()
    {
        if (_loadingUsers)
            return;
        _loadingUsers = true;
        SetBusy(true);
        AdminUi.SetStatus(_infoUsers, "Загрузка...");
        try
        {
            _users = await _authService.GetUsers();
            if (IsDisposed)
                return;
            SetSectionCount("users", _users.Count);
            ApplyUsersFilter();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                AdminUi.SetStatus(_infoUsers, "Ошибка: " + ex.Message, true);
        }
        finally
        {
            _loadingUsers = false;
            if (!IsDisposed)
                SetBusy(false);
        }
    }

    private void ApplyUsersFilter()
    {
        string queryText = _txtUserSearch.Text.Trim();
        string roleFilter = _cmbUserRole.SelectedIndex == 1 ? "client"
            : _cmbUserRole.SelectedIndex == 2 ? "master"
            : _cmbUserRole.SelectedIndex == 3 ? "admin"
            : "";
        IEnumerable<User> query = _users;
        if (queryText.Length > 0)
        {
            query = query.Where(u =>
                (u.FullName ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase) ||
                (u.Login ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase) ||
                (u.Email ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase) ||
                (u.Phone ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase));
        }
        if (roleFilter.Length > 0)
            query = query.Where(u => u.Role == roleFilter);
        query = _cmbUserSort.SelectedIndex == 1
            ? query.OrderBy(u => u.Login)
            : _cmbUserSort.SelectedIndex == 2
                ? query.OrderByDescending(u => u.CreatedAt)
                : query.OrderBy(u => u.FullName);

        _gridUsers.Rows.Clear();
        int count = 0;
        foreach (var user in query)
        {
            int index = _gridUsers.Rows.Add(
                user.Id,
                string.IsNullOrWhiteSpace(user.FullName) ? "—" : user.FullName,
                user.Login,
                user.Email,
                user.Phone,
                UiTheme.RoleTitle(user.Role),
                AdminUi.FormatDateTime(user.CreatedAt));
            _gridUsers.Rows[index].Tag = user;
            count++;
        }
        AdminUi.SetStatus(_infoUsers, count == _users.Count ? $"Пользователей: {count}" : $"Показано: {count} из {_users.Count}");
        UpdateUsersDetails();
        UpdateUsersButtons();
    }

    private void GridUsers_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _gridUsers.Columns[e.ColumnIndex].Name != "Role")
            return;
        var user = _gridUsers.Rows[e.RowIndex].Tag as User;
        if (user == null)
            return;
        e.CellStyle!.ForeColor = UiTheme.RoleColor(user.Role);
        e.CellStyle.Font = UiTheme.Bold(9F);
    }

    private void UpdateUsersButtons()
    {
        var user = _gridUsers.CurrentRow?.Tag as User;
        bool canMake = !_busy && user != null && user.Role == "client";
        _btnMakeMaster.Enabled = canMake;
        _btnRemoveMaster.Enabled = !_busy && user != null && user.Role == "master";
        _btnUsersRefresh.Enabled = !_busy;
    }

    private void UpdateUsersDetails()
    {
        var user = _gridUsers.CurrentRow?.Tag as User;
        if (user == null)
        {
            _lblUserDetails.Text = "Выберите строку в таблице";
            return;
        }
        string name = string.IsNullOrWhiteSpace(user.FullName) ? "—" : user.FullName;
        _lblUserDetails.Text = $"{name}  ·  @{user.Login}" + Environment.NewLine +
                               $"Email: {user.Email}   ·   Телефон: {(string.IsNullOrWhiteSpace(user.Phone) ? "—" : user.Phone)}";
    }

    private async Task MakeMasterAsync()
    {
        var user = _gridUsers.CurrentRow?.Tag as User;
        if (user == null || _busy)
            return;
        string name = string.IsNullOrWhiteSpace(user.FullName) ? user.Login : user.FullName;
        if (MessageBox.Show(this, $"Назначить пользователя «{name}» мастером?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        SetBusy(true);
        AdminUi.SetStatus(_infoUsers, "Сохранение...");
        try
        {
            await _roleService.MakeMaster(user.Id);
            if (IsDisposed)
                return;
            await LoadUsersAsync();
            AdminUi.SetStatus(_infoUsers, $"Пользователь «{name}» назначен мастером");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AdminUi.SetStatus(_infoUsers, "Ошибка: " + ex.Message, true);
                SetBusy(false);
            }
        }
    }

    private async Task RemoveMasterAsync()
    {
        var user = _gridUsers.CurrentRow?.Tag as User;
        if (user == null || _busy)
            return;
        string name = string.IsNullOrWhiteSpace(user.FullName) ? user.Login : user.FullName;
        if (MessageBox.Show(this, $"Снять роль мастера с «{name}»? Пользователь станет клиентом.", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        SetBusy(true);
        AdminUi.SetStatus(_infoUsers, "Сохранение...");
        try
        {
            await _roleService.RemoveMaster(user.Id);
            if (IsDisposed)
                return;
            await LoadUsersAsync();
            AdminUi.SetStatus(_infoUsers, $"Роль мастера снята с «{name}»");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AdminUi.SetStatus(_infoUsers, "Ошибка: " + ex.Message, true);
                SetBusy(false);
            }
        }
    }

    private async Task LoadMastersAsync()
    {
        if (_loadingMasters)
            return;
        _loadingMasters = true;
        SetBusy(true);
        AdminUi.SetStatus(_infoMasters, "Загрузка...");
        try
        {
            var mastersTask = _roleService.GetMasters();
            var ordersTask = _orderService.GetOrders();
            await Task.WhenAll(new Task[] { mastersTask, ordersTask });
            if (IsDisposed)
                return;
            _masters = mastersTask.Result;
            _masterOrders = ordersTask.Result;

            _masterSpecs = _masters
                .SelectMany(m => m.Specializations)
                .GroupBy(x => x.Id)
                .Select(g => g.First())
                .OrderBy(x => x.Name)
                .ToList();
            _suppressFilter = true;
            int selectedSpec = _cmbMasterSpec.SelectedIndex;
            _cmbMasterSpec.Items.Clear();
            _cmbMasterSpec.Items.Add("Все специализации");
            foreach (var spec in _masterSpecs)
                _cmbMasterSpec.Items.Add(spec.Name);
            _cmbMasterSpec.SelectedIndex = Math.Min(Math.Max(selectedSpec, 0), _cmbMasterSpec.Items.Count - 1);
            _suppressFilter = false;

            SetSectionCount("masters", _masters.Count);
            ApplyMastersFilter();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                AdminUi.SetStatus(_infoMasters, "Ошибка: " + ex.Message, true);
        }
        finally
        {
            _loadingMasters = false;
            if (!IsDisposed)
                SetBusy(false);
        }
    }

    private void ApplyMastersFilter()
    {
        string queryText = _txtMasterSearch.Text.Trim();
        int? specId = null;
        if (_cmbMasterSpec.SelectedIndex > 0 && _cmbMasterSpec.SelectedIndex - 1 < _masterSpecs.Count)
            specId = _masterSpecs[_cmbMasterSpec.SelectedIndex - 1].Id;

        IEnumerable<Master> query = _masters;
        if (queryText.Length > 0)
        {
            query = query.Where(m =>
                (m.FullName ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase) ||
                (m.Login ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase) ||
                (m.Email ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase) ||
                (m.Phone ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase));
        }
        if (specId != null)
            query = query.Where(m => m.Specializations.Any(s => s.Id == specId));
        query = _cmbMasterSort.SelectedIndex == 1
            ? query.OrderBy(m => m.Login)
            : query.OrderBy(m => m.FullName);

        _gridMasters.Rows.Clear();
        int count = 0;
        foreach (var master in query)
        {
            var specs = master.Specializations.Count == 0
                ? "—"
                : string.Join(", ", master.Specializations.Select(x => x.Name));
            int ordersCount = _masterOrders.Count(o => o.MasterId == master.Id);
            string name = string.IsNullOrWhiteSpace(master.FullName) ? master.Login : master.FullName;
            int index = _gridMasters.Rows.Add(
                master.Id,
                name,
                master.Login,
                master.Phone,
                specs,
                ordersCount);
            _gridMasters.Rows[index].Tag = master;
            count++;
        }
        AdminUi.SetStatus(_infoMasters, count == _masters.Count ? $"Мастеров: {count}" : $"Показано: {count} из {_masters.Count}");
        UpdateMastersDetails();
        UpdateMastersButtons();
    }

    private void UpdateMastersButtons()
    {
        var master = _gridMasters.CurrentRow?.Tag as Master;
        _btnMasterSpecs.Enabled = !_busy && master != null;
        _btnMasterDemote.Enabled = !_busy && master != null;
        _btnMastersRefresh.Enabled = !_busy;
        _btnSpecsDictionary.Enabled = !_busy;
    }

    private void UpdateMastersDetails()
    {
        var master = _gridMasters.CurrentRow?.Tag as Master;
        if (master == null)
        {
            _lblMasterDetails.Text = "Выберите мастера в таблице";
            return;
        }
        string specs = master.Specializations.Count == 0
            ? "специализации не назначены"
            : string.Join(", ", master.Specializations.Select(x => x.Name));
        _lblMasterDetails.Text = $"Специализации: {specs}";
    }

    private void OpenMasterSpecs()
    {
        var master = _gridMasters.CurrentRow?.Tag as Master;
        if (master == null)
            return;
        _ = ShowMasterSpecsAsync(master);
    }

    private async Task ShowMasterSpecsAsync(Master master)
    {
        try
        {
            var allTask = _roleService.GetSpecializations();
            var currentTask = _roleService.GetMasterSpecializations(master.Id);
            await Task.WhenAll(new Task[] { allTask, currentTask });
            if (IsDisposed)
                return;
            using var dialog = new MasterSpecsForm(_roleService, master, allTask.Result, currentTask.Result);
            var result = dialog.ShowDialog(this);
            if (IsDisposed)
                return;
            await LoadMastersAsync();
            if (result == DialogResult.OK)
                AdminUi.SetStatus(_infoMasters, "Специализации мастера обновлены");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                AdminUi.SetStatus(_infoMasters, "Ошибка: " + ex.Message, true);
        }
    }

    private async Task DemoteSelectedMasterAsync()
    {
        var master = _gridMasters.CurrentRow?.Tag as Master;
        if (master == null || _busy)
            return;
        string name = string.IsNullOrWhiteSpace(master.FullName) ? master.Login : master.FullName;
        if (MessageBox.Show(this, $"Снять роль мастера с «{name}»?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        SetBusy(true);
        AdminUi.SetStatus(_infoMasters, "Сохранение...");
        try
        {
            await _roleService.RemoveMaster(master.Id);
            if (IsDisposed)
                return;
            await LoadMastersAsync();
            AdminUi.SetStatus(_infoMasters, $"Роль мастера снята с «{name}»");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AdminUi.SetStatus(_infoMasters, "Ошибка: " + ex.Message, true);
                SetBusy(false);
            }
        }
    }

    private void OpenSpecsDictionary()
    {
        using var dialog = new SpecializationsDirectoryForm(_roleService);
        dialog.ShowDialog(this);
        if (!IsDisposed)
            _ = LoadMastersAsync();
    }

    private async Task LoadCategoriesAsync()
    {
        if (_loadingCategories)
            return;
        _loadingCategories = true;
        SetBusy(true);
        AdminUi.SetStatus(_infoCategories, "Загрузка...");
        try
        {
            _categories = await _catalogService.GetCategories();
            if (IsDisposed)
                return;
            SetSectionCount("categories", _categories.Count);
            ApplyCategoriesFilter();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                AdminUi.SetStatus(_infoCategories, "Ошибка: " + ex.Message, true);
        }
        finally
        {
            _loadingCategories = false;
            if (!IsDisposed)
                SetBusy(false);
        }
    }

    private void ApplyCategoriesFilter()
    {
        string queryText = _txtCategorySearch.Text.Trim();
        IEnumerable<Category> query = _categories;
        if (queryText.Length > 0)
        {
            query = query.Where(c =>
                (c.Name ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase) ||
                (c.Description ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase));
        }
        query = _cmbCategorySort.SelectedIndex == 1
            ? query.OrderByDescending(c => c.ItemsCount).ThenBy(c => c.Name)
            : query.OrderBy(c => c.Name);

        _gridCategories.Rows.Clear();
        int count = 0;
        foreach (var category in query)
        {
            int index = _gridCategories.Rows.Add(category.Id, category.Name, category.Description, category.ItemsCount);
            _gridCategories.Rows[index].Tag = category;
            count++;
        }
        AdminUi.SetStatus(_infoCategories, count == _categories.Count ? $"Категорий: {count}" : $"Показано: {count} из {_categories.Count}");
        UpdateCategoriesButtons();
    }

    private void UpdateCategoriesButtons()
    {
        var category = _gridCategories.CurrentRow?.Tag as Category;
        _btnCatAdd.Enabled = !_busy;
        _btnCatEdit.Enabled = !_busy && category != null;
        _btnCatDelete.Enabled = !_busy && category != null;
        _btnCatsRefresh.Enabled = !_busy;
    }

    private async Task AddCategoryAsync()
    {
        if (_busy)
            return;
        using var dialog = new CategoryEditForm(_catalogService, null);
        if (dialog.ShowDialog(this) != DialogResult.OK || IsDisposed)
            return;
        await LoadCategoriesAsync();
        AdminUi.SetStatus(_infoCategories, "Категория создана");
    }

    private async Task EditCategoryAsync()
    {
        var category = _gridCategories.CurrentRow?.Tag as Category;
        if (category == null || _busy)
            return;
        using var dialog = new CategoryEditForm(_catalogService, category);
        if (dialog.ShowDialog(this) != DialogResult.OK || IsDisposed)
            return;
        await LoadCategoriesAsync();
        AdminUi.SetStatus(_infoCategories, "Категория изменена");
    }

    private async Task DeleteCategoryAsync()
    {
        var category = _gridCategories.CurrentRow?.Tag as Category;
        if (category == null || _busy)
            return;
        if (MessageBox.Show(this, $"Удалить категорию «{category.Name}»?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        SetBusy(true);
        AdminUi.SetStatus(_infoCategories, "Удаление...");
        try
        {
            await _catalogService.DeleteCategory(category.Id);
            if (IsDisposed)
                return;
            await LoadCategoriesAsync();
            AdminUi.SetStatus(_infoCategories, $"Категория «{category.Name}» удалена");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AdminUi.SetStatus(_infoCategories, "Ошибка: " + ex.Message, true);
                SetBusy(false);
            }
        }
    }

    private async Task LoadCatalogAsync()
    {
        if (_loadingCatalog)
            return;
        _loadingCatalog = true;
        SetBusy(true);
        AdminUi.SetStatus(_infoCatalog, "Загрузка...");
        _suppressFilter = true;
        try
        {
            string? search = string.IsNullOrWhiteSpace(_txtCatalogSearch.Text) ? null : _txtCatalogSearch.Text.Trim();
            int? categoryId = null;
            if (_cmbCatalogCategory.SelectedIndex > 0 && _cmbCatalogCategory.SelectedIndex - 1 < _categories.Count)
                categoryId = _categories[_cmbCatalogCategory.SelectedIndex - 1].Id;
            string? itemType = _cmbCatalogType.SelectedIndex == 1 ? "service" : _cmbCatalogType.SelectedIndex == 2 ? "part" : null;
            string? sortBy = _cmbCatalogSort.SelectedIndex == 1 ? "name_asc"
                : _cmbCatalogSort.SelectedIndex == 2 ? "price_asc"
                : _cmbCatalogSort.SelectedIndex == 3 ? "price_desc"
                : _cmbCatalogSort.SelectedIndex == 4 ? "rating_desc"
                : null;

            var itemsTask = _catalogService.GetCatalog(search: search, categoryId: categoryId, itemType: itemType, sortBy: sortBy);
            var categoriesTask = _catalogService.GetCategories();
            await Task.WhenAll(new Task[] { itemsTask, categoriesTask });
            if (IsDisposed)
                return;
            _catalog = itemsTask.Result;
            _categories = categoriesTask.Result;

            int selectedCategory = _cmbCatalogCategory.SelectedIndex;
            _cmbCatalogCategory.Items.Clear();
            _cmbCatalogCategory.Items.Add("Все категории");
            foreach (var category in _categories)
                _cmbCatalogCategory.Items.Add(category.Name);
            _cmbCatalogCategory.SelectedIndex = Math.Min(Math.Max(selectedCategory, 0), _cmbCatalogCategory.Items.Count - 1);

            _gridCatalog.Rows.Clear();
            foreach (var item in _catalog)
            {
                int photos = item.Photos.Count;
                int index = _gridCatalog.Rows.Add(
                    item.Id,
                    AdminUi.ItemTypeTitle(item.ItemType),
                    item.Name,
                    item.CategoryName,
                    AdminUi.FormatMoney(item.Price),
                    string.IsNullOrWhiteSpace(item.LeadTime) ? "—" : item.LeadTime,
                    AdminUi.IsService(item.ItemType) ? "—" : (item.StockQty ?? 0).ToString(),
                    photos == 0 ? "нет" : photos.ToString());
                _gridCatalog.Rows[index].Tag = item;
            }
            SetSectionCount("catalog", _catalog.Count);
            AdminUi.SetStatus(_infoCatalog, $"Позиций: {_catalog.Count}");
            UpdateCatalogDetails();
            UpdateCatalogButtons();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                AdminUi.SetStatus(_infoCatalog, "Ошибка: " + ex.Message, true);
        }
        finally
        {
            _suppressFilter = false;
            _loadingCatalog = false;
            if (!IsDisposed)
                SetBusy(false);
        }
    }

    private void UpdateCatalogButtons()
    {
        var item = _gridCatalog.CurrentRow?.Tag as CatalogItem;
        _btnCatalogAdd.Enabled = !_busy;
        _btnCatalogEdit.Enabled = !_busy && item != null;
        _btnCatalogPhotos.Enabled = !_busy && item != null;
        _btnCatalogStock.Enabled = !_busy && item != null && !AdminUi.IsService(item.ItemType);
        _btnCatalogDelete.Enabled = !_busy && item != null;
        _btnCatalogRefresh.Enabled = !_busy;
    }

    private void UpdateCatalogDetails()
    {
        var item = _gridCatalog.CurrentRow?.Tag as CatalogItem;
        if (item == null)
        {
            _lblCatalogDetails.Text = "Выберите позицию в таблице";
            return;
        }
        string description = string.IsNullOrWhiteSpace(item.Description) ? "описание не заполнено" : item.Description;
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(item.CompatibleModels))
            parts.Add("Совместимость: " + item.CompatibleModels);
        parts.Add(description);
        _lblCatalogDetails.Text = string.Join("  ·  ", parts);
    }

    private async Task AddCatalogItemAsync()
    {
        if (_busy)
            return;
        if (_categories.Count == 0)
        {
            try
            {
                _categories = await _catalogService.GetCategories();
            }
            catch (Exception ex)
            {
                AdminUi.SetStatus(_infoCatalog, "Ошибка: " + ex.Message, true);
                return;
            }
        }
        if (_categories.Count == 0)
        {
            AdminUi.SetStatus(_infoCatalog, "Сначала создайте категорию", true);
            return;
        }
        using var dialog = new CatalogItemEditForm(_catalogService, _categories, null);
        if (dialog.ShowDialog(this) != DialogResult.OK || IsDisposed)
            return;
        await LoadCatalogAsync();
        AdminUi.SetStatus(_infoCatalog, "Позиция создана");
    }

    private async Task EditCatalogItemAsync()
    {
        var item = _gridCatalog.CurrentRow?.Tag as CatalogItem;
        if (item == null || _busy)
            return;
        if (_categories.Count == 0)
        {
            try
            {
                _categories = await _catalogService.GetCategories();
            }
            catch (Exception ex)
            {
                AdminUi.SetStatus(_infoCatalog, "Ошибка: " + ex.Message, true);
                return;
            }
        }
        using var dialog = new CatalogItemEditForm(_catalogService, _categories, item);
        if (dialog.ShowDialog(this) != DialogResult.OK || IsDisposed)
            return;
        await LoadCatalogAsync();
        AdminUi.SetStatus(_infoCatalog, "Позиция изменена");
    }

    private void OpenPhotos()
    {
        var item = _gridCatalog.CurrentRow?.Tag as CatalogItem;
        if (item == null)
            return;
        using var dialog = new PhotosDialog(_catalogService, item);
        dialog.ShowDialog(this);
        if (!IsDisposed)
            _ = LoadCatalogAsync();
    }

    private async Task ChangeStockAsync()
    {
        var item = _gridCatalog.CurrentRow?.Tag as CatalogItem;
        if (item == null || _busy)
            return;
        using var dialog = new IntPromptForm($"Остаток: {item.Name}", "Количество на складе, шт.", item.StockQty ?? 0, 0, 100000);
        if (dialog.ShowDialog(this) != DialogResult.OK || IsDisposed)
            return;
        SetBusy(true);
        AdminUi.SetStatus(_infoCatalog, "Сохранение...");
        try
        {
            await _catalogService.UpdateItemStock(item.Id, dialog.Value);
            if (IsDisposed)
                return;
            await LoadCatalogAsync();
            AdminUi.SetStatus(_infoCatalog, $"Остаток обновлён: {dialog.Value} шт.");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AdminUi.SetStatus(_infoCatalog, "Ошибка: " + ex.Message, true);
                SetBusy(false);
            }
        }
    }

    private async Task DeleteCatalogItemAsync()
    {
        var item = _gridCatalog.CurrentRow?.Tag as CatalogItem;
        if (item == null || _busy)
            return;
        if (MessageBox.Show(this, $"Удалить позицию «{item.Name}»? Фото и отзывы также будут удалены.", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        SetBusy(true);
        AdminUi.SetStatus(_infoCatalog, "Удаление...");
        try
        {
            await _catalogService.DeleteCatalogItem(item.Id);
            if (IsDisposed)
                return;
            await LoadCatalogAsync();
            AdminUi.SetStatus(_infoCatalog, $"Позиция «{item.Name}» удалена");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AdminUi.SetStatus(_infoCatalog, "Ошибка: " + ex.Message, true);
                SetBusy(false);
            }
        }
    }

    private async Task LoadStatusesAsync()
    {
        if (_loadingStatuses)
            return;
        _loadingStatuses = true;
        SetBusy(true);
        AdminUi.SetStatus(_infoStatuses, "Загрузка...");
        try
        {
            var statusesTask = _orderService.GetStatuses();
            var ordersTask = _orderService.GetOrders();
            await Task.WhenAll(new Task[] { statusesTask, ordersTask });
            if (IsDisposed)
                return;
            _statuses = statusesTask.Result;
            _statusOrders = ordersTask.Result;
            SetSectionCount("statuses", _statuses.Count);
            ApplyStatusesFilter();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                AdminUi.SetStatus(_infoStatuses, "Ошибка: " + ex.Message, true);
        }
        finally
        {
            _loadingStatuses = false;
            if (!IsDisposed)
                SetBusy(false);
        }
    }

    private void ApplyStatusesFilter()
    {
        string queryText = _txtStatusSearch.Text.Trim();
        IEnumerable<Status> query = _statuses;
        if (queryText.Length > 0)
            query = query.Where(s => (s.Name ?? "").Contains(queryText, StringComparison.OrdinalIgnoreCase));
        query = _cmbStatusSort.SelectedIndex == 1
            ? query.OrderBy(s => s.Name)
            : query.OrderBy(s => s.SortOrder).ThenBy(s => s.Id);

        _gridStatuses.Rows.Clear();
        int count = 0;
        foreach (var status in query)
        {
            int ordersCount = _statusOrders.Count(o => o.StatusId == status.Id);
            int index = _gridStatuses.Rows.Add(status.Id, status.Name, status.SortOrder, ordersCount);
            _gridStatuses.Rows[index].Tag = status;
            count++;
        }
        AdminUi.SetStatus(_infoStatuses, count == _statuses.Count ? $"Статусов: {count}" : $"Показано: {count} из {_statuses.Count}");
        UpdateStatusesButtons();
    }

    private void UpdateStatusesButtons()
    {
        var status = _gridStatuses.CurrentRow?.Tag as Status;
        _btnStatusAdd.Enabled = !_busy;
        _btnStatusEdit.Enabled = !_busy && status != null;
        _btnStatusDelete.Enabled = !_busy && status != null;
        _btnStatusesRefresh.Enabled = !_busy;
    }

    private async Task AddStatusAsync()
    {
        if (_busy)
            return;
        using var dialog = new StatusEditForm(_orderService, null);
        if (dialog.ShowDialog(this) != DialogResult.OK || IsDisposed)
            return;
        await LoadStatusesAsync();
        AdminUi.SetStatus(_infoStatuses, "Статус создан");
    }

    private async Task EditStatusAsync()
    {
        var status = _gridStatuses.CurrentRow?.Tag as Status;
        if (status == null || _busy)
            return;
        using var dialog = new StatusEditForm(_orderService, status);
        if (dialog.ShowDialog(this) != DialogResult.OK || IsDisposed)
            return;
        await LoadStatusesAsync();
        AdminUi.SetStatus(_infoStatuses, "Статус изменён");
    }

    private async Task DeleteStatusAsync()
    {
        var status = _gridStatuses.CurrentRow?.Tag as Status;
        if (status == null || _busy)
            return;
        if (MessageBox.Show(this, $"Удалить статус «{status.Name}»?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        SetBusy(true);
        AdminUi.SetStatus(_infoStatuses, "Удаление...");
        try
        {
            await _orderService.DeleteStatus(status.Id);
            if (IsDisposed)
                return;
            await LoadStatusesAsync();
            AdminUi.SetStatus(_infoStatuses, $"Статус «{status.Name}» удалён");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AdminUi.SetStatus(_infoStatuses, "Ошибка: " + ex.Message, true);
                SetBusy(false);
            }
        }
    }

    private async Task LoadOrdersAsync()
    {
        if (_loadingOrders)
            return;
        _loadingOrders = true;
        SetBusy(true);
        AdminUi.SetStatus(_infoOrders, "Загрузка...");
        _suppressFilter = true;
        try
        {
            string? search = string.IsNullOrWhiteSpace(_txtOrdersSearch.Text) ? null : _txtOrdersSearch.Text.Trim();
            int? statusId = null;
            if (_cmbOrdersStatus.SelectedIndex > 0 && _cmbOrdersStatus.SelectedIndex - 1 < _statuses.Count)
                statusId = _statuses[_cmbOrdersStatus.SelectedIndex - 1].Id;
            string? sortBy = _cmbOrdersSort.SelectedIndex == 1 ? "date_asc"
                : _cmbOrdersSort.SelectedIndex == 2 ? "cost_desc"
                : _cmbOrdersSort.SelectedIndex == 3 ? "cost_asc"
                : "date_desc";

            var ordersTask = _orderService.GetOrders(statusId: statusId, search: search, sortBy: sortBy);
            var statusesTask = _orderService.GetStatuses();
            await Task.WhenAll(new Task[] { ordersTask, statusesTask });
            if (IsDisposed)
                return;
            _orders = ordersTask.Result;
            _statuses = statusesTask.Result;

            int selectedStatus = _cmbOrdersStatus.SelectedIndex;
            _cmbOrdersStatus.Items.Clear();
            _cmbOrdersStatus.Items.Add("Все статусы");
            foreach (var status in _statuses)
                _cmbOrdersStatus.Items.Add(status.Name);
            _cmbOrdersStatus.SelectedIndex = Math.Min(Math.Max(selectedStatus, 0), _cmbOrdersStatus.Items.Count - 1);

            _gridOrders.Rows.Clear();
            foreach (var order in _orders)
            {
                string device = (order.DeviceType + " " + order.DeviceModel).Trim();
                string master = string.IsNullOrWhiteSpace(order.MasterName) ? "не назначен" : order.MasterName;
                int index = _gridOrders.Rows.Add(
                    order.OrderNumber,
                    order.ClientName,
                    device,
                    order.StatusName,
                    master,
                    AdminUi.FormatMoney(order.TotalCost),
                    AdminUi.FormatDateTime(order.CreatedAt));
                _gridOrders.Rows[index].Tag = order;
            }
            SetSectionCount("orders", _orders.Count);
            AdminUi.SetStatus(_infoOrders, $"Заявок: {_orders.Count}");
            UpdateOrdersDetails();
            UpdateOrdersButtons();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                AdminUi.SetStatus(_infoOrders, "Ошибка: " + ex.Message, true);
        }
        finally
        {
            _suppressFilter = false;
            _loadingOrders = false;
            if (!IsDisposed)
                SetBusy(false);
        }
    }

    private void UpdateOrdersButtons()
    {
        var order = _gridOrders.CurrentRow?.Tag as Order;
        _btnOrderOpen.Enabled = !_busy && order != null;
        _btnOrderDelete.Enabled = !_busy && order != null;
        _btnOrdersRefresh.Enabled = !_busy;
    }

    private void UpdateOrdersDetails()
    {
        var order = _gridOrders.CurrentRow?.Tag as Order;
        if (order == null)
        {
            _lblOrderDetails.Text = "Выберите заявку в таблице";
            return;
        }
        string malfunction = string.IsNullOrWhiteSpace(order.Malfunction) ? "не указана" : order.Malfunction;
        _lblOrderDetails.Text = $"Неисправность: {malfunction}" + Environment.NewLine +
                                "Двойной щелчок или кнопка «Открыть» — состав, статус и мастер";
    }

    private void OpenOrder()
    {
        var order = _gridOrders.CurrentRow?.Tag as Order;
        if (order == null)
            return;
        using var dialog = new OrderEditForm(order.Id, _orderService, _catalogService, _roleService);
        dialog.ShowDialog(this);
        if (!IsDisposed)
            _ = LoadOrdersAsync();
    }

    private async Task OpenAddOrderAsync()
    {
        if (_busy)
            return;
        using var dialog = new AdminOrderCreateForm(_authService, _deviceService, _orderService);
        if (dialog.ShowDialog(this) == DialogResult.OK && !IsDisposed)
        {
            await LoadOrdersAsync();
            AdminUi.SetStatus(_infoOrders, "Заявка создана");
        }
    }

    private async Task DeleteOrderAsync()
    {
        var order = _gridOrders.CurrentRow?.Tag as Order;
        if (order == null || _busy)
            return;
        if (MessageBox.Show(this, $"Удалить заявку {order.OrderNumber}? Действие нельзя отменить.", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        SetBusy(true);
        AdminUi.SetStatus(_infoOrders, "Удаление...");
        try
        {
            await _orderService.DeleteOrder(order.Id);
            if (IsDisposed)
                return;
            await LoadOrdersAsync();
            AdminUi.SetStatus(_infoOrders, $"Заявка {order.OrderNumber} удалена");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                AdminUi.SetStatus(_infoOrders, "Ошибка: " + ex.Message, true);
                SetBusy(false);
            }
        }
    }
}
