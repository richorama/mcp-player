using McpPlayer.Server.Models;
using McpPlayer.Server.Services;

namespace McpPlayer.Tests;

[TestClass]
public class SetlistParserTests
{
    private readonly SetlistParser _parser = new();

    [TestMethod]
    public void Parse_TitleDashArtist_ReturnsBoth()
    {
        var tracks = _parser.Parse("So What - Miles Davis");

        Assert.AreEqual(1, tracks.Count);
        Assert.AreEqual("So What", tracks[0].Title);
        Assert.AreEqual("Miles Davis", tracks[0].Artist);
    }

    [TestMethod]
    public void Parse_TitleByArtist_ReturnsBoth()
    {
        var tracks = _parser.Parse("Take Five by Dave Brubeck");

        Assert.AreEqual(1, tracks.Count);
        Assert.AreEqual("Take Five", tracks[0].Title);
        Assert.AreEqual("Dave Brubeck", tracks[0].Artist);
    }

    [TestMethod]
    public void Parse_TitleOnly_ReturnsNullArtist()
    {
        var tracks = _parser.Parse("Murmuration");

        Assert.AreEqual(1, tracks.Count);
        Assert.AreEqual("Murmuration", tracks[0].Title);
        Assert.IsNull(tracks[0].Artist);
    }

    [TestMethod]
    public void Parse_NumberedList_StripsNumbers()
    {
        var setlist = """
            1. So What - Miles Davis
            2. Take Five - Dave Brubeck
            3. Blue in Green - Miles Davis
            """;

        var tracks = _parser.Parse(setlist);

        Assert.AreEqual(3, tracks.Count);
        Assert.AreEqual("So What", tracks[0].Title);
        Assert.AreEqual("Take Five", tracks[1].Title);
        Assert.AreEqual("Blue in Green", tracks[2].Title);
    }

    [TestMethod]
    public void Parse_BulletedList_StripsBullets()
    {
        var setlist = """
            - So What - Miles Davis
            * Take Five - Dave Brubeck
            • Blue in Green - Miles Davis
            """;

        var tracks = _parser.Parse(setlist);

        Assert.AreEqual(3, tracks.Count);
        Assert.AreEqual("So What", tracks[0].Title);
        Assert.AreEqual("Take Five", tracks[1].Title);
        Assert.AreEqual("Blue in Green", tracks[2].Title);
    }

    [TestMethod]
    public void Parse_ParenthesisNumbering_StripsPrefix()
    {
        var tracks = _parser.Parse("1) So What - Miles Davis");

        Assert.AreEqual(1, tracks.Count);
        Assert.AreEqual("So What", tracks[0].Title);
    }

    [TestMethod]
    public void Parse_EmptyInput_ReturnsEmpty()
    {
        var tracks = _parser.Parse("");
        Assert.AreEqual(0, tracks.Count);
    }

    [TestMethod]
    public void Parse_BlankLines_AreSkipped()
    {
        var setlist = """
            So What - Miles Davis

            Take Five - Dave Brubeck
            """;

        var tracks = _parser.Parse(setlist);
        Assert.AreEqual(2, tracks.Count);
    }

    [TestMethod]
    public void Parse_EmDash_IsRecognised()
    {
        var tracks = _parser.Parse("So What — Miles Davis");

        Assert.AreEqual(1, tracks.Count);
        Assert.AreEqual("So What", tracks[0].Title);
        Assert.AreEqual("Miles Davis", tracks[0].Artist);
    }

    [TestMethod]
    public void Parse_EnDash_IsRecognised()
    {
        var tracks = _parser.Parse("So What – Miles Davis");

        Assert.AreEqual(1, tracks.Count);
        Assert.AreEqual("So What", tracks[0].Title);
        Assert.AreEqual("Miles Davis", tracks[0].Artist);
    }
}
