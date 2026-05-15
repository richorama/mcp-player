using McpPlayer.Server.Models;

namespace McpPlayer.Server.Services;

public class TrackResolver
{
    private readonly YouTubeAdapter _youtube;
    private readonly ILogger<TrackResolver> _logger;

    public TrackResolver(YouTubeAdapter youtube, ILogger<TrackResolver> logger)
    {
        _youtube = youtube;
        _logger = logger;
    }

    public async Task<ResolvedTrack?> Resolve(string query, CancellationToken ct = default)
    {
        var parsed = ParseQuery(query);
        return await Resolve(parsed, ct);
    }

    public async Task<ResolvedTrack?> Resolve(Track track, CancellationToken ct = default)
    {
        _logger.LogInformation("Resolving track: {Title} by {Artist}", track.Title, track.Artist ?? "(unknown)");

        var result = await _youtube.SearchTrack(track, ct);
        if (result is not null)
        {
            _logger.LogInformation("Resolved via YouTube: {Id} (confidence: {Confidence:F2})", result.Id, result.Confidence);
            return result;
        }

        _logger.LogWarning("YouTube search failed for: {Title}", track.Title);
        return null;
    }

    public async Task<List<ResolvedTrack>> ResolveMany(IEnumerable<Track> tracks, CancellationToken ct = default)
    {
        var results = new List<ResolvedTrack>();
        foreach (var track in tracks)
        {
            var resolved = await Resolve(track, ct);
            if (resolved is not null)
                results.Add(resolved);
        }
        return results;
    }

    internal static Track ParseQuery(string query)
    {
        // Try "Title - Artist" format
        var dashIndex = query.IndexOf(" - ", StringComparison.Ordinal);
        if (dashIndex > 0)
        {
            return new Track(
                query[..dashIndex].Trim(),
                query[(dashIndex + 3)..].Trim());
        }

        // Try "Title by Artist"
        var byIndex = query.IndexOf(" by ", StringComparison.OrdinalIgnoreCase);
        if (byIndex > 0)
        {
            return new Track(
                query[..byIndex].Trim(),
                query[(byIndex + 4)..].Trim());
        }

        return new Track(query.Trim());
    }
}
