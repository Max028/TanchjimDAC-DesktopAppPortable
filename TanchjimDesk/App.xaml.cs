using System.Windows;
using TanchjimDesk.Shell;

namespace TanchjimDesk;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new MainWindow();
        // Started by "Start with Windows": only the notification-area icon, the window opens from there.
        if (e.Args.Contains(WindowsStartup.TrayArgument, StringComparer.OrdinalIgnoreCase)) window.StartInTray();
        else window.Show();
    }
}
