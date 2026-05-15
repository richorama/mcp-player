using McpPlayer.Server.Models;
using McpPlayer.Server.Services;

namespace McpPlayer.Tests;

[TestClass]
public class QueueServiceTests
{
    private readonly QueueService _queue = new();

    private static ResolvedTrack MakeTrack(string id, string title = "Title", string artist = "Artist") =>
        new(id, title, artist, TrackSource.YouTube, 0.8);

    [TestMethod]
    public void GetState_InitiallyEmpty()
    {
        var state = _queue.GetState();

        Assert.IsNull(state.Current);
        Assert.AreEqual(0, state.Upcoming.Count);
        Assert.AreEqual(0, state.History.Count);
    }

    [TestMethod]
    public void Enqueue_FirstTrack_BecomesCurrent()
    {
        var track = MakeTrack("1");

        var state = _queue.Enqueue(track);

        Assert.AreEqual("1", state.Current?.Id);
        Assert.AreEqual(0, state.Upcoming.Count);
    }

    [TestMethod]
    public void Enqueue_SecondTrack_GoesToUpcoming()
    {
        _queue.Enqueue(MakeTrack("1"));
        var state = _queue.Enqueue(MakeTrack("2"));

        Assert.AreEqual("1", state.Current?.Id);
        Assert.AreEqual(1, state.Upcoming.Count);
        Assert.AreEqual("2", state.Upcoming[0].Id);
    }

    [TestMethod]
    public void Enqueue_PositionNext_InsertsAtFront()
    {
        _queue.Enqueue(MakeTrack("1"));
        _queue.Enqueue(MakeTrack("2"));
        var state = _queue.Enqueue(MakeTrack("3"), "next");

        Assert.AreEqual("1", state.Current?.Id);
        Assert.AreEqual("3", state.Upcoming[0].Id);
        Assert.AreEqual("2", state.Upcoming[1].Id);
    }

    [TestMethod]
    public void EnqueueMany_SetsCurrentAndUpcoming()
    {
        var tracks = new[] { MakeTrack("1"), MakeTrack("2"), MakeTrack("3") };

        var state = _queue.EnqueueMany(tracks);

        Assert.AreEqual("1", state.Current?.Id);
        Assert.AreEqual(2, state.Upcoming.Count);
        Assert.AreEqual("2", state.Upcoming[0].Id);
        Assert.AreEqual("3", state.Upcoming[1].Id);
    }

    [TestMethod]
    public void Skip_MovesCurrent_ToHistory()
    {
        _queue.Enqueue(MakeTrack("1"));
        _queue.Enqueue(MakeTrack("2"));

        var state = _queue.Skip();

        Assert.AreEqual("2", state.Current?.Id);
        Assert.AreEqual(1, state.History.Count);
        Assert.AreEqual("1", state.History[0].Id);
    }

    [TestMethod]
    public void Skip_LastTrack_CurrentBecomesNull()
    {
        _queue.Enqueue(MakeTrack("1"));

        var state = _queue.Skip();

        Assert.IsNull(state.Current);
        Assert.AreEqual(1, state.History.Count);
    }

    [TestMethod]
    public void Skip_EmptyQueue_NoOp()
    {
        var state = _queue.Skip();

        Assert.IsNull(state.Current);
        Assert.AreEqual(0, state.History.Count);
    }

    [TestMethod]
    public void Clear_RemovesCurrentAndUpcoming()
    {
        _queue.EnqueueMany([MakeTrack("1"), MakeTrack("2"), MakeTrack("3")]);

        var state = _queue.Clear();

        Assert.IsNull(state.Current);
        Assert.AreEqual(0, state.Upcoming.Count);
    }

    [TestMethod]
    public void Clear_PreservesHistory()
    {
        _queue.EnqueueMany([MakeTrack("1"), MakeTrack("2")]);
        _queue.Skip();

        var state = _queue.Clear();

        Assert.AreEqual(1, state.History.Count);
    }

    [TestMethod]
    public void ClearHistory_RemovesHistory()
    {
        _queue.EnqueueMany([MakeTrack("1"), MakeTrack("2")]);
        _queue.Skip();

        var state = _queue.ClearHistory();

        Assert.AreEqual(0, state.History.Count);
        Assert.IsNotNull(state.Current);
    }

    [TestMethod]
    public void JumpTo_ValidIndex_SetsCurrent()
    {
        _queue.EnqueueMany([MakeTrack("1"), MakeTrack("2"), MakeTrack("3"), MakeTrack("4")]);

        var state = _queue.JumpTo(1); // jump to track "3" (index 1 of upcoming)

        Assert.AreEqual("3", state.Current?.Id);
        Assert.AreEqual(1, state.Upcoming.Count);
        Assert.AreEqual("4", state.Upcoming[0].Id);
    }

    [TestMethod]
    public void JumpTo_MovesSkippedTracksToHistory()
    {
        _queue.EnqueueMany([MakeTrack("1"), MakeTrack("2"), MakeTrack("3"), MakeTrack("4")]);

        var state = _queue.JumpTo(1);

        // History should contain "1" (old current) and "2" (skipped)
        Assert.AreEqual(2, state.History.Count);
        Assert.AreEqual("1", state.History[0].Id);
        Assert.AreEqual("2", state.History[1].Id);
    }

    [TestMethod]
    public void JumpTo_InvalidIndex_NoOp()
    {
        _queue.EnqueueMany([MakeTrack("1"), MakeTrack("2")]);

        var state = _queue.JumpTo(5);

        Assert.AreEqual("1", state.Current?.Id);
        Assert.AreEqual(1, state.Upcoming.Count);
    }

    [TestMethod]
    public void JumpTo_NegativeIndex_NoOp()
    {
        _queue.EnqueueMany([MakeTrack("1"), MakeTrack("2")]);

        var state = _queue.JumpTo(-1);

        Assert.AreEqual("1", state.Current?.Id);
    }

    [TestMethod]
    public void GetState_ReturnsSnapshot_NotReference()
    {
        _queue.Enqueue(MakeTrack("1"));
        _queue.Enqueue(MakeTrack("2"));

        var snapshot = _queue.GetState();
        snapshot.Upcoming.Clear(); // mutate the snapshot

        var actual = _queue.GetState();
        Assert.AreEqual(1, actual.Upcoming.Count); // original unaffected
    }
}
