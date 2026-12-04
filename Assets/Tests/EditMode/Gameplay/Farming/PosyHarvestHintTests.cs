using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class PosyHarvestHintTests : CultivatedCropTestBase
    {
        const string Pick = "PickRipeProduce", Full = "HarvestCultivatedCrop", Pack = "GatherCrop";

        Entity Ripe(string blueprint = "PitchpodCrop")
        {
            var owner = Factory.CreateEntity(blueprint);
            owner.GetPart<CropPart>().GrowthStage = 2;
            Assert.True(Zone.AddEntity(owner, 5, 5));
            return owner;
        }

        InventoryAction Row(Entity owner, string command) =>
            WorldInteractionSystem.GatherActions(owner, Actor).Single(a => a.Command == command);

        void Take(Entity owner, string command)
        {
            var row = Row(owner, command);
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(owner, row.Command), Actor, Zone).Success);
        }

        int Packed(string blueprint) => Actor.GetPart<InventoryPart>().Objects
            .Where(e => e.BlueprintName == blueprint).Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);

        [Test]
        public void DefaultPickComparesTheImmediateYieldsAndTheRootTimeBeforeAnythingIsTaken()
        {
            var owner = Ripe();
            var crop = owner.GetPart<CropPart>();
            crop.MoistureTicks = 29;
            int tick = WorldClock.CurrentTick;
            var choices = WorldInteractionSystem.GatherActions(owner, Actor);
            var pick = choices.First();
            Assert.AreEqual(Pick, pick.Command);
            Assert.AreEqual("pick one and leave the roots", pick.Display);
            StringAssert.Contains("1 resin drops here", pick.Hint);
            StringAssert.Contains("24 moist rounds", pick.Hint);
            StringAssert.Contains("2 resin and 1 seed", pick.Hint);
            Assert.AreEqual('h', Row(owner, Full).Key);
            Assert.AreEqual("uproot and gather into pack", Row(owner, Pack).Display);
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            Assert.AreEqual(2, crop.GrowthStage);
            Assert.AreEqual(29, crop.MoistureTicks);
            Assert.Zero(Count("PitchpodResin") + Packed("PitchpodResin"));
            Take(owner, Pick);
            Assert.AreEqual(1, Count("PitchpodResin"));
            Assert.Zero(Packed("PitchpodResin") + Count("PitchpodSeed"));
            Assert.AreEqual(1, crop.GrowthStage);
            Assert.AreSame(owner, Zone.GetEntityCell(owner).Objects.Single(e => e.BlueprintName == "PitchpodCrop"));
        }

        [TestCase("HarvestCultivatedCrop", 200, 2, 1)]
        [TestCase("GatherCrop", 200, 0, 0)]
        [TestCase("GatherCrop", 1, 1, 1)]
        public void WholeHarvestHintMatchesPhysicalDestination(string command, int weight, int looseResin, int looseSeeds)
        {
            var owner = Ripe();
            Actor.GetPart<InventoryPart>().MaxWeight = weight;
            string hint = Row(owner, command).Hint;
            StringAssert.Contains("2 resin and 1 seed", hint);
            StringAssert.Contains("ground", hint);
            if (command == Pack)
            {
                StringAssert.Contains("fits", hint);
                StringAssert.Contains("pack", hint);
            }
            Take(owner, command);
            Assert.IsNull(Zone.GetEntityCell(owner));
            Assert.AreEqual(looseResin, Count("PitchpodResin"));
            Assert.AreEqual(looseSeeds, Count("PitchpodSeed"));
            Assert.AreEqual(2 - looseResin, Packed("PitchpodResin"));
            Assert.AreEqual(1 - looseSeeds, Packed("PitchpodSeed"));
        }

        [Test]
        public void HintsReflectTheLiveRecipeAndChangedRegrowthTime()
        {
            var owner = Ripe();
            var crop = owner.GetPart<CropPart>();
            crop.YieldCount = 4;
            crop.SeedYieldCount = 2;
            crop.TicksPerStage = 13;
            foreach (var command in new[] { Pick, Full, Pack })
                StringAssert.Contains("4 resin and 2 seeds", Row(owner, command).Hint);
            StringAssert.Contains("13 moist rounds", Row(owner, Pick).Hint);
            Take(owner, Full);
            Assert.AreEqual(4, Count("PitchpodResin"));
            Assert.AreEqual(2, Count("PitchpodSeed"));
        }

        [TestCase(4, true)]
        [TestCase(1, false)]
        public void LookShowsWholeYieldOnVisibleGroundAndOnlyOffersPickingInReach(int viewerX, bool canPick)
        {
            var owner = Ripe();
            var cell = Zone.GetEntityCell(owner);
            cell.Explored = true;
            Assert.True(Zone.MoveEntity(Actor, viewerX, 5));

            var target = WorldInteractionSystem.ResolveTarget(cell, Actor);
            Assert.AreSame(owner, target);
            var rows = WorldMenuLayout.Target(target, cell, Actor);
            Assert.AreEqual(canPick, rows.Any(row => row.Command == Pick));
            foreach (var row in rows.Where(row => row.Command == Pick || row.Command == Full || row.Command == Pack))
                StringAssert.Contains("2 resin and 1 seed", row.Hint);
            Assert.True(rows.Any(row => row.Command == Full));
            Assert.True(rows.Any(row => row.Command == Pack));
        }

        [TestCase("remembered")]
        [TestCase("invisible owner")]
        [TestCase("inactive zone")]
        [TestCase("detached owner")]
        [TestCase("moved owner")]
        public void LookMenuWithholdsFreshYieldWhenItsSelectedCropIsUndisclosed(string change)
        {
            var owner = Ripe();
            var cell = Zone.GetEntityCell(owner);
            cell.Explored = true;
            Assert.True(Zone.MoveEntity(Actor, 4, 5));
            var selected = WorldInteractionSystem.ResolveTarget(cell, Actor);
            Assert.AreSame(owner, selected);

            switch (change)
            {
                case "remembered": cell.IsVisible = false; break;
                case "invisible owner": owner.GetPart<RenderPart>().Visible = false; break;
                case "inactive zone": SettlementRuntime.ActiveZone = new Zone("elsewhere"); break;
                case "detached owner": Assert.True(Zone.RemoveEntity(owner)); break;
                case "moved owner":
                    Assert.True(Zone.MoveEntity(owner, 4, 4));
                    Zone.GetEntityCell(owner).IsVisible = true;
                    Zone.GetEntityCell(owner).Explored = true;
                    break;
            }
            // Look/Enter resolves a target from the cursor cell. An open details reader
            // instead rebuilds using the saved target and cell, even if that crop moved.
            if (change == "remembered" || change == "invisible owner")
                selected = WorldInteractionSystem.ResolveTarget(cell, Actor);
            var rows = WorldMenuLayout.Target(selected, cell, Actor);
            Assert.AreEqual("uproot for produce and seed", rows.Single(row => row.Command == Full).Display);
            Assert.AreEqual("uproot and gather into pack", rows.Single(row => row.Command == Pack).Display);
            foreach (var row in rows.Where(row => row.Command == Pick || row.Command == Full || row.Command == Pack))
                Assert.IsTrue(string.IsNullOrEmpty(row.Hint), change + ": " + row.Command);
        }

        [TestCase("DrawgourdCrop", false)] [TestCase("ClaspbeanCrop", false)] [TestCase("PitchpodCrop", true)]
        public void OtherSpeciesAndChangedProductsDoNotDescribePitchpodResin(string blueprint, bool changedProduct)
        {
            var owner = Ripe(blueprint);
            if (changedProduct) owner.GetPart<CropPart>().YieldBlueprint = "Starapple";
            foreach (var row in WorldInteractionSystem.GatherActions(owner, Actor))
                Assert.False((row.Hint ?? "").Contains("resin"), row.Command);
        }
    }
}
