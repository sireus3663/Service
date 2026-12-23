using System;
using System.Drawing;
using System.Windows.Forms;
using Service_center.Client.Services;
using Service_center.Client.Ui;

namespace Service_center.Client.Forms;

public class AuthDialog : Form
{
    private readonly AuthService _authService;
    private RoundedButton _btnTabLogin = null!;
    private RoundedButton _btnTabRegister = null!;
    private Label _lblLogin = null!;
    private Label _lblPassword = null!;
    private Label _lblEmail = null!;
    private Label _lblFullName = null!;
    private Label _lblPhone = null!;
    private InputBox _txtLogin = null!;
    private InputBox _txtPassword = null!;
    private InputBox _txtEmail = null!;
    private InputBox _txtFullName = null!;
    private InputBox _txtPhone = null!;
    private RoundedButton _btnSubmit = null!;
    private RoundedButton _btnRegister = null!;
    private Label _lblError = null!;
    private Label _btnGuest = null!;

    public AuthDialog(AuthService authService, bool startWithRegister = false)
    {
        _authService = authService;
        InitializeComponents();
        SetMode(startWithRegister);
    }

    private void InitializeComponents()
    {
        Text = "Вход в аккаунт — Сервисный центр";
        ClientSize = new Size(462, 450);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;

        var lblTitle = new Label
        {
            Text = "Вход в аккаунт",
            Font = UiTheme.Bold(16F),
            ForeColor = UiTheme.Text,
            Location = new Point(32, 26),
            AutoSize = true
        };

        var lblHint = new Label
        {
            Text = "Войдите, чтобы открыть профиль, мои заявки и устройства.",
            Font = UiTheme.Regular(9.25F),
            ForeColor = UiTheme.Muted,
            Location = new Point(32, 62),
            Size = new Size(398, 34)
        };

        var close = new Label
        {
            Text = "×",
            Font = UiTheme.Regular(16F),
            ForeColor = UiTheme.Muted2,
            Location = new Point(412, 22),
            AutoSize = true,
            Cursor = Cursors.Hand
        };
        close.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var pnlTabs = new RoundedPanel
        {
            Location = new Point(32, 104),
            Size = new Size(398, 44),
            CornerRadius = 12,
            FillColor = Color.FromArgb(242, 244, 248),
            BorderWidth = 0
        };

        _btnTabLogin = new RoundedButton
        {
            Text = "Вход",
            Location = new Point(4, 4),
            Size = new Size(194, 36),
            CornerRadius = 10
        };
        _btnTabLogin.Click += (s, e) => SetMode(false);

        _btnTabRegister = new RoundedButton
        {
            Text = "Регистрация",
            Location = new Point(200, 4),
            Size = new Size(194, 36),
            CornerRadius = 10,
            FillColor = Color.FromArgb(242, 244, 248),
            ButtonTextColor = UiTheme.Muted
        };
        _btnTabRegister.Click += (s, e) => SetMode(true);

        pnlTabs.Controls.Add(_btnTabLogin);
        pnlTabs.Controls.Add(_btnTabRegister);

        _lblLogin = CreateLabel("Логин");
        _txtLogin = CreateInput("Введите логин");
        _lblEmail = CreateLabel("Email");
        _txtEmail = CreateInput("Введите email");
        _lblPassword = CreateLabel("Пароль");
        _txtPassword = CreateInput("Введите пароль", true);
        _lblFullName = CreateLabel("Имя (ФИО)");
        _txtFullName = CreateInput("Введите имя");
        _lblPhone = CreateLabel("Телефон");
        _txtPhone = CreateInput("Необязательно");

        _btnSubmit = new RoundedButton
        {
            Text = "Войти",
            Size = new Size(398, 44),
            CornerRadius = 11,
            Font = UiTheme.Bold(10.5F)
        };
        _btnSubmit.Click += BtnSubmit_Click;

        _btnRegister = new RoundedButton
        {
            Text = "Создать аккаунт",
            Size = new Size(398, 44),
            CornerRadius = 11,
            Font = UiTheme.Regular(10F),
            FillColor = Color.White,
            BorderColor = UiTheme.Border,
            BorderWidth = 1,
            ButtonTextColor = UiTheme.Text,
            Visible = false
        };
        _btnRegister.Click += BtnRegister_Click;

        _lblError = new Label
        {
            Size = new Size(398, 22),
            Font = UiTheme.Regular(8.75F),
            ForeColor = UiTheme.Danger
        };

        _btnGuest = new Label
        {
            Text = "Продолжить как гость",
            Font = UiTheme.Bold(9.5F),
            ForeColor = UiTheme.Primary,
            Size = new Size(398, 22),
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor = Cursors.Hand
        };
        _btnGuest.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.Add(lblTitle);
        Controls.Add(lblHint);
        Controls.Add(close);
        Controls.Add(pnlTabs);
        Controls.Add(_lblLogin);
        Controls.Add(_txtLogin);
        Controls.Add(_lblEmail);
        Controls.Add(_txtEmail);
        Controls.Add(_lblPassword);
        Controls.Add(_txtPassword);
        Controls.Add(_lblFullName);
        Controls.Add(_txtFullName);
        Controls.Add(_lblPhone);
        Controls.Add(_txtPhone);
        Controls.Add(_btnSubmit);
        Controls.Add(_btnRegister);
        Controls.Add(_lblError);
        Controls.Add(_btnGuest);
    }

    private Label CreateLabel(string text)
    {
        return new Label
        {
            Text = text,
            Font = UiTheme.Bold(9F),
            ForeColor = UiTheme.Muted,
            AutoSize = true
        };
    }

    private InputBox CreateInput(string placeholder, bool password = false)
    {
        return new InputBox
        {
            Size = new Size(398, 42),
            PlaceholderText = placeholder,
            UseSystemPasswordChar = password
        };
    }

    private void SetMode(bool register)
    {
        ClientSize = new Size(462, register ? 690 : 446);
        Color tabBack = Color.FromArgb(242, 244, 248);

        _btnTabLogin.FillColor = register ? tabBack : UiTheme.Primary;
        _btnTabLogin.ButtonTextColor = register ? UiTheme.Muted : Color.White;
        _btnTabLogin.Font = register ? UiTheme.Regular(9.5F) : UiTheme.Bold(9.5F);

        _btnTabRegister.FillColor = register ? UiTheme.Primary : tabBack;
        _btnTabRegister.ButtonTextColor = register ? Color.White : UiTheme.Muted;
        _btnTabRegister.Font = register ? UiTheme.Bold(9.5F) : UiTheme.Regular(9.5F);

        _lblEmail.Visible = register;
        _txtEmail.Visible = register;
        _lblFullName.Visible = register;
        _txtFullName.Visible = register;
        _lblPhone.Visible = register;
        _txtPhone.Visible = register;

        int y = 166;
        PlaceField(_lblLogin, _txtLogin, ref y, 32);

        if (register)
            PlaceField(_lblEmail, _txtEmail, ref y, 32);

        PlaceField(_lblPassword, _txtPassword, ref y, 32);

        if (register)
        {
            PlaceField(_lblFullName, _txtFullName, ref y, 32);
            PlaceField(_lblPhone, _txtPhone, ref y, 32);
        }

        _lblError.Location = new Point(32, y);
        y += 30;

        _btnSubmit.Visible = !register;
        _btnRegister.Visible = register;
        _btnSubmit.Location = new Point(32, y);
        _btnRegister.Location = new Point(32, y);
        y += 56;

        _btnGuest.Location = new Point(32, y);

        _btnSubmit.Text = "Войти";
        _btnRegister.Text = "Создать аккаунт";
        AcceptButton = register ? _btnRegister : _btnSubmit;
        _lblError.Text = "";
    }

    private static void PlaceField(Label label, InputBox input, ref int y, int x)
    {
        label.Location = new Point(x, y);
        input.Location = new Point(x, y + 22);
        y += 78;
    }

    private async void BtnSubmit_Click(object? sender, EventArgs e)
    {
        string login = _txtLogin.Text.Trim();
        string password = _txtPassword.Text;
        if (login.Length == 0 || password.Length == 0)
        {
            ShowError("Введите логин и пароль");
            return;
        }
        _lblError.Text = "";
        SetEnabled(false);
        try
        {
            var result = await _authService.Login(login, password);
            if (result == null)
            {
                ShowError("Нет ответа от сервера");
                return;
            }
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            if (!IsDisposed)
                SetEnabled(true);
        }
    }

    private async void BtnRegister_Click(object? sender, EventArgs e)
    {
        string login = _txtLogin.Text.Trim();
        string email = _txtEmail.Text.Trim();
        string password = _txtPassword.Text;
        string fullName = _txtFullName.Text.Trim();
        string phone = _txtPhone.Text.Trim();
        if (login.Length == 0 || email.Length == 0 || password.Length == 0 || fullName.Length == 0)
        {
            ShowError("Заполните логин, email, пароль и имя");
            return;
        }
        _lblError.Text = "";
        SetEnabled(false);
        try
        {
            var result = await _authService.Register(login, email, password, fullName, phone);
            if (result == null)
            {
                ShowError("Нет ответа от сервера");
                return;
            }
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            if (!IsDisposed)
                SetEnabled(true);
        }
    }

    private void SetEnabled(bool enabled)
    {
        _btnSubmit.Enabled = enabled;
        _btnRegister.Enabled = enabled;
        _btnTabLogin.Enabled = enabled;
        _btnTabRegister.Enabled = enabled;
    }

    private void ShowError(string text)
    {
        _lblError.Text = text;
    }
}