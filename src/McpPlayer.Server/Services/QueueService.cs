using McpPlayer.Server.Models;

namespace McpPlayer.Server.Services;

public class QueueService
{
    private readonly object _lock = new();
    private readonly QueueState _state = new();

    public QueueState GetState()
    {
        lock (_lock)
        {
            return Snapshot();
        }
    }

    public QueueState Enqueue(ResolvedTrack track, string position = "end")
    {
        lock (_lock)
        {
            if (position == "next")
                _state.Upcoming.Insert(0, track);
            else
                _state.Upcoming.Add(track);

            // Auto-set current if nothing is playing
            if (_state.Current is null && _state.Upcoming.Count > 0)
            {
                _state.Current = _state.Upcoming[0];
                _state.Upcoming.RemoveAt(0);
            }

            return Snapshot();
        }
    }

    public QueueState EnqueueMany(IEnumerable<ResolvedTrack> tracks)
    {
        lock (_lock)
        {
            _state.Upcoming.AddRange(tracks);

            if (_state.Current is null && _state.Upcoming.Count > 0)
            {
                _state.Current = _state.Upcoming[0];
                _state.Upcoming.RemoveAt(0);
            }

            return Snapshot();
        }
    }

    public QueueState Skip()
    {
        lock (_lock)
        {
            if (_state.Current is not null)
                _state.History.Add(_state.Current);

            _state.Current = _state.Upcoming.Count > 0 ? _state.Upcoming[0] : null;
            if (_state.Upcoming.Count > 0)
                _state.Upcoming.RemoveAt(0);

            return Snapshot();
        }
    }

    public QueueState Clear()
    {
        lock (_lock)
        {
            _state.Current = null;
            _state.Upcoming.Clear();
            return Snapshot();
        }
    }

    public QueueState ClearHistory()
    {
        lock (_lock)
        {
            _state.History.Clear();
            return Snapshot();
        }
    }

    public QueueState JumpTo(int index)
    {
        lock (_lock)
        {
            if (index < 0 || index >= _state.Upcoming.Count)
                return Snapshot();

            // Move current to history
            if (_state.Current is not null)
                _state.History.Add(_state.Current);

            // Move skipped tracks to history
            for (var i = 0; i < index; i++)
                _state.History.Add(_state.Upcoming[i]);

            _state.Current = _state.Upcoming[index];
            _state.Upcoming.RemoveRange(0, index + 1);

            return Snapshot();
        }
    }

    private QueueState Snapshot() => new()
    {
        Current = _state.Current,
        Upcoming = [.. _state.Upcoming],
        History = [.. _state.History]
    };
}
