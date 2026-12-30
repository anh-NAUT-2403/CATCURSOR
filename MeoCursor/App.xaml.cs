using System.Threading;
using System.Diagnostics;
using System.IO;
using System.Windows;
using MeoCursor.Services;

namespace MeoCursor;

public partial class App : Application
{
    private async void App_Startup(object sender, StartupEventArgs e)
    {
        if (e.Args is ["--updated", var id, var pid] && Guid.TryParseExact(id, "N", out _)
            && int.TryParse(pid, out int parentId))
        {
            if (!EventWaitHandle.TryOpenExisting(@"Local\MeoCursor.Ready." + id, out var ready))
            {
                Shutdown();
                return;
            }
            using (ready)
            {
                new MainWindow().Show();
                ready.Set();
            }
            try
            {
                using var parent = Process.GetProcessById(parentId);
                await Task.Run(() => parent.WaitForExit(10000));
            }
            catch (ArgumentException) { }
            // The overlay may belong to a separate login instance.
            if (EventWaitHandle.TryOpenExisting(@"Local\MeoCursor.Refresh", out var refresh))
            {
                using (refresh) refresh.Set();
                for (int i = 0; i < 40 && Mutex.TryOpenExisting(@"Local\MeoCursor.Cat", out var old); i++)
                {
                    old.Dispose();
                    await Task.Delay(100);
                }
            }
            if (CursorService.Selected is string selected) ShowCat(selected);
            try { File.Delete(Environment.ProcessPath + "." + id + ".previous"); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return;
        }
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
        var refresh = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MeoCursor.Refresh");
        var listener = ThreadPool.RegisterWaitForSingleObject(refresh,
            (_, _) => overlay.Dispatcher.InvokeAsync(overlay.Close), null, Timeout.Infinite, true);
        overlay.Closed += (_, _) =>
        {
            listener.Unregister(null);
            refresh.Dispose();
            instance.Dispose();
        };
        overlay.Show();
    }
}
