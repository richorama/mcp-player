namespace McpPlayer.Server.Models;

public record Track(string Title, string? Artist = null);

public record ResolvedTrack(
    string Id,
    string Title,
    string Artist,
    TrackSource Source,
    double Confidence);

public enum TrackSource
{
    YouTube
}
