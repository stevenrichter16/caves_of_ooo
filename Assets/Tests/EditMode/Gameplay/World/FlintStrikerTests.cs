using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The flint striker (Docs/MACHINE-INVENTED-USES.md, "Spark"): a finite tool that makes ignition where no flame burns. It is one more answer to the shared "is there a flame in
    /// reach" lookup (<c>IgnitionSources</c>), so the torch and the finite cooking fire accept it with no verb of their own; and it can put one point of heat into an adjacent cell
    /// through the same routine every fire ability uses, so an oil slick burns by the shared tile reactions and nothing about oil is written here. Every claim runs through the real
    /// shipped blueprints and the real pack verbs.
    /// </summary>
    public sealed class FlintStrikerTests : FiftyWorldFixture
    {
        const string Oil = "oil";
        const string Spike = "IronSpikeComponent";

        [SetUp] public void SetupStriker()
        {
            Diag.ResetAll(); MessageLog.Clear();
            TileReactionSystem.ResetForTests();
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/TileReactions/Reactions.json")));
        }
        [TearDown] public void TearDownStriker() { TileReactionSystem.ResetForTests(); }

        Entity Striker(int strikes = 20) { var s = Carry("FlintStriker"); s.GetPart<FlintStrikerPart>().Strikes = strikes; return s; }
        int Strikes(Entity s) => s.GetPart<FlintStrikerPart>().Strikes;
        Entity DarkTorch(int x = 11, int y = 10) { var t = Place("Torch", x, y); Assert.True(Act(t, "ExtinguishTorch")); return t; }
        Entity ColdCoals() { var c = Place("SpreadCookingCoals"); c.GetPart<FuelPart>().FuelMass = 10; c.GetPart<ThermalPart>().Temperature = 25; return c; }
        string SparkRow(Entity striker, string direction) => Actions(striker).Single(a => a.Name == "StrikeSpark" && a.Display == "strike a spark " + direction).Command;
        int Records(string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = kind, Limit = 50 }).Records.Count;
        void ExposeOil(int x = 11)
        {
            Zone.TileState.WriteCoating(x, 10, Oil, 5);
            var cell = Zone.GetCell(x, 10);
            cell.IsVisible = cell.Explored = true;
        }

        // ── the blueprint is a small finite tool, not a fire ──

        [Test] public void TheShippedBlueprintIsASmallFiniteToolAndNotAFireOrAStack()
        {
            var s = Factory.CreateEntity("FlintStriker"); Assert.NotNull(s); var part = s.GetPart<FlintStrikerPart>(); Assert.NotNull(part);
            Assert.AreEqual(20, part.Strikes); Assert.AreEqual(20, part.MaxStrikes); Assert.True(s.GetPart<PhysicsPart>().Takeable); Assert.LessOrEqual(s.GetPart<PhysicsPart>().Weight, 2);
            Assert.False(s.HasPart<StackerPart>(), "a tool with its own wear never merges into a stack that would average it away");
            Assert.False(s.HasPart<ThermalPart>() || s.HasPart<FuelPart>() || s.HasPart<LightSourcePart>(), "it is not itself a flame");
            Assert.That(s.GetPart<CommercePart>().Value, Is.InRange(5, 40));
        }

        // ── the shared ignition lookup ──

        [Test] public void ATorchLightsFromTheStrikerWhereNoFireBurnsAndSpendsOneStrike()
        {
            var torch = DarkTorch(); var s = Striker(); Assert.False(torch.GetPart<ThermalPart>().IsAflame);
            Assert.True(Act(torch, "LightTorch"), string.Join("|", MessageLog.GetRecent(2))); Assert.True(torch.GetPart<ThermalPart>().IsAflame); Assert.True(torch.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(19, Strikes(s), "exactly one strike for one lighting");
        }

        [Test] public void ARealFireIsUsedBeforeTheStrikerAndCostsNoStrike_Counter()
        {
            var torch = DarkTorch(); var s = Striker(); Place("SpreadCookingCoals", 9, 10);
            var fireCell = Zone.GetCell(9, 10); fireCell.IsVisible = fireCell.Explored = true;
            Assert.True(Act(torch, "LightTorch")); Assert.True(torch.GetPart<ThermalPart>().IsAflame); Assert.AreEqual(20, Strikes(s), "a burning fire in reach is free; the flint is kept");
        }

        [Test] public void WithoutAStrikerOrAFireTheTorchStillRefuses_Counter()
        {
            var torch = DarkTorch(); Assert.False(Act(torch, "LightTorch")); Assert.False(torch.GetPart<ThermalPart>().IsAflame);
            StringAssert.Contains("burning fire", string.Join("|", MessageLog.GetRecent(3)));
        }

        [Test] public void ASpentStrikerLightsNothingAndKeepsItsRefusal()
        {
            var torch = DarkTorch(); var s = Striker(0); Assert.False(Act(torch, "LightTorch")); Assert.False(torch.GetPart<ThermalPart>().IsAflame); Assert.AreEqual(0, Strikes(s));
        }

        [Test] public void AWetStrikerWillNotSpark_ButADryOneInTheSamePackWill()
        {
            var torch = DarkTorch(); var wet = Striker(); Assert.True(wet.ApplyEffect(new WetEffect(1f))); Assert.False(Act(torch, "LightTorch")); Assert.AreEqual(20, Strikes(wet), "a refusal costs nothing");
            var dry = Striker(5); Assert.True(Act(torch, "LightTorch")); Assert.AreEqual(4, Strikes(dry), "the usable striker is the one that is spent"); Assert.AreEqual(20, Strikes(wet));
        }

        [Test] public void AFrozenStrikerWillNotSpark()
        {
            var torch = DarkTorch(); var s = Striker(); s.AddPart(new MaterialPart { MaterialTagsRaw = "Metal" }); Assert.True(s.ApplyEffect(new FrozenEffect(1))); Assert.False(Act(torch, "LightTorch")); Assert.AreEqual(20, Strikes(s));
        }

        [Test] public void AStrikerOnTheGroundOrAnotherCarriersPackIsNotAFlameInReach_Counter()
        {
            var torch = DarkTorch(); var s = Factory.CreateEntity("FlintStriker"); Assert.True(Zone.AddEntity(s, 12, 10)); Assert.False(Act(torch, "LightTorch"), "it must be carried by the one who lights");
            var other = Factory.CreateEntity("Player"); Assert.True(Zone.AddEntity(other, 5, 5)); var held = Factory.CreateEntity("FlintStriker"); Assert.True(other.GetPart<InventoryPart>().AddObject(held)); Assert.False(Act(torch, "LightTorch"));
            Assert.AreEqual(20, held.GetPart<FlintStrikerPart>().Strikes);
        }

        [Test] public void ColdCoalsRelightFromTheStrikerAndNoRowAppearsWithoutIt()
        {
            var coals = ColdCoals(); Assert.False(Actions(coals).Any(a => a.Command == "RelightCookingFire"), "no flame in reach, no relight row");
            var s = Striker(); Assert.True(Actions(coals).Any(a => a.Command == "RelightCookingFire")); Assert.True(Act(coals, "RelightCookingFire"), string.Join("|", MessageLog.GetRecent(2)));
            Assert.AreEqual(450, coals.GetPart<ThermalPart>().Temperature); Assert.AreEqual(10, coals.GetPart<FuelPart>().FuelMass, "relighting spends a strike, not the fuel"); Assert.AreEqual(19, Strikes(s));
        }

        [Test] public void TheRelightRowSaysWhenItWillSpendAStrikeAndNotWhenAFireIsUsed()
        {
            var coals = ColdCoals(); var s = Striker(); StringAssert.Contains("(1 strike, 20 left)", Actions(coals).Single(a => a.Command == "RelightCookingFire").Display);
            Pack.RemoveObject(s); Place("Campfire", 9, 10);
            var fireCell = Zone.GetCell(9, 10); fireCell.IsVisible = fireCell.Explored = true;
            Assert.False(Actions(coals).Single(a => a.Command == "RelightCookingFire").Display.Contains("strike"), "a real fire costs nothing");
        }

        [Test] public void AStrikeSpentInALightingThatLaterFailsIsGivenBack()
        {
            var torch = DarkTorch(); var s = Striker(); FailAfter(); Assert.False(Act(torch, "LightTorch")); Assert.AreEqual(20, Strikes(s), "an outer failure rolls the strike back"); Assert.False(torch.GetPart<ThermalPart>().IsAflame);
        }

        // ── a spark into the world: only where it would do something, through the shared reactions ──

        [Test] public void SparkRowsAppearOnlyForAdjacentCellsWhereHeatWouldIgnite()
        {
            var s = Striker(); Assert.False(Actions(s).Any(a => a.Name == "StrikeSpark"), "nothing here would catch, so no row invites a wasted strike");
            ExposeOil(); ExposeOil(14); // one adjacent, one out of reach
            var rows = Actions(s).Where(a => a.Name == "StrikeSpark").ToArray(); Assert.AreEqual(1, rows.Length); Assert.AreEqual("strike a spark east", rows[0].Display);
            Assert.True(TileReactionSystem.HeatWouldIgnite(Zone, 11, 10)); Assert.False(TileReactionSystem.HeatWouldIgnite(Zone, 12, 10));
            Assert.AreEqual(ActionTime.OneAction, rows[0].Time);
        }

        [Test] public void ARowWarnsWhenYouAreStandingInTheSlickYouAreAboutToLight()
        {
            var s = Striker(); ExposeOil(); Assert.AreEqual("strike a spark east", Actions(s).Single(a => a.Name == "StrikeSpark").Display);
            ExposeOil(10); Assert.AreEqual("strike a spark east (underfoot)", Actions(s).Single(a => a.Name == "StrikeSpark" && a.Display.Contains("east")).Display);
        }

        [Test] public void ASparkLightsAnOilSlickThroughTheSharedReactionAndSpendsOneStrike()
        {
            var s = Striker(); ExposeOil(); Assert.False(Zone.TileState.HasResidue(11, 10, "embers"));
            Assert.True(Act(s, SparkRow(s, "east")), string.Join("|", MessageLog.GetRecent(2)));
            Assert.False(Zone.TileState.HasCoating(11, 10, Oil), "the slick burned"); Assert.True(Zone.TileState.HasResidue(11, 10, "embers")); Assert.AreEqual(19, Strikes(s));
            Assert.AreEqual(1, Records("StrikerSpark"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FlintGestureUsesThePaidCellAfterTheOilIsConsumed(bool rollback)
        {
            var tool = Striker();
            ExposeOil(9);
            var target = Zone.GetCell(9, 10);
            var calls = new List<(Cell, ToolGesture, string, int, bool)>();
            void Observe(Entity actor, Zone zone, Cell site, ToolGesture action, string material)
                => calls.Add((site, action, material, Strikes(tool), zone.TileState.HasResidue(9, 10, "embers")));
            EntityVisualHooks.ToolCallback += Observe;
            try
            {
                var row = CellMenu(9, 10).Single(a => a.Name == "LightCell" && a.Via == tool);
                Assert.IsEmpty(calls);
                if (rollback) FailAfter();
                Assert.That(ChooseRow(row, 9, 10), Is.EqualTo(!rollback));
                Assert.That(Zone.TileState.HasCoating(9, 10, Oil), Is.EqualTo(rollback));
                if (rollback) { Assert.IsEmpty(calls); Assert.AreEqual(20, Strikes(tool)); }
                else CollectionAssert.AreEqual(new[] { (target, ToolGesture.StrikeFlint, Oil, 19, true) }, calls);
            }
            finally { EntityVisualHooks.ToolCallback -= Observe; }
        }

        [TestCase("Torch", ToolGesture.LightTorch)]
        [TestCase("WickrushCandle", ToolGesture.LightCandle)]
        public void HeldLightMeetsOnlyTheSelectedFlame(string id, ToolGesture gesture)
        {
            var item = Carry(id);
            Assert.True(InventorySystem.Equip(Actor,item));
            if (item.GetPart<LightSourcePart>().Enabled) Assert.True(Act(item,"ExtinguishTorch"));
            // The free flame selected from the pack would be west. Select east
            // explicitly, then cool it while the old menu row is still open.
            Place("SpreadCookingCoals",9,10);
            var east = Place("SpreadCookingCoals",11,10);
            foreach (var x in new[] { 9,11 })
                Zone.GetCell(x,10).IsVisible = Zone.GetCell(x,10).Explored = true;
            var target = Zone.GetEntityCell(east);
            var calls = new List<(Cell, ToolGesture, string, bool)>();
            void Observe(Entity actor, Zone zone, Cell site, ToolGesture action, string material)
                => calls.Add((site, action, material, item.GetPart<TorchLightPart>().ControlledFlameActive));
            EntityVisualHooks.ToolCallback += Observe;
            try
            {
                var row = CellMenu(11,10).Single(a => a.Name == "Light" && a.Via == item);
                bool Light() => InventorySystem.ExecuteCommand(
                    new PerformInventoryActionCommand(item,row.Command,target), Actor,Zone).Success;
                StringAssert.Contains(east.ID,row.Command);
                east.GetPart<ThermalPart>().Temperature = 25;
                Assert.False(Light());
                Assert.IsEmpty(calls);
                east.GetPart<ThermalPart>().Temperature = 500;
                Assert.True(Light());
                Assert.False(Light());
                CollectionAssert.AreEqual(new[] { (target, gesture, east.BlueprintName, true) }, calls);
            }
            finally { EntityVisualHooks.ToolCallback -= Observe; }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CarriedStrikerMeetsAnEquippedWickOnlyAfterPayment(bool rollback)
        {
            var light = Carry("WickrushCandle");
            Assert.True(InventorySystem.Equip(Actor,light));
            var flint = Striker();
            var calls = new List<(Cell, ToolGesture, string, int)>();
            void Observe(Entity actor, Zone zone, Cell site, ToolGesture action, string material)
                => calls.Add((site, action, material, Strikes(flint)));
            EntityVisualHooks.ToolCallback += Observe;
            try
            {
                if (rollback) FailAfter();
                Assert.That(Act(light,"LightTorch"), Is.EqualTo(!rollback));
                if (rollback) { Assert.IsEmpty(calls); Assert.AreEqual(20,Strikes(flint)); }
                else CollectionAssert.AreEqual(new[] { (Zone.GetEntityCell(Actor), ToolGesture.LightCandle, "FlintStriker", 19) }, calls);
            }
            finally { EntityVisualHooks.ToolCallback -= Observe; }
        }

        [Test] public void ASparkIntoACellWithNothingToCatchIsRefusedAndKeepsTheStrike_Counter()
        {
            var s = Striker(); ExposeOil(); string row = SparkRow(s, "east");
            Zone.TileState.RemoveCoating(11, 10, Oil); Assert.False(Act(s, row), "the slick is gone by the time of the strike"); Assert.AreEqual(20, Strikes(s)); Assert.AreEqual(1, Records("StrikerRejected"));
        }

        [Test] public void AStaleSparkSelectionAfterMovingIsRefused()
        {
            var s = Striker(); ExposeOil(); string row = SparkRow(s, "east"); Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 15, 15));
            Assert.False(Act(s, row)); Assert.AreEqual(20, Strikes(s)); Assert.True(Zone.TileState.HasCoating(11, 10, Oil));
        }

        [Test] public void AWetStrikerOffersNoUsableSparkRowButSaysWhy()
        {
            var s = Striker(); ExposeOil(); Assert.True(s.ApplyEffect(new WetEffect(1f))); Assert.False(Actions(s).Any(a => a.Name == "StrikeSpark" && !a.IsDisabled));
            var why = Actions(s).Single(a => a.Name == "StrikeSpark"); Assert.True(why.IsDisabled); StringAssert.Contains("wet", why.DisabledReason);
            s.GetEffect<WetEffect>().Moisture = 0f; s.RemoveEffect<WetEffect>(); s.GetPart<FlintStrikerPart>().Strikes = 0; StringAssert.Contains("worn", Actions(s).Single(a => a.Name == "StrikeSpark").DisabledReason);
        }

        [Test] public void AnUnusableStrikerShowsNoRefusalRowWhereNothingWouldCatch_Counter()
        {
            var s = Striker(0); Assert.False(Actions(s).Any(a => a.Name == "StrikeSpark"));
        }

        [Test] public void ColdAlreadyOnAnOilCellEatsTheSparkSoNoRowInvitesAWastedStrike()
        {
            var s = Striker(); ExposeOil(); Zone.TileState.AddCold(11, 10, 1);
            Assert.False(TileReactionSystem.HeatWouldIgnite(Zone, 11, 10), "heat 1 meets cold 1 and both cancel"); Assert.False(Actions(s).Any(a => a.Name == "StrikeSpark" && !a.IsDisabled));
            Zone.TileState.AddHeat(11, 10, 1); Assert.True(TileReactionSystem.HeatWouldIgnite(Zone, 11, 10), "with heat already there the spark clears the cold");
        }

        // ── knapping: the way to renew it uses a spent part, not a free refill ──

        [Test] public void KnappingRestoresStrikesAtOneIronSpikeAndOnlyWhenWorn()
        {
            var s = Striker(5); Assert.False(Actions(s).Any(a => a.Name == "KnapStriker" && !a.IsDisabled), "no spike, no row");
            Carry("IronSpikeComponent"); var row = Actions(s).Single(a => a.Name == "KnapStriker"); StringAssert.Contains("spike", row.Display); StringAssert.Contains("+10", row.Display);
            Assert.True(Act(s, row.Command)); Assert.AreEqual(15, Strikes(s), "ten strikes for one spike"); Assert.AreEqual(0, Count("IronSpikeComponent"));
            Carry("IronSpikeComponent"); Assert.True(Act(s, Actions(s).Single(a => a.Name == "KnapStriker").Command)); Assert.AreEqual(20, Strikes(s), "never above the maximum");
            Carry("IronSpikeComponent"); Assert.False(Actions(s).Any(a => a.Name == "KnapStriker" && !a.IsDisabled), "a full striker offers no knapping"); Assert.AreEqual(1, Count("IronSpikeComponent"));
        }

        [Test] public void AKnapThatLaterFailsKeepsTheSpikeAndTheStrikes()
        {
            var s = Striker(5); Carry("IronSpikeComponent"); string row = Actions(s).Single(a => a.Name == "KnapStriker").Command; FailAfter();
            Assert.False(Act(s, row)); Assert.AreEqual(5, Strikes(s)); Assert.AreEqual(1, Count("IronSpikeComponent"));
        }

        void EnterOpenBenchGround()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            string id = Enumerable.Range(0, WorldMap.Width * WorldMap.Height)
                .Select(i => WorldMap.ToZoneID(i % WorldMap.Width, i / WorldMap.Width, 0))
                .First(candidate => HeldPlaceZones.Classify(manager, candidate) == HeldPlaceZoneClass.WildSurface);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone(id);
            for (int x = 8; x <= 13; x++)
                for (int y = 8; y <= 13; y++)
                {
                    Place("Grass", x, y);
                    var cell = Zone.GetCell(x, y);
                    cell.IsVisible = cell.Explored = true;
                }
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { [id] = Zone }, id,
                new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = Zone;
        }

        void SetDownBench(Entity bench)
        {
            var row = Actions(bench).Single(a => a.Name == "SetDownFixture" && a.Display == "set down east");
            Assert.True(Act(bench, row.Command));
            var cell = Zone.GetEntityCell(bench);
            Assert.NotNull(cell);
            cell.IsVisible = cell.Explored = true;
            Assert.True(ForgePart.IsNearForge(Actor, Zone));
        }

        static bool BenchServiceRow(InventoryAction row) => !row.IsDisabled
            && row.Display.IndexOf("service striker at bench", StringComparison.OrdinalIgnoreCase) >= 0;

        InventoryAction BenchServiceChoice(Entity striker)
        {
            var rows = Actions(striker).Where(BenchServiceRow).ToArray();
            Assert.That(rows, Has.Length.EqualTo(1), "An installed cold bench should offer a separate striker service.");
            return rows[0];
        }

        [TestCase(0, 15)]
        [TestCase(8, 20)]
        public void BenchStrikerServiceImprovesOneExactToolAndKeepsPortableKnapping(int before, int after)
        {
            EnterOpenBenchGround();
            var bench = Carry("CampBench");
            var striker = Striker(before);
            var spareStriker = Striker(4);
            var spike = Carry(Spike);
            var spareSpike = Carry(Spike);
            Assert.False(ForgePart.IsNearForge(Actor, Zone));
            Assert.False(Actions(striker).Any(BenchServiceRow));

            SetDownBench(bench);
            var portable = Actions(striker).Single(a => a.Name == "KnapStriker" && !a.IsDisabled);
            Assert.That(portable.Display, Does.Contain("+10"));
            var service = BenchServiceChoice(striker);
            Assert.That(service.Display + " " + service.Hint, Does.Contain("+" + (after - before)));
            Assert.True(Act(striker, service.Command));
            Assert.AreEqual(after, Strikes(striker));
            Assert.AreEqual(4, Strikes(spareStriker));
            Assert.AreEqual(1, new[] { spike, spareSpike }.Count(Pack.Contains));
            Assert.AreEqual(1, Count(Spike));
            Assert.That(Pack.Objects, Does.Contain(striker));
            Assert.That(Zone.GetEntityCell(bench), Is.SameAs(Zone.GetCell(11, 10)));
            Assert.False(Act(striker, service.Command));
            Assert.AreEqual(1, Count(Spike));
        }

        [TestCase(10)]
        [TestCase(12)]
        public void BenchStrikerServiceIsOfferedOnlyForMoreThanThePortableGain(int before)
        {
            EnterOpenBenchGround();
            SetDownBench(Carry("CampBench"));
            var striker = Striker(before);
            Carry(Spike);

            var rows = Actions(striker);
            Assert.False(rows.Any(BenchServiceRow));
            var portable = rows.Single(a => a.Name == "KnapStriker" && !a.IsDisabled);
            Assert.True(Act(striker, portable.Command));
            Assert.AreEqual(20, Strikes(striker));
            Assert.Zero(Count(Spike));
        }

        [TestCase("packed")]
        [TestCase("moved")]
        [TestCase("spike replaced")]
        [TestCase("bench fault")]
        public void BenchStrikerServiceRefusesAChangedChoiceWithoutSpending(string change)
        {
            EnterOpenBenchGround();
            var bench = Carry("CampBench");
            SetDownBench(bench);
            var striker = Striker(3);
            var spike = Carry(Spike);
            var row = BenchServiceChoice(striker);
            var currentSpike = spike;
            switch (change)
            {
                case "packed":
                    Assert.True(Act(bench, "TakeUp|" + Uri.EscapeDataString(Zone.ZoneID) + "|" + bench.ID));
                    Assert.That(Pack.Objects, Does.Contain(bench));
                    Assert.False(ForgePart.IsNearForge(Actor, Zone));
                    break;
                case "moved":
                    Assert.True(Zone.MoveEntity(bench, 10, 11));
                    break;
                case "spike replaced":
                    Assert.True(Pack.RemoveObject(spike));
                    Assert.True(Zone.AddEntity(spike, 9, 10));
                    currentSpike = Carry(Spike);
                    break;
                case "bench fault":
                    bench.AddPart(new RepairablePart { Repaired = false });
                    Assert.False(ForgePart.IsNearForge(Actor, Zone));
                    break;
            }
            int tick = Clock.TickCount;

            Assert.False(Act(striker, row.Command));
            Assert.AreEqual(3, Strikes(striker));
            Assert.That(Pack.Objects, Does.Contain(currentSpike));
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.True(Actions(striker).Any(a => a.Name == "KnapStriker" && !a.IsDisabled));
            if (change == "packed" || change == "bench fault") Assert.False(Actions(striker).Any(BenchServiceRow));
        }

        [TestCase(false)] [TestCase(true)]
        public void BenchStrikerServiceRollsBackTheExactToolAndSpikeAfterALateChange(bool labelChange)
        {
            EnterOpenBenchGround();
            var bench = Carry("CampBench");
            SetDownBench(bench);
            var striker = Striker(3);
            var toolState = striker.GetPart<FlintStrikerPart>();
            var otherStriker = Striker(6);
            var spike = Carry(Spike);
            var spikePhysics = spike.GetPart<PhysicsPart>();
            var row = BenchServiceChoice(striker);
            var fault = new RepairablePart { Repaired = false };
            var label = new StorageLabelPart { Mode = (int)StorageLabelMode.ColorMark, ColorIndex = 2 };
            string lastMessage = MessageLog.GetLast();
            var tx = new InventoryTransaction();
            var action = GameEvent.New("InventoryAction");
            try
            {
                action.SetParameter("Actor", (object)Actor);
                action.SetParameter("Zone", (object)Zone);
                action.SetParameter("Command", row.Command);
                action.SetParameter("InventoryTransaction", (object)tx);
                striker.FireEvent(action);
                Assert.True(action.Handled);
                Assert.AreEqual(18, Strikes(striker));
                Assert.False(Pack.Contains(spike));
                Assert.IsNull(spikePhysics.InInventory);
                Assert.AreEqual(lastMessage, MessageLog.GetLast());

                if (labelChange) striker.AddPart(label);
                else
                {
                    bench.AddPart(fault);
                    Assert.False(ForgePart.IsNearForge(Actor, Zone));
                }
                Assert.Throws<InvalidOperationException>(tx.Commit);
                Assert.False(tx.ActionCommitted);
            }
            finally
            {
                action.Release();
                tx.Rollback();
            }

            Assert.True(tx.IsRolledBack);
            if (labelChange) Assert.That(striker.GetPart<StorageLabelPart>(), Is.SameAs(label));
            else Assert.That(bench.GetPart<RepairablePart>(), Is.SameAs(fault));
            Assert.That(striker.GetPart<FlintStrikerPart>(), Is.SameAs(toolState));
            Assert.AreEqual(3, Strikes(striker));
            Assert.AreEqual(6, Strikes(otherStriker));
            Assert.That(Pack.Objects.Single(item => item.BlueprintName == Spike), Is.SameAs(spike));
            Assert.That(spike.GetPart<PhysicsPart>(), Is.SameAs(spikePhysics));
            Assert.That(spikePhysics.InInventory, Is.SameAs(Actor));
            Assert.AreEqual(lastMessage, MessageLog.GetLast());
        }

        // ── state, reader, save, stock, diagnostics ──

        [Test] public void TheReaderStatesTheStrikesLeft()
        {
            var s = Striker(7); var lines = new List<string>(); StateReader.Collect(s, false, Zone, Zone.GetEntityCell(Actor), Actor, lines);
            Assert.True(lines.Any(l => l.Contains("7 strikes")), string.Join(" / ", lines)); s.GetPart<FlintStrikerPart>().Strikes = 0; lines.Clear(); StateReader.Collect(s, false, Zone, Zone.GetEntityCell(Actor), Actor, lines);
            Assert.True(lines.Any(l => l.ToLowerInvariant().Contains("worn")), string.Join(" / ", lines));
        }

        [Test] public void StrikesAreSavedPublicFieldsAndRoundTrip()
        {
            var s = Factory.CreateEntity("FlintStriker"); s.GetPart<FlintStrikerPart>().Strikes = 6; var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(s);
            Assert.AreEqual(6, copy.GetPart<FlintStrikerPart>().Strikes); Assert.AreEqual(20, copy.GetPart<FlintStrikerPart>().MaxStrikes);
        }

        [Test] public void TheTinkerStocksItAboutAsOftenAsItsChance()
        {
            LootTableRegistry.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot/LootTables.json")));
            int with = 0, runs = 600; for (int seed = 0; seed < runs; seed++) if (LootTableRegistry.Roll("TinkerStock", new System.Random(seed)).Contains("FlintStriker")) with++;
            Assert.That(with, Is.InRange(runs * 30 / 100, runs * 50 / 100));
        }

        [Test] public void EveryStrikerLightingLeavesADiagRecordAndIsNotCountedAsASpark()
        {
            var torch = DarkTorch(); Assert.False(Act(torch, "LightTorch")); var s = Striker(); Assert.True(Act(torch, "LightTorch"));
            Assert.AreEqual(1, Records("StrikerLit")); Assert.AreEqual(0, Records("StrikerSpark"), "lighting a torch is not a spark into a cell");
        }
        [Test]
        public void LightPreviewShowsTheLastStrikeAndRespectsTheSpentFlint()
        {
            var torch = DarkTorch();
            var flint = Striker(1);
            var row = Actions(torch).Single(a => a.Name == "Light");
            Assert.That(row.Display + " " + row.Hint, Does.Contain("1 strike").And.Contain("1 left"));
            Assert.AreEqual(1, Strikes(flint));
            Assert.True(Act(torch, row.Command));
            Assert.AreEqual(0, Strikes(flint));
            Assert.True(Act(torch, "ExtinguishTorch"));
            var spent = Actions(torch).Single(a => a.Name == "Light");
            Assert.True(spent.IsDisabled);
            Assert.That(spent.DisabledReason, Does.Contain("knap"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LightPreviewLateWetnessOnTheToolOrFlintCancelsLightingAndPreservesTheChange(bool wetFlint)
        {
            var torch = DarkTorch();
            var flint = Striker(1);
            var changed = wetFlint ? flint : torch;
            var row = Actions(torch).Single(a => a.Name == "Light");
            Actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID == "AfterInventoryAction") changed.ApplyEffect(new WetEffect(1));
                }
            });
            Assert.False(Act(torch, row.Command));
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(1, Strikes(flint));
            Assert.True(changed.HasEffect<WetEffect>());
        }

        [Test]
        public void LightPreviewChangedStrikeBalanceKeepsOnlyTheIndependentDebit()
        {
            var torch = DarkTorch();
            var flint = Striker(3);
            var row = Actions(torch).Single(a => a.Name == "Light");
            Actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID == "AfterInventoryAction") flint.GetPart<FlintStrikerPart>().Strikes--;
                }
            });
            Assert.False(Act(torch, row.Command));
            Assert.AreEqual(2, Strikes(flint));
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LightPreviewCannotSubstituteAnotherStrikerForTheQuotedSource(bool freeFire)
        {
            var torch = DarkTorch();
            var flint = Striker(2);
            var spare = Striker(5);
            var fire = freeFire ? Place("SpreadCookingCoals", 9, 10) : null;
            Zone.GetCell(9, 10).IsVisible = Zone.GetCell(9, 10).Explored = true;
            var row = Actions(torch).Single(a => a.Name == "Light");
            Assert.False(row.IsDisabled);
            Assert.That(row.Display, Does.Contain(freeFire ? "nearby fire" : "1 strike"));
            Actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID != "BeforeInventoryAction") return;
                    if (fire != null) Zone.RemoveEntity(fire);
                    else flint.ApplyEffect(new WetEffect(1));
                }
            });
            Assert.False(Act(torch, row.Command));
            Assert.AreEqual(2, Strikes(flint));
            Assert.AreEqual(5, Strikes(spare));
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
        }

    }
}
