using System;
using System.Windows;

namespace DpiProfileSwitch
{
    internal static class Program
    {
        [STAThread]
        internal static void Main()
        {
            Application application = new Application();
            application.Run(new MainWindow());
        }
    }
}
