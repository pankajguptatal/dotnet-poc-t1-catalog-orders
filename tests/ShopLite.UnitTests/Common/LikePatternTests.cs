using ShopLite.Api.Common;

namespace ShopLite.UnitTests.Common;

/// <summary>Checks that user text can't turn into LIKE wildcards.</summary>
[TestClass]
public sealed class LikePatternTests
{
    [TestMethod]
    public void Contains_WrapsTermInPercentSigns()
    {
        Assert.AreEqual("%mouse%", LikePattern.Contains("mouse"));
    }

    [TestMethod]
    [DataRow("100%", @"%100\%%")]
    [DataRow("a_b", @"%a\_b%")]
    [DataRow(@"c:\temp", @"%c:\\temp%")]
    public void Contains_EscapesWildcardsAndEscapeCharacter(string term, string expected)
    {
        Assert.AreEqual(expected, LikePattern.Contains(term));
    }
}
