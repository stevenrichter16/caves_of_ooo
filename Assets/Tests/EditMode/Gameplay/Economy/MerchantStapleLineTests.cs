using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// A consignment fills each staple line as one stack, so a floor above one needs a
    /// good that stacks that far. ProvisionerStock asked for two tonic flasks — a liquid
    /// vessel, which does not stack — and the guard that catches it throws, which voids
    /// the whole consignment. The provisioner, the first shop most players meet, had no
    /// managed shelf at all from 2026-11-23 until this test.
    /// </summary>
    [TestFixture] public sealed class MerchantStapleLineTests : FiftyWorldFixture
    {
        [Test]
        public void EveryStapleLineAboveOneStacksThatFar()
        {
            var broken = MerchantStockService.AuthoredStapleLines().Where(line => line.Floor > 1)
                .Select(line => (line, sample: Factory.CreateEntity(line.Blueprint)))
                .Select(pair => (pair.line, stack: pair.sample?.GetPart<StackerPart>()))
                .Where(pair => pair.stack == null || pair.stack.MaxStack < pair.line.Floor)
                .Select(pair => $"{pair.line.Profile} asks for {pair.line.Floor} {pair.line.Blueprint}"
                    + $" but it stacks to {(pair.stack == null ? "no stack at all" : pair.stack.MaxStack.ToString())}")
                .ToArray();
            foreach (var line in MerchantStockService.AuthoredStapleLines().Where(line => line.Floor > 1))
                TestContext.WriteLine($"{line.Profile,-20} {line.Blueprint,-22} floor {line.Floor}"
                    + $" stacks to {Factory.CreateEntity(line.Blueprint)?.GetPart<StackerPart>()?.MaxStack.ToString() ?? "-"}");
            Assert.IsEmpty(broken, string.Join("; ", broken));
        }

        /// <summary>Counter-check: a floor of one needs nothing, so the gate must not
        /// complain about the unstackable staples that are authored at one.</summary>
        [Test]
        public void SingleLinesMayHoldThingsThatDoNotStack()
        {
            var singles = MerchantStockService.AuthoredStapleLines().Where(line => line.Floor == 1)
                .Where(line => Factory.CreateEntity(line.Blueprint)?.GetPart<StackerPart>() == null).ToArray();
            TestContext.WriteLine("unstackable staples authored at one: "
                + string.Join(", ", singles.Select(line => $"{line.Profile}/{line.Blueprint}")));
            Assert.IsNotEmpty(singles, "if nothing unstackable is stocked, this gate proves nothing");
        }

        /// <summary>And the shelf it was voiding comes back: a fresh provisioner stocks
        /// every authored line on arrival.</summary>
        [Test]
        public void AFreshProvisionerStocksEveryAuthoredLine()
        {
            var oldTrader = TraderPart.Factory; var oldRestock = TraderRestockSystem.Factory;
            TraderPart.Factory = null; TraderRestockSystem.Factory = Factory;
            try
            {
                var keeper = Factory.CreateEntity("Provisioner");
                Assert.IsTrue(Zone.AddEntity(keeper, 12, 10));
                keeper.ID = "provisioner-staple-lines";
                keeper.GetPart<InventoryPart>().MaxWeight = 1000;
                TradeSystem.SetDrams(keeper, 10000);
                Assert.IsTrue(MerchantStockService.Reconcile(keeper, Zone, 10), "the arrival consignment must build");
                var pack = keeper.GetPart<InventoryPart>();
                foreach (var line in MerchantStockService.AuthoredStapleLines().Where(l => l.Profile == "ProvisionerStock"))
                {
                    int units = pack.Objects.Where(item => item?.BlueprintName == line.Blueprint).Sum(BarterDeal.Units);
                    TestContext.WriteLine($"  {line.Blueprint,-22} floor {line.Floor} shelf {units}");
                    Assert.GreaterOrEqual(units, line.Floor, $"{line.Blueprint} must reach its floor");
                }
            }
            finally { TraderPart.Factory = oldTrader; TraderRestockSystem.Factory = oldRestock; }
        }
    }
}
