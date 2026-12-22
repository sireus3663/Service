using System;
using System.Drawing;
using System.Windows.Forms;
using Service_center.Client.Services;

namespace Service_center.Client.Forms;

public class LoginForm : Form
{
    private readonly AuthService _authService;
    private Label _lblTitle = null!;
    private Label _lblLogin = null!;
    private Label _lblPassword = null!;
    private Label _lblError = null!;
    private TextBox _txtLogin = null!;
    private TextBox _txtPassword = null!;
    private Button _btnLogin = null!;
    private Button _btnRegister = null!;

    public LoginForm(AuthService authService)
    {
        _authService = authService;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        Text = "Вход — Сервисный центр";
        Size = new Size(400, 260);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;

        _lblTitle = new Label
        {
            Text = "Вход в систему",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            Location = new Point(20, 15),
            AutoSize = true
        };

        _lblLogin = new Label
        {
            Text = "Логин:",
            Location = new Point(20, 55),
            AutoSize = true
        };
        _txtLogin = new TextBox
        {
            Location = new Point(100, 51),
            Size = new Size(250, 24)
        };

        _lblPassword = new Label
        {
            Text = "Пароль:",
            Location = new Point(20, 88),
            AutoSize = true
        };
        _txtPassword = new TextBox
        {
            Location = new Point(100, 84),
            Size = new Size(250, 24),
            UseSystemPasswordChar = true
        };

        _btnLogin = new Button
        {
            Text = "Войти",
            Location = new Point(20, 130),
            Size = new Size(160, 32)
        };
        _btnLogin.Click += BtnLogin_Click;

        _btnRegister = new Button
        {
            Text = "Регистрация",
            Location = new Point(190, 130),
            Size = new Size(160, 32)
        };
        _btnRegister.Click += BtnRegister_Click;

        _lblError = new Label
        {
            Location = new Point(20, 178),
            Size = new Size(340, 35),
            ForeColor = Color.DarkRed
        };

        Controls.Add(_lblTitle);
        Controls.Add(_lblLogin);
        Controls.Add(_txtLogin);
        Controls.Add(_lblPassword);
        Controls.Add(_txtPassword);
        Controls.Add(_btnLogin);
        Controls.Add(_btnRegister);
        Controls.Add(_lblError);

        AcceptButton = _btnLogin;
    }

    private async void BtnLogin_Click(object? sender, EventArgs e)
    {
        string login = _txtLogin.Text.Trim();
        string password = _txtPassword.Text;
        if (login.Length == 0 || password.Length == 0)
        {
            ShowError("Введите логин и пароль");
            return;
        }

        _lblError.Text = "";
        _btnLogin.Enabled = false;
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
                _btnLogin.Enabled = true;
        }
    }

    private void BtnRegister_Click(object? sender, EventArgs e)
    {
        using var form = new RegisterForm(_authService);
        if (form.ShowDialog(this) == DialogResult.OK)
            DialogResult = DialogResult.OK;
    }

    private void ShowError(string text)
    {
        _lblError.Text = text;
    }
}