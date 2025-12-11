using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Headers;

namespace App;

public class GitHubReleaseInfo
{
    public string tag_name { get; set; } = "";
    public GitHubAsset[] assets { get; set; } = Array.Empty<GitHubAsset>();
}

public class GitHubAsset
{
    public string name { get; set; } = "";
    public string browser_download_url { get; set; } = "";
}

public static class UpdateService
{
    private static readonly HttpClient http = new HttpClient();

    public static async Task<GitHubReleaseInfo?> GetLatestRelease(string owner, string repo, string? token = null)
    {
        var url = $"https://api.github.com/repos/{owner}/{repo}/releases/latest";
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.UserAgent.Add(new ProductInfoHeaderValue("AutoUpdateSample", "1.0"));
        if (!string.IsNullOrEmpty(token))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var res = await http.SendAsync(req);
        if (!res.IsSuccessStatusCode) return null;
        var json = await res.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<GitHubReleaseInfo>(json);
    }

    public static Version? TryParseVersion(string s)
    {
        try { return new Version(s.TrimStart('v', 'V')); } catch { return null; }
    }

    public static async Task<bool> CheckAndDownloadUpdate(string owner, string repo, Version installedVersion, string downloadDir, string updaterExePath, string? token = null)
    {
        var latest = await GetLatestRelease(owner, repo, token);
        if (latest == null) return false;

        var latestVersion = TryParseVersion(latest.tag_name);
        if (latestVersion == null || latestVersion <= installedVersion) return false;

        var asset = Array.Find(latest.assets, a => a.name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        if (asset == null) return false;

        Directory.CreateDirectory(downloadDir);
        var zipPath = Path.Combine(downloadDir, asset.name);

        using var resp = await http.GetAsync(asset.browser_download_url);
        resp.EnsureSuccessStatusCode();
        await using (var fs = File.Create(zipPath))
            await resp.Content.CopyToAsync(fs);

        var appExe = Process.GetCurrentProcess().MainModule?.FileName ?? "";
        var appDir = Path.GetDirectoryName(appExe) ?? AppContext.BaseDirectory;

        var psi = new ProcessStartInfo
        {
            FileName = updaterExePath,
            Arguments = $"--zip \"{zipPath}\" --target \"{appDir}\" --launch \"{appExe}\"",
            UseShellExecute = false
        };

        Process.Start(psi);
        return true;
    }
}

public class Program
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("App v" + typeof(Program).Assembly.GetName().Version);
        var installedVersion = new Version(typeof(Program).Assembly.GetName().Version!.ToString());
        var tempDir = Path.Combine(Path.GetTempPath(), "AutoUpdateSample", "updates");

        var updaterExe = Path.Combine(AppContext.BaseDirectory, "Updater", "Updater" + (OperatingSystem.IsWindows() ? ".exe" : ""));

        // Configure seu owner/repo do GitHub Releases
        var owner = "<owner>"; // TODO: editar
        var repo = "<repo>";   // TODO: editar

        _ = await UpdateService.CheckAndDownloadUpdate(owner, repo, installedVersion, tempDir, updaterExe);

        Console.WriteLine("App running. Press Ctrl+C to exit.");
        await Task.Delay(TimeSpan.FromMinutes(10));
    }
}
