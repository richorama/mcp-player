namespace McpPlayer.Server.Models;

public class QueueState
{
    public ResolvedTrack? Current { get; set; }
    public List<ResolvedTrack> Upcoming { get; set; } = [];
    public List<ResolvedTrack> History { get; set; } = [];
}
