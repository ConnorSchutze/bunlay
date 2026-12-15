using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bunlay.App.Updates;

/// <summary>A downloadable release.</summary>
/// <param name="Version">The release version.</param>
/// <param name="InstallerUrl">The installer download address.</param>
public sealed record ReleaseInfo(Version Version, string InstallerUrl);

/// <summary>Checks GitHub for a newer release and installs it.</summary>
public static partial class Updater
{
    // A release build is at a tag: height 0 and a clean tree.
    [GeneratedRegex(@"^v(\d+\.\d+\.\d+)-0-g[0-9a-f]+$")]
    private static partial Regex ReleaseVersionPattern();

    /// <summary>The newer release that the last check found, or null.</summary>
    public static ReleaseInfo? FoundRelease { get; private set; }

    /// <summary>When the last check reached GitHub, or null before the
    /// first reached check.</summary>
    public static DateTime? LastCheck { get; private set; }

    /// <summary>Checks GitHub for a release above the current version.
    /// A dev build runs the check but never finds a release.</summary>
    /// <returns>The newer release, or null. A dev build, a current
    /// version, and every failure give null.</returns>
    public static async Task<ReleaseInfo?> CheckAsync()
    {
        Version? current = GetReleaseVersion();
        try
        {
            using HttpClient client = CreateClient(TimeSpan.FromSeconds(10));
            string json = await client.GetStringAsync(
                $"https://api.github.com/repos/{AppInfo.Repository}/releases/latest");
            LastCheck = DateTime.Now;
            ReleaseInfo? latest = ParseRelease(json);
            FoundRelease = latest is not null && current is not null
                && latest.Version > current
                ? latest : null;
            return FoundRelease;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Downloads the installer, starts it, and closes the
    /// application.</summary>
    /// <exception cref="HttpRequestException">The download failed.</exception>
    /// <exception cref="IOException">The file write failed.</exception>
    public static async Task DownloadAndInstallAsync(ReleaseInfo release)
    {
        string path = Path.Combine(
            Path.GetTempPath(), $"BunlaySetup-{release.Version}.exe");
        using (HttpClient client = CreateClient(TimeSpan.FromMinutes(5)))
        await using (Stream download = await client.GetStreamAsync(release.InstallerUrl))
        await using (FileStream file = File.Create(path))
        {
            await download.CopyToAsync(file);
        }
        Process.Start(path, "/VERYSILENT /NORESTART");
        System.Windows.Application.Current.Shutdown();
    }

    /// <summary>Reads the version of this build when it is a release
    /// build.</summary>
    /// <returns>The version, or null for a dev build.</returns>
    private static Version? GetReleaseVersion()
    {
        string? informational = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        if (informational is null)
        {
            return null;
        }
        Match match = ReleaseVersionPattern().Match(informational);
        return match.Success ? Version.Parse(match.Groups[1].Value) : null;
    }

    /// <summary>Reads the version and the installer address from the GitHub
    /// answer.</summary>
    /// <returns>The release, or null when the answer has no exe asset.</returns>
    private static ReleaseInfo? ParseRelease(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        string? tag = root.GetProperty("tag_name").GetString();
        if (tag is null || !tag.StartsWith('v')
            || !Version.TryParse(tag.AsSpan(1), out Version? version))
        {
            return null;
        }
        foreach (JsonElement asset in root.GetProperty("assets").EnumerateArray())
        {
            string? url = asset.GetProperty("browser_download_url").GetString();
            if (url?.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) == true)
            {
                return new ReleaseInfo(version, url);
            }
        }
        return null;
    }

    /// <summary>Builds a client with the agent header that GitHub
    /// requires.</summary>
    /// <returns>The client.</returns>
    private static HttpClient CreateClient(TimeSpan timeout)
    {
        HttpClient client = new() { Timeout = timeout };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.Name);
        return client;
    }
}
