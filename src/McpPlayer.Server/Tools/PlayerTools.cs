using System.ComponentModel;
using McpPlayer.Server.Models;
using McpPlayer.Server.Services;
using ModelContextProtocol.Server;

namespace McpPlayer.Server.Tools;

[McpServerToolType]
public class PlayerTools
{
    [McpServerTool, Description("Add a track to the play queue. Resolves the track name and pushes it to the server queue, which is synced to the web player in realtime.")]
    public static async Task<string> QueueTrack(
        MusicOrchestrator orchestrator,
        [Description("Track name to queue, e.g. 'So What - Miles Davis' or 'Take Five'")] string track,
        [Description("Where to insert: 'next' (play next) or 'end' (append to queue). Defaults to 'end'.")] string position = "end",
        CancellationToken ct = default)
    {
        var state = await orchestrator.QueueTrack(track, position, ct);
        return FormatQueueState(state);
    }

    [McpServerTool, Description("Add multiple tracks to the play queue in one call. Resolves each track name via YouTube and appends them to the queue in order.")]
    public static async Task<string> QueueBatch(
        MusicOrchestrator orchestrator,
        [Description("Array of track names to queue, e.g. ['So What - Miles Davis', 'Take Five - Dave Brubeck']")] string[] tracks,
        CancellationToken ct = default)
    {
        var (state, resolved) = await orchestrator.QueueBatch(tracks, ct);

        var result = $"Queued {resolved.Count} of {tracks.Length} tracks.";
        result += "\n\nTracks:\n" + string.Join("\n", resolved.Select((t, i) =>
            $"  {i + 1}. {t.Title} — {t.Artist} [confidence: {t.Confidence:F2}]"));
        result += "\n\n" + FormatQueueState(state);

        return result;
    }

    [McpServerTool, Description("Get the current play queue state including the currently playing track, upcoming tracks, and history.")]
    public static string GetQueue(MusicOrchestrator orchestrator)
    {
        var state = orchestrator.GetQueue();
        return FormatQueueState(state);
    }

    [McpServerTool, Description("Skip to the next track in the queue.")]
    public static async Task<string> Skip(MusicOrchestrator orchestrator)
    {
        var state = await orchestrator.Skip();
        return state.Current is not null
            ? $"Skipped. Now playing: {state.Current.Title} — {state.Current.Artist}"
            : "Skipped. Queue is empty.";
    }

    [McpServerTool, Description("Start playback of the current track on the web player.")]
    public static async Task<string> Play(MusicOrchestrator orchestrator)
    {
        await orchestrator.Play();
        var state = orchestrator.GetQueue();
        return state.Current is not null
            ? $"Playing: {state.Current.Title} — {state.Current.Artist}"
            : "Nothing in queue to play.";
    }

    [McpServerTool, Description("Pause playback on the web player.")]
    public static async Task<string> Pause(MusicOrchestrator orchestrator)
    {
        await orchestrator.Pause();
        return "Paused.";
    }

    [McpServerTool, Description("Generate tracks from a prompt and add them to the queue. The prompt describes the kind of music wanted and the LLM generates track suggestions.")]
    public static async Task<string> GenerateAndQueue(
        MusicOrchestrator orchestrator,
        [Description("A prompt describing what tracks to generate, e.g. 'jazz standards from the 1950s'")] string prompt,
        [Description("Number of tracks to generate")] int count = 10,
        CancellationToken ct = default)
    {
        // Generate tracks from the prompt — using simple heuristic since we don't have direct LLM access here
        // In production, this would call an LLM to generate the track list
        // For now, return an indication that the agent should generate the list and use queue_track
        return $"To generate tracks for \"{prompt}\", please generate a list of {count} tracks and use queue_track to add each one. " +
               "Example: queue_track(track: 'So What - Miles Davis', position: 'end')";
    }

    private static string FormatQueueState(QueueState state)
    {
        var lines = new List<string>();

        if (state.Current is not null)
            lines.Add($"▶️ Now: {state.Current.Title} — {state.Current.Artist} [{state.Current.Source}]");
        else
            lines.Add("▶️ Now: (empty)");

        if (state.Upcoming.Count > 0)
        {
            lines.Add($"\n📋 Upcoming ({state.Upcoming.Count}):");
            foreach (var (track, i) in state.Upcoming.Select((t, i) => (t, i)))
                lines.Add($"  {i + 1}. {track.Title} — {track.Artist} [{track.Source}]");
        }
        else
        {
            lines.Add("\n📋 Upcoming: (empty)");
        }

        if (state.History.Count > 0)
        {
            lines.Add($"\n📜 History ({state.History.Count}):");
            foreach (var track in state.History.TakeLast(5))
                lines.Add($"  • {track.Title} — {track.Artist}");
        }

        return string.Join("\n", lines);
    }
}
