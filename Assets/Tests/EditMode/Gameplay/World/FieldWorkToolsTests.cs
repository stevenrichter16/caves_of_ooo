using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class FieldWorkToolsTests : FiftyWorldFixture
    {
        EntityFactory oldForge;
        [SetUp] public void PrepareTools()
        {
            foreach(var c in Zone.Cells){c.IsVisible=true;c.Explored=true;}
            oldForge=ForgePart.Factory;ForgePart.Factory=Factory;MaterialProcessRegistry.ResetForTests();
            TileReactionSystem.ResetForTests();
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Data/TileReactions/Reactions.json")));
        }
        [TearDown] public void RestoreTools(){TileReactionSystem.ResetForTests();ForgePart.Factory=oldForge;MaterialProcessRegistry.ResetForTests();}

        [TestCase("make_hearth_nozzle", "HearthNozzle", 2)]
        [TestCase("make_steam_condenser", "SteamCondenser", 1)]
        public void SetAsideSpikeExplainsWhyReadyRecipesWaitAndTakingItBackEnablesThem(string recipe, string product, int units)
        {
            Place("TinkersForge");
            var spike = Carry("IronSpikeComponent");
            var clay = Carry("FireClay");
            clay.GetPart<StackerPart>().StackCount = units;
            string prefix = "MaterialProcess|" + recipe + "|";
            string previous = Choice(spike, prefix);
            Assert.IsTrue(CraftingMarkPart.Toggle(spike));
            var marker = spike.GetPart<CraftingMarkPart>();

            var choices = Actions(spike);
            var blocked = choices.SingleOrDefault(row => row.Name == recipe);
            Assert.That(blocked, Is.Not.Null);
            Assert.That(blocked.DisabledCode, Is.EqualTo("crafting-reserved"));
            StringAssert.Contains("Take back (crafting)", blocked.DisabledReason);
            Assert.That(choices.Any(row => row.Command.StartsWith(prefix)), Is.False);
            Assert.That(Act(spike, previous), Is.False);
            Assert.AreSame(marker, spike.GetPart<CraftingMarkPart>());
            Assert.That(Count("FireClay"), Is.EqualTo(units));

            Assert.IsFalse(CraftingMarkPart.Toggle(spike));
            Assert.That(Act(spike, Choice(spike, prefix)), Is.True);
            Assert.That(Count("FireClay"), Is.Zero);
            Assert.That(Count("IronSpikeComponent"), Is.Zero);
            Assert.That(Count(product), Is.EqualTo(1));
        }

        [TestCase("short")]
        [TestCase("noncanonical")]
        [TestCase("foreign-marker")]
        public void ReadyRecipeReservationDoesNotReplaceOtherRefusalReasons(string failure)
        {
            Place("TinkersForge");
            var spike = Carry("IronSpikeComponent");
            var clay = Carry("FireClay");
            CraftingMarkPart.Toggle(spike);
            if (failure == "noncanonical")
            {
                clay.GetPart<StackerPart>().StackCount = 2;
                spike.SetIntProperty("UnrepresentedMaterialState", 1);
            }
            if (failure == "foreign-marker")
            {
                clay.GetPart<StackerPart>().StackCount = 2;
                spike.GetPart<CraftingMarkPart>().ParentEntity = clay;
            }

            var row = Actions(spike).SingleOrDefault(action => action.Name == "make_hearth_nozzle");
            if (failure == "short") Assert.That(row?.DisabledCode, Is.EqualTo("short"));
            else Assert.That(row, Is.Null);
            Assert.That(CraftingMarkPart.IsMarked(spike), Is.True);
        }

        Entity Hearth()
        {
            var h=Place("CampHearth",9,10);h.GetPart<FuelPart>().FuelMass=15;h.GetPart<ThermalPart>().Temperature=450;
            if(!h.HasPart<InstallationMarkerPart>())h.AddPart(new InstallationMarkerPart());h.GetPart<InstallationMarkerPart>().Origin=HeldFixtureActions.PlayerOrigin;if(!h.HasPart<InstallablePart>())h.AddPart(new InstallablePart());h.GetPart<InstallablePart>().State=InstallablePart.Installed;h.GetPart<PhysicsPart>().Takeable=false;return h;
        }
        string Row(Entity tool,string prefix,int x=11,int y=10)=>Choice(tool,prefix,a=>a.Command.Contains("|"+x+"|"+y+"|"));
        int Stored(Entity tool)=>Convert.ToInt32(tool.Parts.Single(p=>p.Name=="FieldWorkTool").GetType().GetField("Charge").GetValue(tool.Parts.Single(p=>p.Name=="FieldWorkTool")));
        [TestCase("HearthNozzle")] [TestCase("DischargeRod")] [TestCase("SteamCondenser")]
        public void ReusableToolsHaveExplicitUsesAndDoNotInventLightOrFuel(string blueprint)
        {
            var tool=Carry(blueprint);Assert.True(tool.HasPart("FieldWorkTool"));Assert.AreEqual(ItemCategory.Tools,ItemCategory.GetCategory(tool));
            Assert.False(tool.HasPart<FuelPart>());Assert.False(tool.HasPart<LightSourcePart>());
            Assert.False(tool.HasPart<StackerPart>());Assert.IsNotEmpty(UseGuides.SectionText(tool,Zone,null,Actor));
        }
        [Test] public void NozzleSpendsFiveActualFuelAndThawsThroughSharedTileRules()
        {
            var h=Hearth();var tool=Carry("HearthNozzle");Zone.TileState.WriteCoating(11,10,"ice",5);
            Assert.True(Act(tool,Row(tool,"DirectHearthHeat|")));Assert.AreEqual(10,h.GetPart<FuelPart>().FuelMass);
            Assert.False(Zone.TileState.HasCoating(11,10,"ice"));Assert.AreEqual(0,PoolUnits());
        }

        [Test]
        public void NozzleShowsHeatIceInBothMenusAndRetainsOrdinaryHeatForOtherGround()
        {
            var hearth = Hearth();
            var tool = Carry("HearthNozzle");
            Zone.TileState.WriteCoating(11, 10, "ice", 5);
            var rows = Actions(tool).Where(action => action.Command.StartsWith("DirectHearthHeat|")).ToArray();
            var thaw = rows.Single(action => action.ActsOnCell(11, 10));
            var direct = rows.Single(action => action.ActsOnCell(10, 11));
            var worldThaw = CellMenu(11, 10).Single(action => action.Via == tool && action.Command.StartsWith("DirectHearthHeat|"));

            Assert.That(thaw.Display, Does.Contain("heat ice").IgnoreCase);
            Assert.That(thaw.Display, Does.Contain("5 fuel"));
            Assert.That(thaw.Hint, Does.Contain("thaw").IgnoreCase);
            Assert.That(thaw.Hint, Does.Contain("water").IgnoreCase);
            Assert.That(worldThaw.Display, Does.Contain("heat ice").IgnoreCase);
            Assert.That(direct.Display, Does.Contain("direct hearth heat").IgnoreCase);
            Assert.That(thaw.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(worldThaw.Time, Is.EqualTo(thaw.Time));
            Assert.That(direct.Time, Is.EqualTo(thaw.Time));
            Assert.AreEqual(15f, hearth.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(5, Zone.TileState.CoatingTurns(11, 10, "ice"));
        }

        [TestCase(false, true)] [TestCase(true, false)]
        public void HiddenOrUnexploredIceNeverOffersAHeatRow(bool visible, bool explored)
        {
            Hearth();
            var tool = Carry("HearthNozzle");
            var cell = Zone.GetCell(11, 10);
            Zone.TileState.WriteCoating(cell.X, cell.Y, "ice", 5);
            cell.IsVisible = visible;
            cell.Explored = explored;

            Assert.False(Actions(tool).Any(action => action.Command.StartsWith("DirectHearthHeat|") && action.ActsOnCell(cell.X, cell.Y)));
            Assert.False(CellMenu(cell.X, cell.Y).Any(action => action.Via == tool && action.Command.StartsWith("DirectHearthHeat|")));
            Assert.AreEqual(5, Zone.TileState.CoatingTurns(cell.X, cell.Y, "ice"));
        }

        [TestCase(false)] [TestCase(true)]
        public void AThawQuoteCannotSpendFuelAfterIceMeltsEvenWithOilStillPresent(bool meltsDuringAction)
        {
            var hearth = Hearth();
            var fuel = hearth.GetPart<FuelPart>();
            var tool = Carry("HearthNozzle");
            Zone.TileState.WriteCoating(11, 10, "oil", 12);
            Zone.TileState.WriteCoating(11, 10, "ice", 5);
            string command = Row(tool, "DirectHearthHeat|");
            string afterMelt = null;
            void Melt()
            {
                Assert.True(Zone.TileState.RemoveCoating(11, 10, "ice"));
                afterMelt = Zone.TileState.ToSaveString();
            }
            if (meltsDuringAction)
            {
                Actor.AddPart(new Probe { Run = e =>
                {
                    if (e.ID != "AfterInventoryAction") return;
                    Assert.AreEqual(10f, fuel.FuelMass, "The five fuel has been staged before the ice melts.");
                    Melt();
                } });
            }
            else Melt();

            Assert.False(Act(tool, command));
            Assert.NotNull(afterMelt);
            Assert.AreEqual(afterMelt, Zone.TileState.ToSaveString());
            Assert.AreEqual(12, Zone.TileState.CoatingTurns(11, 10, "oil"));
            Assert.AreEqual(15f, fuel.FuelMass);
        }

        [Test]
        public void NewIceInvalidatesTheOrdinaryHeatQuoteButAFreshThawQuoteWorks()
        {
            var hearth = Hearth();
            var tool = Carry("HearthNozzle");
            string ordinary = Row(tool, "DirectHearthHeat|");
            Zone.TileState.WriteCoating(11, 10, "ice", 5);
            string frozen = Zone.TileState.ToSaveString();

            Assert.False(Act(tool, ordinary));
            Assert.AreEqual(15f, hearth.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(frozen, Zone.TileState.ToSaveString());
            string thaw = Row(tool, "DirectHearthHeat|");
            Assert.AreNotEqual(ordinary, thaw);
            Assert.True(Act(tool, thaw));
            Assert.False(Zone.TileState.HasCoating(11, 10, "ice"));
            Assert.AreEqual(10f, hearth.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(0, PoolUnits());
        }

        [TestCase("oil dries", false)]
        [TestCase("oil dries", true)]
        [TestCase("oil arrives", false)]
        [TestCase("cold arrives", true)]
        public void NozzleRechecksWhetherTheQuotedTargetCanIgnite(string change, bool duringPayment)
        {
            var hearth = Hearth();
            var fuel = hearth.GetPart<FuelPart>();
            var tool = Carry("HearthNozzle");
            bool initiallyOiled = change != "oil arrives";
            if (initiallyOiled) Zone.TileState.WriteCoating(11, 10, "oil", 12);

            InventoryAction ChoiceForTarget() => CellMenu(11, 10).Single(action =>
                action.Via == tool && action.Command.StartsWith("DirectHearthHeat|"));

            var offered = ChoiceForTarget();
            Assert.AreEqual(initiallyOiled ? ToolGroups.Ignite : "", offered.Group);
            string changedGround = null;
            void ChangeGround()
            {
                if (change == "oil dries") Assert.True(Zone.TileState.RemoveCoating(11, 10, "oil"));
                if (change == "oil arrives") Zone.TileState.WriteCoating(11, 10, "oil", 12);
                if (change == "cold arrives") Zone.TileState.AddCold(11, 10, 1);
                changedGround = Zone.TileState.ToSaveString();
            }

            Probe observer = null;
            if (duringPayment)
            {
                observer = new Probe { Run = e =>
                {
                    if (e.ID != "AfterInventoryAction") return;
                    Assert.AreEqual(10f, fuel.FuelMass);
                    ChangeGround();
                } };
                Actor.AddPart(observer);
            }
            else ChangeGround();

            Assert.False(Act(tool, offered.Command));
            Assert.NotNull(changedGround);
            Assert.AreEqual(changedGround, Zone.TileState.ToSaveString());
            Assert.AreEqual(15f, fuel.FuelMass);
            if (observer != null) Actor.RemovePart(observer);

            var fresh = ChoiceForTarget();
            Assert.AreNotEqual(offered.Command, fresh.Command);
            Assert.AreEqual(initiallyOiled ? "" : ToolGroups.Ignite, fresh.Group);
            Assert.True(Act(tool, fresh.Command));
            Assert.AreEqual(10f, fuel.FuelMass);
            if (change == "oil arrives") Assert.False(Zone.TileState.HasCoating(11, 10, "oil"));
        }

        [Test]
        public void ActiveColdCanAbsorbThePaidHeatWithoutThawingIce()
        {
            var hearth = Hearth();
            var tool = Carry("HearthNozzle");
            Zone.TileState.WriteCoating(11, 10, "ice", 5);
            Zone.TileState.AddCold(11, 10, 1);
            var row = Actions(tool).Single(action => action.Command.StartsWith("DirectHearthHeat|") && action.ActsOnCell(11, 10));

            Assert.That(row.Display, Does.Contain("heat ice").IgnoreCase);
            Assert.That(row.Hint, Does.Contain("can thaw").IgnoreCase);
            Assert.That(row.Hint, Does.Contain("cold").IgnoreCase);
            Assert.True(Act(tool, row.Command));
            Assert.AreEqual(10f, hearth.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(0, Zone.TileState.Get(11, 10).Cold);
            Assert.AreEqual(5, Zone.TileState.CoatingTurns(11, 10, "ice"));
            Assert.False(Zone.TileState.HasCoating(11, 10, "water"));
            Assert.AreEqual(0, PoolUnits());
        }

        [TestCase("cold")] [TestCase("empty")] [TestCase("public")] [TestCase("nonplayer")]
        public void NozzleCannotUseUnpaidOrUnownedHeat(string change)
        {
            var h=Hearth();var tool=Carry("HearthNozzle");
            if(change=="cold")h.GetPart<ThermalPart>().Temperature=25;
            if(change=="empty")h.GetPart<FuelPart>().FuelMass=4;
            if(change=="public")h.GetPart<InstallationMarkerPart>().Origin="World";
            if(change=="nonplayer")Actor.Tags.Remove("Player");
            Assert.False(Actions(tool).Any(a=>a.Command.StartsWith("DirectHearthHeat|")));
        }
        [Test] public void FailedNozzleActionLeavesFuelAndGroundUnchanged()
        {
            var h=Hearth();var tool=Carry("HearthNozzle");Zone.TileState.WriteCoating(11,10,"ice",5);
            string command=Row(tool,"DirectHearthHeat|");FailAfter();Assert.False(Act(tool,command));
            Assert.AreEqual(15,h.GetPart<FuelPart>().FuelMass);Assert.True(Zone.TileState.HasCoating(11,10,"ice"));
        }
        [Test] public void RodLoadsOneRootAndCarriesExactlyOneDischargeAcrossTwoCells()
        {
            var tool=Carry("DischargeRod");Carry("SparkRoot");Place("CopperPipe",12,10);
            Assert.True(Act(tool,Choice(tool,"LoadDischargeRod|")));Assert.AreEqual(0,Count("SparkRoot"));Assert.AreEqual(1,Stored(tool));
            string command=Row(tool,"DischargeRod|",12,10);Assert.True(Act(tool,command));Assert.AreEqual(0,Stored(tool));Assert.False(Act(tool,command));
        }
        [Test] public void LoadedRodRoundTripsWithoutGeneratingCharges()
        {
            var tool=Carry("DischargeRod");Carry("SparkRoot");Assert.True(Act(tool,Choice(tool,"LoadDischargeRod|")));
            var saved=PartRoundTripHelper.RoundTripEntityViaTokenGraph(tool);Assert.AreEqual(1,Stored(saved));Assert.AreEqual(tool.ID,saved.ID);
            Assert.False(Actions(tool).Any(a=>a.Command.StartsWith("LoadDischargeRod|")));
        }
        [Test] public void BlockedOrHiddenIntermediateCellCannotBeDischargedThrough()
        {
            var tool=Carry("DischargeRod");Carry("SparkRoot");Place("CopperPipe",12,10);Assert.True(Act(tool,Choice(tool,"LoadDischargeRod|")));
            Place("Rock",11,10);Assert.False(Actions(tool).Any(a=>a.Command.Contains("|12|10|")));
        }
        [Test] public void FailedRodLoadReturnsTheRootWithoutCharging()
        {
            var tool=Carry("DischargeRod");Carry("SparkRoot");string command=Choice(tool,"LoadDischargeRod|");FailAfter();
            Assert.False(Act(tool,command));Assert.AreEqual(1,Count("SparkRoot"));Assert.AreEqual(0,Stored(tool));
        }
        [Test] public void CondenserSharesTheExistingVentBudgetAndFillsOnlyTheChosenFlask()
        {
            var vent=Place("SteamVent");var stock=SourceStockPart.For(Zone,vent,Clock.TickCount);int before=stock.Available;
            var tool=Carry("SteamCondenser");var flask=Flask(0);
            var events = new System.Collections.Generic.List<(Cell,ToolGesture,string)>();
            void Observe(Entity actor,Zone zone,Cell at,ToolGesture gesture,string receiver) => events.Add((at,gesture,receiver));
            EntityVisualHooks.ToolCallback += Observe;
            try
            {
                var command = Choice(tool,"CondenseSteam|");
                Assert.IsEmpty(events);
                Assert.True(Act(tool,command));
                Assert.False(Act(tool,command));
                CollectionAssert.AreEqual(new[] { (Zone.GetEntityCell(vent),ToolGesture.CondenseSteam,flask.BlueprintName) },events);
            }
            finally { EntityVisualHooks.ToolCallback -= Observe; }
            Assert.AreEqual(1,Units(flask));Assert.AreEqual("water",flask.GetPart<LiquidVesselPart>().LiquidId);Assert.AreEqual(before-1,stock.Available);
        }
        [Test]
        public void ASpentVentExplainsItsSharedLimitWithoutChangingStockOrMaskingAFreshVent()
        {
            var vent = Place("SteamVent");
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            var tool = Carry("SteamCondenser");
            var flask = Flask(1);
            var stale = Choice(tool, "CondenseSteam|");
            stock.Available = 0;

            Assert.IsFalse(Act(tool, stale));
            int now = Clock.TickCount;
            var fresh = Place("SteamVent", 9, 10);
            var rows = Actions(tool);
            var blocked = rows.Single(row => row.DisabledCode == "vent-spent");
            Assert.IsTrue(blocked.IsDisabled);
            Assert.That(blocked.DisabledReason, Does.Contain("one catch per game day"));
            Assert.That(rows.Single(row => row.Command.StartsWith("CondenseSteam|")).ActsOnCell(9, 10), Is.True);
            Assert.That(CellMenu(11, 10).Single(row => row.Via == tool && row.DisabledCode == "vent-spent").DisabledReason,
                Is.EqualTo(blocked.DisabledReason));
            Assert.That(CellMenu(9, 10).Any(row => row.DisabledCode == "vent-spent"), Is.False);
            Assert.That(UseGuides.SectionText(tool, Zone, null, Actor), Does.Contain(blocked.DisabledReason.TrimEnd('.')));
            Assert.AreEqual(now, Clock.TickCount);
            Assert.AreEqual(now, stock.LastTick);
            Assert.AreEqual(0, stock.Available);
            Assert.AreEqual(1, Units(flask));
            Assert.IsFalse(fresh.HasPart<SourceStockPart>());

            Zone.GetCell(11, 10).IsVisible = false;
            Assert.IsFalse(Actions(tool).Any(row => row.DisabledCode == "vent-spent"));
        }

        [TestCase("pack")]
        [TestCase("east")]
        [TestCase("southeast")]
        public void CondenserSupplyKeepsOnePackChoicePerVesselAndBothWorldFaces(string side)
        {
            var vent = Place("SteamVent");
            Place("SteamVent", 11, 11);
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            var before = stock.Available;
            var tool = Carry("SteamCondenser");
            var first = Flask(1);
            var second = Flask(1);
            var rows = Actions(tool).Where(a => a.Command.StartsWith("CondenseSteam|")).ToArray();
            Assert.That(rows, Has.Length.EqualTo(2));
            Assert.That(rows.Select(a => a.Display).Distinct().Count(), Is.EqualTo(2));
            Assert.False(rows.Any(a => a.Display.Contains("east")));
            var pack = rows.Single(a => a.Display.Contains("flask 2"));
            InventoryAction Face(int y) => CellMenu(11, y).Single(a => a.Via == tool
                && a.Command.StartsWith("CondenseSteam|") && a.Display.Contains("flask 2"));
            var east = Face(10);
            var southeast = Face(11);
            Assert.That(southeast.Command, Does.StartWith("CondenseSteam|11|11|"));
            Assert.That(east.Command, Does.StartWith("CondenseSteam|11|10|"));
            Assert.That(UseGuides.SectionText(tool, Zone, null, Actor), Does.Contain("flask 2"));
            Assert.True(Actions(tool).Any(a => a.Command == pack.Command));
            Assert.AreEqual(before, stock.Available);
            Assert.True(side == "pack" ? Act(tool, pack.Command) : side == "east"
                ? ChooseRow(east, 11, 10) : ChooseRow(southeast, 11, 11));
            Assert.AreEqual(1, Units(first));
            Assert.AreEqual(2, Units(second));
            Assert.AreEqual(before - 1, stock.Available);
            Assert.False(Act(tool, pack.Command));
            Assert.AreEqual(before - 1, stock.Available);
        }

        [Test]
        public void CondenserSupplyNamesEachIndependentVentByAVisibleFace()
        {
            var east = Place("SteamVent");
            var west = Place("SteamVent", 9, 10);
            var eastStock = SourceStockPart.For(Zone, east, Clock.TickCount);
            var westStock = SourceStockPart.For(Zone, west, Clock.TickCount);
            int left = westStock.Available, right = eastStock.Available;
            var tool = Carry("SteamCondenser");
            var flask = Flask(0);
            var rows = Actions(tool).Where(a => a.Command.StartsWith("CondenseSteam|")).ToArray();
            Assert.That(rows, Has.Length.EqualTo(2));
            Assert.That(rows.Single(a => a.ActsOnCell(11, 10)).Display, Does.Contain("east"));
            var take = rows.Single(a => a.Display.Contains("west"));
            Assert.True(take.ActsOnCell(9, 10));
            Assert.That(take.Hint, Does.Not.Contain("Split a flask stack"));
            Assert.True(Act(tool, take.Command));
            Assert.AreEqual(1, Units(flask));
            Assert.AreEqual(left - 1, westStock.Available);
            Assert.AreEqual(right, eastStock.Available);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CondenserSupplyShowsOneSpentNoticeAndWillNotSubstituteANewFace(bool hideVent)
        {
            var east = Place("SteamVent");
            Place("SteamVent", 11, 11);
            var stock = SourceStockPart.For(Zone, east, Clock.TickCount);
            var tool = Carry("SteamCondenser");
            var flask = Flask(0);
            stock.Available = 0;
            Assert.That(Actions(tool).Count(a => a.DisabledCode == "vent-spent"), Is.EqualTo(1));
            foreach (int y in new[] { 10, 11 })
                Assert.That(CellMenu(11, y).Count(a => a.Via == tool && a.DisabledCode == "vent-spent"), Is.EqualTo(1));
            stock.Available = 1;
            var old = Actions(tool).Single(a => a.Command.StartsWith("CondenseSteam|"));
            int hidden = old.ActsOnCell(11, 10) ? 10 : 11;
            var cell = Zone.GetCell(11, hidden);
            if (hideVent) cell.Objects.Single(e => e.BlueprintName == "SteamVent").GetPart<RenderPart>().Visible = false;
            else cell.IsVisible = false;
            Assert.False(Act(tool, old.Command));
            var current = Actions(tool).Single(a => a.Command.StartsWith("CondenseSteam|"));
            Assert.False(current.ActsOnCell(11, hidden));
            Assert.False(current.Display.Contains("east"));
            Assert.AreEqual(1, stock.Available);
            Assert.AreEqual(0, Units(flask));
        }

        [Test]
        public void CondenserSupplyDoesNotRequireAViewerForAnEmptyReader()
        {
            var tool = Carry("SteamCondenser");
            var rows = new InventoryActionList();
            tool.GetPart<FieldWorkToolPart>().AddUseRows(null, Zone, rows);
            Assert.IsEmpty(rows.Actions);
        }

        [Test]
        public void CondenserRefillsAfterTheSameSavedDailyBoundary()
        {
            var vent = Place("SteamVent");
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            stock.Available = 0;
            var tool = Carry("SteamCondenser");
            var flask = Flask(1);

            Clock.AdvanceClock(SourceStockPart.RegenTicks - 1);
            Assert.That(Actions(tool).Single(row => row.DisabledCode == "vent-spent").IsDisabled, Is.True);
            Clock.AdvanceClock(1);
            var quote = Choice(tool, "CondenseSteam|");
            Assert.AreEqual(0, stock.Available);
            Assert.IsTrue(Act(tool, quote));
            Assert.AreEqual(0, stock.Available);
            Assert.AreEqual(Clock.TickCount, stock.LastTick);
            Assert.AreEqual(2, Units(flask));
        }

        [TestCase(1)]
        [TestCase(11)]
        public void CondenserAddsOneWaterToTheExactExistingFlask(int initial)
        {
            var vent = Place("SteamVent");
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            int before = stock.Available;
            var tool = Carry("SteamCondenser");
            var flask = Flask(initial);
            var row = Actions(tool).Single(a => a.Command.StartsWith("CondenseSteam|"));
            Assert.That(row.Display, Does.Contain($"{initial}/12 to {initial + 1}/12"));
            Assert.IsTrue(Act(tool, row.Command));
            Assert.That(Pack.Objects, Does.Contain(flask));
            Assert.AreEqual(initial + 1, Units(flask));
            Assert.AreEqual("water", flask.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(before - 1, stock.Available);
            Assert.AreEqual(initial < 11, Actions(tool).Any(a => a.Command.StartsWith("CondenseSteam|")));
        }

        [Test]
        public void VentMenuDistinguishesDifferentFillLevelsAndPaysTheChosenFlask()
        {
            var vent = Place("SteamVent");
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            int before = stock.Available;
            var tool = Carry("SteamCondenser");
            var shallow = Flask(1);
            var deep = Flask(7);
            var rows = CellMenu(11, 10).Where(a => a.Via == tool && a.Command.StartsWith("CondenseSteam|")).ToArray();
            Assert.AreEqual(2, rows.Length);
            var row = rows.Single(a => a.Display.Contains("7/12 to 8/12"));
            Assert.IsTrue(ChooseRow(row, 11, 10));
            Assert.AreEqual(1, Units(shallow));
            Assert.AreEqual(8, Units(deep));
            Assert.AreEqual(before - 1, stock.Available);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CondenserKeepsBothMatchingFlasksSelectableInTheVentMenu(bool differentMarks)
        {
            var vent = Place("SteamVent");
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            int before = stock.Available;
            int now = Clock.TickCount;
            var condenser = Carry("SteamCondenser");
            var garden = Flask(1);
            var spare = Flask(1);
            garden.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "Garden water" });
            spare.AddPart(new StorageLabelPart { Mode = (int)(differentMarks ? StorageLabelMode.ColorMark : StorageLabelMode.Text),
                ColorIndex = 4, Text = differentMarks ? "" : "Garden water" });

            string first = differentMarks ? "[Garden water]" : "liquid flask 1";
            string second = differentMarks ? "[Cyan mark]" : "liquid flask 2";
            var packRows = Actions(condenser).Where(row => row.Command.StartsWith("CondenseSteam|")).ToArray();
            var worldRows = CellMenu(11, 10).Where(row => row.Via == condenser && row.Command.StartsWith("CondenseSteam|")).ToArray();
            Assert.That(worldRows, Has.Length.EqualTo(2));
            Assert.That(packRows.Any(row => row.Display.Contains(first)), Is.True);
            Assert.That(packRows.Any(row => row.Display.Contains(second)), Is.True);
            Assert.That(UseGuides.SectionText(condenser, Zone, null, Actor), Does.Contain(second));
            var choice = worldRows.Single(row => row.Display.Contains(second));
            Assert.That(choice.Display, Does.Contain("1/12 to 2/12"));
            Assert.That(Clock.TickCount, Is.EqualTo(now));
            Assert.That(stock.Available, Is.EqualTo(before));
            Assert.That(ChooseRow(choice, 11, 10), Is.True);
            Assert.That(Units(garden), Is.EqualTo(1));
            Assert.That(Units(spare), Is.EqualTo(2));
            Assert.That(stock.Available, Is.EqualTo(before - 1));
        }

        [Test]
        public void CrowdedCondenserChoicesUseOneGroupAndShowTheMarkedFlaskFirst()
        {
            var vent = Place("SteamVent");
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            int before = stock.Available;
            int now = Clock.TickCount;
            var condenser = Carry("SteamCondenser");
            var ordinary = Flask(1);
            var other = Flask(1);
            var garden = Flask(1);
            garden.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "Garden water" });
            var cell = Zone.GetCell(11, 10);

            const string heading = "condense water";
            var menu = CellMenu(11, 10);
            var group = menu.SingleOrDefault(row => row.Command == WorldInteractionSystem.ToolGroupPrefix + heading);
            Assert.That(group, Is.Not.Null);
            Assert.That(menu.Any(row => row.Via == condenser), Is.False);
            var children = WorldMenuLayout.Children(cell, Actor, heading, vent, false)
                .Where(row => row.Via == condenser).ToArray();
            Assert.That(children, Has.Length.EqualTo(3));
            Assert.That(children[0].Display, Is.EqualTo("liquid flask [Garden water]"));
            Assert.That(children.Skip(1).All(row => row.Display == "liquid flask"), Is.True);
            Assert.That(children[0].WorldMenuAside, Is.EqualTo("1/12 → 2/12"));
            Assert.That(children.Select(row => row.WorldMenuAside).Distinct().Count(), Is.EqualTo(3));
            for (int number = 1; number <= 2; number++)
            {
                var matching = children.Single(row => row.WorldMenuAside.StartsWith($"#{number} ·"));
                Assert.That(matching.Hint, Does.Contain($"liquid flask {number}"));
            }
            Assert.That(Clock.TickCount, Is.EqualTo(now));
            Assert.That(stock.Available, Is.EqualTo(before));
            Assert.That(ChooseRow(children[0], 11, 10), Is.True);
            Assert.That(Units(garden), Is.EqualTo(2));
            Assert.That(Units(ordinary), Is.EqualTo(1));
            Assert.That(Units(other), Is.EqualTo(1));
            Assert.That(stock.Available, Is.EqualTo(before - 1));
        }

        [TestCase("Waterskin", 0)]
        [TestCase("DrawgourdShell", 2)]
        public void VentMenuFillsTheChosenWaterOnlyVesselFromTheExistingSharedCatch(string blueprint, int initial)
        {
            var holder = Place("SteamVent", 11, 9);
            var stock = SourceStockPart.For(Zone, holder, Clock.TickCount);
            stock.Available = 1;
            var vent = Place("SteamVent");
            var tool = Carry("SteamCondenser");
            var flask = Flask(1);
            var vessel = Carry(blueprint);
            var receiver = vessel.GetPart<WaterskinPart>();
            receiver.Charges = initial;
            int capacity = receiver.Capacity;

            var rows = CellMenu(11, 10)
                .Where(a => a.Via == tool && a.Command.StartsWith("CondenseSteam|", StringComparison.Ordinal))
                .ToArray();
            Assert.AreEqual(2, rows.Length);
            var row = rows.Single(a => a.Display.Contains(vessel.GetPart<RenderPart>().DisplayName)
                && a.Display.Contains($"{initial}/{capacity} to {initial + 1}/{capacity}"));
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.AreEqual(initial, receiver.Charges);
            Assert.AreEqual(1, stock.Available);

            Assert.IsTrue(ChooseRow(row, 11, 10));
            Assert.That(Pack.Objects, Does.Contain(vessel));
            Assert.AreSame(receiver, vessel.GetPart<WaterskinPart>());
            Assert.AreEqual(initial + 1, receiver.Charges);
            Assert.AreEqual(1, Units(flask));
            Assert.AreEqual(0, stock.Available);
            Assert.IsFalse(vent.HasPart<SourceStockPart>());
            Assert.IsFalse(Actions(tool).Any(a => a.Command.StartsWith("CondenseSteam|", StringComparison.Ordinal)));
        }

        [TestCase(-1, 0)]
        [TestCase(1, 2)]
        public void LateCondenserVetoPreservesIndependentWaterOnlyVesselChanges(int independent, int remaining)
        {
            var vent = Place("SteamVent");
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            int before = stock.Available;
            var tool = Carry("SteamCondenser");
            var vessel = Carry("DrawgourdShell");
            var receiver = vessel.GetPart<WaterskinPart>();
            receiver.Charges = 1;
            string command = Choice(tool, "CondenseSteam|");
            int quotedWaterAtVeto = -1;
            int catchesAtVeto = -1;
            Actor.AddPart(new Probe { Run = e =>
            {
                if (e.ID != "AfterInventoryAction") return;
                quotedWaterAtVeto = receiver.Charges;
                catchesAtVeto = stock.Available;
                receiver.Charges += independent;
                throw new InvalidOperationException("late water-only receiver veto");
            }});

            Assert.IsFalse(Act(tool, command));
            Assert.AreEqual(2, quotedWaterAtVeto);
            Assert.AreEqual(before - 1, catchesAtVeto);
            Assert.AreSame(receiver, vessel.GetPart<WaterskinPart>());
            Assert.AreEqual(remaining, receiver.Charges);
            Assert.AreEqual(before, stock.Available);
        }

        [Test]
        public void FullAndFrozenWaterOnlyVesselsDoNotOfferACondensationChoice()
        {
            var vent = Place("SteamVent");
            var tool = Carry("SteamCondenser");
            var full = Skin(units: 3);
            var frozen = Carry("DrawgourdShell");
            if (!frozen.HasPart<StatusEffectsPart>()) frozen.AddPart(new StatusEffectsPart());
            if (!frozen.HasPart<MaterialPart>()) frozen.AddPart(new MaterialPart { MaterialTagsRaw = "Metal" });
            Assert.IsTrue(frozen.ApplyEffect(new FrozenEffect(1)));

            Assert.IsFalse(Actions(tool).Any(a => a.Command.StartsWith("CondenseSteam|", StringComparison.Ordinal)));
            Assert.AreEqual(3, Units(full));
            Assert.AreEqual(0, Units(frozen));
            Assert.IsFalse(vent.HasPart<SourceStockPart>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InterruptedCondenserTopUpPreservesPreviouslyHeldWater(bool stale)
        {
            var vent = Place("SteamVent");
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            int before = stock.Available;
            var tool = Carry("SteamCondenser");
            var flask = Flask(1);
            string command = Choice(tool, "CondenseSteam|");
            if (stale) flask.GetPart<LiquidVesselPart>().Volume = 2;
            else FailAfter();
            Assert.IsFalse(Act(tool, command));
            Assert.AreEqual(stale ? 2 : 1, Units(flask));
            Assert.AreEqual("water", flask.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(before, stock.Available);
        }

        [TestCase(-1, 0)]
        [TestCase(1, 2)]
        public void FailedCondenserTopUpLeavesAnIndependentWaterChange(int unrelatedChange, int expected)
        {
            var vent = Place("SteamVent");
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount);
            int before = stock.Available;
            var tool = Carry("SteamCondenser");
            var flask = Flask(1);
            var receiver = flask.GetPart<LiquidVesselPart>();
            string command = Choice(tool, "CondenseSteam|");
            Actor.AddPart(new Probe { Run = e =>
            {
                if (e.ID == "AfterInventoryAction") receiver.Volume += unrelatedChange;
            }});

            Assert.IsFalse(Act(tool, command));
            Assert.AreEqual(expected, receiver.Volume);
            Assert.AreEqual(expected == 0 ? "" : "water", receiver.LiquidId);
            Assert.AreEqual(before, stock.Available);
        }

        [Test] public void LookingAtUntouchedVentCreatesNoResourceStock()
        {
            var vent=Place("SteamVent");var tool=Carry("SteamCondenser");Flask(0);
            Assert.True(Actions(tool).Any(a=>a.Command.StartsWith("CondenseSteam|")));UseGuides.SectionText(tool,Zone,null,Actor);
            Assert.False(vent.HasPart<SourceStockPart>());
        }
        [TestCase("AshBed")] [TestCase("SpreadCookingCoals")]
        public void HeatAloneIsNotPotableWater(string blueprint)
        {Place(blueprint);var tool=Carry("SteamCondenser");Flask(0);Assert.False(Actions(tool).Any(a=>a.Command.StartsWith("CondenseSteam|")));}
        [Test] public void CondenserDoesNotOverwriteTheContentsOfANonemptyFlask()
        {Place("SteamVent");var tool=Carry("SteamCondenser");Flask(1,"oil");Assert.False(Actions(tool).Any(a=>a.Command.StartsWith("CondenseSteam|")));}
        [Test] public void FailedCondensingReturnsSourceStockAndLeavesFlaskEmpty()
        {
            var vent=Place("SteamVent");var stock=SourceStockPart.For(Zone,vent,Clock.TickCount);int before=stock.Available;
            var tool=Carry("SteamCondenser");var flask=Flask(0);string command=Choice(tool,"CondenseSteam|");FailAfter();Assert.False(Act(tool,command));
            Assert.AreEqual(before,stock.Available);Assert.AreEqual(0,Units(flask));
        }
        [TestCase("HearthNozzle","DirectHearthHeat|")] [TestCase("DischargeRod","DischargeRod|")] [TestCase("SteamCondenser","CondenseSteam|")]
        public void MovingAfterSelectionCannotRetargetThePaidAction(string blueprint,string prefix)
        {
            var tool=Carry(blueprint);
            if(blueprint=="HearthNozzle")Hearth();
            if(blueprint=="DischargeRod"){Carry("SparkRoot");Place("CopperPipe");Assert.True(Act(tool,Choice(tool,"LoadDischargeRod|")));}
            if(blueprint=="SteamCondenser"){Place("SteamVent");Flask(0);}
            string command=Actions(tool).First(a=>a.Command.StartsWith(prefix)).Command;
            Zone.MoveEntity(Actor,10,11);Assert.False(Act(tool,command));
        }
        public sealed class Probe : Part
        { public Action<GameEvent> Run;public override bool HandleEvent(GameEvent e){Run?.Invoke(e);return true;} }
        [TestCase("make_hearth_nozzle","HearthNozzle","FireClay",2)]
        [TestCase("make_discharge_rod","DischargeRod","KnotflaxCord",1)]
        [TestCase("make_steam_condenser","SteamCondenser","FireClay",1)]
        public void ActualForgeManifestMakesOnePristineToolFromFiniteMaterials(string recipe,string result,string extra,int count)
        {
            Place("TinkersForge");var spike=Carry("IronSpikeComponent");var material=Carry(extra);material.GetPart<StackerPart>().StackCount=count;
            string command=Choice(spike,"MaterialProcess|"+recipe+"|");UseGuides.SectionText(spike,Zone,null,Actor);
            Actions(spike);Actions(spike);
            Assert.True(Act(spike,command));Assert.AreEqual(0,Count("IronSpikeComponent"));Assert.AreEqual(0,Count(extra));Assert.AreEqual(1,Count(result));
            var tool=Pack.Objects.Single(e=>e.BlueprintName==result);Assert.AreEqual(0,Stored(tool));Assert.False(tool.HasPart<StackerPart>());
        }

        [TestCase("make_steam_condenser", "SteamCondenser", 1, false)]
        [TestCase("make_hearth_nozzle", "HearthNozzle", 2, false)]
        [TestCase("make_hearth_nozzle", "HearthNozzle", 2, true)]
        public void ForgePaysFromTheExactCarriedClayStackAndPreservesUnspentProvenance(
            string recipe, string result, int quantity, bool interrupted)
        {
            Place("TinkersForge");
            var spike = Carry("IronSpikeComponent");
            var clay = Carry("FireClay");
            string key = Guid.NewGuid().ToString("N");
            Assert.True(ConnectedSpreadProgress.BindClay(clay, key, 0));
            var origin = clay.GetPart<ConnectedClayOriginPart>();
            var stack = clay.GetPart<StackerPart>();
            stack.StackCount = 3;
            origin.Units = 3;

            string action = Choice(spike, "MaterialProcess|" + recipe + "|");
            bool sawPayment = false;
            Actor.AddPart(new Probe { Run = e =>
            {
                if (e.ID != "AfterInventoryAction") return;
                sawPayment = true;
                Assert.That(stack.StackCount, Is.EqualTo(3 - quantity));
                Assert.That(origin.Units, Is.EqualTo(quantity == 1 ? 2 : 0));
                Assert.That(Count(result), Is.EqualTo(1));
            } });
            if (interrupted) FailAfter();

            Assert.That(Act(spike, action), Is.EqualTo(!interrupted));
            Assert.True(sawPayment);
            Assert.That(stack.StackCount, Is.EqualTo(interrupted ? 3 : 3 - quantity));
            Assert.That(origin.Units, Is.EqualTo(interrupted ? 3 : quantity == 1 ? 2 : 0));
            Assert.That(origin.WorldKey, Is.EqualTo(key));
            Assert.That(origin.OwnerID, Is.EqualTo(clay.ID));
            Assert.That(clay.GetPart<ConnectedClayOriginPart>(), Is.SameAs(origin));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
            Assert.That(Count("IronSpikeComponent"), Is.EqualTo(interrupted ? 1 : 0));
            Assert.That(Count(result), Is.EqualTo(interrupted ? 0 : 1));
        }

        [TestCase(null)]
        [TestCase("NoDropOnDeath")]
        [TestCase("Temporary")]
        public void AFullMarkedPaymentRefundObeysTheActualDeathDropPolicy(string noDropTag)
        {
            Place("TinkersForge");
            var spike = Carry("IronSpikeComponent");
            var clay = Carry("FireClay");
            Assert.True(ConnectedSpreadProgress.BindClay(clay, Guid.NewGuid().ToString("N"), 0));
            if (noDropTag != null) Actor.SetTag(noDropTag);
            string action = Choice(spike, "MaterialProcess|make_steam_condenser|");
            bool sawPayment = false;
            Actor.AddPart(new Probe { Run = e =>
            {
                if (e.ID != "AfterInventoryAction") return;
                sawPayment = true;
                Assert.False(Pack.Objects.Contains(clay));
                Assert.That(clay.GetPart<ConnectedClayOriginPart>().Units, Is.Zero);
                CombatSystem.HandleDeath(Actor, null, Zone);
            } });

            Assert.False(Act(spike, action));
            Assert.True(sawPayment);
            Assert.True(CombatSystem.IsDeathHandled(Actor));
            Assert.That(Zone.GetReadOnlyEntities().Count(e => e.ID == clay.ID), Is.EqualTo(noDropTag == null ? 1 : 0));
            Assert.That(clay.GetPart<ConnectedClayOriginPart>().Units, Is.EqualTo(noDropTag == null ? 1 : 0));
        }

        [Test]
        public void CarriedForgeRefundLeavesAnIndependentlyMovedMarkedRemainderOnTheGround()
        {
            Place("TinkersForge");
            var spike = Carry("IronSpikeComponent");
            var clay = Carry("FireClay");
            string key = Guid.NewGuid().ToString("N");
            Assert.True(ConnectedSpreadProgress.BindClay(clay, key, 0));
            var origin = clay.GetPart<ConnectedClayOriginPart>();
            var stack = clay.GetPart<StackerPart>();
            stack.StackCount = 2;
            origin.Units = 3;
            int health = Actor.GetStatValue("Hitpoints");
            string action = Choice(spike, "MaterialProcess|make_steam_condenser|");
            bool sawPayment = false;
            Actor.AddPart(new Probe { Run = e =>
            {
                if (e.ID != "AfterInventoryAction") return;
                sawPayment = true;
                Assert.That(stack.StackCount, Is.EqualTo(1));
                Assert.That(origin.Units, Is.EqualTo(2));
                Assert.That(Count("SteamCondenser"), Is.EqualTo(1));
                Assert.True(Pack.RemoveObject(clay));
                Assert.True(Zone.AddEntity(clay, 13, 10));
                Actor.GetStat("Hitpoints").BaseValue--;
            } });

            Assert.False(Act(spike, action));
            Assert.True(sawPayment);
            Assert.That(Actor.GetStatValue("Hitpoints"), Is.EqualTo(health - 1));
            Assert.That(Zone.GetEntityPosition(clay), Is.EqualTo((13, 10)));
            Assert.That(Zone.GetCell(13, 10).Objects.Single(e => e.BlueprintName == "FireClay"), Is.SameAs(clay));
            Assert.False(Pack.Objects.Contains(clay));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.That(clay.GetPart<ConnectedClayOriginPart>(), Is.SameAs(origin));
            Assert.That(origin.OwnerID, Is.EqualTo(clay.ID));
            Assert.That(origin.WorldKey, Is.EqualTo(key));
            Assert.That(origin.Units, Is.EqualTo(3));
            Assert.That(stack.StackCount, Is.EqualTo(2));
            Assert.That(Pack.Objects.Single(e => e.BlueprintName == "IronSpikeComponent"), Is.SameAs(spike));
            Assert.That(Count("SteamCondenser"), Is.Zero);
        }

        [Test] public void ExplicitComponentPermissionIncludingDenialAlwaysWins()
        {
            Place("TinkersForge");var spike=Carry("IronSpikeComponent");Carry("KnotflaxCord");spike.AddPart(new MaterialProcessInputPart{ProcessIds=""});
            Assert.False(Actions(spike).Any(a=>a.Command.StartsWith("MaterialProcess|")));
        }
        [Test] public void FinalFiveFuelCanBeUsedWithoutCreatingNegativeFuel()
        {
            var h=Hearth();h.GetPart<FuelPart>().FuelMass=5;var tool=Carry("HearthNozzle");
            Assert.True(Act(tool,Row(tool,"DirectHearthHeat|")));Assert.AreEqual(0,h.GetPart<FuelPart>().FuelMass);
        }
        [TestCase(134217728f)] [TestCase(67108864f)]
        public void RoundedFuelCannotPretendToPayFive(float amount)
        {
            var h=Hearth();h.GetPart<FuelPart>().MaxFuel=amount;h.GetPart<FuelPart>().FuelMass=amount;var tool=Carry("HearthNozzle");
            Assert.False(Actions(tool).Any(a=>a.Command.StartsWith("DirectHearthHeat|")));
        }
        [Test] public void NewlyFrozenReceiverInvalidatesTheCapturedSelection()
        {
            Place("SteamVent");var tool=Carry("SteamCondenser");var flask=Flask(0);flask.AddPart(new StatusEffectsPart());flask.AddPart(new MaterialPart{MaterialTagsRaw="Metal"});
            string command=Choice(tool,"CondenseSteam|");Assert.True(flask.ApplyEffect(new FrozenEffect(1)));
            Assert.False(Act(tool,command));Assert.AreEqual(0,Units(flask));
        }
        [Test] public void LateReceiverFreezeRefundsOnlyTheNewWaterAndSourceCatch()
        {
            var vent=Place("SteamVent");var stock=SourceStockPart.For(Zone,vent,0);int before=stock.Available;
            var tool=Carry("SteamCondenser");var flask=Flask(0);flask.AddPart(new StatusEffectsPart());flask.AddPart(new MaterialPart{MaterialTagsRaw="Metal"});string command=Choice(tool,"CondenseSteam|");
            Actor.AddPart(new Probe{Run=e=>{if(e.ID=="AfterInventoryAction")Assert.True(flask.ApplyEffect(new FrozenEffect(1)));}});
            Assert.False(Act(tool,command));Assert.AreEqual(0,Units(flask));Assert.AreEqual(before,stock.Available);Assert.True(flask.HasEffect<FrozenEffect>());
        }
        [Test] public void FailedFirstCatchDoesNotLeaveAnAlternateFullStock()
        {
            var vent=Place("SteamVent");var tool=Carry("SteamCondenser");var flask=Flask(0);string command=Choice(tool,"CondenseSteam|");FailAfter();
            Assert.False(Act(tool,command));Assert.False(vent.HasPart<SourceStockPart>());Assert.AreEqual(0,Units(flask));
        }
        [Test] public void ExistingConnectedAshBedHolderPaysForTheSelectedSteamVent()
        {
            var ash=Place("AshBed",10,9);var stock=SourceStockPart.For(Zone,ash,0);stock.Available=1;
            var vent=Place("SteamVent");var tool=Carry("SteamCondenser");var flask=Flask(0);Assert.True(Act(tool,Choice(tool,"CondenseSteam|")));
            Assert.AreEqual(1,Units(flask));Assert.AreEqual(0,stock.Available);Assert.False(vent.HasPart<SourceStockPart>());
            Assert.False(Actions(tool).Any(a=>a.Command.StartsWith("CondenseSteam|")));
        }
        [Test] public void OneGameDayRestoresOnlyOneWaterCatch()
        {
            var vent=Place("SteamVent");var stock=SourceStockPart.For(Zone,vent,0);stock.Available=0;stock.LastTick=-SourceStockPart.RegenTicks;
            var tool=Carry("SteamCondenser");var flask=Flask(0);Assert.True(Act(tool,Choice(tool,"CondenseSteam|")));
            Assert.AreEqual(1,Units(flask));Assert.AreEqual(0,stock.Available);Assert.AreEqual(0,stock.LastTick);
        }
        [Test] public void AStackOfEmptyFlasksMustBeSplitBeforeCatching()
        {
            Place("SteamVent");var tool=Carry("SteamCondenser");var flask=Flask(0);flask.AddPart(new StackerPart{StackCount=3,MaxStack=20});
            Assert.False(Actions(tool).Any(a=>a.Command.StartsWith("CondenseSteam|")));Assert.AreEqual(0,Units(flask));
        }
        [Test] public void ReaderDoesNotReplaceAnOpenHeatQuote()
        {
            Hearth();var tool=Carry("HearthNozzle");string command=Row(tool,"DirectHearthHeat|");
            UseGuides.SectionText(tool,Zone,null,Actor);Assert.True(Act(tool,command));
        }
        [Test] public void CommittedObserverCannotLaunchHeatAfterMovingTheSource()
        {
            var h=Hearth();var tool=Carry("HearthNozzle");Zone.TileState.WriteCoating(11,10,"ice",5);
            var probe=new Probe{Run=e=>
            {
                if(e.ID!="InventoryAction")return;var tx=e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction");
                typeof(CavesOfOoo.Core.Inventory.InventoryTransaction).GetMethod("AfterCommit",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                    .Invoke(tx,new object[]{(Action)(()=>Zone.MoveEntity(h,8,10))});
            }};tool.AddPart(probe);tool.Parts.Remove(probe);tool.Parts.Insert(0,probe);string command=Row(tool,"DirectHearthHeat|");
            Assert.True(Act(tool,command));Assert.AreEqual(10,h.GetPart<FuelPart>().FuelMass);Assert.True(Zone.TileState.HasCoating(11,10,"ice"));
        }
        [Test] public void FailedToolWorkDoesNotHealIndependentPlayerDamage()
        {
            Hearth();var tool=Carry("HearthNozzle");string command=Row(tool,"DirectHearthHeat|");int hp=Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new Probe{Run=e=>{if(e.ID=="AfterInventoryAction"){Actor.GetStat("Hitpoints").BaseValue--;throw new InvalidOperationException("injury survives");}}});
            Assert.False(Act(tool,command));Assert.AreEqual(hp-1,Actor.GetStatValue("Hitpoints"));
        }
        [TestCase("HearthNozzle","DirectHearthHeat|")] [TestCase("DischargeRod","DischargeRod|")] [TestCase("SteamCondenser","CondenseSteam|")]
        public void RepeatedMenuGatherRetainsTheSameCurrentChoice(string blueprint,string prefix)
        {
            var tool=Carry(blueprint);
            if(blueprint=="HearthNozzle")Hearth();
            if(blueprint=="DischargeRod"){Carry("SparkRoot");Place("CopperPipe");Assert.True(Act(tool,Choice(tool,"LoadDischargeRod|")));}
            if(blueprint=="SteamCondenser"){Place("SteamVent");Flask(0);}
            string command=Actions(tool).First(a=>a.Command.StartsWith(prefix)).Command;
            for(int i=0;i<3;i++){Actions(tool);UseGuides.SectionText(tool,Zone,null,Actor);}
            Assert.True(Act(tool,command));Assert.False(Act(tool,command));
        }
        [Test] public void SteadySteamSourceDoesNotDependOnItsIncidentalCoolingTemperature()
        {
            var vent=Place("SteamVent");vent.GetPart<ThermalPart>().Temperature=25;
            Assert.Greater(vent.GetPart<TileStateSourcePart>().Heat,0);
            var tool=Carry("SteamCondenser");var flask=Flask(0);
            Assert.True(Act(tool,Choice(tool,"CondenseSteam|")));Assert.AreEqual(1,Units(flask));
        }
        [TestCase("equipped")] [TestCase("quantity")] [TestCase("pack-alias")] [TestCase("effect")]
        public void LastRootMustRemainOneFullyRemovedUnitBeforeChargeCanCommit(string change)
        {
            var tool=Carry("DischargeRod");var root=Carry("SparkRoot");
            if(change=="effect"){root.AddPart(new StatusEffectsPart());root.AddPart(new MaterialPart{MaterialTagsRaw="Metal"});}
            string command=Choice(tool,"LoadDischargeRod|");
            Actor.AddPart(new Probe{Run=e=>
            {
                if(e.ID!="AfterInventoryAction")return;
                if(change=="equipped")root.GetPart<PhysicsPart>().Equipped=Actor;
                if(change=="quantity")root.GetPart<StackerPart>().StackCount=2;
                if(change=="pack-alias")Pack.Objects.Add(root);
                if(change=="effect")Assert.True(root.ApplyEffect(new WetEffect(.5f)));
            }});
            Assert.False(Act(tool,command));Assert.AreEqual(0,Stored(tool));
            Assert.LessOrEqual(Pack.Objects.Count(e=>e==root),1,"rollback must not insert a second reference over an independent alias");
            if(change=="equipped")Assert.AreSame(Actor,root.GetPart<PhysicsPart>().Equipped);
            if(change=="quantity")Assert.AreEqual(2,root.GetPart<StackerPart>().StackCount,"independent quantity change is not rewound");
        }
        DoorPart IntermediateDoor(bool open)
        {
            var item=Place("SalvagedTimber",11,10);item.GetPart<PhysicsPart>().Takeable=false;
            var door=new DoorPart{IsOpen=open};item.AddPart(door);return door;
        }
        [TestCase(true)] [TestCase(false)]
        public void TwoCellDischargeUsesSharedDoorBlockingEvenWithVisibleFarGround(bool open)
        {
            var tool=Carry("DischargeRod");Carry("SparkRoot");Assert.True(Act(tool,Choice(tool,"LoadDischargeRod|")));
            Place("CopperPipe",12,10);IntermediateDoor(open);
            Assert.AreEqual(!open,Zone.GetCell(11,10).BlocksMovement());
            Assert.AreEqual(open,Actions(tool).Any(a=>a.Command.StartsWith("DischargeRod|12|10|")));
        }
        [Test] public void DoorClosingDuringDischargePreservesDoorAndStoredCharge()
        {
            var tool=Carry("DischargeRod");Carry("SparkRoot");Assert.True(Act(tool,Choice(tool,"LoadDischargeRod|")));
            Place("CopperPipe",12,10);var door=IntermediateDoor(true);string command=Row(tool,"DischargeRod|",12,10);
            Actor.AddPart(new Probe{Run=e=>{if(e.ID=="AfterInventoryAction")Assert.True(door.TrySetOpen(Actor,Zone,false));}});
            Assert.False(Act(tool,command));Assert.True(door.IsClosed);Assert.AreEqual(1,Stored(tool));Assert.AreEqual(0,Zone.TileState.Get(12,10)?.Charge??0);
        }
    }
}
