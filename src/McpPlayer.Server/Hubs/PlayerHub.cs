using McpPlayer.Server.Models;
using McpPlayer.Server.Services;
using Microsoft.AspNetCore.SignalR;

namespace McpPlayer.Server.Hubs;

public class PlayerHub : Hub
{
    private readonly QueueService _queue;
    private readonly ILogger<PlayerHub> _logger;

    public PlayerHub(QueueService queue, ILogger<PlayerHub> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);

        // Send current queue state to newly connected client
        var state = _queue.GetState();
        await Clients.Caller.SendAsync("PlayerEvent", new QueueUpdatedEvent(state));

        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Client reports current playback position
    /// </summary>
    public Task NowPlaying(NowPlayingUpdate update)
    {
        _logger.LogDebug("Now playing: {TrackId} at {PositionMs}ms", update.TrackId, update.PositionMs);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Client reports track ended — auto-advance to next
    /// </summary>
    public async Task TrackEnded()
    {
        _logger.LogInformation("Track ended, advancing queue");
        var state = _queue.Skip();

        await Clients.All.SendAsync("PlayerEvent", new QueueUpdatedEvent(state));

        if (state.Current is not null)
            await Clients.All.SendAsync("PlayerEvent", new PlayCommandEvent(state.Current.Id));
    }
}
