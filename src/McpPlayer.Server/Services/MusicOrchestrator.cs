using McpPlayer.Server.Hubs;
using McpPlayer.Server.Models;
using Microsoft.AspNetCore.SignalR;

namespace McpPlayer.Server.Services;

public class MusicOrchestrator
{
    private readonly QueueService _queue;
    private readonly TrackResolver _resolver;
    private readonly SetlistParser _parser;
    private readonly IHubContext<PlayerHub> _hub;
    private readonly ILogger<MusicOrchestrator> _logger;

    public MusicOrchestrator(
        QueueService queue,
        TrackResolver resolver,
        SetlistParser parser,
        IHubContext<PlayerHub> hub,
        ILogger<MusicOrchestrator> logger)
    {
        _queue = queue;
        _resolver = resolver;
        _parser = parser;
        _hub = hub;
        _logger = logger;
    }

    public async Task<QueueState> QueueTrack(string trackQuery, string position = "end", CancellationToken ct = default)
    {
        var resolved = await _resolver.Resolve(trackQuery, ct);
        if (resolved is null)
            throw new InvalidOperationException($"Could not resolve track: {trackQuery}");

        var state = _queue.Enqueue(resolved, position);
        await BroadcastQueueUpdate(state);
        return state;
    }

    public QueueState GetQueue() => _queue.GetState();

    public async Task<QueueState> Skip()
    {
        var state = _queue.Skip();
        await BroadcastQueueUpdate(state);

        if (state.Current is not null)
            await _hub.Clients.All.SendAsync("PlayerEvent", new PlayCommandEvent(state.Current.Id));
        else
            await _hub.Clients.All.SendAsync("PlayerEvent", new PauseCommandEvent());

        return state;
    }

    public async Task Play()
    {
        var state = _queue.GetState();
        if (state.Current is not null)
            await _hub.Clients.All.SendAsync("PlayerEvent", new PlayCommandEvent(state.Current.Id));
    }

    public async Task Pause()
    {
        await _hub.Clients.All.SendAsync("PlayerEvent", new PauseCommandEvent());
    }

    public async Task<QueueState> Clear()
    {
        var state = _queue.Clear();
        await _hub.Clients.All.SendAsync("PlayerEvent", new PauseCommandEvent());
        await BroadcastQueueUpdate(state);
        return state;
    }

    public async Task<QueueState> ClearHistory()
    {
        var state = _queue.ClearHistory();
        await BroadcastQueueUpdate(state);
        return state;
    }

    public async Task<QueueState> JumpTo(int index)
    {
        var state = _queue.JumpTo(index);
        await BroadcastQueueUpdate(state);

        if (state.Current is not null)
            await _hub.Clients.All.SendAsync("PlayerEvent", new PlayCommandEvent(state.Current.Id));

        return state;
    }

    public async Task<(QueueState State, List<ResolvedTrack> Tracks)> CreateQueueFromSetlist(
        string setlist, CancellationToken ct = default)
    {
        var tracks = _parser.Parse(setlist);
        _logger.LogInformation("Parsed {Count} tracks from setlist", tracks.Count);

        var resolved = await _resolver.ResolveMany(tracks, ct);
        _logger.LogInformation("Resolved {Count} tracks", resolved.Count);

        var state = _queue.EnqueueMany(resolved);
        await BroadcastQueueUpdate(state);

        return (state, resolved);
    }

    public async Task<(QueueState State, List<ResolvedTrack> Resolved)> QueueBatch(
        string[] trackQueries, CancellationToken ct = default)
    {
        var tracks = trackQueries.Select(q => new Track(q)).ToList();
        var resolved = await _resolver.ResolveMany(tracks, ct);
        _logger.LogInformation("Batch queued {Count}/{Total} tracks", resolved.Count, trackQueries.Length);

        var state = _queue.EnqueueMany(resolved);
        await BroadcastQueueUpdate(state);

        return (state, resolved);
    }

    public async Task<QueueState> GenerateAndQueue(IEnumerable<Track> generatedTracks, CancellationToken ct = default)
    {
        var resolved = await _resolver.ResolveMany(generatedTracks, ct);
        var state = _queue.EnqueueMany(resolved);
        await BroadcastQueueUpdate(state);
        return state;
    }

    private async Task BroadcastQueueUpdate(QueueState state)
    {
        await _hub.Clients.All.SendAsync("PlayerEvent", new QueueUpdatedEvent(state));
    }
}
