using System;
using System.Drawing;
using System.Windows.Forms;
using Service_center.Client.Services;

namespace Service_center.Client.Forms;

public class RegisterForm : Form
{
    private readonly AuthService _authService;
    private Label _lblTitle = null!;
    private Label _lblLogin = null!;
    private Label _lblEmail = null!;
    private Label _lblPassword = null!;
    private Label _lblFullName = null!;
    private Label _lblError = null!;
    private TextBox _txtLogin = null!;
    private TextBox _txtEmail = null!;
    private TextBox _txtPassword = null!;
    private TextBox _txtFullName = null!;
    private Button _btnRegister = null!;
    private Button _btnBack = null!;

    public RegisterForm(AuthService authService)
    {
        _authService = authService;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        Text = "Регистрация — Сервисный центр";
        Size = new Size(440, 330);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;

        _lblTitle = new Label
        {
            Text = "Регистрация",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            Location = new Point(20, 15),
            AutoSize = true
        };

        _lblLogin = new Label { Text = "Логин:", Location = new Point(20, 55), AutoSize = true };
        _txtLogin = new TextBox { Location = new Point(130, 51), Size = new Size(270, 24) };

        _lblEmail = new Label { Text = "Email:", Location = new Point(20, 88), AutoSize = true };
        _txtEmail = new TextBox { Location = new Point(130, 84), Size = new Size(270, 24) };

        _lblPassword = new Label { Text = "Пароль:", Location = new Point(20, 121), AutoSize = true };
        _txtPassword = new TextBox { Location = new Point(130, 117), Size = new Size(270, 24), UseSystemPasswordChar = true };

        _lblFullName = new Label { Text = "Имя:", Location = new Point(20, 154), AutoSize = true };
        _txtFullName = new TextBox { Location = new Point(130, 150), Size = new Size(270, 24) };

        _btnRegister = new Button
        {
            Text = "Зарегистрироваться",
            Location = new Point(20, 195),
            Size = new Size(180, 32)
        };
        _btnRegister.Click += BtnRegister_Click;

        _btnBack = new Button
        {
            Text = "Назад",
            Location = new Point(220, 195),
            Size = new Size(150, 32)
        };
        _btnBack.Click += BtnBack_Click;

        _lblError = new Label
        {
            Location = new Point(20, 240),
            Size = new Size(390, 35),
            ForeColor = Color.DarkRed
        };

        Controls.Add(_lblTitle);
        Controls.Add(_lblLogin);
        Controls.Add(_txtLogin);
        Controls.Add(_lblEmail);
        Controls.Add(_txtEmail);
        Controls.Add(_lblPassword);
        Controls.Add(_txtPassword);
        Controls.Add(_lblFullName);
        Controls.Add(_txtFullName);
        Controls.Add(_btnRegister);
        Controls.Add(_btnBack);
        Controls.Add(_lblError);

        AcceptButton = _btnRegister;
    }

    private async void BtnRegister_Click(object? sender, EventArgs e)
    {
        string login = _txtLogin.Text.Trim();
        string email = _txtEmail.Text.Trim();
        string password = _txtPassword.Text;
        string fullName = _txtFullName.Text.Trim();

        if (login.Length == 0 || email.Length == 0 || password.Length == 0 || fullName.Length == 0)
        {
            _lblError.Text = "Заполните все поля";
            return;
        }

        _lblError.Text = "";
        _btnRegister.Enabled = false;
        try
        {
            var result = await _authService.Register(login, email, password, fullName);
            if (result == null)
            {
                _lblError.Text = "Нет ответа от сервера";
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
                _btnRegister.Enabled = true;
        }
    }

    private void BtnBack_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
    }
}