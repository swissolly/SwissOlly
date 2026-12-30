using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace SwissOlly.Core.Models;

public enum UpdateCheckOutcome
{
    UpToDate,
    NewerAvailable,
    Failed,
}

/// <summary>What "Check for updates" found. <see cref="DownloadPageUrl"/> is set only when a newer version exists.</summary>
public sealed record UpdateCheckResult(
    UpdateCheckOutcome Outcome,
    string Message,
    string? LatestVersion = null,
    string? DownloadPageUrl = null);

/// <summary>
/// The "Check for updates" button in Settings. It makes one HTTPS request to GitHub's releases
/// API, only when clicked, and sends nothing about the PC: the request carries the app's name and
/// version as its user agent and nothing else. SwissOlly downloads nothing itself; a newer version
/// is offered as a link to its release page, opened in the browser.
/// </summary>
public static class UpdateCheck
{
    public const string LatestReleaseApiUrl = "https://api.github.com/repos/swissolly/SwissOlly/releases/latest";

    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    /// <summary>The largest answer read from GitHub: 1 MB.</summary>
    public const int MaxResponseBytes = 1024 * 1024;

    public static async Task<UpdateCheckResult> CheckAsync(
        HttpMessageHandler handler,
        string currentVersion,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        // A release answer is a few kilobytes; refuse anything far larger rather than read it all.
        using var client = new HttpClient(handler, disposeHandler: false)
        {
            Timeout = timeout ?? DefaultTimeout,
            MaxResponseContentBufferSize = MaxResponseBytes,
        };
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApiUrl);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("SwissOlly", UserAgentVersion(currentVersion)));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");

        try
        {
            using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return Failed("GitHub lists no release of SwissOlly yet.");
            }

            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
            {
                // Unauthenticated API calls are limited per network address, 60 an hour.
                return Failed("GitHub is limiting requests from this network. Try again in an hour.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return Failed($"GitHub answered with error {(int)response.StatusCode}. Try again later.");
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return Evaluate(currentVersion, json);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failed("GitHub didn't answer in time. Check the connection and try again.");
        }
        catch (HttpRequestException)
        {
            return Failed("Couldn't reach GitHub. Check the connection and try again.");
        }
    }

    /// <summary>
    /// Compares the running version with the release GitHub calls latest (drafts and pre-releases
    /// are never "latest"). The download link is built from the version number, never taken from
    /// the answer, so a tampered answer can't send the browser elsewhere.
    /// </summary>
    public static UpdateCheckResult Evaluate(string currentVersion, string json)
    {
        string? tag;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("tag_name", out var tagElement)
                || tagElement.ValueKind != JsonValueKind.String)
            {
                return Unreadable();
            }

            tag = tagElement.GetString();
        }
        catch (JsonException)
        {
            return Unreadable();
        }

        if (!TryParseVersion(tag, out var latest))
        {
            return Unreadable();
        }

        var latestText = latest.ToString(3);
        var downloadPage = AppVersionInfo.ReleaseNotesUrl(latestText);
        if (!TryParseVersion(currentVersion, out var current))
        {
            return new UpdateCheckResult(UpdateCheckOutcome.NewerAvailable, $"The newest version is {latestText}.", latestText, downloadPage);
        }

        return latest > current
            ? new UpdateCheckResult(UpdateCheckOutcome.NewerAvailable, $"SwissOlly {latestText} is available. You have {current.ToString(3)}.", latestText, downloadPage)
            : new UpdateCheckResult(UpdateCheckOutcome.UpToDate, $"You have the newest version, {current.ToString(3)}.", latestText);
    }

    /// <summary>"v1.2.1", "1.2.1" or "1.2" as a three-part version; a suffix such as "-beta" is ignored.</summary>
    public static bool TryParseVersion(string? text, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        if (trimmed.StartsWith('v') || trimmed.StartsWith('V'))
        {
            trimmed = trimmed[1..];
        }

        var cut = trimmed.IndexOfAny(['-', '+', ' ']);
        if (cut >= 0)
        {
            trimmed = trimmed[..cut];
        }

        if (!Version.TryParse(trimmed, out var parsed))
        {
            return false;
        }

        version = new Version(parsed.Major, parsed.Minor, Math.Max(parsed.Build, 0));
        return true;
    }

    private static string UserAgentVersion(string currentVersion) =>
        TryParseVersion(currentVersion, out var version) ? version.ToString(3) : "unknown";

    private static UpdateCheckResult Failed(string message) => new(UpdateCheckOutcome.Failed, message);

    private static UpdateCheckResult Unreadable() => Failed("GitHub's answer couldn't be read. Try again later.");
}
