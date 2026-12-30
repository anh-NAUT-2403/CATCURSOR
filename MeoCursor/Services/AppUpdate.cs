using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace MeoCursor.Services;

internal record AppUpdate(Version Version, Uri Url, long Size, string Digest)
{
    private const string Repo = "anh-NAUT-2403/CATCURSOR";
    private static readonly HttpClient Client = new();
    internal static readonly Version Current = Version.Parse(typeof(AppUpdate).Assembly.GetName().Version!.ToString(3));
    private static string Executable => Environment.ProcessPath!;

    static AppUpdate() => Client.DefaultRequestHeaders.UserAgent.ParseAdd($"MeoCursor/{Current}");

    internal static async Task<AppUpdate?> Check(CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        using var response = await Client.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest", timeout.Token);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
        var root = json.RootElement;
        string? tag = root.GetProperty("tag_name").GetString();
        if (!Version.TryParse(tag?.TrimStart('v'), out var latest) || tag != $"v{latest}")
            throw new InvalidDataException("Số phiên bản không hợp lệ.");
        if (latest <= Current) return null;

        bool installed = File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));
        var assets = root.GetProperty("assets").EnumerateArray().ToArray();
        foreach (string name in installed ? new[] { "MeoCursor-Light.exe", "MeoCursor.exe" } : new[] { "MeoCursor.exe" })
        {
            var asset = assets.FirstOrDefault(a => a.GetProperty("name").GetString() == name);
            if (asset.ValueKind == JsonValueKind.Undefined) continue;
            var url = new Uri($"https://github.com/{Repo}/releases/download/{tag}/{name}");
            long size = asset.GetProperty("size").GetInt64();
            var digest = asset.GetProperty("digest").GetString();
            if (asset.GetProperty("browser_download_url").GetString() == url.AbsoluteUri
                && size is > 0 and < 250_000_000 && digest?.Length == 71 && digest.StartsWith("sha256:"))
                return new(latest, url, size, digest[7..]);
        }
        throw new InvalidDataException("Bản phát hành chưa có tệp cập nhật hợp lệ.");
    }

    internal async Task Install(IProgress<int> progress, CancellationToken token)
    {
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "MeoCursor.runtimeconfig.json")))
            throw new InvalidDataException("Hãy mở bản đã đóng gói để cập nhật.");
        string temp = Executable + "." + Guid.NewGuid().ToString("N") + ".download";
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromMinutes(10));
            await Download(temp, progress, timeout.Token);
            token.ThrowIfCancellationRequested();
            if (FileVersionInfo.GetVersionInfo(temp).FileVersion != $"{Version}.0")
                throw new InvalidDataException("Phiên bản tệp không khớp.");
            await Replace(temp);
        }
        finally { File.Delete(temp); }
    }

    private async Task Download(string path, IProgress<int> progress, CancellationToken token)
    {
        using var response = await Client.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage?.RequestUri?.Scheme != "https") throw new InvalidDataException("Kết nối không hợp lệ.");
        await using var input = await response.Content.ReadAsStreamAsync(token);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[65536];
        long total = 0;
        int last = -1;
        int count;
        while ((count = await input.ReadAsync(buffer, token).ConfigureAwait(false)) != 0)
        {
            total += count;
            if (total > Size) throw new InvalidDataException("Tệp tải về vượt kích thước dự kiến.");
            hash.AppendData(buffer, 0, count);
            await output.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
            int percent = (int)(100 * total / Size);
            if (percent != last) progress.Report(last = percent);
        }
        if (total != Size || !Digest.Equals(Convert.ToHexString(hash.GetHashAndReset()), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Tệp tải về không khớp mã kiểm tra SHA-256.");
    }

    private static async Task Replace(string temp)
    {
        string id = Guid.NewGuid().ToString("N");
        string backup = Executable + "." + id + ".previous";
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\MeoCursor.Ready." + id);
        File.Move(Executable, backup);
        bool moved = false;
        try
        {
            File.Move(temp, Executable);
            moved = true;
            using var next = Process.Start(new ProcessStartInfo(Executable)
            {
                UseShellExecute = false,
                ArgumentList = { "--updated", id, Environment.ProcessId.ToString() }
            }) ?? throw new IOException("Không thể mở bản mới.");
            if (!await Task.Run(() =>
            {
                for (int i = 0; i < 120; i++)
                {
                    if (ready.WaitOne(250)) return true;
                    if (next.HasExited) break;
                }
                return false;
            }))
                throw new IOException("Bản mới chưa khởi động được.");
        }
        catch
        {
            if (moved) File.Move(Executable, temp);
            File.Move(backup, Executable);
            throw;
        }
    }
}
