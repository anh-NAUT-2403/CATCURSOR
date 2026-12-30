using System.Windows;
using System.IO;
using MeoCursor.Services;

namespace MeoCursor;

public partial class MainWindow : Window
{
    private readonly CancellationTokenSource lifetime = new();
    private bool checking;
    private bool installing;

    private async void Update_Click(object sender, RoutedEventArgs e) => await CheckUpdate(true);

    private async Task CheckUpdate(bool manual)
    {
        if (checking) return;
        checking = true;
        UpdateButton.IsEnabled = false;
        if (manual) Status.Text = "Đang kiểm tra phiên bản mới…";
        try
        {
            var update = await AppUpdate.Check(lifetime.Token);
            if (!IsVisible) return;
            if (update == null)
            {
                if (manual) Status.Text = $"Bạn đang dùng bản mới nhất (v{AppUpdate.Current}).";
                return;
            }
            Status.Text = $"Đã có v{update.Version}.";
            if (MessageBox.Show(this, $"Cập nhật lên v{update.Version} ({update.Size / 1048576d:F1} MB) ngay? Mèo và cài đặt của bạn sẽ được giữ lại. Ứng dụng sẽ tự mở lại.",
                "Cập nhật MeoCursor", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes) return;

            installing = true;
            IsEnabled = false;
            UpdateProgress.Visibility = Visibility.Visible;
            UpdateProgress.Value = 0;
            UpdateProgress.BringIntoView();
            Status.Text = "Đang tải… 0%";
            await update.Install(new Progress<int>(n =>
            {
                if (!installing) return;
                UpdateProgress.Value = n;
                Status.Text = n == 100 ? "Đang kiểm tra và mở bản mới…" : $"Đang tải… {n}%";
            }), lifetime.Token);
            installing = false;
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            if (manual || installing)
                Status.Text = ex is InvalidDataException ? ex.Message :
                    installing ? "Cập nhật thất bại. Kiểm tra mạng và quyền ghi thư mục ứng dụng." :
                    "Không thể kiểm tra cập nhật. Vui lòng thử lại sau.";
        }
        finally
        {
            checking = installing = false;
            IsEnabled = UpdateButton.IsEnabled = true;
            UpdateProgress.Visibility = Visibility.Collapsed;
        }
    }

    public MainWindow()
    {
        InitializeComponent();
        VersionLabel.Text = $"MeoCursor v{AppUpdate.Current}";
        ContentRendered += async (_, _) => await CheckUpdate(false);
        Closing += (_, e) => e.Cancel = installing;
        Closed += (_, _) => lifetime.Cancel();
        RainbowView.Source = RainbowCatVisual.CreatePreview();
        string? selected = null;
        try
        {
            selected = CursorService.Selected;
            AutoStart.IsChecked = selected == null || CursorService.AutoStart;
        }
        catch (System.Security.SecurityException)
        {
            Status.Text = "Windows đang chặn quyền đọc cài đặt con trỏ.";
        }
        White.IsChecked = selected is null or "white";
        Orange.IsChecked = selected == "orange";
        Gray.IsChecked = selected == "gray";
        Rainbow.IsChecked = selected == "rainbow";
    }

    private void ChooseCat(object sender, RoutedEventArgs e)
    {
        if (sender != White) White.IsChecked = false;
        if (sender != Orange) Orange.IsChecked = false;
        if (sender != Gray) Gray.IsChecked = false;
        if (sender != Rainbow) Rainbow.IsChecked = false;

        ApplyButton.IsEnabled = White.IsChecked == true || Orange.IsChecked == true
            || Gray.IsChecked == true || Rainbow.IsChecked == true;
        Status.Text = ApplyButton.IsEnabled ? "" : "Chọn một bé mèo để áp dụng.";
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string cat = Rainbow.IsChecked == true ? "rainbow"
                : White.IsChecked == true ? "white"
                : Orange.IsChecked == true ? "orange" : "gray";
            CursorService.Apply(cat, AutoStart.IsChecked == true);
            App.ShowCat(cat);
            Status.Text = "Di chuyển để mèo đuổi theo. Dừng lại để mèo nằm vờn hoặc chạy quanh len.";
        }
        catch (Exception ex)
        {
            Status.Text = "Lỗi khi áp dụng: " + ex.Message;
        }
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            CursorService.Restore();
            White.IsChecked = Orange.IsChecked = Gray.IsChecked = Rainbow.IsChecked = false;
            ApplyButton.IsEnabled = false;
            AutoStart.IsChecked = false;
            Status.Text = "Đã khôi phục con trỏ Windows và tắt tự khởi động.";
        }
        catch (Exception ex)
        {
            Status.Text = "Lỗi khi khôi phục: " + ex.Message;
        }
    }
}
