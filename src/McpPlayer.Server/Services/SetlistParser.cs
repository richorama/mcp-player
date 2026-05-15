using System.Text.RegularExpressions;
using McpPlayer.Server.Models;

namespace McpPlayer.Server.Services;

public partial class SetlistParser
{
    public List<Track> Parse(string setlist)
    {
        var tracks = new List<Track>();
        var lines = setlist.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            // Strip leading number/bullet: "1. ", "1) ", "- ", "* "
            var cleaned = LeadingNumberOrBullet().Replace(line, "").Trim();
            if (string.IsNullOrWhiteSpace(cleaned))
                continue;

            // Try "Title - Artist" or "Title by Artist"
            var dashMatch = TitleArtistDash().Match(cleaned);
            if (dashMatch.Success)
            {
                tracks.Add(new Track(
                    dashMatch.Groups["title"].Value.Trim(),
                    dashMatch.Groups["artist"].Value.Trim()));
                continue;
            }

            var byMatch = TitleArtistBy().Match(cleaned);
            if (byMatch.Success)
            {
                tracks.Add(new Track(
                    byMatch.Groups["title"].Value.Trim(),
                    byMatch.Groups["artist"].Value.Trim()));
                continue;
            }

            // Just a title
            tracks.Add(new Track(cleaned));
        }

        return tracks;
    }

    [GeneratedRegex(@"^(\d+[\.\)]\s*|[-*•]\s*)")]
    private static partial Regex LeadingNumberOrBullet();

    [GeneratedRegex(@"^(?<title>.+?)\s*[-–—]\s*(?<artist>.+)$")]
    private static partial Regex TitleArtistDash();

    [GeneratedRegex(@"^(?<title>.+?)\s+by\s+(?<artist>.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex TitleArtistBy();
}
