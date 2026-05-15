using System.Net;
using System.Text.Json;
using McpPlayer.Server.Models;

namespace McpPlayer.Server.Services;

public class YouTubeAdapter
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<YouTubeAdapter> _logger;

    public YouTubeAdapter(HttpClient http, IConfiguration config, ILogger<YouTubeAdapter> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
        _http.BaseAddress = new Uri("https://www.googleapis.com");
    }

    public async Task<ResolvedTrack?> SearchTrack(Track track, CancellationToken ct = default)
    {
        var apiKey = _config["YouTube:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("No YouTube API key configured");
            return null;
        }

        var query = string.IsNullOrEmpty(track.Artist)
            ? track.Title
            : $"{track.Title} {track.Artist}";

        try
        {
            var url = $"/youtube/v3/search?part=snippet&type=video&videoCategoryId=10&maxResults=5&q={Uri.EscapeDataString(query)}&key={apiKey}";
            var response = await _http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadFromJsonAsync<JsonElement>(ct);

            if (json.TryGetProperty("items", out var items) && items.GetArrayLength() > 0)
            {
                var first = items[0];
                var videoId = first.GetProperty("id").GetProperty("videoId").GetString()!;
                var snippet = first.GetProperty("snippet");
                var title = WebUtility.HtmlDecode(snippet.GetProperty("title").GetString() ?? track.Title);
                var channel = WebUtility.HtmlDecode(snippet.GetProperty("channelTitle").GetString() ?? track.Artist ?? "Unknown");

                var confidence = CalculateConfidence(track, title, channel);

                return new ResolvedTrack(videoId, CleanTitle(title), channel, TrackSource.YouTube, confidence);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "YouTube search failed for: {Query}", query);
        }

        return null;
    }

    internal static double CalculateConfidence(Track original, string resolvedTitle, string channel)
    {
        var titleLower = resolvedTitle.ToLowerInvariant();
        var originalLower = original.Title.ToLowerInvariant();

        var titleMatch = titleLower.Contains(originalLower) ? 0.6 : 0.3;
        var artistMatch = !string.IsNullOrEmpty(original.Artist) &&
                          channel.Contains(original.Artist, StringComparison.OrdinalIgnoreCase) ? 0.3 : 0.1;

        // Penalise live/cover/remix unless that's what was asked
        if (titleLower.Contains("live") && !originalLower.Contains("live")) titleMatch -= 0.1;
        if (titleLower.Contains("cover") && !originalLower.Contains("cover")) titleMatch -= 0.15;
        if (titleLower.Contains("remix") && !originalLower.Contains("remix")) titleMatch -= 0.1;

        return Math.Max(0.1, titleMatch + artistMatch);
    }

    /// <summary>
    /// Clean common YouTube title noise like "(Official Video)" etc.
    /// </summary>
    internal static string CleanTitle(string title)
    {
        var cleaned = title;
        string[] noise = ["(Official Video)", "(Official Music Video)", "(Official Audio)",
            "(Audio)", "(Lyrics)", "(Lyric Video)", "[Official Video]", "[Official Music Video]",
            "[Official Audio]", "(HD)", "(HQ)", "(Official)", "[Official]"];

        foreach (var n in noise)
            cleaned = cleaned.Replace(n, "", StringComparison.OrdinalIgnoreCase);

        return cleaned.Trim();
    }
}
