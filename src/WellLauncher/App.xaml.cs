using System.Windows;

namespace WellLauncher;

public partial class App : Application
{
    private readonly Mutex _session = new(false, @"Local\Wellway.WellLauncher");

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            if (!_session.WaitOne(0))
            {
                MessageBox.Show("Well Launcher 已在运行。", "Well Launcher");
                Shutdown();
                return;
            }
        }
        catch (AbandonedMutexException) { }
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _session.Dispose();
        base.OnExit(e);
    }
}
