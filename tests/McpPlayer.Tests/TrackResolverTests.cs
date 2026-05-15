using McpPlayer.Server.Models;
using McpPlayer.Server.Services;

namespace McpPlayer.Tests;

[TestClass]
public class TrackResolverTests
{
    [TestMethod]
    public void ParseQuery_TitleDashArtist_SplitsCorrectly()
    {
        var track = TrackResolver.ParseQuery("So What - Miles Davis");

        Assert.AreEqual("So What", track.Title);
        Assert.AreEqual("Miles Davis", track.Artist);
    }

    [TestMethod]
    public void ParseQuery_TitleByArtist_SplitsCorrectly()
    {
        var track = TrackResolver.ParseQuery("Take Five by Dave Brubeck");

        Assert.AreEqual("Take Five", track.Title);
        Assert.AreEqual("Dave Brubeck", track.Artist);
    }

    [TestMethod]
    public void ParseQuery_TitleOnly_ArtistIsNull()
    {
        var track = TrackResolver.ParseQuery("Murmuration");

        Assert.AreEqual("Murmuration", track.Title);
        Assert.IsNull(track.Artist);
    }

    [TestMethod]
    public void ParseQuery_TrimsWhitespace()
    {
        var track = TrackResolver.ParseQuery("  So What - Miles Davis  ");

        Assert.AreEqual("So What", track.Title);
        Assert.AreEqual("Miles Davis", track.Artist);
    }

    [TestMethod]
    public void ParseQuery_ByIsCaseInsensitive()
    {
        var track = TrackResolver.ParseQuery("Take Five BY Dave Brubeck");

        Assert.AreEqual("Take Five", track.Title);
        Assert.AreEqual("Dave Brubeck", track.Artist);
    }
}
