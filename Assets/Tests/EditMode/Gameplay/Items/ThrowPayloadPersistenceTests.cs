using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class ThrowPayloadPersistenceTests : FiftyWorldFixture
    {
        static readonly FieldInfo ReactionsField = typeof(TileReactionSystem).GetField("_reactions", BindingFlags.Static | BindingFlags.NonPublic);
        static readonly FieldInfo ReactionsInitialized = typeof(TileReactionSystem).GetField("<IsInitialized>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        List<TileReactionSystem.TileReaction> previousReactions;
        bool previousInitialized;
        [SetUp] public void LoadActualReactions()
        {
            previousReactions = new List<TileReactionSystem.TileReaction>((List<TileReactionSystem.TileReaction>)ReactionsField.GetValue(null));
            previousInitialized = TileReactionSystem.IsInitialized;
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Data/TileReactions/Reactions.json")));
            Assert.True(TileReactionSystem.IsInitialized);
        }
        [TearDown] public void RestoreReactions()
        {
            TileReactionSystem.ResetForTests();
            ((List<TileReactionSystem.TileReaction>)ReactionsField.GetValue(null)).AddRange(previousReactions);
            ReactionsInitialized.SetValue(null, previousInitialized);
        }
        Entity[] Films => Zone.GetReadOnlyEntities().Where(e => e.HasPart<FiniteLiquidFilmPart>()).ToArray();
        int Matter => Films.Sum(e => e.GetPart<LiquidPoolPart>().Volume);
        void Burst(string blueprint, bool focused = false, int x = 15, int y = 10, string serial = "throw-1")
            => Burst(Factory.CreateEntity(blueprint), focused, x, y, serial);
        void Burst(Entity item, bool focused = false, int x = 15, int y = 10, string serial = "throw-1")
            => ThrowPayloadResolver.Resolve(Actor, item, Zone, Zone.GetCell(x, y), null, null, focused, new Random(17), serial);
        Entity Creature(int x, int y, string id = "victim")
        {
            var e = Factory.CreateEntity("Player"); e.ID = id;
            Assert.True(Zone.AddEntity(e, x, y)); return e;
        }
        Entity Wall(int x, int y)
        {
            var e = new Entity { ID = "wall-" + x + "-" + y };
            e.SetTag("Solid"); e.SetTag("Wall"); e.AddPart(new PhysicsPart());
            Assert.True(Zone.AddEntity(e, x, y)); return e;
        }
        [TestCase(false)]
        [TestCase(true)]
        public void SoakedScrabblerInBrineSeparatesBurstShockAndWorldStep(bool pool)
        {
            SettlementRuntime.ActiveZone = Zone;
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            if (pool) Place("BrinePool", 10, 14);
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            var bug = Place("MarlbackScrabbler", 10, 14);
            bug.ApplyEffect(new WetEffect(.53f), null, Zone);
            bug.ApplyEffect(new LiquidCoveredEffect("brine", 30), null, Zone);
            var tonic = Carry("LightningTonic");
            Clock.RestoreSavedState(7064, true, Actor, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold },
                new TurnManager.SavedTurnEntry { Entity = bug, Energy = 500 }
            });
            Assert.AreEqual(15, bug.GetStatValue("Hitpoints"));
            MessageLog.Clear();
            var cmd = new ThrowItemCommand(tonic, ThrowIntent.AtEntity(bug, 10, 14), new Random(17));
            Assert.True(InventorySystem.ExecuteCommand(cmd, Actor, Zone).ActionCommitted);
            Assert.AreEqual(pool ? 10 : 15, bug.GetStatValue("Hitpoints"), "one immediate ground contact");
            Assert.AreSame(Actor, bug.GetEffect<ElectrifiedEffect>().DamageSource);
            Clock.EndTurn(Actor, Zone);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            Assert.AreEqual(pool ? 6 : 11, bug.GetStatValue("Hitpoints"), "the next status tick");
            MaterialSimSystem.TickMaterialEntities(Zone);
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            Assert.AreEqual(pool ? 1 : 11, bug.GetStatValue("Hitpoints"), "the next world resolution");
            string log = string.Join(" ", MessageLog.GetMessages());
            StringAssert.Contains("takes 4 electric shock damage", log);
            Assert.AreEqual(pool ? 2 : 0,
                log.Split(new[] { "takes 5 damage from the ground current." }, StringSplitOptions.None).Length - 1, log);
        }

        // Hold the recipe, target, geometry and input fixed. Change only the
        // next opportunity to act. Exercise a real brew and throw, then ask
        // the scheduler which statuses the next player action can spend.
        [TestCase(500, false, false)]
        [TestCase(0, false, true)]
        [TestCase(100, false, false)]
        [TestCase(100, true, true)]
        public void FireAndWaterFlaskDependsOnWhoActsNext(int snakeEnergy, bool rested, bool expectPair)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var reactions = typeof(MaterialReactionResolver).GetField("_reactions", flags);
            var initialized = typeof(MaterialReactionResolver).GetField("_initialized", flags);
            var previous = new List<MaterialReactionBlueprint>((List<MaterialReactionBlueprint>)reactions.GetValue(null));
            bool ready = MaterialReactionResolver.IsInitialized;
            try
            {
                string data = Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data");
                MaterialReactionResolver.InitializeFromJsonSources(
                    Directory.GetFiles(Path.Combine(data, "MaterialReactions"), "*.json")
                        .OrderBy(p => p, StringComparer.Ordinal).Select(File.ReadAllText));
                BrewRuleRegistry.InitializeFromJson(File.ReadAllText(Path.Combine(data, "Alchemy/BrewRules.json")));
                ResonanceSystem.Initialize(File.ReadAllText(Path.Combine(data, "Resonance/Resonance.json")));
                foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
                var snake = Place("SariSnake", 12, 10);
                Carry("TonicFlask");
                var ingredients = new[] { Carry("BlastcapSpore"), Carry("EmberFruit"), Carry("BogSap") };
                Assert.True(BrewingService.TryBrew(Actor, Factory, ingredients, out var flask, out _, out string reason), reason);
                string recipe = flask.GetPart<BrewItemPart>().EffectsRaw;
                StringAssert.Contains("Burning:1", recipe);
                StringAssert.Contains("Poison:", recipe);
                StringAssert.Contains("Wet:", recipe);

                var rite = new Rites_RenderedSteam();
                Actor.GetPart<SkillsPart>().AddSkill(rite);
                var ink = Carry("RenderedSteamGrimoire").GetPart<GrimoireChargePart>();
                if (rested) Assert.True(Actor.ApplyEffect(new WellRestedEffect()));
                // At tick 91 a rested traveler at 110 speed can have earned
                // 10010 energy and used 9000. A 100-speed target has 100 left.
                Clock.RestoreSavedState(91, true, Actor, new List<TurnManager.SavedTurnEntry>
                {
                    new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold + (rested ? 10 : 0) },
                    new TurnManager.SavedTurnEntry { Entity = snake, Energy = snakeEnergy }
                });
                var cmd = new ThrowItemCommand(flask, ThrowIntent.AtEntity(snake, 12, 10), new Random(17));
                Assert.True(InventorySystem.ExecuteCommand(cmd, Actor, Zone).ActionCommitted);
                Assert.False(Pack.Contains(flask));
                Assert.True(snake.HasEffect<PoisonedEffect>());
                Assert.True(snake.HasEffect<BurningEffect>());
                Assert.True(snake.HasEffect<WetEffect>());
                Clock.EndTurn(Actor, Zone);
                Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());

                var marks = ResonanceSystem.Preview(snake, rite.Element, rite.Slots);
                string detail = recipe + " next decision at " + Clock.TickCount + ", spend "
                    + string.Join(",", marks.Consumed) + ", keep " + string.Join(",", marks.Declined);
                TestContext.WriteLine(detail);
                Assert.AreEqual(expectPair, marks.Consumed.Contains("Wet") && marks.Consumed.Contains("Burning"), detail);
                Assert.AreEqual(!expectPair, snake.HasEffect<SteamEffect>(), detail);
                int initialInk = ink.Charges;
                string read = (string)AbilityClarityTestSupport.Query("RitePreviewBuilder", "Build",
                    Actor, Zone, rite.ActivatedAbilityID, 0, 0);
                StringAssert.Contains(expectPair ? "Spend: Burning, Wet" : "Spend: none", read);
                Assert.AreEqual(initialInk, ink.Charges);
                MessageLog.Clear();
                Assert.True(rite.Cast(Zone, Zone.GetEntityCell(Actor)), detail);
                Assert.AreEqual(initialInk - 1, ink.Charges);
                Assert.False(snake.HasEffect<BurningEffect>());
                Assert.False(snake.HasEffect<WetEffect>());
                string log = string.Join(" ", MessageLog.GetMessages());
                TestContext.WriteLine(log);
                Assert.AreEqual(expectPair, log.Contains("to scalding steam"), log);
                if (snake.GetStatValue("Hitpoints") > 0)
                    Assert.AreEqual(expectPair, snake.HasEffect<ConfusedEffect>(), log);
            }
            finally
            {
                reactions.SetValue(null, previous);
                initialized.SetValue(null, ready);
                BrewRuleRegistry.ResetForTests();
                ResonanceSystem.ResetForTests();
            }
        }

        [TestCase("WaterTonic")][TestCase("AcidTonic")]
        public void BroadAndFocusedConserveTheSameNineExposureUnits(string blueprint)
        {
            Burst(blueprint); Assert.AreEqual(9, Matter); Assert.AreEqual(9, Films.Length);
            foreach (var e in Films) { Assert.AreEqual(1, e.GetPart<LiquidPoolPart>().Volume); Zone.RemoveEntity(e); }
            Burst(blueprint, true); Assert.AreEqual(9, Matter); Assert.AreEqual(1, Films.Length);
            Assert.AreEqual(6, Films[0].GetPart<FiniteLiquidFilmPart>().RemainingRounds);
            Assert.AreEqual(Actor.ID, Films[0].GetPart<FiniteLiquidFilmPart>().SourceActorId);
        }
        [Test] public void CropAcidDoseCreatesThreeUnitsRatherThanANineUnitFlask()
        { Burst("ScarletSundewDew"); Assert.AreEqual(3, Matter); Assert.AreEqual(3, Films.Length); }
        [Test] public void ClippingLosesAllocatedMatterWithoutRedistributingItThroughWalls()
        {
            Wall(15, 9); Wall(16, 10); Burst("WaterTonic");
            Assert.AreEqual(6, Matter, "two wall cells and their sealed NE corner lose allocations");
            Assert.IsFalse(Films.Any(e => Zone.GetEntityCell(e) == Zone.GetCell(16, 9)));
        }
        [Test] public void DoseRevalidatesCurrentPositionAfterAnEarlierTargetCallbackMovesAnotherOwner()
        {
            var first = Creature(15, 10, "a"); var moved = Creature(15, 9, "b");
            first.AddPart(new PayloadRelocationProbe { Zone = Zone, Other = moved });
            Burst("WaterTonic"); Assert.NotNull(first.GetEffect<WetEffect>());
            Assert.Null(moved.GetEffect<WetEffect>(), "a snapshot owner moved outside the initial footprint is not dosed remotely");
        }
        [Test] public void WideOwnerReceivesOneDirectDoseAndNoImmediateFilmCoating()
        {
            var body = Creature(15, 10); body.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0" });
            var counter = new PayloadDoseProbe(); body.AddPart(counter); Burst("WaterTonic");
            Assert.AreEqual(1, counter.Applied); Assert.Null(body.GetEffect<LiquidCoveredEffect>()); Assert.AreEqual(9, Matter);
        }
        [Test] public void FocusedSpareNeighbourAndBroadHealingRetainsFriendlyFire()
        {
            var a = Creature(15, 10, "a"); var b = Creature(16, 10, "b");
            a.GetStat("Hitpoints").BaseValue = b.GetStat("Hitpoints").BaseValue = 1;
            Burst("HealingTonic", true); Assert.Greater(a.GetStatValue("Hitpoints"), 1); Assert.AreEqual(1, b.GetStatValue("Hitpoints"));
            Burst("HealingTonic"); Assert.Greater(b.GetStatValue("Hitpoints"), 1); Assert.Zero(Matter);
        }
        [TestCase("HealingTonic")][TestCase("Antidote")][TestCase("BurnSalve")][TestCase("Panacea")]
        [TestCase("SpeedTonic")][TestCase("StrengthTonic")][TestCase("StoneskinTonic")][TestCase("PoisonTonic")]
        [TestCase("BleedTonic")][TestCase("CharredTonic")][TestCase("KnitmossPad")][TestCase("ShalebeanWax")]
        [TestCase("KnotflaxBandage")][TestCase("ClaspbeanPulp")][TestCase("SumpsievePad")][TestCase("AbsentmintLeaf")]
        [TestCase("MargincressRibbon")][TestCase("SootrootPulp")][TestCase("BrinebuttonPaste")][TestCase("KnucklecapWax")]
        public void DirectOnlyFamiliesNeverInventCollectibleOrContactTerrain(string blueprint)
        { var item = Factory.CreateEntity(blueprint); Assert.True(ThrowPayloadResolver.HasTonicPayload(item)); Burst(item); Assert.Zero(Matter); }
        [TestCase("FireTonic", "heat")][TestCase("CinderpeaOil", "heat")]
        [TestCase("FrostTonic", "cold")][TestCase("LightningTonic", "charge")]
        public void BareFloorEnergyIsOnePerCellWithoutInventingAnEnduringTrap(string blueprint, string channel)
        {
            Burst(blueprint, true); var s = Zone.TileState.Get(15, 10); Assert.NotNull(s);
            Assert.AreEqual(1, channel == "heat" ? s.Heat : channel == "cold" ? s.Cold : s.Charge);
            Assert.Zero(Matter); Assert.False(Zone.TileState.HasCoating(15, 10, "oil"));
        }
        [Test] public void MultiEffectBrewUsesOneAcidMatterBudgetAndDeduplicatedEnergyChannels()
        {
            var brew = Factory.CreateEntity("BrewedTonic");
            brew.AddPart(new BrewItemPart { EffectsRaw = "Wet:2;Acidic:2;Burning:1;Burning:2", Form = "Throwable" });
            Burst(brew, true); Assert.AreEqual(9, Matter); Assert.AreEqual("acid", Films.Single().GetPart<LiquidPoolPart>().LiquidId);
            Assert.AreEqual(1, Zone.TileState.Heat(15, 10));
        }
        [Test] public void FiniteWaterCannotFillEitherVesselAndOrdinaryWaterStillCan()
        {
            Burst("WaterTonic", true, 11, 10); var film = Films.Single(); var flask = Flask(0); var skin = Skin();
            Assert.False(Act(flask, "FillLiquidVessel|" + Id(film) + "|water")); Assert.False(Act(skin, "FillWaterskin"));
            Assert.Zero(Units(flask)); Assert.Zero(Units(skin)); Assert.AreEqual(9, Matter);
            Zone.RemoveEntity(film); Pool(8); Assert.True(Act(skin, "FillWaterskin")); Assert.AreEqual(3, Units(skin));
        }
        [Test] public void PourCannotMergeRecoverableDramsIntoTheNoncollectibleFilm()
        {
            Burst("WaterTonic", true, 11, 10); var flask = Flask(3);
            Assert.True(Act(flask, Pour(flask, false))); Assert.AreEqual(9, Matter);
            Assert.AreEqual(3, Zone.GetCell(11, 10).Objects.Where(e => !e.HasPart<FiniteLiquidFilmPart>()).Sum(e => e.GetPart<LiquidPoolPart>()?.Volume ?? 0));
        }
        [Test] public void WideEntryDebitsOnePerLaunchAndTrueReentryCanSpendAnotherUnit()
        {
            Burst("AcidTonic"); var mover = Creature(13, 9); mover.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;0,1" });
            Assert.True(MovementSystem.TryMove(mover, Zone, 1, 0));
            Assert.AreEqual(8, Matter); Assert.AreEqual(1, mover.GetEffect<LiquidCoveredEffect>().Amount);
            Assert.True(MovementSystem.TryMove(mover, Zone, -1, 0)); Assert.True(MovementSystem.TryMove(mover, Zone, 1, 0));
            Assert.AreEqual(7, Matter); Assert.AreEqual(2, mover.GetEffect<LiquidCoveredEffect>().Amount);
        }
        [Test] public void ResidualAcidUsesRealDelayedTypedDamageAndLiveThrowerCredit()
        {
            Burst("AcidTonic", true); var mover = Creature(14, 10); var probe = new PayloadSourceProbe(); mover.AddPart(probe);
            Assert.True(MovementSystem.TryMove(mover, Zone, 1, 0)); var coat = mover.GetEffect<LiquidCoveredEffect>();
            Assert.AreEqual(Actor.ID, coat.SourceActorId); Assert.AreEqual(40, mover.GetStatValue("Hitpoints"));
            var ev = GameEvent.New("BeginTakeAction"); ev.SetParameter("Zone", Zone);
            try { coat.OnTurnStart(mover, ev); } finally { ev.Release(); }
            Assert.AreEqual(37, mover.GetStatValue("Hitpoints")); Assert.AreSame(Actor, probe.Source);
        }
        [Test] public void MixedSourceCoatingClearsCreditAndSameSourcePreservesIt()
        {
            var coat = new LiquidCoveredEffect("acid", 1) { SourceActorId = Actor.ID };
            Assert.True(coat.OnStack(new LiquidCoveredEffect("acid", 1) { SourceActorId = Actor.ID })); Assert.AreEqual(Actor.ID, coat.SourceActorId);
            Assert.True(coat.OnStack(new LiquidCoveredEffect("acid", 1) { SourceActorId = "other" })); Assert.AreEqual("", coat.SourceActorId);
            Assert.True(coat.OnStack(new LiquidCoveredEffect("acid", 1) { SourceActorId = Actor.ID })); Assert.AreEqual("", coat.SourceActorId);
        }
        [Test] public void FilmAgesOnlyAtPlayerWorldBoundaryAndNeverDeletesIndependentWater()
        {
            Zone.TileState.WriteCoating(15, 10, "water", 20); Burst("WaterTonic", true);
            ZoneTileStateSystem.ResolveAfterAbility(Zone, Actor); Assert.AreEqual(6, Films.Single().GetPart<FiniteLiquidFilmPart>().RemainingRounds);
            for (int i = 0; i < 6; i++) ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            Assert.Zero(Matter); Assert.IsEmpty(Films); Assert.AreEqual(14, Zone.TileState.CoatingTurns(15, 10, "water"));
        }
        [TestCase(false)][TestCase(true)] public void ConsumingReactionRetiresActualWaterFilmWithoutResurrection(bool freeze)
        {
            Burst("WaterTonic", true); if (freeze) Zone.TileState.AddCold(15, 10, 1); else Zone.TileState.AddHeat(15, 10, 1);
            ZoneTileStateSystem.ResolveAfterAbility(Zone, Actor); Assert.IsEmpty(Films); Assert.Zero(Matter);
            Assert.False(Zone.TileState.HasCoating(15, 10, "water"));
            Assert.True(freeze ? Zone.TileState.HasCoating(15, 10, "ice") : Zone.TileState.Cloud(15, 10) == "steam");
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone); Assert.False(Zone.TileState.HasCoating(15, 10, "water"));
        }
        [Test] public void ChargeConsumesEnergyButNotTheWaterFilm()
        {
            Burst("WaterTonic", true); Zone.TileState.AddCharge(15, 10, 1); ZoneTileStateSystem.ResolveAfterAbility(Zone, Actor);
            Assert.AreEqual(9, Matter); Assert.Zero(Zone.TileState.Charge(15, 10));
        }
        [Test] public void FiniteAcidNavigationPenaltyDisappearsWhenItsMatterExpires()
        {
            Burst("AcidTonic", true); Assert.Greater(TerrainNavigationWeight.ForCell(Zone.GetCell(15, 10), Actor), 0);
            for (int i = 0; i < 6; i++) ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            Assert.Zero(TerrainNavigationWeight.ForCell(Zone.GetCell(15, 10), Actor));
        }
        [Test] public void SessionRoundTripPreservesFiniteMatterSourceAndIndependentCoating()
        {
            using (var f = new DecodeIsolationFixture(aura: false))
            {
                var zone = f.Saved.ZoneManager.ActiveZone;
                zone.TileState.WriteCoating(5, 6, "water", 19);
                ThrowPayloadResolver.Resolve(f.Saved.Player, Factory.CreateEntity("WaterTonic"), zone, zone.GetCell(5, 6), null, null, true, new Random(17), "saved-launch");
                ZoneTileStateSystem.OnPlayerTurnEnd(zone);
                var first = DecodeIsolationFixture.Decode(f.EncodeSaved());
                var again = DecodeIsolationFixture.Decode(DecodeIsolationFixture.Serialize(first));
                var loaded = again.ZoneManager.ActiveZone;
                var film = loaded.GetReadOnlyEntities().Single(e => e.HasPart<FiniteLiquidFilmPart>());
                Assert.AreEqual(9, film.GetPart<LiquidPoolPart>().Volume);
                Assert.AreEqual(5, film.GetPart<FiniteLiquidFilmPart>().RemainingRounds);
                Assert.AreEqual(again.Player.ID, film.GetPart<FiniteLiquidFilmPart>().SourceActorId);
                Assert.AreEqual("saved-launch", film.GetPart<FiniteLiquidFilmPart>().ThrowSerial);
                for (int i = 0; i < 5; i++) ZoneTileStateSystem.OnPlayerTurnEnd(loaded);
                Assert.False(loaded.GetReadOnlyEntities().Any(e => e.HasPart<FiniteLiquidFilmPart>()));
                Assert.AreEqual(13, loaded.TileState.CoatingTurns(5, 6, "water"));
            }
        }
        [Test] public void ExplicitGroundClearConsumesFilmAndOverlappingFilmsDoNotMultiplyLayerRefund()
        {
            Burst("WaterTonic", true); Burst("WaterTonic", true, serial: "throw-2");
            Assert.AreEqual(18, Matter); Assert.AreEqual(1, Zone.TileState.CountLayers(15, 10));
            Assert.AreEqual(1, Zone.TileState.Clear(15, 10)); Assert.Zero(Matter); Assert.IsEmpty(Films);
        }
        [Test] public void KnownFootprintDoesNotUseHiddenWallAsAnOracle()
        {
            for (int x = 14; x <= 16; x++) for (int y = 9; y <= 11; y++) { Zone.GetCell(x, y).IsVisible = true; Zone.GetCell(x, y).Explored = true; }
            Wall(15, 9); Zone.GetCell(15, 9).IsVisible = false;
            var known = new List<Cell>(); var actual = new List<Cell>();
            ThrowPayloadResolver.CollectFootprint(Zone, Zone.GetCell(15, 10), false, known, true);
            ThrowPayloadResolver.CollectFootprint(Zone, Zone.GetCell(15, 10), false, actual);
            Assert.AreEqual(9, known.Count); Assert.AreEqual(8, actual.Count);
        }
        [TestCase(false)][TestCase(true)]
        public void FilmContactRequiresItsActualCurrentOccupant(bool touching)
        {
            Burst("AcidTonic", true); var film = Films.Single();
            var mover = Creature(touching ? 15 : 25, 10);
            var ev = GameEvent.New("EntityEnteredCell"); ev.SetParameter("Actor", mover); ev.SetParameter("Zone", Zone);
            try { film.FireEvent(ev); } finally { ev.Release(); }
            Assert.AreEqual(touching ? 8 : 9, Matter);
            Assert.AreEqual(touching, mover.GetEffect<LiquidCoveredEffect>() != null,
                "a stale or forged entry event cannot dose an owner somewhere else");
        }
        [Test] public void DirectOnlyTonicDoesNotClaimOrResolveUnrelatedPrimedGround()
        {
            Zone.TileState.WriteCoating(30, 20, "oil", 8); Zone.TileState.AddHeat(30, 20, 1);
            Burst("HealingTonic", true);
            Assert.True(Zone.TileState.HasCoating(30, 20, "oil"));
            Assert.AreEqual(1, Zone.TileState.Heat(30, 20)); Assert.False(Zone.TileState.HasResidue(30, 20, "embers"));
            ZoneTileStateSystem.ResolveAfterAbility(Zone, Actor);
            Assert.False(Zone.TileState.HasCoating(30, 20, "oil"), "positive control: these are real primed shipped reactions");
        }
        [Test] public void FilmProjectionDoesNotHideMalformedCloudStateFromSessionValidation()
        {
            using (var f = new DecodeIsolationFixture(aura: false))
            {
                var zone = f.Saved.ZoneManager.ActiveZone;
                ThrowPayloadResolver.Resolve(f.Saved.Player, Factory.CreateEntity("WaterTonic"), zone, zone.GetCell(5, 6), null, null, true, new Random(17), "saved-launch");
                var state = zone.TileState.Get(5, 6); state.Cloud = ""; state.CloudTurns = 4;
                Assert.Throws<InvalidDataException>(() => f.EncodeSaved());
                Assert.AreEqual(4, state.CloudTurns, "rejection preserves invalid source for diagnosis instead of silently clamping");
            }
        }
        [Test] public void ReactionRechecksEachVictimsCurrentOccupiedCellAfterEarlierDamageCallback()
        {
            var first = Creature(15, 10, "first"); var moved = Creature(15, 10, "moved");
            first.AddPart(new PayloadDamageRelocationProbe { Zone = Zone, Other = moved });
            Zone.TileState.WriteCoating(15, 10, "water", 6); Zone.TileState.AddCharge(15, 10, 1);
            ZoneTileStateSystem.ResolveAfterAbility(Zone, Actor);
            Assert.Less(first.GetStatValue("Hitpoints"), 40, "real shipped reaction positive control");
            Assert.AreSame(Zone.GetCell(30, 20), Zone.GetEntityCell(moved));
            Assert.AreEqual(40, moved.GetStatValue("Hitpoints")); Assert.Null(moved.GetEffect<ElectrifiedEffect>());
        }
        void Reveal()
        {
            foreach (var cell in Zone.Cells) { cell.IsVisible = true; cell.Explored = true; }
        }

        [Test]
        public void EveryShippedThrowableTreatmentPreviewsTheVisibleBystanderAndSelf()
        {
            Reveal();
            var other = Creature(10, 11);
            other.GetPart<RenderPart>().DisplayName = "witness";
            var stock = Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("Tonic"))
                .Select(b => Factory.CreateEntity(b.Name)).Where(ThrowPayloadResolver.HasTonicPayload).ToList();
            Assert.That(stock.Select(e => e.BlueprintName), Does.Contain("HealingTonic").And.Contain("SumpsievePad")
                .And.Contain("FireTonic").And.Contain("ScarletSundewDew"));
            TestContext.WriteLine("Shipped throwable treatments (" + stock.Count + "): " +
                string.Join(", ", stock.Select(e => e.BlueprintName).OrderBy(s => s)));
            var brew = Factory.CreateEntity("BrewedTonic");
            brew.AddPart(new BrewItemPart { EffectsRaw = "Wet:2;Burning:1", Form = "Throwable" });
            stock.Add(brew);
            foreach (var item in stock)
            {
                var aim = ThrowIntent.Ground(10, 10);
                var broad = ThrowPreview.Build(Zone, Actor, item, aim, 8, false, false);
                var focused = ThrowPreview.Build(Zone, Actor, item, aim, 8, true, false);
                Assert.That(broad.Outcome, Does.Contain("Broad splash").And.Contain("you").And.Contain("witness")
                    .And.Not.Contain("Direct targets only"), item.BlueprintName);
                Assert.That(focused.Outcome, Does.Contain("Focused splash").And.Contain("you")
                    .And.Not.Contain("witness"), item.BlueprintName);
            }
            Assert.AreEqual(0, Zone.TileState.WrittenCount);
            Assert.Zero(Matter);
        }

        [Test]
        public void SightOfTheSplashCanChangeWithoutMovingTheCursorOrTakingATurn()
        {
            Reveal();
            var other = Creature(10, 11);
            var render = other.GetPart<RenderPart>();
            render.DisplayName = "private name";
            var item = Factory.CreateEntity("HealingTonic");
            ThrowPreview Read() => ThrowPreview.Build(Zone, Actor, item, ThrowIntent.Ground(10, 10), 8, false, false);
            var seen = Read();
            Assert.That(seen.Outcome, Does.Contain("private name"));
            render.Visible = false;
            Assert.False(seen.IsCurrent(Zone, Actor, 10, 10));
            var hidden = Read();
            Assert.That(hidden.Outcome, Does.Not.Contain("private name"));
            render.Visible = true;
            Assert.False(hidden.IsCurrent(Zone, Actor, 10, 10));
            Zone.GetCell(10, 11).IsVisible = false;
            Assert.That(Read().Outcome, Does.Not.Contain("private name").And.Contain("uncertain"));
            Zone.RemoveEntity(other);
            Zone.GetCell(10, 11).IsVisible = true;
            Assert.AreEqual(hidden.Outcome, Read().Outcome, "An unrendered owner must not influence even a count.");
        }

        [Test]
        public void OverflowCountsOnlyKnownCreaturesAndKeepsTheThrowerVisible()
        {
            Reveal();
            var item = Factory.CreateEntity("HealingTonic");
            ThrowPreview Read() => ThrowPreview.Build(Zone, Actor, item, ThrowIntent.Ground(10, 10), 8, false, false);
            var a = Creature(10, 9, "a");
            a.GetPart<RenderPart>().DisplayName = "first";
            Creature(11, 10, "b");
            Creature(11, 11, "c");
            var visible = Read();
            Assert.That(visible.Outcome, Does.Contain("you").And.Contain("first").And.Contain("1 more"));
            var hidden = Creature(10, 11, "hidden");
            hidden.GetPart<RenderPart>().Visible = false;
            var same = Read();
            Assert.AreEqual(visible.Outcome, same.Outcome);
            a.GetPart<RenderPart>().DisplayName = "renamed";
            Assert.False(same.IsCurrent(Zone, Actor, 10, 10));
            Assert.That(Read().Outcome, Does.Contain("renamed").And.Not.Contain("first"));
        }

        [Test]
        public void NeighborsUseKnownGeometryAndLargeBodiesAppearOnce()
        {
            Reveal();
            var wide = Creature(15, 11, "wide");
            wide.GetPart<RenderPart>().DisplayName = "long visitor";
            wide.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0" });
            var corner = Creature(16, 9, "corner");
            corner.GetPart<RenderPart>().DisplayName = "around corner";
            var wall = Wall(15, 9);
            wall.AddPart(new RenderPart { Visible = true });
            Wall(16, 10).AddPart(new RenderPart { Visible = true });
            var item = Factory.CreateEntity("HealingTonic");
            ThrowPreview Read() => ThrowPreview.Build(Zone, Actor, item, ThrowIntent.Ground(15, 10), 8, false, false);
            var preview = Read();
            Assert.That(preview.Outcome, Does.Not.Contain("around corner"));
            Assert.AreEqual(1, preview.Outcome.Split(new[] { "long visitor" }, StringSplitOptions.None).Length - 1);
            wall.GetPart<RenderPart>().Visible = false;
            Assert.False(preview.IsCurrent(Zone, Actor, 15, 10));
            Assert.That(Read().Outcome, Does.Contain("around corner"), "Hidden cover cannot narrow a known footprint.");
            Zone.GetCell(12, 10).IsVisible = false;
            Assert.That(Read().Outcome, Does.Contain("uncertain").And.Not.Contain("long visitor"));
            Zone.GetCell(12, 10).IsVisible = true;
            Assert.That(ThrowPreview.Build(Zone, Actor, Factory.CreateEntity("SalvagedTimber"),
                ThrowIntent.Ground(15, 10), 8, false, false).Outcome, Does.Not.Contain("long visitor"));
        }

        [Test]
        public void ASeparateContactAndBystanderWithTheSameNameRemainDistinguishable()
        {
            Reveal();
            var near = Creature(11, 10, "first");
            var other = Creature(11, 11, "second");
            near.GetPart<RenderPart>().DisplayName = other.GetPart<RenderPart>().DisplayName = "same snake";
            var item = Factory.CreateEntity("HealingTonic");
            var preview = ThrowPreview.Build(Zone, Actor, item, ThrowIntent.Ground(12, 10), 8, false, false);
            Assert.AreSame(near, preview.Trace.HitEntity);
            Assert.That(preview.Outcome, Does.Contain("First contact: same snake (east)").And.Contain("same snake [11,11]"));
            Assert.That(preview.Outcome, Does.Contain("you").And.Not.Contain("Direct targets only"));
        }

        [TestCase("WaterTonic", "9 contact units")]
        [TestCase("FrostTonic", "1 cold")]
        [TestCase("HealingTonic", "no ground residue")]
        public void BottledPayloadQuotesImpactAndOnlyItsOwnGroundEffect(string blueprint, string ground)
        {
            var bottle = Factory.CreateEntity(blueprint);
            Assert.True(TonicExamineService.TryDescribeDetails(bottle, out var description));
            foreach (var cell in Zone.Cells) { cell.IsVisible = true; cell.Explored = true; }
            var aim = ThrowPreview.Build(Zone, Actor, bottle, ThrowIntent.Ground(12, 10), 8, false, false);
            foreach (string text in new[] { description, aim.Description })
                Assert.That(text, Does.Contain("shatters").And.Contain(ground).And.Not.Contain("liquid budget"));
        }

        [TestCase("SumpsievePad")]
        [TestCase("KnotflaxBandage")]
        [TestCase("ClaspbeanPulp")]
        [TestCase("AbsentmintLeaf")]
        public void AppliedTreatmentsDescribeTheirThrowWithoutGlassOrLiquid(string blueprint)
        {
            var item = Factory.CreateEntity(blueprint);
            Assert.True(TonicExamineService.TryDescribeDetails(item, out var examine));
            Assert.That(examine, Does.Contain("landing square").And.Contain("Focused Splash"));
            Assert.That(examine.ToLowerInvariant(), Does.Not.Contain("shatter").And.Not.Contain("liquid budget"));
            Assert.That(examine, Does.Contain("no ground residue"));
            foreach (var cell in Zone.Cells) { cell.IsVisible = true; cell.Explored = true; }
            var preview = ThrowPreview.Build(Zone, Actor, item, ThrowIntent.Ground(15, 10), 8, false, false);
            Assert.That(preview.Description, Does.Contain("spent").And.Not.Contain("shatters").And.Not.Contain("later reactions"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SumpsievePadCuresPoisonOnEachCreatureInTheLandingArea(bool focused)
        {
            var center = Creature(12, 10, "center");
            var neighbor = Creature(12, 11, "neighbor");
            Assert.True(center.ApplyEffect(new PoisonedEffect()));
            Assert.True(neighbor.ApplyEffect(new PoisonedEffect()));
            foreach (var cell in Zone.Cells) { cell.IsVisible = true; cell.Explored = true; }
            if (focused) Assert.True(Actor.GetPart<SkillsPart>().AddSkill("Throwing_FocusedSplash"));
            var pad = Carry("SumpsievePad");
            pad.GetPart<StackerPart>().StackCount = 2;
            var command = new ThrowItemCommand(pad, ThrowIntent.Ground(12, 10), new Random(17), ThrowMode.Ordinary, focused);
            Assert.True(InventorySystem.ExecuteCommand(command, Actor, Zone).ActionCommitted);
            Assert.AreEqual(1, Pack.Objects.Where(o => o.BlueprintName == "SumpsievePad")
                .Sum(o => o.GetPart<StackerPart>().StackCount));
            Assert.False(center.HasEffect<PoisonedEffect>());
            Assert.AreEqual(focused, neighbor.HasEffect<PoisonedEffect>());
            Assert.Zero(Matter);
        }

        [TestCase("WaterTonic", "9 contact units", "6 local turns")]
        [TestCase("ScarletSundewDew", "3 contact units", "too little to collect")]
        [TestCase("HealingTonic", "splash", "no ground residue")]
        [TestCase("FireTonic", "1 heat", "existing ground reactions")]
        [TestCase("FrostTonic", "1 cold", "existing ground reactions")]
        [TestCase("LightningTonic", "1 charge", "existing ground reactions")]
        public void ExamineDisclosesActualGroundDeliveryWithoutInventingPersistentTraps(string blueprint, string first, string second)
        {
            var item = Factory.CreateEntity(blueprint); Assert.True(TonicExamineService.TryDescribeDetails(item, out var text));
            StringAssert.Contains(first, text); StringAssert.Contains(second, text);
            StringAssert.Contains("Broad", text); StringAssert.Contains("Focused", text);
            Assert.Zero(Matter); Assert.AreEqual(0, Zone.TileState.WrittenCount, "description is a pure query");
        }
        [TestCase(false)][TestCase(true)] public void SplashSharesAuthoritativeLowCoverVersusSealedGeometry(bool sealedCover)
        {
            var cover = new Entity { ID = "cover" };
            cover.AddPart(new PhysicsPart { Solid = true, ThrowHeight = sealedCover ? 2.4f : .65f });
            Assert.True(Zone.AddEntity(cover, 15, 9));
            Assert.AreEqual(sealedCover, ThrowProfile.For(cover).Sealed);
            Burst("WaterTonic"); Assert.AreEqual(sealedCover ? 8 : 9, Matter);
        }
        [TestCase(false)][TestCase(true)] public void OpenDoorSplashUsesItsApertureEvenWithAnOldSolidFlag(bool closed)
        {
            var door = new Entity { ID = "door" };
            var physics = new PhysicsPart(); door.AddPart(physics); door.AddPart(new DoorPart { IsOpen = !closed });
            physics.Solid = true; // legacy/custom profile; aperture is still authoritative
            Assert.True(Zone.AddEntity(door, 15, 9));
            Burst("WaterTonic"); Assert.AreEqual(closed ? 8 : 9, Matter);
        }
    }
    public sealed class PayloadDamageRelocationProbe : Part
    {
        public Zone Zone; public Entity Other;
        public override bool HandleEvent(GameEvent e)
        { if (e.ID == "TakeDamage") Zone.MoveEntity(Other, 30, 20); return true; }
    }
    public sealed class PayloadRelocationProbe : Part
    {
        public Zone Zone; public Entity Other;
        public override bool HandleEvent(GameEvent e)
        { if (e.ID == "BeforeApplyEffect") Zone.MoveEntity(Other, 30, 20); return true; }
    }
    public sealed class PayloadDoseProbe : Part
    {
        public int Applied;
        public override bool HandleEvent(GameEvent e) { if (e.ID == "BeforeApplyEffect") Applied++; return true; }
    }
    public sealed class PayloadSourceProbe : Part
    {
        public Entity Source;
        public override bool HandleEvent(GameEvent e) { if (e.ID == "TakeDamage") Source = e.GetParameter<Entity>("Source"); return true; }
    }
}
