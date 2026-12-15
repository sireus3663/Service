using System;
using System.Windows.Forms;

namespace Service_center.Client;


internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Form());
    }
}