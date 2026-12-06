using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace WinFeatureLab.Services;

public class UpdateCheckResult
{
    public bool Success { get; set; }
    public bool IsUpdateAvailable { get; set; }
    public string CurrentVersion { get; set; } = "1.0.0";
    public string LatestVersion { get; set; } = "1.0.0";
    public string ReleaseUrl { get; set; } = "https://github.com/edizdar/WinFeatureLab/releases/latest";
    public string ReleaseNotes { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
}

public static class UpdateService
{
    public const string RepoOwner = "edizdar";
    public const string RepoName = "WinFeatureLab";
    public const string ReleasesPageUrl = $"https://github.com/{RepoOwner}/{RepoName}/releases/latest";
    private const string ApiLatestUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(8)
    };

    static UpdateService()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd($"WinFeatureLab/{GetCurrentVersion()}");
        Http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public static string GetCurrentVersion()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver == null) return "1.0.0";
        return $"{ver.Major}.{ver.Minor}.{ver.Build}";
    }

    public static async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        var currentStr = GetCurrentVersion();
        var result = new UpdateCheckResult
        {
            CurrentVersion = currentStr,
            LatestVersion = currentStr,
            ReleaseUrl = ReleasesPageUrl
        };

        try
        {
            using var response = await Http.GetAsync(ApiLatestUrl, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                result.Success = false;
                result.ErrorMessage = $"HTTP {(int)response.StatusCode}";
                return result;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var tag = root.TryGetProperty("tag_name", out var tagProp) ? (tagProp.GetString() ?? "") : "";
            var cleanTag = tag.TrimStart('v', 'V').Trim();
            var htmlUrl = root.TryGetProperty("html_url", out var urlProp) ? (urlProp.GetString() ?? ReleasesPageUrl) : ReleasesPageUrl;
            var body = root.TryGetProperty("body", out var bodyProp) ? (bodyProp.GetString() ?? "") : "";

            result.Success = true;
            result.LatestVersion = string.IsNullOrWhiteSpace(cleanTag) ? currentStr : cleanTag;
            result.ReleaseUrl = htmlUrl;
            result.ReleaseNotes = body.Length > 450 ? body[..450] + "..." : body;

            if (Version.TryParse(cleanTag, out var latestVer) &&
                Version.TryParse(currentStr, out var currentVer))
            {
                result.IsUpdateAvailable = latestVer > currentVer;
            }
        }
        catch (Exception ex)
        {
            // Gracefully handle offline / DNS / timeout without crashing
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }
}
