using System.Drawing;
using System.Windows.Forms;
using Service_center.Client.Services;

namespace Service_center.Client.Pages;

public class ProfilePage : PageBase
{
    private readonly SessionContext _session;
    private Label _lblTitle = null!;
    private Label _lblLogin = null!;
    private Label _lblFullName = null!;
    private Label _lblEmail = null!;
    private Label _lblPhone = null!;
    private Label _lblRole = null!;
    private Label _lblToken = null!;

    public ProfilePage(SessionContext session)
    {
        _session = session;
        InitializeComponents();
    }

    private void InitializeComponents()
    {
        BackColor = Color.White;

        _lblTitle = new Label
        {
            Text = "Профиль",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            Location = new Point(15, 12),
            AutoSize = true
        };

        _lblLogin = new Label { Location = new Point(15, 60), AutoSize = true };
        _lblFullName = new Label { Location = new Point(15, 95), AutoSize = true };
        _lblEmail = new Label { Location = new Point(15, 130), AutoSize = true };
        _lblPhone = new Label { Location = new Point(15, 165), AutoSize = true };
        _lblRole = new Label { Location = new Point(15, 200), AutoSize = true };
        _lblToken = new Label { Location = new Point(15, 235), AutoSize = true };

        Controls.Add(_lblTitle);
        Controls.Add(_lblLogin);
        Controls.Add(_lblFullName);
        Controls.Add(_lblEmail);
        Controls.Add(_lblPhone);
        Controls.Add(_lblRole);
        Controls.Add(_lblToken);
    }

    public override void OnActivated()
    {
        var user = _session.CurrentUser;
        if (user == null)
        {
            _lblLogin.Text = "Пользователь не авторизован";
            _lblFullName.Text = "";
            _lblEmail.Text = "";
            _lblPhone.Text = "";
            _lblRole.Text = "";
            _lblToken.Text = "";
            return;
        }

        _lblLogin.Text = "Логин: " + user.Login;
        _lblFullName.Text = "Имя: " + user.FullName;
        _lblEmail.Text = "Email: " + user.Email;
        _lblPhone.Text = "Телефон: " + (string.IsNullOrWhiteSpace(user.Phone) ? "-" : user.Phone);
        _lblRole.Text = "Роль: " + user.Role;
        _lblToken.Text = string.IsNullOrEmpty(_session.Token) ? "Токен: нет" : "Токен: получен";
    }
}