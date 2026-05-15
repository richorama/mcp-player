using System.Text.Json.Serialization;

namespace McpPlayer.Server.Models;

[JsonDerivedType(typeof(QueueUpdatedEvent), "QUEUE_UPDATED")]
[JsonDerivedType(typeof(PlayCommandEvent), "PLAY_COMMAND")]
[JsonDerivedType(typeof(PauseCommandEvent), "PAUSE_COMMAND")]
[JsonDerivedType(typeof(SkipCommandEvent), "SKIP_COMMAND")]
public abstract record PlayerEvent(string Type);

// Server → Client
public record QueueUpdatedEvent(QueueState Queue) : PlayerEvent("QUEUE_UPDATED");
public record PlayCommandEvent(string TrackId) : PlayerEvent("PLAY_COMMAND");
public record PauseCommandEvent() : PlayerEvent("PAUSE_COMMAND");
public record SkipCommandEvent() : PlayerEvent("SKIP_COMMAND");

// Client → Server
public record NowPlayingUpdate(string TrackId, long PositionMs);
