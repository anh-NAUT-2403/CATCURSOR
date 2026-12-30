using System.Threading;
using System.Windows;
using MeoCursor.Services;

namespace MeoCursor;

public partial class App : Application
{
    private void App_Startup(object sender, StartupEventArgs e)
    {
        if (e.Args.Contains("--startup"))
        {
            try
            {
                if (CursorService.Selected is string cat && CursorService.AutoStart)
                {
                    CursorService.Apply(cat, true);
                    ShowCat(cat);
                    if (Windows.Count > 0)
                        return;
                }
                Shutdown();
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "MeoCursor");
            }
        }
        new MainWindow().Show();
    }

    internal static void ShowCat(string cat)
    {
        // A second settings window can update the existing cat through the saved selection.
        var instance = new Mutex(false, @"Local\MeoCursor.Cat", out bool created);
        if (!created)
        {
            instance.Dispose();
            return;
        }

        var overlay = new CatOverlay(cat);
        overlay.Closed += (_, _) => instance.Dispose();
        overlay.Show();
    }
}
