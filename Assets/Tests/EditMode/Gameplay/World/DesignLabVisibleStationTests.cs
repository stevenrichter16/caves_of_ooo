using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabVisibleStationTests : FiftyWorldFixture
    {
        EntityFactory oldForge;
        [SetUp] public void Ready()
        {
            oldForge = ForgePart.Factory; ForgePart.Factory = Factory; MaterialProcessRegistry.ResetForTests();
            foreach (var cell in Zone.Cells) { cell.IsVisible = true; cell.Explored = true; }
        }
        [TearDown] public void Restore()
        { ForgePart.Factory = oldForge; MaterialProcessRegistry.ResetForTests(); }

        [TestCase(false)] [TestCase(true)]
        public void HiddenEarlierForgeDoesNotSuppressVisibleForge(bool unexplored)
        {
            var hidden = Place("TinkersForge", 9, 9); var visible = Place("TinkersForge");
            if (unexplored) Zone.GetEntityCell(hidden).Explored = false;
            else Zone.GetEntityCell(hidden).IsVisible = false;
            var find = Carry("ReleasedExtractionTool");
            var row = Actions(find).SingleOrDefault(a => a.Command.StartsWith("MaterialProcess|reclaim|", StringComparison.Ordinal));
            Assert.NotNull(row, "Visible ready forge must still offer recovery.");
            StringAssert.StartsWith("MaterialProcess|reclaim|" + Id(visible) + "|", row.Command);
            Assert.True(Act(find, row.Command)); Assert.AreEqual(1, Count("RecoveredIronBlank"));
            Assert.AreEqual(0, Count("ReleasedExtractionTool"));
        }

        [TestCase(false)] [TestCase(true)]
        public void HiddenOnlyForgeDoesNotAuthorizeRecovery(bool unexplored)
        {
            var forge = Place("TinkersForge");
            if (unexplored) Zone.GetEntityCell(forge).Explored = false;
            else Zone.GetEntityCell(forge).IsVisible = false;
            var find = Carry("ReleasedExtractionTool");
            Assert.False(Actions(find).Any(a => a.Command.StartsWith("MaterialProcess|reclaim|", StringComparison.Ordinal)));
            Assert.AreEqual(1, Count("ReleasedExtractionTool")); Assert.AreEqual(0, Count("RecoveredIronBlank"));
        }

        [Test]
        public void SelectedForgeDoesNotSilentlySwitchWhenItBecomesHidden()
        {
            var selected = Place("TinkersForge", 9, 9); Place("TinkersForge");
            var find = Carry("ReleasedExtractionTool"); string command = Choice(find, "MaterialProcess|reclaim|");
            StringAssert.StartsWith("MaterialProcess|reclaim|" + Id(selected) + "|", command);
            Zone.GetEntityCell(selected).IsVisible = false;
            Assert.False(Act(find, command)); Assert.AreEqual(1, Count("ReleasedExtractionTool"));
            Assert.AreEqual(0, Count("RecoveredIronBlank"));
        }

        [Test]
        public void UnreadyAndHiddenProvidersDoNotObscureTheThirdVisibleProvider()
        {
            var broken = Place("TinkersForge", 9, 9); broken.AddPart(new NotReady());
            var hidden = Place("TinkersForge", 9, 10); Zone.GetEntityCell(hidden).IsVisible = false;
            var visible = Place("TinkersForge", 11, 10); var find = Carry("ReleasedExtractionTool");
            string command = Choice(find, "MaterialProcess|reclaim|");
            StringAssert.StartsWith("MaterialProcess|reclaim|" + Id(visible) + "|", command);
            Assert.True(Act(find, command)); Assert.AreEqual(1, Count("RecoveredIronBlank"));
        }

        [Test]
        public void SameIdReplacementCannotInheritSelectedStationQuote()
        {
            var selected = Place("TinkersForge"); var find = Carry("ReleasedExtractionTool");
            string command = Choice(find, "MaterialProcess|reclaim|");
            Assert.True(Zone.RemoveEntity(selected)); var replacement = Place("TinkersForge"); replacement.ID = selected.ID;
            Assert.False(Act(find, command)); Assert.AreEqual(1, Count("ReleasedExtractionTool"));
            Assert.AreEqual(0, Count("RecoveredIronBlank"));
        }

        [TestCase("Warhammer", true)] [TestCase("Cudgel", false)] [TestCase("PeatMalletHeadComponent", false)]
        public void SavedBlankTransfersToAnvilButAnvilDoesNotBecomeAForge(string tool, bool qualified)
        {
            Place("TinkersForge"); var find = Carry("ReleasedExtractionTool");
            Assert.True(Act(find, Choice(find, "MaterialProcess|reclaim|")));
            var blank = Pack.Objects.Single(e => e.BlueprintName == "RecoveredIronBlank");
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(blank);
            Assert.True(Pack.RemoveObject(blank)); Assert.True(Pack.AddObject(loaded));
            Assert.AreEqual(blank.ID, loaded.ID);
            Assert.True(Zone.RemoveEntity(Actor)); Zone = new Zone("lab-fresh-anvil"); SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            foreach (var cell in Zone.Cells) { cell.IsVisible = true; cell.Explored = true; }
            var hidden = Place("TinkersForge", 9, 9); Zone.GetEntityCell(hidden).IsVisible = false;
            var anvil = Place("SmithAnvil"); var hammer = Carry(tool); Carry("ReleasedExtractionTool");
            var rows = CellMenu(11, 10);
            var point = rows.SingleOrDefault(a => a.Command.StartsWith("MaterialProcess|point|", StringComparison.Ordinal));
            Assert.AreEqual(qualified, point != null);
            if (qualified)
            {
                Assert.AreSame(loaded, point.Via); StringAssert.Contains(Id(anvil), point.Command);
                Assert.True(ChooseRow(point, 11, 10)); Assert.AreEqual(1, Count("IronSpikeComponent"));
                var spike = Pack.Objects.Single(e => e.BlueprintName == "IronSpikeComponent");
                Carry("SalvagedTimber"); Carry("KnotflaxCord"); Carry("KnotflaxCord");
                Assert.False(Actions(spike).Any(a => a.Command.StartsWith("MaterialProcess|make_hand_sieve|", StringComparison.Ordinal)));
                Assert.True(Pack.Objects.Contains(hammer));
            }
            else Assert.AreEqual(1, Count("RecoveredIronBlank"));
            Assert.False(Actions(Pack.Objects.Single(e => e.BlueprintName == "ReleasedExtractionTool"))
                .Any(a => a.Command.StartsWith("MaterialProcess|reclaim|", StringComparison.Ordinal)));
            if (qualified)
            {
                Place("TinkersForge", 10, 11);
                var spike = Pack.Objects.Single(e => e.BlueprintName == "IronSpikeComponent");
                Assert.True(Act(spike, Choice(spike, "MaterialProcess|make_hand_sieve|")));
                Assert.AreEqual(1, Count("HandSieve"));
                Assert.True(Pack.Objects.Contains(hammer));
            }
        }

        sealed class HideAfter : Part
        {
            public Action Callback;
            public override bool HandleEvent(GameEvent e)
            { if (e.ID == "AfterInventoryAction") Callback(); return true; }
        }

        sealed class NotReady : Part, IStationReadinessGuard
        {
            public bool Blocked = true;
            public bool TryBlock(Entity station, Zone zone, out string code)
            { code = Blocked ? "lab-unready" : null; return Blocked; }
        }

        // DL-007: transfer the reference's menu/commit recheck principle to
        // a mutable CoO station capability; this is not a Qud implementation port.
        [TestCase(false)] [TestCase(true)]
        public void QuotedReclaimRechecksMutableReadinessWithoutBorrowingAnotherForge(bool blocked)
        {
            var selected = Place("TinkersForge", 9, 9); Place("TinkersForge");
            var guard = new NotReady { Blocked = false }; selected.AddPart(guard);
            var find = Carry("ReleasedExtractionTool");
            string command = Choice(find, "MaterialProcess|reclaim|");
            StringAssert.StartsWith("MaterialProcess|reclaim|" + Id(selected) + "|", command);
            for (int i = 0; i < 3; i++) Assert.AreEqual(command, Choice(find, "MaterialProcess|reclaim|"));
            Assert.AreEqual(1, Count("ReleasedExtractionTool"));
            Assert.AreEqual(0, Count("RecoveredIronBlank")); Assert.AreEqual(0, Count("SalvagedTimber"));
            guard.Blocked = blocked;
            Assert.AreEqual(!blocked, Act(find, command));
            Assert.AreEqual(blocked ? 1 : 0, Count("ReleasedExtractionTool"));
            Assert.AreEqual(blocked ? 0 : 1, Count("RecoveredIronBlank"));
            Assert.AreEqual(blocked ? 0 : 1, Count("SalvagedTimber"));
            TestContext.WriteLine("DL007 mutableReadinessBlocked=" + blocked + ";success=" + !blocked
                + ";salvage=" + Count("ReleasedExtractionTool") + ";blank=" + Count("RecoveredIronBlank")
                + ";timber=" + Count("SalvagedTimber"));
        }

        [Test]
        public void VisibilityLostInLateCallbackRollsBackWithoutSwitchingToAnotherForge()
        {
            var chosen = Place("TinkersForge", 9, 9); Place("TinkersForge");
            var find = Carry("ReleasedExtractionTool"); string command = Choice(find, "MaterialProcess|reclaim|");
            Actor.AddPart(new HideAfter { Callback = () => Zone.GetEntityCell(chosen).IsVisible = false });
            Assert.False(Act(find, command)); Assert.AreEqual(1, Count("ReleasedExtractionTool"));
            Assert.AreEqual(0, Count("RecoveredIronBlank")); Assert.AreEqual(0, Count("SalvagedTimber"));
        }
    }
}
