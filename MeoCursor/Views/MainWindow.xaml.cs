using System.Windows;
using System.Net.Http;
using System.Text.Json;
using System.Diagnostics;
using MeoCursor.Services;

namespace MeoCursor;

public partial class MainWindow : Window
{
    private const string Repo = "anh-NAUT-2403/CATCURSOR";
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(12) };
    private static readonly Version Current = Version.Parse(typeof(MainWindow).Assembly.GetName().Version!.ToString(3));

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        UpdateButton.IsEnabled = false;
        Status.Text = "Đang kiểm tra phiên bản mới…";
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repo}/releases/latest");
            request.Headers.UserAgent.ParseAdd($"MeoCursor/{Current}");
            using var response = await Client.SendAsync(request);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                Status.Text = "Chưa có bản phát hành công khai trên GitHub.";
                return;
            }
            response.EnsureSuccessStatusCode();
            using var data = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var tag = data.RootElement.GetProperty("tag_name").GetString();
            if (!Version.TryParse(tag?.TrimStart('v'), out var latest))
            {
                Status.Text = "Không nhận diện được số phiên bản trên GitHub.";
                return;
            }
            if (latest <= Current)
            {
                Status.Text = $"Bạn đang dùng bản mới nhất (v{Current}).";
                return;
            }
            Status.Text = $"Đã có v{latest}.";
            if (IsVisible && MessageBox.Show(this,
                $"Mở GitHub để tải MeoCursor v{latest}? Chọn Khôi phục và đóng ứng dụng trước khi chạy bộ cài hoặc thay tệp cũ.",
                "Cập nhật MeoCursor", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo($"https://github.com/{Repo}/releases/latest") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException
            or KeyNotFoundException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            Status.Text = "Không thể kiểm tra cập nhật. Hãy kiểm tra mạng và thử lại sau.";
        }
        finally { UpdateButton.IsEnabled = true; }
    }

    public MainWindow()
    {
        InitializeComponent();
        VersionLabel.Text = $"MeoCursor v{Current}";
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
