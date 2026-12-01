using NodeWar.Lobby;
using NUnit.Framework;
public class SettingsSummaryTests
{
    [TestCase(0, "None")]
    [TestCase(1, "Matches")]
    [TestCase(3, "Matches, Friends")]
    [TestCase(19, "Matches, Friends +1")]
    [TestCase(63, "Matches, Friends +4")]
    [TestCase(128, "None")]
    public void SummaryUsesFirstTwoSelectedNames(int mask, string expected)
    {
        Assert.AreEqual(expected, SettingsSummary.Summarize(new[] { "Matches", "Friends", "Online friends", "Guild", "Replays", "Offers" }, mask));
    }
}
