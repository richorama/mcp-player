using McpPlayer.Server.Models;
using McpPlayer.Server.Services;

namespace McpPlayer.Tests;

[TestClass]
public class YouTubeAdapterTests
{
    // ── CleanTitle ─────────────────────────────────────────

    [TestMethod]
    public void CleanTitle_RemovesOfficialVideo()
    {
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What (Official Video)"));
    }

    [TestMethod]
    public void CleanTitle_RemovesOfficialMusicVideo()
    {
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What (Official Music Video)"));
    }

    [TestMethod]
    public void CleanTitle_RemovesOfficialAudio()
    {
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What (Official Audio)"));
    }

    [TestMethod]
    public void CleanTitle_RemovesBracketVariants()
    {
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What [Official Video]"));
    }

    [TestMethod]
    public void CleanTitle_RemovesLyrics()
    {
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What (Lyrics)"));
    }

    [TestMethod]
    public void CleanTitle_RemovesHDAndHQ()
    {
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What (HD)"));
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What (HQ)"));
    }

    [TestMethod]
    public void CleanTitle_IsCaseInsensitive()
    {
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What (official video)"));
    }

    [TestMethod]
    public void CleanTitle_RemovesMultipleNoiseTags()
    {
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What (Official Video) (HD)"));
    }

    [TestMethod]
    public void CleanTitle_LeavesCleanTitleUnchanged()
    {
        Assert.AreEqual("So What", YouTubeAdapter.CleanTitle("So What"));
    }

    // ── CalculateConfidence ────────────────────────────────

    [TestMethod]
    public void CalculateConfidence_ExactTitleAndArtist_HighScore()
    {
        var track = new Track("So What", "Miles Davis");

        var score = YouTubeAdapter.CalculateConfidence(track, "So What", "Miles Davis");

        Assert.IsTrue(score >= 0.8, $"Expected >= 0.8, got {score}");
    }

    [TestMethod]
    public void CalculateConfidence_TitleContained_MediumScore()
    {
        var track = new Track("So What", "Miles Davis");

        var score = YouTubeAdapter.CalculateConfidence(track, "So What - Miles Davis (Remastered)", "Miles Davis");

        Assert.IsTrue(score >= 0.8, $"Expected >= 0.8, got {score}");
    }

    [TestMethod]
    public void CalculateConfidence_NoTitleMatch_LowerScore()
    {
        var track = new Track("So What", "Miles Davis");

        var score = YouTubeAdapter.CalculateConfidence(track, "Completely Different Song", "Miles Davis");

        Assert.IsTrue(score < 0.7, $"Expected < 0.7, got {score}");
    }

    [TestMethod]
    public void CalculateConfidence_NoArtistMatch_LowerScore()
    {
        var track = new Track("So What", "Miles Davis");

        var score = YouTubeAdapter.CalculateConfidence(track, "So What", "Random Channel");

        Assert.IsTrue(score < 0.8, $"Expected < 0.8, got {score}");
    }

    [TestMethod]
    public void CalculateConfidence_LivePenalty_ReducesScore()
    {
        var track = new Track("So What", "Miles Davis");

        var normal = YouTubeAdapter.CalculateConfidence(track, "So What", "Miles Davis");
        var live = YouTubeAdapter.CalculateConfidence(track, "So What Live at Newport", "Miles Davis");

        Assert.IsTrue(live < normal, $"Live ({live}) should be less than normal ({normal})");
    }

    [TestMethod]
    public void CalculateConfidence_CoverPenalty_ReducesScore()
    {
        var track = new Track("So What", "Miles Davis");

        var normal = YouTubeAdapter.CalculateConfidence(track, "So What", "Miles Davis");
        var cover = YouTubeAdapter.CalculateConfidence(track, "So What Cover", "Miles Davis");

        Assert.IsTrue(cover < normal, $"Cover ({cover}) should be less than normal ({normal})");
    }

    [TestMethod]
    public void CalculateConfidence_RemixPenalty_ReducesScore()
    {
        var track = new Track("So What", "Miles Davis");

        var normal = YouTubeAdapter.CalculateConfidence(track, "So What", "Miles Davis");
        var remix = YouTubeAdapter.CalculateConfidence(track, "So What Remix", "Miles Davis");

        Assert.IsTrue(remix < normal, $"Remix ({remix}) should be less than normal ({normal})");
    }

    [TestMethod]
    public void CalculateConfidence_LiveRequestedNoLivePenalty()
    {
        var track = new Track("So What Live", "Miles Davis");

        var score = YouTubeAdapter.CalculateConfidence(track, "So What Live at Newport", "Miles Davis");

        // Should not get the live penalty since "live" was in the original query
        Assert.IsTrue(score >= 0.8, $"Expected >= 0.8, got {score}");
    }

    [TestMethod]
    public void CalculateConfidence_NeverBelowMinimum()
    {
        var track = new Track("XXXXXX", "YYYYYY");

        var score = YouTubeAdapter.CalculateConfidence(track, "Completely Different", "Unknown Channel");

        Assert.IsTrue(score >= 0.1, $"Score should never be below 0.1, got {score}");
    }
}
