using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// §11: a counter's purchasing power, at the point of decision. The trade screen's
    /// money line showed the trader's purse while buying and the player's own while
    /// selling, so the one number that decides whether a haul is worth carrying — how
    /// much the counter can actually pay — was invisible until a sale was refused.
    /// </summary>
    public sealed class CounterPurchasingPowerTests
    {
        [Test]
        public void BuyingStillShowsOnlyWhatTheCounterCanSpendAgainst()
        {
            Assert.AreEqual("300 drams", TradeUI.MoneyLine(buying: true, traderDrams: 300, playerDrams: 50));
        }

        [Test]
        public void Receipts_SellingNamesBothPurses()
        {
            foreach (var (player, trader) in new[] { (50, 250), (50, 2), (0, 100) })
                TestContext.WriteLine($"player {player}, counter {trader}: \"{TradeUI.MoneyLine(false, trader, player)}\"");

            string line = TradeUI.MoneyLine(buying: false, traderDrams: 2, playerDrams: 50);
            Assert.That(line, Does.StartWith("50 drams"), "your own purse stays first");
            Assert.That(line, Does.Contain("2"), "and the counter's purse is named before you try");
            Assert.AreNotEqual(TradeUI.MoneyLine(false, 250, 50), TradeUI.MoneyLine(false, 2, 50),
                "a rich counter and a thin one must not read the same");
        }

        /// <summary>A sale is refused outright above the counter's purse, which is the
        /// behaviour the line now warns about rather than changes.</summary>
        [Test]
        public void TheLineWarnsAboutARefusalItDoesNotChange()
        {
            Assert.That(TradeUI.MoneyLine(false, 2, 50), Does.Not.Contain("can pay for"),
                "it reports a purse, it does not promise a price");
        }
    }
}
