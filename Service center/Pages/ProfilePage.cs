using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Service_center.Client.Models;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Pages;

public class ProfilePage : PageBase
{
    private readonly SessionContext _session;
    private readonly AuthService _authService;
    private readonly CatalogService _catalogService;
    private readonly OrderService _orderService;
    private readonly DeviceService _deviceService;
    private readonly RoleService _roleService;

    private RoundedPanel _hero = null!;
    private RoundedPanel _cardUser = null!;
    private RoundedPanel _cardPass = null!;
    private RoundedPanel _cardRole = null!;
    private AvatarBox _avatar = null!;
    private Label _lblFullName = null!;
    private Label _lblRoleBadge = null!;
    private Label _lblSubtitle = null!;
    private InputBox _txtNick = null!;
    private RoundedButton _btnSaveNick = null!;
    private Label _lblAccountInfo = null!;
    private Label _lblOldLabel = null!;
    private Label _lblNewLabel = null!;
    private Label _lblConfirmLabel = null!;
    private InputBox _txtOldPassword = null!;
    private InputBox _txtNewPassword = null!;
    private InputBox _txtConfirmPassword = null!;
    private RoundedButton _btnChangePassword = null!;
    private Label _lblPasswordStatus = null!;
    private Panel _statsPanel = null!;
    private Label _lblSpecTitle = null!;
    private FlowLayoutPanel _specFlow = null!;
    private Label _lblFeatures = null!;
    private Label _lblRoleNote = null!;

    public ProfilePage(SessionContext session, AuthService authService, CatalogService catalogService, OrderService orderService, DeviceService deviceService, RoleService roleService)
    {
        _session = session;
        _authService = authService;
        _catalogService = catalogService;
        _orderService = orderService;
        _deviceService = deviceService;
        _roleService = roleService;
        InitializeComponents();
        ApplyUser();
    }

    private void InitializeComponents()
    {
        BackColor = UiTheme.Background;
        DoubleBuffered = true;
        AutoScroll = true;

        _hero = new RoundedPanel { CornerRadius = 18, FillColor = Color.White };
        _avatar = new AvatarBox { Location = new Point(26, 28), Size = new Size(72, 72) };
        _lblFullName = new Label { Font = UiTheme.Bold(17F), ForeColor = UiTheme.Text, BackColor = Color.White, AutoSize = true, Location = new Point(118, 32) };
        _lblRoleBadge = new Label { Font = UiTheme.Bold(8.5F), ForeColor = UiTheme.Primary, BackColor = UiTheme.PrimarySoft, AutoSize = true, Padding = new Padding(10, 5, 10, 5), Location = new Point(300, 38) };
        _lblSubtitle = new Label { Font = UiTheme.Regular(9.5F), ForeColor = UiTheme.Muted, BackColor = Color.White, AutoSize = true, Location = new Point(118, 82) };
        _hero.Controls.Add(_avatar);
        _hero.Controls.Add(_lblFullName);
        _hero.Controls.Add(_lblRoleBadge);
        _hero.Controls.Add(_lblSubtitle);

        _cardUser = new RoundedPanel { CornerRadius = 18, FillColor = Color.White };
        _cardUser.Controls.Add(CreateTitle("Личные данные", 20));
        _cardUser.Controls.Add(new Label { Text = "Основная информация об аккаунте", Font = UiTheme.Regular(9F), ForeColor = UiTheme.Muted, BackColor = Color.White, AutoSize = true, Location = new Point(24, 50) });
        _cardUser.Controls.Add(new Label { Text = "Ник (отображаемое имя)", Font = UiTheme.Bold(8.75F), ForeColor = UiTheme.Muted, BackColor = Color.White, AutoSize = true, Location = new Point(24, 84) });
        _txtNick = new InputBox { Location = new Point(24, 106), Size = new Size(360, 42), PlaceholderText = "Введите отображаемое имя" };
        _btnSaveNick = new RoundedButton { Text = "Сохранить", Size = new Size(126, 42), CornerRadius = 11, Font = UiTheme.Bold(9.5F), Location = new Point(396, 106) };
        _btnSaveNick.Click += BtnSaveNick_Click;
        _lblAccountInfo = new Label { Font = UiTheme.Regular(9F), ForeColor = UiTheme.Muted, BackColor = Color.White, AutoSize = true, Location = new Point(24, 156) };
        _cardUser.Controls.Add(_txtNick);
        _cardUser.Controls.Add(_btnSaveNick);
        _cardUser.Controls.Add(_lblAccountInfo);

        _cardPass = new RoundedPanel { CornerRadius = 18, FillColor = Color.White };
        _cardPass.Controls.Add(CreateTitle("Смена пароля", 20));
        _cardPass.Controls.Add(new Label { Text = "Новый пароль не должен совпадать с текущим", Font = UiTheme.Regular(9F), ForeColor = UiTheme.Muted, BackColor = Color.White, AutoSize = true, Location = new Point(24, 50) });

        _lblOldLabel = CreateFieldLabel("Текущий пароль");
        _lblNewLabel = CreateFieldLabel("Новый пароль");
        _lblConfirmLabel = CreateFieldLabel("Повторите пароль");
        _txtOldPassword = new InputBox { Size = new Size(180, 42), PlaceholderText = "Введите пароль", UseSystemPasswordChar = true, Location = new Point(24, 114) };
        _txtNewPassword = new InputBox { Size = new Size(180, 42), PlaceholderText = "Введите пароль", UseSystemPasswordChar = true, Location = new Point(216, 114) };
        _txtConfirmPassword = new InputBox { Size = new Size(180, 42), PlaceholderText = "Повторите пароль", UseSystemPasswordChar = true, Location = new Point(408, 114) };

        _btnChangePassword = new RoundedButton { Text = "Изменить пароль", Size = new Size(192, 42), CornerRadius = 11, Font = UiTheme.Bold(9.5F), Location = new Point(24, 176) };
        _btnChangePassword.Click += BtnChangePassword_Click;
        _lblPasswordStatus = new Label { Font = UiTheme.Regular(9F), ForeColor = UiTheme.Muted, BackColor = Color.White, Size = new Size(560, 44), Location = new Point(24, 228) };

        _cardPass.Controls.Add(_lblOldLabel);
        _cardPass.Controls.Add(_txtOldPassword);
        _cardPass.Controls.Add(_lblNewLabel);
        _cardPass.Controls.Add(_txtNewPassword);
        _cardPass.Controls.Add(_lblConfirmLabel);
        _cardPass.Controls.Add(_txtConfirmPassword);
        _cardPass.Controls.Add(_btnChangePassword);
        _cardPass.Controls.Add(_lblPasswordStatus);

        _cardRole = new RoundedPanel { CornerRadius = 18, FillColor = Color.White };
        _cardRole.Controls.Add(CreateTitle("Возможности роли", 20));
        _statsPanel = new Panel { Location = new Point(24, 56), Size = new Size(302, 150), BackColor = Color.White };
        _lblSpecTitle = new Label { Text = "Специализации", Font = UiTheme.Bold(8.75F), ForeColor = UiTheme.Muted, BackColor = Color.White, AutoSize = true, Location = new Point(24, 220), Visible = false };
        _specFlow = new FlowLayoutPanel { Location = new Point(24, 242), Size = new Size(302, 36), BackColor = Color.White, WrapContents = false, AutoScroll = false, Visible = false };
        _cardRole.Controls.Add(new Label { Text = "Что доступно", Font = UiTheme.Bold(8.75F), ForeColor = UiTheme.Muted, BackColor = Color.White, AutoSize = true, Location = new Point(24, 280) });
        _lblFeatures = new Label { Font = UiTheme.Regular(9.25F), ForeColor = UiTheme.Text, BackColor = Color.White, Size = new Size(302, 150), Location = new Point(24, 304) };
        _lblRoleNote = new Label { Text = "Права определяются ролью пользователя на сервере.", Font = UiTheme.Regular(8.25F), ForeColor = UiTheme.Muted2, BackColor = Color.White, Size = new Size(302, 30), Location = new Point(24, 452) };
        _cardRole.Controls.Add(_statsPanel);
        _cardRole.Controls.Add(_lblSpecTitle);
        _cardRole.Controls.Add(_specFlow);
        _cardRole.Controls.Add(_lblFeatures);
        _cardRole.Controls.Add(_lblRoleNote);

        Controls.Add(_hero);
        Controls.Add(_cardUser);
        Controls.Add(_cardPass);
        Controls.Add(_cardRole);

        Resize += (s, e) => LayoutContent();
    }

    private Label CreateTitle(string text, int y)
    {
        return new Label
        {
            Text = text,
            Font = UiTheme.Bold(12F),
            ForeColor = UiTheme.Text,
            BackColor = Color.White,
            AutoSize = true,
            Location = new Point(24, y)
        };
    }

    private Label CreateFieldLabel(string text)
    {
        return new Label
        {
            Text = text,
            Font = UiTheme.Bold(8.75F),
            ForeColor = UiTheme.Muted,
            BackColor = Color.White,
            AutoSize = true
        };
    }

    private void LayoutContent()
    {
        int width = Math.Max(760, ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
        int leftWidth = Math.Max(430, width - 368);
        int rightWidth = width - leftWidth - 18;
        if (rightWidth < 300)
        {
            rightWidth = 300;
            leftWidth = width - rightWidth - 18;
        }

        _hero.SetBounds(0, 0, width, 150);
        _cardUser.SetBounds(0, 166, leftWidth, 196);
        _cardPass.SetBounds(0, 378, leftWidth, 280);
        _cardRole.SetBounds(leftWidth + 18, 166, rightWidth, 492);

        _txtNick.Width = Math.Max(120, leftWidth - 24 - 10 - _btnSaveNick.Width - 24);
        _btnSaveNick.Left = _txtNick.Right + 10;

        int fieldWidth = Math.Max(92, (leftWidth - 48 - 24) / 3);
        int x1 = 24;
        int x2 = x1 + fieldWidth + 12;
        int x3 = x2 + fieldWidth + 12;
        _lblOldLabel.Location = new Point(x1, 88);
        _lblNewLabel.Location = new Point(x2, 88);
        _lblConfirmLabel.Location = new Point(x3, 88);
        _txtOldPassword.SetBounds(x1, 112, fieldWidth, 42);
        _txtNewPassword.SetBounds(x2, 112, fieldWidth, 42);
        _txtConfirmPassword.SetBounds(x3, 112, Math.Max(80, leftWidth - 24 - x3), 42);

        int innerRight = rightWidth - 48;
        _statsPanel.Width = innerRight;
        _lblSpecTitle.Location = new Point(24, 220);
        _specFlow.Width = innerRight;
        _lblFeatures.Width = innerRight;
        _lblRoleNote.Width = innerRight;
    }

    public override void OnActivated()
    {
        LayoutContent();
        ApplyUser();
        _ = LoadStatsAsync();
    }

    private void ApplyUser()
    {
        var user = _session.CurrentUser;
        if (user == null)
            return;

        string full = string.IsNullOrWhiteSpace(user.FullName) ? user.Login : user.FullName;
        _avatar.Initials = UiTheme.Initials(full);
        _avatar.CircleColor = UiTheme.RoleColor(user.Role);
        _lblFullName.Text = full;
        _lblRoleBadge.Text = UiTheme.RoleTitle(user.Role);
        _lblRoleBadge.ForeColor = UiTheme.RoleColor(user.Role);
        _lblRoleBadge.BackColor = UiTheme.RoleSoft(user.Role);
        int nameWidth = TextRenderer.MeasureText(full, _lblFullName.Font).Width;
        _lblRoleBadge.Left = 118 + nameWidth + 14;
        _lblRoleBadge.Top = 38;

        var parts = new List<string> { "@" + user.Login };
        if (!string.IsNullOrWhiteSpace(user.Email))
            parts.Add(user.Email);
        if (!string.IsNullOrWhiteSpace(user.Phone))
            parts.Add(user.Phone);
        _lblSubtitle.Text = string.Join("  •  ", parts);

        _txtNick.Text = user.FullName;
        _lblAccountInfo.Text = $"Логин: {user.Login}     Email: {user.Email}";
        _lblFeatures.Text = FeaturesForRole(user.Role);
        _lblSpecTitle.Visible = false;
        _specFlow.Visible = false;
    }

    private static string FeaturesForRole(string? role)
    {
        if (role == "admin")
            return "•  Управление каталогом и фото\n\n•  Управление мастерами и специализациями\n\n•  Управление статусами заявок\n\n•  Управление всеми заявками";
        if (role == "master")
            return "•  Просмотр всех заявок клиентов\n\n•  Смена статусов заявок\n\n•  Добавление услуг и запчастей";
        return "•  Каталог услуг и запчастей\n\n•  Оформление заявок на ремонт\n\n•  Мои устройства и заявки\n\n•  Отзывы и оценки";
    }

    private async Task LoadStatsAsync()
    {
        var user = _session.CurrentUser;
        if (user == null)
            return;

        try
        {
            if (user.Role == "admin")
            {
                var catalogTask = _catalogService.GetCatalog();
                var usersTask = _authService.GetUsers();
                var ordersTask = _orderService.GetOrders();
                var mastersTask = _roleService.GetMasters();
                await Task.WhenAll(new Task[] { catalogTask, usersTask, ordersTask, mastersTask });
                SetStats(new[]
                {
                    (catalogTask.Result.Count.ToString(), "Позиций каталога"),
                    (usersTask.Result.Count.ToString(), "Пользователей"),
                    (ordersTask.Result.Count.ToString(), "Заявок"),
                    (mastersTask.Result.Count.ToString(), "Мастера")
                });
            }
            else if (user.Role == "master")
            {
                var allTask = _orderService.GetOrders();
                var specsTask = _roleService.GetMasterSpecializations(user.Id);
                await Task.WhenAll(new Task[] { allTask, specsTask });
                int mine = 0;
                foreach (var order in allTask.Result)
                {
                    if (order.MasterId == user.Id)
                        mine++;
                }
                SetStats(new[]
                {
                    (mine.ToString(), "Назначено заявок"),
                    (allTask.Result.Count.ToString(), "Всего заявок")
                });
                SetSpecs(specsTask.Result);
            }
            else
            {
                var ordersTask = _orderService.GetMyOrders(user.Id);
                var devicesTask = _deviceService.GetDevices();
                await Task.WhenAll(new Task[] { ordersTask, devicesTask });
                int reviewsCount = 0;
                try
                {
                    var reviews = await _catalogService.GetUserReviews(user.Id);
                    reviewsCount = reviews.Count;
                }
                catch (Exception)
                {
                }
                SetStats(new[]
                {
                    (ordersTask.Result.Count.ToString(), "Мои заявки"),
                    (devicesTask.Result.Count.ToString(), "Мои устройства"),
                    (reviewsCount.ToString(), "Мои отзывы")
                });
            }
        }
        catch (Exception)
        {
        }
    }

    private void SetStats((string Number, string Label)[] stats)
    {
        while (_statsPanel.Controls.Count > 0)
        {
            var control = _statsPanel.Controls[0];
            _statsPanel.Controls.RemoveAt(0);
            control.Dispose();
        }

        int gap = 10;
        int width = _statsPanel.Width;
        if (stats.Length >= 4)
        {
            int tileW = (width - gap) / 2;
            for (int i = 0; i < stats.Length; i++)
                _statsPanel.Controls.Add(CreateStatTile(stats[i], (i % 2) * (tileW + gap), (i / 2) * 76, tileW, 66, 16F, 8F));
        }
        else
        {
            int tileW = (width - gap * (stats.Length - 1)) / stats.Length;
            for (int i = 0; i < stats.Length; i++)
                _statsPanel.Controls.Add(CreateStatTile(stats[i], i * (tileW + gap), 0, tileW, 92, 19F, 8F));
        }
    }

    private RoundedPanel CreateStatTile((string Number, string Label) stat, int x, int y, int w, int h, float numSize, float labelSize)
    {
        var tile = new RoundedPanel
        {
            Location = new Point(x, y),
            Size = new Size(w, h),
            CornerRadius = 13,
            FillColor = Color.FromArgb(247, 249, 252),
            BorderColor = Color.FromArgb(237, 241, 247),
            BorderWidth = 1,
            BackColor = Color.White
        };
        var lblNum = new Label
        {
            Text = stat.Number,
            Font = UiTheme.Bold(numSize),
            ForeColor = UiTheme.Text,
            BackColor = Color.FromArgb(247, 249, 252),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 8),
            Size = new Size(w - 1, 32)
        };
        var lblText = new Label
        {
            Text = stat.Label,
            Font = UiTheme.Regular(labelSize),
            ForeColor = UiTheme.Muted,
            BackColor = Color.FromArgb(247, 249, 252),
            TextAlign = ContentAlignment.TopCenter,
            Location = new Point(2, 40),
            Size = new Size(w - 5, h - 42)
        };
        tile.Controls.Add(lblNum);
        tile.Controls.Add(lblText);
        return tile;
    }

    private void SetSpecs(List<Specialization> items)
    {
        while (_specFlow.Controls.Count > 0)
        {
            var control = _specFlow.Controls[0];
            _specFlow.Controls.RemoveAt(0);
            control.Dispose();
        }
        _lblSpecTitle.Visible = true;
        _specFlow.Visible = true;
        if (items.Count == 0)
        {
            _specFlow.Controls.Add(new Label
            {
                Text = "Специализации не назначены",
                Font = UiTheme.Regular(9F),
                ForeColor = UiTheme.Muted,
                BackColor = Color.White,
                AutoSize = true
            });
            return;
        }
        string role = _session.CurrentUser?.Role ?? "master";
        foreach (var spec in items)
        {
            var chip = new RoundedPanel
            {
                Height = 30,
                CornerRadius = 15,
                FillColor = UiTheme.RoleSoft(role),
                BorderWidth = 0,
                Margin = new Padding(0, 0, 8, 0),
                BackColor = Color.White
            };
            var lbl = new Label
            {
                Text = spec.Name,
                Font = UiTheme.Bold(8.25F),
                ForeColor = UiTheme.RoleColor(role),
                BackColor = UiTheme.RoleSoft(role),
                AutoSize = true,
                Location = new Point(12, 7)
            };
            chip.Controls.Add(lbl);
            chip.Width = lbl.PreferredWidth + 24;
            _specFlow.Controls.Add(chip);
        }
    }

    private async void BtnSaveNick_Click(object? sender, EventArgs e)
    {
        string nick = _txtNick.Text.Trim();
        if (nick.Length == 0)
        {
            MessageBox.Show("Ник не может быть пустым", "Профиль", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (_session.CurrentUser != null && nick == _session.CurrentUser.FullName)
        {
            MessageBox.Show("Ник не изменился", "Профиль", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        _btnSaveNick.Enabled = false;
        try
        {
            string updated = await _authService.ChangeName(nick);
            _txtNick.Text = updated;
            ApplyUser();
            MessageBox.Show("Ник изменён", "Профиль", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось изменить ник: " + ex.Message, "Профиль", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed)
                _btnSaveNick.Enabled = true;
        }
    }

    private async void BtnChangePassword_Click(object? sender, EventArgs e)
    {
        string oldPassword = _txtOldPassword.Text;
        string newPassword = _txtNewPassword.Text;
        string confirm = _txtConfirmPassword.Text;
        _lblPasswordStatus.ForeColor = UiTheme.Danger;

        if (oldPassword.Length == 0 || newPassword.Length == 0 || confirm.Length == 0)
        {
            _lblPasswordStatus.Text = "Заполните все поля";
            return;
        }
        if (newPassword != confirm)
        {
            _lblPasswordStatus.Text = "Новый пароль и подтверждение не совпадают";
            return;
        }
        if (newPassword == oldPassword)
        {
            _lblPasswordStatus.Text = "Новый пароль не должен совпадать с текущим";
            return;
        }

        _lblPasswordStatus.Text = "";
        _btnChangePassword.Enabled = false;
        try
        {
            await _authService.ChangePassword(oldPassword, newPassword);
            _txtOldPassword.Text = "";
            _txtNewPassword.Text = "";
            _txtConfirmPassword.Text = "";
            _lblPasswordStatus.ForeColor = UiTheme.Success;
            _lblPasswordStatus.Text = "Пароль изменён. Сессия обновлена.";
        }
        catch (Exception ex)
        {
            _lblPasswordStatus.ForeColor = UiTheme.Danger;
            _lblPasswordStatus.Text = ex.Message;
        }
        finally
        {
            if (!IsDisposed)
                _btnChangePassword.Enabled = true;
        }
    }
}