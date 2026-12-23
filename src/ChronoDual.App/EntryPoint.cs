using System;
namespace ChronoDual;
internal static class EntryPoint
{
    [STAThread]
    public static void Main()
    {
#if NET10_0_OR_GREATER
        // Before creating any WPF/WinForms window; net48 uses the manifest instead.
        System.Windows.Forms.Application.SetHighDpiMode(System.Windows.Forms.HighDpiMode.PerMonitorV2);
#endif
        var app=new App();
        app.InitializeComponent();
        app.Run();
    }
}
