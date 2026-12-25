using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // These tests intentionally use existing menu and command APIs so the RED
    // fixture compiles before CropWateringService is introduced.
    public sealed class MundaneCropWateringTests : ConnectedCropTimeTestBase
    {
        const string Prefix = "WaterCrop|";
        Entity player;
        [SetUp] public void ResetActor() => player = null;

        Entity Player()
        {
            if (player != null) return player;
            player = Factory.CreateEntity("Player");
            Assert.True(Zone.AddEntity(player, 4, 5));
            return player;
        }

        Entity Planted(bool prepared = true, bool standing = true, int water = 0, int stage = 0, int length = 30)
        {
            var soil = Factory.CreateEntity("Grass");
            soil.SetTag("Plantable");
            if (prepared) soil.AddPart(new CultivatedSoilPart());
            Assert.True(Zone.AddEntity(soil, 5, 5));
            var owner = Crop(standing, water, stage, length);
            Assert.True(Reconcile(owner.GetPart<CropPart>(), Zone, Clock.TickCount));
            if (water > 0) owner.GetPart<CropPart>().Water(water);
            return owner;
        }

        Entity Vessel(string kind = "skin", int units = 3)
        {
            var vessel = Factory.CreateEntity(kind == "flask" ? "LiquidFlask" : kind == "gourd" ? "DrawgourdShell" : "Waterskin");
            Assert.NotNull(vessel);
            if (kind == "flask")
            {
                var liquid = vessel.GetPart<LiquidVesselPart>();
                Assert.NotNull(liquid);
                liquid.LiquidId = units == 0 ? "" : "water";
                liquid.Volume = units;
            }
            else vessel.GetPart<WaterskinPart>().Charges = units;
            Assert.True(Player().GetPart<InventoryPart>().AddObject(vessel));
            return vessel;
        }

        static int Units(Entity vessel) => vessel.GetPart<WaterskinPart>()?.Charges ?? vessel.GetPart<LiquidVesselPart>().Volume;
        static string Command(Entity vessel) => Prefix + Uri.EscapeDataString(vessel.ID);
        bool Act(Entity crop, Entity vessel) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(crop, Command(vessel)), Player(), Zone).Success;
        InventoryAction[] Rows(Entity crop) => WorldInteractionSystem.GatherActions(crop, Player())
            .Where(a => a.Command.StartsWith(Prefix, StringComparison.Ordinal)).ToArray();

        InventoryAction[] FromPack(Entity vessel) => InventorySystem.GetActions(Player(), vessel)
            .Where(a => a.Name == "WaterFromVessel").ToArray();

        bool Use(Entity vessel, string command) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(vessel, command), Player(), Zone).Success;

        void Reveal(int x = 5, int y = 5)
        {
            var cell = Zone.GetCell(x, y);
            cell.IsVisible = cell.Explored = true;
        }

        [TestCase("skin", false)] [TestCase("flask", true)]
        public void WateringLogSeparatesTwoPaymentsOneGrowingRoundApart(string kind, bool pack)
        {
            var owner = Planted(length: 32);
            var crop = owner.GetPart<CropPart>();
            var vessel = Vessel(kind);
            Reveal();
            bool Water() => pack ? Use(vessel, FromPack(vessel).Single().Command) : Act(owner, vessel);

            Assert.True(Water());
            AssertState(crop, 0, 0, 40);
            Assert.That(MessageLog.GetLast(), Does.Contain("Water for 40 more growing rounds.").And.Contain("2 water left"));
            Clock.AdvanceClock(10);
            Assert.That(Rows(owner).Single().Hint, Does.Contain("adds 1 growing round."));
            Assert.True(Water());
            AssertState(crop, 0, 1, 40);
            Assert.That(MessageLog.GetLast(), Does.Contain("Water for 1 more growing round.").And.Contain("1 water left"));
            MessageLog.Clear();
            Assert.False(Act(owner, vessel));
            Assert.AreEqual(1, Units(vessel));
            Assert.That(string.Join(" ", MessageLog.GetRecent(3)), Does.Not.Contain("Water for"));
        }

        [TestCase(0, "Water for 8 more growing rounds.")]
        [TestCase(7, "Water for 1 more growing round.")]
        [TestCase(8, "Already enough water for harvest.")]
        public void WateringLogCountsOnlyTheAdditionalWaterUsableBeforeHarvest(int moisture, string result)
        {
            var owner = Planted(water: moisture, stage: 1, length: 24);
            var crop = owner.GetPart<CropPart>();
            crop.TicksInStage = 16;
            var vessel = Vessel("gourd", 1);
            Reveal();
            Assert.True(Act(owner, vessel));
            Assert.That(MessageLog.GetLast(), Does.Contain(result).And.Contain("0 water left"));
            AssertState(crop, 1, 16, 40);
        }

        [TestCase("hidden")] [TestCase("veto")] [TestCase("stale")]
        public void WateringLogReservesTheGrowthReportForVisibleCommittedWork(string caseName)
        {
            var owner = Planted();
            var vessel = Vessel();
            Reveal();
            var row = FromPack(vessel).Single();
            MessageLog.Clear();
            if (caseName == "stale")
            {
                owner.GetPart<CropPart>().Water(1);
                Assert.False(Use(vessel, row.Command));
            }
            else
            {
                if (caseName == "veto") Player().AddPart(new FailAfterWater());
                else Zone.GetCell(5, 5).IsVisible = false;
                bool paid = Act(owner, vessel);
                Assert.AreEqual(caseName == "hidden", paid);
            }
            Assert.AreEqual(caseName == "hidden" ? 2 : 3, Units(vessel));
            Assert.That(string.Join(" ", MessageLog.GetRecent(4)), Does.Not.Contain("Water for").And.Not.Contain("for harvest."));
        }


        [TestCase("Waterskin")] [TestCase("DrawgourdShell")] [TestCase("SunbladderShell")] [TestCase("RaingourdCup")]
        [TestCase("LiquidFlask")] [TestCase("TonicFlask")] [TestCase("ClayFlask")]
        [TestCase("GreybladderCup")] [TestCase("WritingInkVial")]
        public void PackRowPaysExactlyOneFromTheChosenShellAndNeverSpills(string name)
        {
            var crop = Planted(stage: 1, length: 24).GetPart<CropPart>();
            crop.TicksInStage = 17;
            Reveal();
            var spare = Vessel("flask", 3);
            var chosen = Factory.CreateEntity(name);
            if (chosen.GetPart<WaterskinPart>() is WaterskinPart skin) skin.Charges = 1;
            else
            {
                var flask = chosen.GetPart<LiquidVesselPart>();
                flask.Volume = 1; flask.LiquidId = "water";
            }
            Assert.True(Player().GetPart<InventoryPart>().AddObject(chosen));
            var row = FromPack(chosen).Single();
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.That(row.Display, Does.Contain("east").And.Contain("1 water").And.Contain("7 growing rounds"));
            Assert.AreEqual(1, Units(chosen));
            AssertState(crop, 1, 17, 0);
            Assert.False(Use(spare, row.Command));
            Assert.True(Use(chosen, row.Command));
            Assert.Zero(Units(chosen));
            Assert.True(string.IsNullOrEmpty(chosen.GetPart<LiquidVesselPart>()?.LiquidId));
            Assert.AreEqual(3, Units(spare));
            AssertState(crop, 1, 17, 40);
            Assert.IsEmpty(FromPack(spare));
            Assert.False(Zone.GetCell(5, 5).Objects.Any(o => o.HasPart<LiquidPoolPart>()));
            Assert.False(Zone.TileState.HasCoating(5, 5, "water"));
        }

        [Test]
        public void EveryAuthoredGrowingCropAcceptsTheSameSingleMeasure()
        {
            var soil = Factory.CreateEntity("Grass");
            soil.SetTag("Plantable"); soil.AddPart(new CultivatedSoilPart());
            Assert.True(Zone.AddEntity(soil, 5, 5));
            Reveal();
            var skin = Vessel();
            var names = Factory.Blueprints.Values.Where(bp => bp.Parts.ContainsKey("Crop")).Select(bp => bp.Name).ToArray();
            Assert.GreaterOrEqual(names.Length, 40);
            foreach (var name in names)
            {
                var owner = Factory.CreateEntity(name);
                Assert.True(Zone.AddEntity(owner, 5, 5));
                var crop = owner.GetPart<CropPart>();
                crop.MoistureTicks = 0;
                skin.GetPart<WaterskinPart>().Charges = 2;
                var rows = FromPack(skin);
                Assert.AreEqual(1, rows.Length, name);
                Assert.True(Use(skin, rows[0].Command), name);
                Assert.AreEqual(1, Units(skin), name);
                Assert.AreEqual(40, crop.MoistureTicks, name);
                Zone.RemoveEntity(owner);
            }
        }

        [TestCase("dry ground")] [TestCase("empty bed")] [TestCase("not tilled")] [TestCase("hidden")]
        [TestCase("unexplored")] [TestCase("unseen crop")] [TestCase("ripe")] [TestCase("enough")]
        [TestCase("empty flask")] [TestCase("brine")] [TestCase("ink")] [TestCase("duplicate source")]
        [TestCase("flooded")] [TestCase("ambiguous bed")]
        public void PackOffersNoSpeculativeOrWastefulTending(string condition)
        {
            var vessel = Vessel("flask", condition == "empty flask" ? 0 : 2);
            Reveal();
            if (condition != "dry ground")
            {
                var owner = Planted(prepared: condition != "not tilled", stage: 1, length: 12);
                switch (condition)
                {
                    case "empty bed": Zone.RemoveEntity(owner); break;
                    case "hidden": Zone.GetCell(5, 5).IsVisible = false; break;
                    case "unexplored": Zone.GetCell(5, 5).Explored = false; break;
                    case "unseen crop": owner.GetPart<RenderPart>().Visible = false; break;
                    case "ripe": owner.GetPart<CropPart>().GrowthStage = 2; break;
                    case "enough": owner.GetPart<CropPart>().MoistureTicks = 12; break;
                    case "brine": case "ink": vessel.GetPart<LiquidVesselPart>().LiquidId = condition; break;
                    case "duplicate source": vessel.AddPart(new WaterskinPart { Charges = 1 }); break;
                    case "flooded": Assert.True(Zone.AddEntity(Factory.CreateEntity("PouredLiquidPool"), 5, 5)); break;
                    case "ambiguous bed": Crop(water: 0); break;
                }
            }
            Assert.IsEmpty(FromPack(vessel));
        }

        [Test]
        public void TwoSameNamedBedsUseDirectionsAndDoNotRedirectAStaleChoice()
        {
            var east = Planted();
            var west = Crop(water: 0, x: 3);
            var soil = Factory.CreateEntity("Grass"); soil.SetTag("Plantable"); soil.AddPart(new CultivatedSoilPart());
            Assert.True(Zone.AddEntity(soil, 3, 5));
            Reveal(); Reveal(3);
            var vessel = Vessel();
            var rows = FromPack(vessel);
            Assert.AreEqual(2, rows.Length);
            var command = rows.Single(a => a.Display.Contains("east")).Command;
            Zone.RemoveEntity(east);
            var replacement = Crop(water: 0);
            Assert.False(Use(vessel, command));
            Assert.True(Use(vessel, rows.Single(a => a.Display.Contains("west")).Command));
            Assert.AreEqual(2, Units(vessel));
            Assert.Zero(replacement.GetPart<CropPart>().MoistureTicks);
            Assert.AreEqual(40, west.GetPart<CropPart>().MoistureTicks);
        }

        [TestCase("supply")] [TestCase("visibility")] [TestCase("actor")] [TestCase("soil")] [TestCase("moisture")]
        [TestCase("after supply")] [TestCase("after visibility")] [TestCase("after actor")]
        [TestCase("after soil")] [TestCase("after moisture")] [TestCase("after exception")]
        public void ChangedPlanCancelsWithoutReversingIndependentChanges(string fault)
        {
            var crop = Planted().GetPart<CropPart>();
            Reveal();
            var vessel = Vessel("flask", 2);
            var command = FromPack(vessel).Single().Command;
            void Change()
            {
                switch (fault.Replace("after ", ""))
                {
                    case "supply": vessel.GetPart<LiquidVesselPart>().Volume = 1; break;
                    case "visibility": Zone.GetCell(5, 5).IsVisible = false; break;
                    case "actor": Zone.MoveEntity(player, 4, 4); break;
                    case "soil": Zone.RemoveEntity(Zone.GetCell(5, 5).Objects.Single(o => o.HasPart<CultivatedSoilPart>())); break;
                    case "moisture": crop.MoistureTicks = 6; break;
                    case "exception": throw new InvalidOperationException("Cancel watering.");
                }
            }
            if (fault.StartsWith("after ")) player.AddPart(new ChangeAfterWater { Change = Change });
            else Change();
            Assert.False(Use(vessel, command));
            Assert.AreEqual(fault.EndsWith("supply") ? 1 : 2, Units(vessel));
            Assert.AreEqual(fault.EndsWith("moisture") ? 6 : 0, crop.MoistureTicks);
        }

        [TestCase(true, true)] [TestCase(false, true)]
        [TestCase(true, false)] [TestCase(false, false)]
        public void EitherMenuPreservesIndependentHarmOnFailedWatering(bool pack, bool throwAfter)
        {
            var owner = Planted();
            var vessel = Vessel();
            Reveal();
            var row = pack ? FromPack(vessel).Single() : Rows(owner).Single();
            var health = Player().GetStat("Hitpoints");
            int before = health.BaseValue;
            player.AddPart(new ChangeAfterWater { Change = () =>
            {
                health.BaseValue--;
                if (throwAfter) throw new InvalidOperationException("Independent interruption.");
                Zone.GetCell(5, 5).IsVisible = false;
            } });
            Assert.False(Use(pack ? vessel : owner, row.Command));
            Assert.AreEqual(before - 1, health.BaseValue);
            Assert.AreEqual(3, Units(vessel));
            Assert.Zero(owner.GetPart<CropPart>().MoistureTicks);
        }

        [TestCase(0, 0, "here")] [TestCase(0, -1, "north")] [TestCase(1, -1, "northeast")]
        [TestCase(1, 0, "east")] [TestCase(1, 1, "southeast")] [TestCase(0, 1, "south")]
        [TestCase(-1, 1, "southwest")] [TestCase(-1, 0, "west")] [TestCase(-1, -1, "northwest")]
        public void PartlyMoistBedNamesItsExactDirectionAndOnlyTheUsefulTopUp(int dx, int dy, string direction)
        {
            var crop = Planted(water: 38).GetPart<CropPart>();
            var vessel = Vessel();
            if (dx != 1 || dy != 0) Assert.True(Zone.MoveEntity(player, 5 - dx, 5 - dy));
            Reveal();
            var row = FromPack(vessel).Single();
            Assert.That(row.Display, Does.Contain(" " + direction + " (1 water, +2 growing rounds)"));
            Assert.True(Use(vessel, row.Command));
            Assert.AreEqual(2, Units(vessel));
            Assert.AreEqual(40, crop.MoistureTicks);
        }

        sealed class ChangeAfterWater : Part
        {
            public Action Change;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") Change();
                return true;
            }
        }

        [TestCase(0, 0, 24, 0, 40)]
        [TestCase(0, 0, 24, 39, 1)]
        [TestCase(1, 16, 24, 0, 8)]
        [TestCase(0, 0, 7, 0, 14)]
        public void WaterRowQuotesOnlyAdditionalUsefulGrowingRounds(int stage, int progress, int stageLength,
            int stored, int additional)
        {
            var owner = Planted(water: stored, stage: stage, length: stageLength);
            var crop = owner.GetPart<CropPart>();
            crop.TicksInStage = progress;
            var vessel = Vessel("flask");
            var spare = Vessel("gourd", 2);
            string noun = additional == 1 ? "round" : "rounds";

            InventoryAction row = null;
            for (int view = 0; view < 2; view++)
            {
                row = Rows(owner).Single(option => !option.IsDisabled && option.Command == Command(vessel));
                Assert.That(row.Display, Does.Contain("1 of 3"));
                Assert.That(row.Display + " " + row.Hint,
                    Does.Match($@"(?i)\badds {additional} growing {noun}\b"));
            }
            AssertState(crop, stage, progress, stored);
            Assert.AreEqual(0, crop.LastGrowthWorldTick);
            Assert.AreEqual(0, Clock.TickCount);
            Assert.AreEqual(3, Units(vessel));
            Assert.AreEqual(2, Units(spare));

            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(owner, row.Command), Player(), Zone).Success);
            Assert.AreEqual(2, Units(vessel));
            Assert.AreSame(Player(), vessel.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(2, Units(spare));
            AssertState(crop, stage, progress, 40);
            Assert.False(Zone.GetCell(5, 5).Objects.Any(item => item.HasPart<LiquidPoolPart>()));
            Assert.False(Zone.TileState.HasCoating(5, 5, "water"));
        }

        [Test]
        public void EnoughForTheRemainingGrowthIsClearBeforeAnOptionalTopUp()
        {
            var owner = Planted(water: 9, stage: 1, length: 24);
            var crop = owner.GetPart<CropPart>();
            crop.TicksInStage = 16;
            var vessel = Vessel();

            var row = Rows(owner).Single(choice => choice.Command == Command(vessel) && !choice.IsDisabled);
            Assert.That(row.Display, Does.Contain("1 of 3"));
            Assert.That(row.Display, Does.Contain("optional").IgnoreCase);
            Assert.That(row.Display + " " + row.Hint, Does.Contain("enough water already").IgnoreCase
                .And.Not.Contain("adds 31 growing rounds"));
            AssertState(crop, 1, 16, 9);
            Assert.AreEqual(0, Clock.TickCount);
            Assert.AreEqual(3, Units(vessel));
            Assert.True(Act(owner, vessel));
            Assert.AreEqual(2, Units(vessel));
            AssertState(crop, 1, 16, 40);
        }

        private string ExamineVisibleCrop(Entity owner)
        {
            var cell = Zone.GetEntityCell(owner);
            cell.IsVisible = cell.Explored = true;
            var document = ExamineDocumentBuilder.BuildWorld(owner, Zone, cell, Player());
            Assert.NotNull(document, "The actually visible world crop must remain inspectable.");
            Assert.True(ExamineDocumentBuilder.IsCurrentSubject(document));
            return string.Join("\n", document.Sections.Select(section => section.Text));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DryRowExplainsTheWaterSourceItAccepts(bool prepared)
        {
            var owner = Planted(prepared: prepared, standing: false);
            var skin = Vessel();
            string read = ExamineVisibleCrop(owner);
            Assert.That(read, Does.Contain("Conjure Rain"));
            Assert.AreEqual(prepared, read.Contains("clean water"));
            Assert.AreEqual(!prepared, read.Contains("no prepared bed"));
            Assert.AreEqual(prepared, Rows(owner).Any(x => x.Command == Command(skin) && !x.IsDisabled));
            Assert.AreEqual(3, Units(skin));
            Assert.AreEqual(0, Clock.TickCount);
        }

        [Test]
        public void WorldExamineAndWaterQuoteProjectTheSameEarnedWetTimeWithoutAdvancingIt()
        {
            var owner = Planted(water: 3, length: 24);
            var crop = owner.GetPart<CropPart>();
            crop.TicksInStage = 23;
            var vessel = Vessel("flask");
            Clock.AdvanceClock(19);

            string read = ExamineVisibleCrop(owner);
            Assert.That(read, Does.Contain("Growth: sprout").And.Contain("covers 2 of 24 remaining growing rounds"));
            var row = Rows(owner).Single(choice => choice.Command == Command(vessel) && !choice.IsDisabled);
            Assert.That(row.Display + " " + row.Hint, Does.Contain("adds 22 growing rounds"));
            Assert.AreEqual(read, ExamineVisibleCrop(owner));
            AssertState(crop, 0, 23, 3);
            Assert.AreEqual(0, crop.LastGrowthWorldTick);
            Assert.AreEqual(0, crop.GrowthWetTickRemainder);
            Assert.AreEqual(19, Clock.TickCount);
            Assert.AreEqual(3, Units(vessel));

            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(owner, row.Command), Player(), Zone).Success);
            AssertState(crop, 1, 0, 40);
            Assert.AreEqual(19, crop.LastGrowthWorldTick);
            Assert.AreEqual(9, crop.GrowthWetTickRemainder);
            Assert.AreEqual(2, Units(vessel));
        }

        [TestCase(99, 0, 0, 3)]
        [TestCase(CropTime.CurrentVersion, 0, -20, 3)]
        [TestCase(CropTime.CurrentVersion, 0, 20, 3)]
        [TestCase(CropTime.CurrentVersion, 20, 0, 3)]
        [TestCase(CropTime.CurrentVersion, 0, 1, 0)]
        [TestCase(0, 0, 0, 3)]
        [TestCase(0, -1, 1, 3)]
        public void ACorruptCropClockOffersNoGrowthClaimAndCannotSpendWater(int version, int last, int fraction, int moisture)
        {
            var owner = Planted(water: moisture, length: 24);
            var crop = owner.GetPart<CropPart>();
            crop.GrowthTimingVersion = version;
            crop.LastGrowthWorldTick = last;
            crop.GrowthWetTickRemainder = fraction;
            var vessel = Vessel("flask");
            Clock.AdvanceClock(19);

            Assert.That(ExamineVisibleCrop(owner), Does.Not.Contain("Growth:").And.Not.Contain("Soil water covers"));
            Assert.IsEmpty(Rows(owner));
            Assert.False(Act(owner, vessel));
            AssertState(crop, 0, 0, moisture);
            Assert.AreEqual((version, last, fraction), (crop.GrowthTimingVersion, crop.LastGrowthWorldTick, crop.GrowthWetTickRemainder));
            Assert.AreEqual(3, Units(vessel));
        }

        [Test]
        public void ValidLegacyCropIsReadableWithoutInventingElapsedGrowth()
        {
            var owner = Planted(water: 3, length: 24);
            var crop = owner.GetPart<CropPart>();
            crop.TicksInStage = 23;
            crop.GrowthTimingVersion = 0;
            crop.LastGrowthWorldTick = -1;
            var vessel = Vessel("flask");
            Clock.AdvanceClock(19);

            Assert.That(ExamineVisibleCrop(owner), Does.Contain("Growth: seed").And.Contain("covers 3 of 25 remaining growing rounds"));
            Assert.That(Rows(owner).Single(row => row.Command == Command(vessel)).Hint, Does.Contain("adds 22 growing rounds"));
            Assert.AreEqual((0, -1, 0), (crop.GrowthTimingVersion, crop.LastGrowthWorldTick, crop.GrowthWetTickRemainder));
            AssertState(crop, 0, 23, 3);
            Assert.AreEqual(3, Units(vessel));

            Assert.True(Act(owner, vessel));
            AssertState(crop, 0, 23, 40);
            Assert.AreEqual((CropTime.CurrentVersion, 19, 0), (crop.GrowthTimingVersion, crop.LastGrowthWorldTick, crop.GrowthWetTickRemainder));
            Assert.AreEqual(2, Units(vessel));
        }

        [TestCase("skin")] [TestCase("gourd")] [TestCase("flask")]
        public void ExactCarriedWaterUnitTopsOnePreparedCropWithoutMakingAPool(string kind)
        {
            var crop = Planted(); var vessel = Vessel(kind);
            var row = Rows(crop).SingleOrDefault(a => a.Command == Command(vessel));
            Assert.NotNull(row, "A real planted crop must offer the exact carried vessel in the world menu.");
            StringAssert.Contains("water", row.Display.ToLowerInvariant());
            Assert.True(Act(crop, vessel));
            Assert.AreEqual(2, Units(vessel));
            AssertState(crop.GetPart<CropPart>(), 0, 0, 40);
            Assert.AreEqual(CropPart.WET_SOIL_BG, crop.GetPart<RenderPart>().BackgroundColor);
            Assert.False(Zone.GetCell(5, 5).Objects.Any(e => e.HasPart<LiquidPoolPart>()));
            Assert.False(Zone.TileState.HasCoating(5, 5, "water"));
            Assert.True(CultivatedSoilPart.IsCultivated(Zone, Zone.GetCell(5, 5)));
            Assert.AreSame(Player(), vessel.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("skin")] [TestCase("flask")]
        public void LastUnitLeavesTheSameReusableEmptyVessel(string kind)
        {
            var crop = Planted(); var vessel = Vessel(kind, 1);
            Assert.True(Act(crop, vessel));
            Assert.AreEqual(0, Units(vessel));
            Assert.Contains(vessel, Player().GetPart<InventoryPart>().Objects);
            if (kind == "flask") Assert.AreEqual("", vessel.GetPart<LiquidVesselPart>().LiquidId);
            Assert.IsEmpty(Rows(crop));
            Assert.False(Act(crop, vessel));
            Assert.AreEqual(0, Units(vessel));
        }

        [TestCase("ripe")] [TestCase("full")]
        public void AlreadyRipeOrFullyWateredCropsDoNotSpendAnotherUnit(string condition)
        {
            var owner = Planted(water: condition == "full" ? 40 : 0, stage: condition == "ripe" ? 2 : 0);
            var vessel = Vessel();
            Assert.IsEmpty(Rows(owner)); Assert.False(Act(owner, vessel));
            Assert.AreEqual(3, Units(vessel));
            Assert.AreEqual(condition == "full" ? 40 : 0, owner.GetPart<CropPart>().MoistureTicks);
        }

        [Test] public void WetTopUpPreservesFractionAndUsesMaximumRatherThanAddition()
        {
            var owner = Planted(water: 2); var crop = owner.GetPart<CropPart>(); var vessel = Vessel();
            Clock.AdvanceClock(9);
            Assert.True(Act(owner, vessel));
            AssertState(crop, 0, 0, 40); Assert.AreEqual(9, crop.GrowthWetTickRemainder);
            Assert.False(Act(owner, vessel)); Assert.AreEqual(2, Units(vessel));
            Clock.AdvanceClock(1); Assert.True(Reconcile(crop, Zone, Clock.TickCount));
            AssertState(crop, 0, 1, 39); Assert.AreEqual(0, crop.GrowthWetTickRemainder);
        }

        [Test] public void OldDryIntervalCannotBorrowTheNewWater()
        {
            var owner = Planted(water: 1); var crop = owner.GetPart<CropPart>(); var vessel = Vessel();
            Clock.AdvanceClock(109);
            Assert.True(Act(owner, vessel));
            AssertState(crop, 0, 1, 40); Assert.AreEqual(0, crop.GrowthWetTickRemainder);
            Assert.AreEqual(109, crop.LastGrowthWorldTick);
            Clock.AdvanceClock(1); Assert.True(Reconcile(crop, Zone, Clock.TickCount));
            AssertState(crop, 0, 1, 40);
        }

        [Test] public void MenuReadsDoNotReconcileElapsedGrowthOrSpendResources()
        {
            var owner = Planted(water: 2); var crop = owner.GetPart<CropPart>(); var vessel = Vessel();
            Clock.AdvanceClock(109);
            for (int i = 0; i < 3; i++) Assert.AreEqual(1, Rows(owner).Length);
            AssertState(crop, 0, 0, 2); Assert.AreEqual(0, crop.LastGrowthWorldTick);
            Assert.AreEqual(0, crop.GrowthWetTickRemainder); Assert.AreEqual(3, Units(vessel));
            Assert.AreEqual(109, Clock.TickCount);
        }

        [TestCase(false)] [TestCase(true)]
        public void CompatibilityBoundaryRequiresPreparedSoilEvenForLegacyCrops(bool prepared)
        {
            var owner = Planted(prepared, standing: false); var vessel = Vessel();
            Assert.AreEqual(prepared ? 1 : 0, Rows(owner).Length);
            Assert.AreEqual(prepared, Act(owner, vessel));
            Assert.AreEqual(prepared ? 2 : 3, Units(vessel));
            Assert.AreEqual(prepared ? 40 : 0, owner.GetPart<CropPart>().MoistureTicks);
        }

        [TestCase(false)] [TestCase(true)]
        public void DueMaturityIsSettledBeforeRefusingWaterAndNeverDebits(bool standing)
        {
            var owner = Planted(standing: standing, water: 1, stage: 1, length: 2);
            var crop = owner.GetPart<CropPart>(); crop.TicksInStage = 1; var vessel = Vessel();
            Clock.AdvanceClock(10);
            Assert.False(Act(owner, vessel)); Assert.AreEqual(3, Units(vessel));
            Assert.AreEqual(standing, Zone.GetEntityCell(owner) != null);
            Assert.AreEqual(standing ? 0 : 2, Count("CandyCarrot"));
            if (standing) AssertState(crop, 2, 0, 0);
        }

        [TestCase("skin")] [TestCase("flask")]
        public void OuterFailureRestoresOnlyNewSupplyAndRetainsEarnedElapsedGrowth(string kind)
        {
            var owner = Planted(water: 2); var crop = owner.GetPart<CropPart>(); var vessel = Vessel(kind);
            Clock.AdvanceClock(19); Player().AddPart(new FailAfterWater());
            Assert.False(Act(owner, vessel));
            Assert.AreEqual(3, Units(vessel));
            AssertState(crop, 0, 1, 1); Assert.AreEqual(19, crop.LastGrowthWorldTick);
            Assert.AreEqual(9, crop.GrowthWetTickRemainder);
            Assert.AreEqual(CropPart.WET_SOIL_BG, owner.GetPart<RenderPart>().BackgroundColor);
        }

        [TestCase("skin")] [TestCase("flask")]
        public void SelectedEmptyOrRemovedVesselNeverFallsBackToOtherWater(string kind)
        {
            var owner = Planted(); var chosen = Vessel(kind, 1); var spare = Vessel("gourd");
            Assert.AreEqual(2, Rows(owner).Length);
            Assert.True(Player().GetPart<InventoryPart>().RemoveObject(chosen));
            Assert.False(Act(owner, chosen)); Assert.AreEqual(3, Units(spare));
            Assert.AreEqual(0, owner.GetPart<CropPart>().MoistureTicks);
            Assert.True(Act(owner, spare)); Assert.AreEqual(2, Units(spare));
        }

        [TestCase("oil")] [TestCase("acid")] [TestCase("")]
        public void NonWaterOrEmptyLiquidVesselCannotIrrigate(string liquid)
        {
            var owner = Planted(); var vessel = Vessel("flask", liquid == "" ? 0 : 3);
            vessel.GetPart<LiquidVesselPart>().LiquidId = liquid;
            Assert.IsEmpty(Rows(owner)); Assert.False(Act(owner, vessel));
            Assert.AreEqual(liquid == "" ? 0 : 3, Units(vessel));
            Assert.AreEqual(liquid, vessel.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(0, owner.GetPart<CropPart>().MoistureTicks);
        }

        [TestCase("far")] [TestCase("removed")] [TestCase("flooded")] [TestCase("dead")]
        public void ChangedPhysicalContextRefusesThePreviouslyOfferedWater(string change)
        {
            var owner = Planted(); var vessel = Vessel(); Assert.AreEqual(1, Rows(owner).Length);
            if (change == "far") Assert.True(Zone.MoveEntity(Player(), 20, 20));
            if (change == "removed") Assert.True(Zone.RemoveEntity(owner));
            if (change == "flooded")
            {
                var pool = new Entity { ID = Guid.NewGuid().ToString("N") };
                pool.AddPart(new PhysicsPart()); pool.AddPart(new LiquidPoolPart { LiquidId = "water", Volume = 3 });
                Assert.True(Zone.AddEntity(pool, 5, 5));
            }
            if (change == "dead") Player().GetStat("Hitpoints").BaseValue = 0;
            Assert.False(Act(owner, vessel)); Assert.AreEqual(3, Units(vessel));
            Assert.AreEqual(0, owner.GetPart<CropPart>().MoistureTicks);
        }

        [Test] public void EmptyPreparedSoilHasNoWaterStorageOrPaidWateringAction()
        {
            var crop = Planted(); var vessel = Vessel(); Assert.True(Zone.RemoveEntity(crop));
            var soil = Zone.GetCell(5, 5).Objects.Single(e => e.HasPart<CultivatedSoilPart>());
            Assert.IsEmpty(Rows(soil)); Assert.False(Act(soil, vessel)); Assert.AreEqual(3, Units(vessel));
            Assert.False(Zone.GetCell(5, 5).Objects.Any(e => e.HasPart<LiquidPoolPart>()));
        }

        sealed class FailAfterWater : Part
        {
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command").StartsWith(Prefix, StringComparison.Ordinal))
                    throw new InvalidOperationException("Intentional watering rollback boundary.");
                return true;
            }
        }
    }
}
