using System.Net;
using System.Windows;

namespace DoomsLauncher
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            ServicePointManager.DefaultConnectionLimit = 128;
            base.OnStartup(e);
        }
    }
}
