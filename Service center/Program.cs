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

        var serverUrl = SessionStore.LoadServerUrl() ?? ApiConfig.DefaultServerUrl;
        if (ApiConfig.PingAsync(serverUrl).GetAwaiter().GetResult())
        {
            ApiConfig.ApplyServerUrl(serverUrl);
        }
        else
        {
            using var dialog = new ServerUrlDialog(serverUrl);
            if (dialog.ShowDialog() != DialogResult.OK)
                return;
        }

        var session = new SessionContext();
        var api = new ApiClient();
        var authService = new AuthService(api, session);
        authService.TryRestoreSessionAsync().GetAwaiter().GetResult();
        var deviceService = new DeviceService(api);
        var catalogService = new CatalogService(api);
        var orderService = new OrderService(api);
        var roleService = new RoleService(api);

        Application.Run(new MainForm(api, session, authService, deviceService, catalogService, orderService, roleService));
    }
}