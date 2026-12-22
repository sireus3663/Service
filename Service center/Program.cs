using System;
using System.Windows.Forms;
using Service_center.Client.Forms;
using Service_center.Client.Services;

namespace Service_center.Client;


internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var session = new SessionContext();
        var api = new ApiClient();
        var authService = new AuthService(api, session);
        var deviceService = new DeviceService(api);
        var catalogService = new CatalogService(api);
        var orderService = new OrderService(api);

        while (true)
        {
            using var loginForm = new LoginForm(authService);
            if (loginForm.ShowDialog() != DialogResult.OK)
                break;

            using var mainForm = new MainForm(api, session, authService, deviceService, catalogService, orderService);
            Application.Run(mainForm);
            if (!mainForm.LogoutRequested)
                break;
        }
    }
}