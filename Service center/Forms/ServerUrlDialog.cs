using System;
using System.Drawing;
using System.Windows.Forms;
using Service_center.Client.Services;

namespace Service_center.Client.Forms;

public class ServerUrlDialog : Form
{
    private readonly TextBox _txtUrl;
    private readonly Button _btnConnect;
    private readonly Label _lblError;

    public string ServerUrl { get; private set; } = string.Empty;

    public ServerUrlDialog(string initialUrl)
    {
        Text = "Адрес сервера";
        ClientSize = new Size(420, 170);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lblTitle = new Label
        {
            Text = "Введите адрес сервера:",
            Location = new Point(20, 20),
            AutoSize = true
        };

        _txtUrl = new TextBox
        {
            Text = initialUrl,
            Location = new Point(20, 48),
            Size = new Size(380, 24)
        };

        _btnConnect = new Button
        {
            Text = "Подключиться",
            Location = new Point(280, 90),
            Size = new Size(120, 30)
        };
        _btnConnect.Click += BtnConnect_Click;

        _lblError = new Label
        {
            Text = string.Empty,
            ForeColor = Color.Firebrick,
            Location = new Point(20, 90),
            Size = new Size(250, 45)
        };

        AcceptButton = _btnConnect;
        Controls.Add(lblTitle);
        Controls.Add(_txtUrl);
        Controls.Add(_btnConnect);
        Controls.Add(_lblError);
    }

    private async void BtnConnect_Click(object? sender, EventArgs e)
    {
        var url = ApiConfig.Normalize(_txtUrl.Text);
        if (string.IsNullOrEmpty(url))
        {
            _lblError.Text = "Введите адрес сервера";
            return;
        }

        _btnConnect.Enabled = false;
        _txtUrl.Enabled = false;
        _lblError.Text = "Проверка сервера...";

        var ok = await ApiConfig.PingAsync(url);
        if (ok)
        {
            ApiConfig.ApplyServerUrl(url);
            SessionStore.SaveServerUrl(ApiConfig.ServerUrl);
            ServerUrl = ApiConfig.ServerUrl;
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        _lblError.Text = "Не удалось подключиться к серверу";
        _btnConnect.Enabled = true;
        _txtUrl.Enabled = true;
    }
}
