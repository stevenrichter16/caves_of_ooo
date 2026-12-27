using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The water, fire and planting tools on the interact (C) menu of the thing they act on (Docs/WORLD-TOOL-ROWS.md): a flask fills from a pool and pours on a cell, a waterskin fills from a well or pool and douses a burning thing,
    /// a seed is planted in a prepared bed. Each row is the pack row's own command run by the carried item, offered only on the cell it acts on and only within reach, and each has the counter that proves the gate.
    /// </summary>
    public sealed class WorldToolFamilyRowsTests : FiftyWorldFixture
    {
        [SetUp] public void SetupFamilies() { Diag.ResetAll(); MessageLog.Clear(); Pack.MaxWeight = 1000; }

        InventoryAction[] Rows(int x, int y, string name) => CellMenu(x, y).Where(a => a.Name == name).ToArray();
        Entity BurningProp(int x = 11, int y = 10)
        {
            var prop = Place("PhysicalObject", x, y); prop.AddPart(new ThermalPart { Temperature = 450, FlameTemperature = 300 });
            prop.AddPart(new FuelPart { FuelMass = 20, MaxFuel = 20 }); prop.AddPart(new MaterialPart { MaterialTagsRaw = "Wood,Flammable" }); Assert.True(prop.ApplyEffect(new BurningEffect(1)), "fixture: it burns");
            var cell = Zone.GetCell(x, y); cell.IsVisible = cell.Explored = true;
            return prop;
        }

        // ── liquid vessels ──

        Entity VisibleWaterPool(int volume, int x = 11, int y = 10)
        {
            var pool = Pool(volume, "water", x, y);
            var cell = Zone.GetEntityCell(pool);
            cell.Explored = cell.IsVisible = true;
            return pool;
        }

        [Test]
        public void OnlyDisclosedPoolDrawsReportTheWaterRemaining()
        {
            var skin = Skin();
            var pool = VisibleWaterPool(4);
            Zone.GetEntityCell(pool).IsVisible = false;
            Act(skin, "FillWaterskin");
            Assert.False(MessageLog.GetRecent(5).Any(m => m.Contains("left in the pool") || m.Contains("pool is empty")));
        }

        [Test]
        public void FlaskDrawAndSkinDrawBothReportTheLastMeasure()
        {
            var pool = VisibleWaterPool(4);
            var flask = Flask(0, "water", 3);
            Assert.True(ChooseRow(Rows(11, 10, "FillLiquid").Single(), 11, 10));
            Assert.AreEqual(3, Units(flask));
            Assert.AreEqual(1, pool.GetPart<LiquidPoolPart>().Volume);
            Assert.That(MessageLog.GetRecent(5), Has.Some.Contains("1 measure left in the pool."));
            var skin = Skin();
            Assert.True(ChooseRow(Rows(11, 10, "FillWater").Single(), 11, 10));
            Assert.AreEqual(1, Units(skin));
            Assert.That(MessageLog.GetRecent(5), Has.Some.Contains("The pool is empty."));
        }

        [Test] public void APoolsOwnMenuOffersToFillTheFlask_RunByTheFlask_AndNoOtherCellDoes()
        {
            var pool = VisibleWaterPool(5); Place("Grass", 12, 10); Assert.IsEmpty(Rows(11, 10, "FillLiquid"), "no vessel carried"); var flask = Flask(0, "water", 12);
            var rows = Rows(11, 10, "FillLiquid"); Assert.AreEqual(1, rows.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display))); Assert.AreSame(flask, rows[0].Via);
            Assert.AreEqual(Choice(flask, "FillLiquidVessel|"), rows[0].Command, "the very command the pack row runs"); Assert.AreEqual(ActionTime.OneAction, rows[0].Time); Assert.IsEmpty(Rows(12, 10, "FillLiquid"), "a cell with no pool");
            Assert.True(ChooseRow(rows[0], 11, 10), string.Join("|", MessageLog.GetRecent(3))); Assert.AreEqual(5, Units(flask)); Assert.AreEqual(0, PoolUnits(11, 10));
        }

        Entity Tray()
        {
            var tray = Factory.CreateEntity("PhysicalObject"); tray.GetPart<PhysicsPart>().Solid = true; tray.GetPart<PhysicsPart>().Takeable = false;
            tray.AddPart(new ContainerPart()); tray.AddPart(new ContainedLiquidSourcePart()); Assert.True(tray.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("CinderhookAxeHeadComponent")));
            Assert.True(Zone.AddEntity(tray, 11, 10)); Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true; return tray;
        }

        [Test] public void ATraysOwnMenuOffersToDrawItsLiquidIntoTheFlask_RunByTheFlask()
        {
            var tray = Tray(); Assert.IsEmpty(Rows(11, 10, "FillLiquid"), "no vessel carried"); var flask = Flask(0, "water", 12);
            var rows = Rows(11, 10, "FillLiquid"); Assert.AreEqual(1, rows.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display))); Assert.AreSame(flask, rows[0].Via);
            Assert.AreEqual("FillLiquidVessel|" + Id(tray) + "|oil", rows[0].Command, "the very command the pack row runs"); StringAssert.Contains("tray", rows[0].Display); Assert.IsEmpty(Rows(12, 10, "FillLiquid"));
            var packed = Actions(flask).Single(a => a.Command == rows[0].Command);
            Assert.AreEqual("fill with oil from tray (east)", packed.Display);
            StringAssert.StartsWith(packed.Display, rows[0].Display);
            Assert.AreEqual("Draw 12 oil. 0 left in the tray.", rows[0].Hint);
            Assert.True(ChooseRow(rows[0], 11, 10), string.Join("|", MessageLog.GetRecent(3))); Assert.AreEqual(12, Units(flask));
        }

        [Test] public void TwoFlasksThatHoldDifferentlyEachOfferToFillFromThePool_AndSayWhichIsWhich()
        {
            VisibleWaterPool(9); var empty = Flask(0, "water", 12); var part = Flask(5, "water", 12); var other = Flask(5, "water", 12);
            StringAssert.Contains("(2)", Groups(11, 10, ToolGroups.Fill).Single().Display);
            var rows = Listed(11, 10, ToolGroups.Fill); Assert.AreEqual(2, rows.Count, string.Join(" / ", rows.Select(r => r.Display)));
            Assert.AreEqual(1, rows.Count(r => r.Via == empty && r.Display.Contains("(empty)"))); Assert.AreEqual(1, rows.Count(r => (r.Via == part || r.Via == other) && r.Display.Contains("(5/12 water)")), "two flasks that hold the same are one choice");
        }

        [Test] public void ACellOffersToPourTheFlaskOnIt_BothWays_AndTheCellYouStandInOffersItToo()
        {
            var flask = Flask(3, "oil"); Place("Grass", 11, 10); Place("Grass", 10, 10);
            var rows = CellMenu(11, 10).Where(a => a.Name == "PourLiquid" || a.Name == "PourOneLiquid").ToArray(); Assert.AreEqual(2, rows.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display)));
            Assert.True(rows.All(r => r.Via == flask)); Assert.AreEqual(Pour(flask, false), rows.Single(r => r.Name == "PourLiquid").Command); Assert.AreEqual(Pour(flask, true), rows.Single(r => r.Name == "PourOneLiquid").Command);
            Assert.AreEqual(2, CellMenu(10, 10).Count(a => a.Name == "PourLiquid" || a.Name == "PourOneLiquid"), "the 'here' pair belongs to the cell you stand in");
            Assert.IsEmpty(CellMenu(14, 10).Where(a => a.Name == "PourLiquid" || a.Name == "PourOneLiquid"), "a cell out of reach");
            Assert.True(ChooseRow(rows.Single(r => r.Name == "PourOneLiquid"), 11, 10), string.Join("|", MessageLog.GetRecent(3))); Assert.AreEqual(2, Units(flask));
        }

        [TestCase("Waterskin", true)]
        [TestCase("Waterskin", false)]
        [TestCase("DrawgourdShell", true)]
        [TestCase("DrawgourdShell", false)]
        [TestCase("SunbladderShell", false)]
        [TestCase("RaingourdCup", true)]
        public void WaterCarrierCanPourOnTheChosenGroundFromTheWorldMenu(string blueprint, bool single)
        {
            var item = Carry(blueprint);
            var water = item.GetPart<WaterskinPart>();
            water.Charges = water.Capacity;
            var tile = Zone.GetCell(11, 10);
            tile.Explored = tile.IsVisible = true;
            Place("Grass", 11, 10);
            string name = single ? "PourOneLiquid" : "PourLiquid";
            var rows = Rows(11, 10, name);
            Assert.AreEqual(1, rows.Length);
            Assert.AreSame(item, rows[0].Via);
            Assert.AreEqual(Pour(item, single), rows[0].Command);
            Assert.AreEqual(ActionTime.OneAction, rows[0].Time);
            Assert.True(ChooseRow(rows[0], 11, 10));
            int amount = single ? 1 : water.Capacity;
            string units = single ? "1 measure" : $"{amount} measures";
            Assert.That(MessageLog.GetRecent(5), Has.Some.Contains($"You pour {units} of water"));
            Assert.AreEqual(water.Capacity - amount, Units(item));
            Assert.AreEqual(amount, PoolUnits());
            Assert.AreEqual(0, PoolUnits(10, 10));
            Assert.True(Pack.Contains(item));
            if (!single) Assert.False(Actions(item).Any(a => a.Group == ToolGroups.Pour));
            Assert.False(Act(item, rows[0].Command), "the old quantity changed");
            Assert.AreEqual(amount, PoolUnits());
        }

        [Test]
        public void WaterCarrierCanMoveAFiniteTwelveMeasurePoolWithoutCreatingOrLosingWater()
        {
            var skin = Skin();
            VisibleWaterPool(12);
            var other = Zone.GetCell(10, 11);
            other.IsVisible = other.Explored = true;
            for (int i = 1; i <= 4; i++)
            {
                Assert.True(ChooseRow(Rows(11, 10, "FillWater").Single(), 11, 10));
                string report = i == 4 ? "The pool is empty." : $"{12 - 3 * i} measures left in the pool.";
                Assert.That(MessageLog.GetRecent(5), Has.Some.Contains(report));
                Assert.AreEqual(3, Units(skin));
                Assert.True(Act(skin, Pour(skin, false, 10, 11)));
                Assert.AreEqual(0, Units(skin));
                Assert.AreEqual(12 - 3 * i, PoolUnits(11, 10));
                Assert.AreEqual(3 * i, PoolUnits(10, 11));
            }
        }

        [TestCase("hidden")]
        [TestCase("mixed")]
        [TestCase("lost")]
        [TestCase("invalid volume")]
        [TestCase("upper deck")]
        public void WaterCarrierRefusesInvalidPourWithoutMovingAnyWater(string failure)
        {
            var skin = Skin(2);
            var cell = Zone.GetCell(11, 10);
            cell.Explored = cell.IsVisible = true;
            var old = Pour(skin, false);
            switch (failure)
            {
                case "hidden": cell.IsVisible = false; break;
                case "mixed": Pool(1, "oil"); break;
                case "lost": Assert.True(Pack.RemoveObject(skin)); break;
                case "invalid volume": skin.GetPart<WaterskinPart>().Capacity = 1; break;
                case "upper deck":
                    var bridge = new UpperLevelLayout();
                    Assert.True(bridge.TryAddSurface(10, 10, UpperSupport.Span));
                    Assert.True(Zone.RemoveEntity(Actor));
                    Assert.True(Zone.TryInstallUpperLevel(bridge));
                    Assert.True(Zone.AddEntity(Actor, 10, 10, WalkLevel.Upper));
                    break;
            }
            Assert.False(Actions(skin).Any(a => a.Command == old));
            Assert.False(Act(skin, old));
            Assert.AreEqual(2, Units(skin));
            Assert.AreEqual(failure == "mixed" ? 1 : 0, PoolUnits());
        }

        [Test]
        public void WaterCarrierRollbackRestoresTheSkinAndRemovesTheNewPuddle()
        {
            var skin = Skin(3);
            var cell = Zone.GetCell(11, 10);
            cell.Explored = cell.IsVisible = true;
            var tx = new Core.Inventory.InventoryTransaction();
            var command = Pour(skin, false);
            Assert.True(LiquidVesselService.TryAct(Actor, skin, Zone, command, tx));
            Assert.AreEqual(3, PoolUnits());
            Assert.AreEqual(0, Units(skin));
            tx.Rollback();
            Assert.AreEqual(0, PoolUnits());
            Assert.AreEqual(3, Units(skin));
            Assert.False(Zone.TileState.HasCoating(11, 10, "water"));
            Assert.False(MessageLog.GetRecent(10).Any(line => line.StartsWith("You pour")));
        }

        [Test] public void AnEmptyFlaskOffersNothingToPour_Counter() { Flask(0); Place("Grass", 11, 10); Assert.IsEmpty(CellMenu(11, 10).Where(a => a.Name.StartsWith("Pour"))); }

        // ── a burning thing ──

        [Test] public void ABurningThingsOwnMenuOffersToDouseItWithTheSkin_RunBySkin()
        {
            var prop = BurningProp(); Assert.IsEmpty(Rows(11, 10, "DouseWorld"), "no water carried"); var water = Skin(3);
            var rows = Rows(11, 10, "DouseWorld"); Assert.AreEqual(1, rows.Length); Assert.AreSame(water, rows[0].Via); Assert.AreEqual("DouseWorld|" + Id(prop), rows[0].Command); Assert.AreEqual(ActionTime.OneAction, rows[0].Time);
            var calm = Place("PhysicalObject", 10, 11); Assert.IsEmpty(Rows(10, 11, "DouseWorld"), "a thing that is not burning is not offered");
            Assert.True(ChooseRow(rows[0], 11, 10)); Assert.AreEqual(2, Units(water)); Assert.False(prop.HasEffect<BurningEffect>());
        }

        [Test] public void FireClayOnABurningObjectAndOnACreatureKeepsEachRecipientSeparate()
        {
            var prop = BurningProp(); var clay = Carry("FireClay"); var rows = Rows(11, 10, "SmotherFire"); Assert.AreEqual(1, rows.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display)));
            Assert.AreSame(clay, rows[0].Via); Assert.AreEqual(Actions(clay).Single(a => a.Name == "SmotherFire" && a.Command.Contains(Id(prop))).Command, rows[0].Command, "the very command the pack row runs");
            Zone.GetCell(10, 11).IsVisible = Zone.GetCell(10, 11).Explored = true;
            var creature = Place("MarlbackScrabbler", 10, 11); var heat = creature.GetPart<ThermalPart>(); heat.FlameTemperature = 400; heat.HeatCapacity = 1.6f; Assert.True(creature.ApplyEffect(new BurningEffect(1))); heat.Temperature = 500;
            var rescue = Rows(10, 11, "SmotherFire").Single();
            Assert.AreEqual(Choice(clay, "SmotherFire|", a => a.Command.Split('|')[4] == Id(creature)), rescue.Command);
            Assert.AreNotEqual(rows[0].Command, rescue.Command);
            Assert.True(ChooseRow(rows[0], 11, 10), string.Join("|", MessageLog.GetRecent(3))); Assert.False(prop.HasEffect<BurningEffect>());
        }

        [Test]
        public void TwoSameNamedBurningObjectsKeepTheirOwnWaterChoices()
        {
            var first = BurningProp();
            var second = BurningProp();
            var skin = Skin(3);
            var cell = Zone.GetCell(11, 10);
            Assert.AreEqual(1, Groups(11, 10, "put out fire").Length);
            var children = WorldMenuLayout.Children(cell, Actor, "put out fire", first, false);
            var firstCommand = "DouseWorld|" + Id(first);
            var secondCommand = "DouseWorld|" + Id(second);
            CollectionAssert.AreEquivalent(new[] { firstCommand, secondCommand }, children.Where(row => row.Via == skin).Select(row => row.Command));
            var choices = children.Where(row => row.Via == skin).ToArray();
            Assert.True(choices.All(row => row.Display == skin.GetPart<RenderPart>().DisplayName));
            Assert.AreEqual(2, choices.Select(row => row.WorldMenuAside).Distinct().Count());
            Assert.True(ChooseRow(children.Single(row => row.Command == firstCommand), 11, 10));
            Assert.False(first.HasEffect<BurningEffect>());
            Assert.True(second.HasEffect<BurningEffect>());
            Assert.AreEqual(2, Units(skin));
        }

        // ── cooking at a fire ──

        [Test] public void ACampfiresOwnMenuOffersToCookTheRawStack_RunByTheFood_AndNoOtherCellDoes()
        {
            var fire = Place("Campfire", 11, 10); Place("Grass", 10, 11);
            var fireCell = Zone.GetEntityCell(fire);
            fireCell.IsVisible = fireCell.Explored = true;
            Assert.IsEmpty(Rows(11, 10, "Cook"), "nothing raw carried"); var raw = Carry("Emberwheat");
            var rows = Rows(11, 10, "Cook"); Assert.AreEqual(1, rows.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display))); Assert.AreSame(raw, rows[0].Via); Assert.AreEqual($"CookAt|{System.Uri.EscapeDataString(Zone.ZoneID)}|11|10|{Id(fire)}", rows[0].Command); Assert.AreEqual(ActionTime.OneAction, rows[0].Time);
            Assert.IsEmpty(Rows(10, 11, "Cook"), "a cell with no fire"); Place("Campfire", 14, 10); Assert.IsEmpty(Rows(14, 10, "Cook"), "a fire out of reach");
            int raws = Count("Emberwheat"); Assert.True(ChooseRow(rows[0], 11, 10), string.Join("|", MessageLog.GetRecent(3))); Assert.AreEqual(0, Count("Emberwheat")); Assert.AreEqual(raws, Count("ToastedEmberwheat"), "the stack is cooked");
        }

        // ── the waterskin's fill, from the source you chose ──

        [TestCase("hidden")]
        [TestCase("unseen")]
        [TestCase("forgotten")]
        public void AHiddenSourceCannotAdvertiseItsNameOrQuantityThroughVisibleGround(string state)
        {
            var shell = Carry("SunbladderShell");
            shell.GetPart<WaterskinPart>().Charges = 0;
            Place("Grass", 11, 10);
            var source = VisibleWaterPool(7);
            var cell = Zone.GetEntityCell(source);
            Assert.AreEqual(1, Rows(11, 10, "FillWater").Length);
            if (state == "hidden") source.GetPart<RenderPart>().Visible = false;
            if (state == "unseen") cell.IsVisible = false;
            if (state == "forgotten") cell.Explored = false;
            Assert.IsEmpty(Rows(11, 10, "FillWater"));
            Assert.AreEqual(7, source.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(0, Units(shell));
        }

        [TestCase("Waterskin", "waterskin", 3)]
        [TestCase("DrawgourdShell", "drawgourd shell", 3)]
        [TestCase("SunbladderShell", "sunbladder shell", 2)]
        [TestCase("RaingourdCup", "raingourd cup", 4)]
        public void FillingOneCarrierNamesItAndAccountsForTheLastMeasure(string blueprint, string name, int capacity)
        {
            var vessel = Carry(blueprint);
            var skin = vessel.GetPart<WaterskinPart>();
            Assert.AreEqual(capacity, skin.Capacity);
            skin.Charges = 0;
            StringAssert.Contains(name, Actions(vessel).Single(a => a.Name == "DrinkWater").DisabledReason);
            var source = VisibleWaterPool(1);
            var row = Rows(11, 10, "FillWater").Single();
            StringAssert.Contains("fill the " + name, row.Display);
            StringAssert.Contains($"1/{capacity}", row.Hint);
            StringAssert.Contains("0 left", row.Hint);
            Assert.AreSame(vessel, row.Via);
            Assert.True(ChooseRow(row, 11, 10));
            Assert.AreEqual(1, skin.Charges);
            Assert.AreEqual(0, source.GetPart<LiquidPoolPart>().Volume);
            Assert.That(MessageLog.GetRecent(5).Any(m => m.Contains(name) && m.Contains($"1/{capacity}")));
            skin.Charges = capacity;
            StringAssert.Contains(name, Actions(vessel).Single(a => a.Name == "FillWater").DisabledReason);
        }

        [TestCase("Waterskin")] [TestCase("DrawgourdShell")]
        [TestCase("SunbladderShell")] [TestCase("RaingourdCup")]
        [TestCase("LiquidFlask")] [TestCase("ClayFlask")] [TestCase("TonicFlask")]
        [TestCase("WritingInkVial")] [TestCase("GreybladderCup")]
        public void FillPickerKeepsSeparateMarksOnEqualVessels(string blueprint)
        {
            var source = VisibleWaterPool(1);
            Entity Marked(string mark)
            {
                var item = Factory.CreateEntity(blueprint);
                item.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = mark });
                if (item.GetPart<LiquidVesselPart>() is { } flask)
                {
                    flask.Volume = 0;
                    flask.LiquidId = "";
                }
                Assert.True(Pack.AddObject(item));
                return item;
            }
            var keep = Marked("Kitchen");
            var use = Marked("Trail");
            int before = Units(keep);
            Assert.AreEqual(before, Units(use));
            Assert.AreEqual(1, Groups(11, 10, ToolGroups.Fill).Length);
            var choices = WorldMenuLayout.Children(Zone.GetEntityCell(source), Actor, ToolGroups.Fill, source, false);
            StringAssert.Contains("Kitchen", choices.Single(a => a.Via == keep).Display);
            var row = choices.Single(a => a.Via == use);
            StringAssert.Contains("Trail", row.Display);
            Assert.IsNotEmpty(row.WorldMenuAside);
            Assert.True(ChooseRow(row, 11, 10));
            Assert.AreEqual(before, Units(keep));
            Assert.AreEqual(before + 1, Units(use));
            Assert.True(MessageLog.GetRecent(5).Any(m => m.Contains("Trail") && m.Contains("+1 water")));
        }

        [Test] public void MixedFillShowsTheCurrentLevelOfEachDistinctCarrier()
        {
            var source = VisibleWaterPool(1);
            var shell = Carry("SunbladderShell");
            var cup = Carry("RaingourdCup");
            var flask = Flask(0);
            var rows = WorldMenuLayout.Children(Zone.GetEntityCell(source), Actor, ToolGroups.Fill, source, false);
            Assert.AreEqual("1/2", rows.Single(a => a.Via == shell).WorldMenuAside);
            Assert.AreEqual("0/4", rows.Single(a => a.Via == cup).WorldMenuAside);
            Assert.AreEqual("empty", rows.Single(a => a.Via == flask).WorldMenuAside);
            Assert.AreEqual(1, Units(shell));
            Assert.AreEqual(1, PoolUnits(11, 10));
        }

        [Test] public void APoolOfWaterOffersToFillTheSkinFromIt_NamingThatSource_AndFillsIt()
        {
            var skin = Skin(0); var pool = VisibleWaterPool(5); var rows = Rows(11, 10, "FillWater"); Assert.AreEqual(1, rows.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display)));
            Assert.AreSame(skin, rows[0].Via); Assert.AreEqual("FillWaterskin|" + Id(pool), rows[0].Command); Assert.AreEqual(ActionTime.OneAction, rows[0].Time); StringAssert.Contains("fill the waterskin", rows[0].Display);
            Assert.True(ChooseRow(rows[0], 11, 10), string.Join("|", MessageLog.GetRecent(3))); Assert.AreEqual(3, Units(skin)); Assert.AreEqual(2, PoolUnits(11, 10));
        }

        [Test] public void TheFillTakesFromTheSourceYouChose_NotTheFirstBesideYou()
        {
            var skin = Skin(0); VisibleWaterPool(5); VisibleWaterPool(5, 10, 11);
            foreach (var (x, y, other) in new[] { (11, 10, (10, 11)), (10, 11, (11, 10)) })
            {
                skin.GetPart<WaterskinPart>().Charges = 0; PoolUnitsReset(); var row = Rows(x, y, "FillWater").Single();
                Assert.True(ChooseRow(row, x, y)); Assert.AreEqual(2, PoolUnits(x, y), "drawn from the pool you chose"); Assert.AreEqual(5, PoolUnits(other.Item1, other.Item2), "the other was never touched");
            }
        }
        void PoolUnitsReset() { foreach (var p in Zone.GetReadOnlyEntities().Where(e => e.HasPart<LiquidPoolPart>())) p.GetPart<LiquidPoolPart>().Volume = 5; }

        [Test] public void NoFillRowForAFullSkin_ABrinePool_OrWaterTwoCellsOff_Counter()
        {
            var skin = Skin(3); VisibleWaterPool(5); Assert.IsEmpty(Rows(11, 10, "FillWater"), "the skin is full");
            skin.GetPart<WaterskinPart>().Charges = 0; Assert.AreEqual(1, Rows(11, 10, "FillWater").Length, "fixture: offered once there is room");
            VisibleWaterPool(5, 10, 11).GetPart<LiquidPoolPart>().LiquidId = "brine"; Assert.IsEmpty(Rows(10, 11, "FillWater"), "brine is not fresh water"); VisibleWaterPool(5, 12, 10); Assert.IsEmpty(Rows(12, 10, "FillWater"), "two cells off");
        }

        [Test] public void AFillRowGoneStaleIsRefusedAndChangesNothing_AndAMalformedFillIsRefused()
        {
            var skin = Skin(0); var pool = VisibleWaterPool(5); var row = Rows(11, 10, "FillWater").Single();
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 18, 10)); Assert.False(ChooseRow(row, 11, 10), "you have walked away since the menu was drawn"); Assert.AreEqual(0, Units(skin)); Assert.AreEqual(5, PoolUnits(11, 10));
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, 10, 10)); Zone.RemoveEntity(pool); Assert.False(ChooseRow(row, 11, 10), "the water is gone"); Assert.AreEqual(0, Units(skin));
            Assert.False(Act(skin, "FillWaterskin|")); Assert.False(Act(skin, "FillWaterskin|%zz")); Assert.False(Act(skin, "FillWaterskin|" + Id(Actor))); Assert.AreEqual(0, Units(skin));
        }

        [Test] public void AStunnedPlayerIsOfferedNoFillRow_Counter()
        {
            Skin(0); VisibleWaterPool(5); Assert.AreEqual(1, Rows(11, 10, "FillWater").Length, "fixture: offered while able");
            Assert.True(Actor.ApplyEffect(new StunnedEffect(duration: 5)), "fixture: the stun lands"); Assert.True(Actor.GetPart<StatusEffectsPart>().IsActionBlocked(), "fixture: stunned"); Assert.IsEmpty(Rows(11, 10, "FillWater"));
        }

        [Test] public void ThePlainFillStillTakesTheFirstFreshSourceBesideYou_TheOldCommandIsUnchanged()
        {
            var skin = Skin(0); Pool(5, "water", 11, 10); Assert.True(Act(skin, "FillWaterskin")); Assert.AreEqual(3, Units(skin));
        }

        // ── a seed in a prepared bed ──

        [Test] public void APreparedBedOffersToPlantTheSeed_AndYourOwnBedToo_ButBareGroundDoesNot_Counter()
        {
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            Bed(11, 10); Bed(10, 10); Place("Grass", 12, 10); Assert.IsEmpty(Rows(11, 10, "PlantAdjacent"), "no seed carried"); var seed = Seed();
            var adjacent = Rows(11, 10, "PlantAdjacent"); Assert.AreEqual(1, adjacent.Length); Assert.AreSame(seed, adjacent[0].Via); Assert.AreEqual(ActionTime.OneAction, adjacent[0].Time);
            Assert.AreEqual(Actions(seed).Single(a => a.Name == "PlantAdjacent" && a.Display.EndsWith(" east")).Command, adjacent[0].Command, "the very command the pack row runs");
            var here = Rows(10, 10, "Plant"); Assert.AreEqual(1, here.Length, "the bed you stand on"); Assert.AreEqual("PlantSeed", here[0].Command);
            Assert.AreEqual(ActionTime.Free, here[0].Time, "the plain plant costs no turn in the pack, so none from the menu either"); Assert.AreEqual(ActionTime.Free, Actions(seed).Single(a => a.Name == "Plant").Time);
            Assert.IsEmpty(CellMenu(12, 10).Where(a => a.Name == "Plant" || a.Name == "PlantAdjacent"), "bare ground is not a prepared bed");
            Assert.True(ChooseRow(adjacent[0], 11, 10), string.Join("|", MessageLog.GetRecent(3))); Assert.AreEqual(1, Zone.GetCell(11, 10).Objects.Count(o => o.HasPart<CropPart>()));
            Assert.IsEmpty(Rows(11, 10, "PlantAdjacent"), "a bed that holds a crop is not offered again");
        }

        [Test] public void YourOwnCellOffersToPlantOnlyWhereTheSeedCouldTake_Counter()
        {
            var seed = Seed(); Place("Grass", 10, 10); Assert.IsEmpty(Rows(10, 10, "Plant"), "plantable but untilled: this seed needs a prepared bed");
            Assert.True(Actions(seed).Any(a => a.Name == "Plant"), "fixture: the pack still lists it"); Zone.GetCell(10, 10).Objects.First(o => o.HasTag("Plantable")).AddPart(new CultivatedSoilPart()); Assert.AreEqual(1, Rows(10, 10, "Plant").Length, "tilled now");
        }

        [Test] public void YourOwnCellOffersNoPlantingWhereACropAlreadyGrowsOrTheGroundIsBarren_Counter()
        {
            var seed = Seed(); Bed(10, 10); Assert.AreEqual(1, Rows(10, 10, "Plant").Length, "fixture: a tilled bed you stand on");
            var crop = Place("CandyCarrotCrop", 10, 10); Assert.IsEmpty(Rows(10, 10, "Plant"), "something already grows here"); Assert.True(Actions(seed).Any(a => a.Name == "Plant"), "the pack still lists it");
            Zone.RemoveEntity(crop); Assert.AreEqual(1, Rows(10, 10, "Plant").Length, "fixture: offered again once the crop is gone");
            Zone.GetCell(10, 10).Objects.First(o => o.HasTag("Plantable")).SetTag("Barren"); Assert.IsEmpty(Rows(10, 10, "Plant"), "barren ground takes nothing");
        }

        [Test] public void APlainSeedOffersToPlantOnOrdinaryGroundButNotOnBarrenGround_Counter()
        {
            var seed = Carry("CandyCarrotSeed"); var grass = Place("Grass", 10, 10); Assert.False(seed.GetPart<SeedPart>().RequireCultivatedSoil, "fixture: a seed that needs no tilled bed");
            Assert.AreEqual(1, Rows(10, 10, "Plant").Length, "plain plantable ground takes it"); grass.SetTag("Barren"); Assert.IsEmpty(Rows(10, 10, "Plant"), "barren ground takes nothing");
            Assert.True(Actions(seed).Any(a => a.Name == "Plant"), "the pack still lists it");
        }

        // ── each heading groups rows from different tools that are the same kind of work ──

        InventoryAction[] Groups(int x, int y, string heading) => CellMenu(x, y).Where(a => a.Name == "ToolGroup" && a.Command == WorldInteractionSystem.ToolGroupPrefix + heading).ToArray();
        List<InventoryAction> Listed(int x, int y, string heading) => WorldInteractionSystem.BuildToolGroupActions(Zone.GetCell(x, y), Actor, heading).Where(a => a.Via != null).ToList();

        [TestCase(ToolGroups.Lay, "HushStrip", "KnotflaxCord")]
        [TestCase(ToolGroups.Plant, "CandyCarrotSeed", "EmberwheatSeed")]
        [TestCase(ToolGroups.Spread, "FrogOil", "SilverSand")]
        public void TwoDistinctGroundChoicesShareOneRowButASingleChoiceStaysDirect(string heading, string first, string second)
        {
            Bed();
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            var firstItem = Carry(first);
            Assert.That(CellMenu(11, 10).Count(row => row.Group == heading && row.Via == firstItem), Is.EqualTo(1));
            Assert.IsEmpty(Groups(11, 10, heading));

            var secondItem = Carry(second);
            var group = Groups(11, 10, heading).Single();
            StringAssert.Contains("(2)", group.Display);
            Assert.IsFalse(CellMenu(11, 10).Any(row => row.Group == heading));
            CollectionAssert.AreEquivalent(new[] { firstItem, secondItem }, Listed(11, 10, heading).Select(row => row.Via));

            Assert.True(Pack.RemoveObject(secondItem));
            Assert.IsEmpty(Groups(11, 10, heading));
            Assert.That(CellMenu(11, 10).Count(row => row.Group == heading && row.Via == firstItem), Is.EqualTo(1));
        }

        [Test] public void AStripACordAndALoadedTrapAreOneLayRowThatOpensTheirList()
        {
            Place("Grass", 11, 10); var strip = Carry("HushStrip"); var cord = Carry("KnotflaxCord"); var trap = Carry("SpringTrap"); Carry("FireMoss"); Assert.True(Act(trap, Actions(trap).Single(a => a.Name == "LoadSpringTrap").Command), "fixture: a loaded trap");
            var group = Groups(11, 10, ToolGroups.Lay); Assert.AreEqual(1, group.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display))); StringAssert.Contains("(3)", group[0].Display);
            Assert.IsFalse(CellMenu(11, 10).Any(a => a.Name == "LayDevice" || a.Name == "LayCordSnare" || a.Name == "LaySpringTrap"), "not also inline"); CollectionAssert.AreEquivalent(new[] { strip, cord, trap }, Listed(11, 10, ToolGroups.Lay).Select(a => a.Via).ToArray());
        }

        [Test] public void ThreeVesselsAtAPoolAreOneFillRowThatOpensTheirList()
        {
            VisibleWaterPool(20); Flask(0, "water", 12); Flask(5, "water", 12); Flask(3, "water", 12);
            var group = Groups(11, 10, ToolGroups.Fill); Assert.AreEqual(1, group.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display))); StringAssert.Contains("(3)", group[0].Display); Assert.AreEqual(3, Listed(11, 10, ToolGroups.Fill).Count(a => a.Name == "FillLiquid"));
        }

        [Test] public void ThreeSeedsAtAPreparedBedAreOnePlantRowThatOpensTheirList()
        {
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            Bed(11, 10); Carry("CandyCarrotSeed"); Carry("EmberwheatSeed"); Carry("KnotflaxSeed");
            var group = Groups(11, 10, ToolGroups.Plant); Assert.AreEqual(1, group.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display))); StringAssert.Contains("(3)", group[0].Display); Assert.AreEqual(3, Listed(11, 10, ToolGroups.Plant).Count(a => a.Name == "PlantAdjacent"));
        }

        [Test] public void ThreeRawFoodsAtACampfireAreOneCookRowThatOpensTheirList()
        {
            var fire = Place("Campfire", 11, 10);
            var fireCell = Zone.GetEntityCell(fire);
            fireCell.IsVisible = fireCell.Explored = true;
            Carry("Emberwheat"); Carry("Mushroom"); Carry("RawMeat");
            Assert.AreEqual("cook >>", Groups(11, 10, ToolGroups.Cook).Single().Display);
            Assert.AreEqual(3, Listed(11, 10, ToolGroups.Cook).Count(a => a.Name == "Cook"));
        }

        [Test]
        public void SingleCookChoiceNamesEachRawFoodAndShowsTheExactStack(
            [Values("Campfire", "OverturnedCart")] string source, [Values(1, 4)] int count)
        {
            var fire = Place(source, 11, 10);
            var cell = Zone.GetEntityCell(fire);
            cell.IsVisible = cell.Explored = true;
            Carry("CookedMeat");
            if (source == "OverturnedCart")
            {
                Assert.True(fire.ApplyEffect(new BurningEffect(1f, Actor), Actor, Zone));
                Zone.GetEntityCell(Actor).IsVisible = true;
            }
            Assert.IsEmpty(Rows(11, 10, "Cook"));
            foreach (var bp in Factory.Blueprints.Where(pair => pair.Value.Parts.ContainsKey("Cookable")).Select(pair => pair.Key))
            {
                var food = Carry(bp);
                food.GetPart<StackerPart>().StackCount = count;
                var row = WorldMenuLayout.Target(fire, cell, Actor).Single(a => a.Name == "Cook");
                Assert.AreEqual($"cook [{food.GetPart<RenderPart>().DisplayName} x{count}]", row.Display, bp);
                Assert.AreSame(food, row.Via);
                Assert.AreEqual(ActionTime.OneAction, row.Time);
                Assert.True(Pack.RemoveObject(food));
            }
        }

        [Test] public void TheSecondFoodOpensACountedListAndCookingTheBulbLeavesThePerchOnTheMenu()
        {
            var fire = Place("Campfire", 11, 10);
            var cell = Zone.GetEntityCell(fire);
            cell.IsVisible = cell.Explored = true;
            var perch = Carry("LakePerch");
            perch.GetPart<StackerPart>().StackCount = 2;
            var root = Carry("Hearthbulb");
            var rows = WorldMenuLayout.Target(fire, cell, Actor);
            Assert.AreEqual("cook >>", rows.Single(a => WorldInteractionSystem.ToolGroupHeading(a.Command) == ToolGroups.Cook).Display);
            Assert.False(rows.Any(a => a.Name == "Cook"));
            var choices = WorldMenuLayout.Children(cell, Actor, ToolGroups.Cook, fire, false);
            Assert.AreEqual(3, choices.Count);
            Assert.AreEqual("<< back", choices.Last().Display);
            var fish = choices.Single(a => a.Via == perch);
            Assert.AreEqual("lake perch", fish.Display);
            Assert.AreEqual("x2", fish.WorldMenuAside);
            var bulb = choices.Single(a => a.Via == root);
            Assert.AreEqual("hearthbulb", bulb.Display);
            Assert.AreEqual("x1", bulb.WorldMenuAside);
            Assert.True(ChooseRow(bulb, 11, 10));
            Assert.AreEqual(1, Count("RoastedHearthbulb"));
            Assert.AreEqual(2, Count("LakePerch"));
            Assert.AreEqual("cook [lake perch x2]", Rows(11, 10, "Cook").Single().Display);
        }

        [Test] public void MarkedStacksOfTheSameFoodKeepSeparateCookChoices()
        {
            var fire = Place("Campfire", 11, 10);
            var cell = Zone.GetEntityCell(fire);
            cell.IsVisible = cell.Explored = true;
            var first = Carry("LakePerch");
            first.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Supper" });
            var second = Carry("LakePerch");
            Assert.AreEqual(1, Groups(11, 10, ToolGroups.Cook).Length);
            var choices = WorldMenuLayout.Children(cell, Actor, ToolGroups.Cook, fire, false);
            StringAssert.Contains("Supper", choices.Single(a => a.Via == first).Display);
            Assert.True(ChooseRow(choices.Single(a => a.Via == second), 11, 10));
            CollectionAssert.Contains(Pack.Objects, first);
            Assert.AreEqual(1, Count("RoastedLakePerch"));
        }

        [Test] public void TwoBurningObjectsOnOneTileKeepTheirOwnCookingCommands()
        {
            var first = Place("OverturnedCart", 11, 10);
            var second = Place("OverturnedCart", 11, 10);
            var cell = Zone.GetEntityCell(first);
            cell.IsVisible = cell.Explored = true;
            Assert.True(first.ApplyEffect(new BurningEffect(1f, Actor), Actor, Zone));
            Assert.True(second.ApplyEffect(new BurningEffect(1f, Actor), Actor, Zone));
            var meat = Carry("RawMeat");
            Assert.AreEqual(2, Actions(meat).Count(row => row.Name == "Cook"));
            Assert.AreEqual("cook >>", Groups(11, 10, ToolGroups.Cook).Single().Display);
            var choices = WorldMenuLayout.Children(cell, Actor, ToolGroups.Cook, first, false)
                .Where(row => row.Name == "Cook").ToArray();
            Assert.AreEqual(2, choices.Length);
            Assert.AreNotEqual(choices[0].WorldMenuAside, choices[1].WorldMenuAside);
            Assert.True(first.RemoveEffect<BurningEffect>());
            Assert.False(ChooseRow(choices.Single(row => row.Command.EndsWith("|" + Id(first))), 11, 10));
            Assert.AreEqual(1, Count("RawMeat"));
            Assert.True(ChooseRow(choices.Single(row => row.Command.EndsWith("|" + Id(second))), 11, 10));
            Assert.AreEqual(1, Count("CookedMeat"));
        }

        [Test] public void GreaseGritAndABrineFilmAreOneSpreadRowThatOpensTheirList()
        {
            Place("Grass", 11, 10); foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true; Carry("FrogOil"); Carry("SilverSand"); Carry("GlimmerBrine");
            var group = Groups(11, 10, ToolGroups.Spread); Assert.AreEqual(1, group.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display))); StringAssert.Contains("(3)", group[0].Display);
            CollectionAssert.AreEquivalent(new[] { "SpreadGrease", "ScatterGrit", "MaterialField" }, Listed(11, 10, ToolGroups.Spread).Select(a => a.Name).ToArray());
        }

        [Test] public void ThreeSeedsOnTheBedYouStandOnAreOnePlantRowThatOpensTheirList()
        {
            Bed(10, 10); Carry("CandyCarrotSeed"); Carry("EmberwheatSeed"); Carry("KnotflaxSeed");
            var group = Groups(10, 10, ToolGroups.Plant); Assert.AreEqual(1, group.Length, string.Join(" / ", CellMenu(10, 10).Select(a => a.Display))); Assert.AreEqual(3, Listed(10, 10, ToolGroups.Plant).Count(a => a.Name == "Plant"));
        }

        [Test] public void ThreeVesselsAtATrayAreOneFillRowThatOpensTheirList()
        {
            Tray(); Flask(0, "water", 12); Flask(5, "oil", 12); Flask(3, "oil", 12);
            var group = Groups(11, 10, ToolGroups.Fill); Assert.AreEqual(1, group.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display))); StringAssert.Contains("(3)", group[0].Display); Assert.AreEqual(3, Listed(11, 10, ToolGroups.Fill).Count(a => a.Name == "FillLiquid"));
        }
    }
}
