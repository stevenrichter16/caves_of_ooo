using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>S30-S32 (Docs/SYSTEMIC-DEPTH.md): gas immunity works, fire cooks whatever a hearth
    /// would cook and all of it, and a creature lying in wait does not snore.</summary>
    public sealed class PlainSenseRulesTests : FiftyWorldFixture
    {
        static string Data(string folder) => Path.Combine(Application.dataPath, "Resources/Content/Data", folder);

        [SetUp] public void Rules()
        {
            GasRegistry.InitializeFromJsonSources(Directory.GetFiles(Data("GasDefinitions"), "*.json").Select(File.ReadAllText));
            MaterialReactionResolver.InitializeFromJsonSources(Directory.GetFiles(Data("MaterialReactions"), "*.json").Select(File.ReadAllText));
        }
        [TearDown] public void Clear() { GasRegistry.ResetForTests(); MaterialReactionResolver.InitializeFromJsonSources(null); }

        static bool Affected(Entity target, string gasType)
        {
            var e = GameEvent.New("CheckGasCanAffect"); e.SetParameter("GasType", (object)gasType);
            return target.FireEventAndRelease(e);
        }

        [TestCase("Rotling", "Poison")] [TestCase("SporeShambler", "FungalSpores")]
        public void ACreatureOfTheGasIsNotHurtByIt(string creature, string gas)
            => Assert.False(Affected(Factory.CreateEntity(creature), gas));

        [TestCase("Rotling", "Cryo")] [TestCase("SporeShambler", "Poison")] [TestCase("Villager", "Poison")]
        public void OtherGasesAndOtherCreaturesAreUnchanged_Counter(string creature, string gas)
            => Assert.True(Affected(Factory.CreateEntity(creature), gas));

        Entity Heated(string blueprint, int count, float temperature)
        {
            var food = Place(blueprint);
            if (count > 1) food.GetPart<StackerPart>().StackCount = count;
            var heat = food.GetPart<ThermalPart>(); Assert.NotNull(heat, blueprint + " cannot be warmed"); heat.Temperature = temperature;
            MaterialReactionResolver.EvaluateReactions(food, Zone);
            return Zone.GetCell(11, 10).Objects.Single(e => e.HasTag("Food"));
        }

        [TestCase("RawMeat", "CookedMeat")] [TestCase("Starapple", "RoastedStarapple")] [TestCase("LakePerch", "RoastedLakePerch")]
        [TestCase("CutlassPerch", "RoastedCutlassPerch")] [TestCase("Mushroom", "RoastedMushroom")]
        [TestCase("Emberwheat", "ToastedEmberwheat")] [TestCase("Hearthbulb", "RoastedHearthbulb")]
        public void HeatOnTheGroundCooksWhatAHearthCooks(string raw, string cooked)
        {
            var food = Heated(raw, 3, 200f);
            Assert.AreEqual(cooked, food.BlueprintName); Assert.AreEqual(3, food.GetPart<StackerPart>().StackCount, "all of it");
        }

        void KindleEast()
        {
            var skills = Actor.GetPart<SkillsPart>();
            if (skills == null) Actor.AddPart(skills = new SkillsPart());
            var spell = new Pyromancy_Kindle();
            skills.AddSkill(spell);
            var aim = new SkillEventContext { Attacker = Actor, Zone = Zone, DirectionX = 1, Rng = new System.Random(42) };
            MessageLog.Clear();
            Assert.True(spell.OnCommand(aim));
            Assert.True(aim.BlocksTurnAdvance);
        }

        [TestCase("RawMeat", "CookedMeat")]
        [TestCase("Starapple", "RoastedStarapple")]
        [TestCase("LakePerch", "RoastedLakePerch")]
        [TestCase("CutlassPerch", "RoastedCutlassPerch")]
        [TestCase("Mushroom", "RoastedMushroom")]
        [TestCase("Emberwheat", "ToastedEmberwheat")]
        [TestCase("Hearthbulb", "RoastedHearthbulb")]
        public void AKindleHitHeatsLooseFoodAndTheTurnCooksTheWholeStack(string raw, string cooked)
        {
            var food = Place(raw);
            var stack = food.GetPart<StackerPart>();
            stack.StackCount = 3;
            var spot = Zone.GetEntityCell(food);
            spot.IsVisible = spot.Explored = true;
            var spare = Carry(raw);
            float before = spare.GetPart<ThermalPart>().Temperature;
            KindleEast();
            Assert.Greater(food.GetPart<ThermalPart>().Temperature, 25f, "Did the spell actually deliver heat?");
            MaterialSimSystem.TickMaterialEntities(Zone);
            var result = spot.Objects.Single(e => e.HasTag("Food"));
            Assert.AreEqual(cooked, result.BlueprintName);
            Assert.AreEqual(3, result.GetPart<StackerPart>().StackCount);
            Assert.True(Pack.Objects.Contains(spare));
            Assert.AreEqual(before, spare.GetPart<ThermalPart>().Temperature);
            Assert.AreEqual(1, MessageLog.GetMessages().Count(m => m.Contains("cooks through")));
        }

        [TestCase(50f, false, false)] // A little warmth cannot cook.
        [TestCase(3f, true, false)]   // Hot enough, still too moist at the reaction.
        [TestCase(3f, false, true)]   // Identical dose and heat capacity, dry.
        [TestCase(1.4f, true, true)]  // Normal meat dries enough on this tick.
        public void KindleRespectsTheTemperatureAndMoistureAtTheTimeOfCooking(float capacity, bool wet, bool cooks)
        {
            var raw = Place("RawMeat");
            var spot = Zone.GetEntityCell(raw);
            spot.IsVisible = spot.Explored = true;
            var heat = raw.GetPart<ThermalPart>();
            heat.HeatCapacity = capacity;
            var water = wet ? new WetEffect(1f) : null;
            if (wet) Assert.True(raw.ApplyEffect(water));
            float before = heat.Temperature;
            KindleEast();
            Assert.Greater(heat.Temperature, before);
            Assert.True(spot.Objects.Contains(raw), "A hit supplies heat. Only material reactions cook.");
            MaterialSimSystem.TickMaterialEntities(Zone);
            if (wet) Assert.AreEqual(cooks, water.Moisture <= .5f, "actual moisture after evaporation");
            Assert.AreEqual(!cooks, spot.Objects.Contains(raw));
            Assert.AreEqual(cooks, spot.Objects.Any(e => e.BlueprintName == "CookedMeat"));
            Assert.AreEqual(cooks, MessageLog.GetMessages().Any(m => m.Contains("cooks through")));
        }

        void Bridge(UpperSupport support)
        {
            var layout = new UpperLevelLayout();
            Assert.True(layout.TryAddSurface(11, 10, UpperSupport.Solid));
            Assert.True(layout.TryAddSurface(12, 10, support));
            Assert.True(layout.TryAddStair(11, 11, 11, 10));
            Assert.True(Zone.TryInstallUpperLevel(layout));
            Zone.RemoveEntity(Actor);
            Assert.True(Zone.AddEntity(Actor, 11, 10, WalkLevel.Upper));
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void OnlySeeingTheFoodCookTeachesTheLesson(bool seeDeck, bool seeRoad)
        {
            Bridge(UpperSupport.Span);
            var raw = Factory.CreateEntity("RawMeat");
            Assert.True(Zone.AddEntity(raw, 12, 10, WalkLevel.Upper));
            Zone.GetEntityCell(raw).IsVisible = seeDeck;
            Zone.GetCell(12, 10).IsVisible = seeRoad;
            raw.GetPart<ThermalPart>().Temperature = 200;
            var prior = CavesOfOoo.Storylets.StoryletPart.LocalPlayer;
            try
            {
                CavesOfOoo.Storylets.StoryletPart.LocalPlayer = Actor;
                MaterialReactionResolver.EvaluateReactions(raw, Zone);
                Assert.AreEqual(seeDeck, Actor.Properties.ContainsKey(WorldLessons.Prefix + "raw-cooks"));
            }
            finally { CavesOfOoo.Storylets.StoryletPart.LocalPlayer = prior; }
        }

        [Test]
        public void AnUnplaceableProductDoesNotEraseItsSourceOrAnnounceSuccess()
        {
            Bridge(UpperSupport.Span);
            var raw = Factory.CreateEntity("Mushroom");
            // A deliberately unsuitable product. A loose pool cannot be placed on a bridge.
            raw.GetPart<CookablePart>().Into = "WaterPuddle";
            Assert.True(Zone.AddEntity(raw, 12, 10, WalkLevel.Upper));
            Zone.GetEntityCell(raw).IsVisible = Zone.GetCell(12, 10).IsVisible = true;
            raw.GetPart<ThermalPart>().Temperature = 200;
            var prior = CavesOfOoo.Storylets.StoryletPart.LocalPlayer;
            try
            {
                CavesOfOoo.Storylets.StoryletPart.LocalPlayer = Actor;
                MessageLog.Clear();
                MaterialReactionResolver.EvaluateReactions(raw, Zone);
                Assert.AreSame(Zone.GetCell(12, 10, WalkLevel.Upper), Zone.GetEntityCell(raw));
                Assert.AreEqual(0, Count("WaterPuddle"));
                Assert.False(MessageLog.GetMessages().Any(m => m.Contains("cooks through")));
                Assert.False(Actor.Properties.ContainsKey(WorldLessons.Prefix + "raw-cooks"));
            }
            finally { CavesOfOoo.Storylets.StoryletPart.LocalPlayer = prior; }
        }

        [TestCase(UpperSupport.Span)]
        [TestCase(UpperSupport.Solid)]
        public void FoodCookedOnABridgeStaysOnTheSameDeck(UpperSupport support)
        {
            Bridge(support);
            var raw = Factory.CreateEntity("RawMeat");
            raw.GetPart<StackerPart>().StackCount = 3;
            Assert.True(Zone.AddEntity(raw, 12, 10, WalkLevel.Upper));
            var deck = Zone.GetEntityCell(raw);
            deck.IsVisible = deck.Explored = true;
            var below = support == UpperSupport.Span ? Place("RawMeat", 12, 10) : null;

            KindleEast();
            Assert.Greater(raw.GetPart<ThermalPart>().Temperature, 25f);
            MaterialSimSystem.TickMaterialEntities(Zone);
            Assert.False(deck.Objects.Contains(raw));
            Assert.AreEqual(3, deck.Objects.SingleOrDefault(e => e.BlueprintName == "CookedMeat")
                ?.GetPart<StackerPart>().StackCount ?? 0, "The meal must stay in reach.");
            Assert.AreEqual(3, Count("CookedMeat"));
            Assert.AreEqual(below == null ? 0 : 1, Count("RawMeat"));
            if (below != null) Assert.AreEqual(25f, below.GetPart<ThermalPart>().Temperature);
        }

        [Test]
        public void KindleStopsAtTheFirstTargetWithoutCookingFoodBehindIt()
        {
            var barrier = Place("SandstoneWall");
            var food = Place("RawMeat", 13, 10);
            Zone.GetEntityCell(barrier).IsVisible = Zone.GetEntityCell(food).IsVisible = true;
            KindleEast();
            MaterialSimSystem.TickMaterialEntities(Zone);
            Assert.AreEqual(25f, food.GetPart<ThermalPart>().Temperature);
            Assert.NotNull(Zone.GetEntityCell(food));
        }

        [TestCase("Cudgel", true)]
        [TestCase("CurationSaltRake", true)]
        [TestCase("FirstRootGlaive", true)]
        [TestCase("LeatherArmor", true)]
        [TestCase("ShortSword", false)]
        public void KindleHeatsTheExposedPieceAndItsOwnMaterialDecidesWhetherItBurns(string blueprint, bool burns)
        {
            var piece = Place(blueprint);
            var spare = Carry(blueprint);
            var cell = Zone.GetEntityCell(piece);
            cell.IsVisible = cell.Explored = true;
            var heat = piece.GetPart<ThermalPart>();
            Assert.NotNull(heat, "The equipment has no thermal response.");
            float start = heat.Temperature;
            KindleEast();
            Assert.Greater(heat.Temperature, start);
            Assert.AreEqual(burns, piece.HasEffect<BurningEffect>());
            Assert.AreSame(cell, Zone.GetEntityCell(piece));
            Assert.False(spare.HasEffect<BurningEffect>());
            Assert.AreEqual(start, spare.GetPart<ThermalPart>().Temperature);
        }

        [TestCase(true, true, true)]
        [TestCase(false, true, true)]
        [TestCase(true, false, true)]
        [TestCase(true, true, false)]
        public void ASoakingWetClubCanTakeHeatWithoutIgnitingOnImpact(bool inSight, bool explored, bool rendered)
        {
            var club = Place("Cudgel");
            var cell = Zone.GetEntityCell(club);
            cell.IsVisible = inSight;
            cell.Explored = explored;
            club.GetPart<RenderPart>().Visible = rendered;
            bool visible = inSight && explored && rendered;
            Assert.True(club.ApplyEffect(new WetEffect(1f)));
            KindleEast();
            Assert.False(club.HasEffect<BurningEffect>());
            Assert.Greater(club.GetPart<ThermalPart>()?.Temperature ?? 0f, 25f);
            Assert.AreEqual(visible, MessageLog.GetMessages().Any(m => m.Contains("too wet to catch")));
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            Assert.AreEqual(visible, cast.Facts.Any(f => f.Text == "Too wet to catch fire" && f.Subject == club.GetDisplayName()));
            if (!visible)
            {
                Assert.False(MessageLog.GetMessages().Any(m => m.Contains("cudgel")));
                Assert.False(cast.Facts.Any(f => f.Subject == club.GetDisplayName()));
            }
        }

        [TestCase("Cudgel", "old")]
        [TestCase("CurationSaltRake", "old")]
        [TestCase("Cudgel", "different")]
        [TestCase("Cudgel", "warm")]
        [TestCase("Cudgel", "other recipe")]
        public void AStoredClubKeepsItsIdentityAndAnyAuthoredOrChangedMaterial(string blueprint, string mode)
        {
            var item = Carry(blueprint);
            if (item.GetPart<MaterialPart>() is { } prior)
            {
                foreach (string tag in prior.MaterialTags) item.Tags.Remove(tag);
                item.RemovePart(prior);
            }
            if (item.GetPart<ThermalPart>() is { } old) item.RemovePart(old);
            if (mode == "different") item.AddPart(new MaterialPart { MaterialID = "Stone", MaterialTagsRaw = "Stone" });
            if (mode == "warm") item.AddPart(new ThermalPart { Temperature = 70f });
            if (mode == "other recipe") item.GetPart<CompositionPart>().MaterialsRaw = "Stone";

            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.SetActiveZone(Zone);
            using var bytes = new MemoryStream();
            GameSessionState.Capture("wood-in-pack", "native", manager, Clock, Actor).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var player = GameSessionState.Load(new SaveReader(bytes, Factory)).Player;
            var loaded = player.GetPart<InventoryPart>().Objects.Single(e => e.ID == item.ID);
            Assert.AreSame(player, loaded.GetPart<PhysicsPart>().InInventory);
            if (mode != "old")
            {
                Assert.AreEqual(mode == "different" ? "Stone" : null, loaded.GetPart<MaterialPart>()?.MaterialID);
                Assert.AreEqual(mode == "warm" ? 70f : (float?) null, loaded.GetPart<ThermalPart>()?.Temperature);
                return;
            }
            var fresh = Factory.CreateEntity(blueprint);
            Assert.AreEqual("Wood", loaded.GetPart<MaterialPart>()?.MaterialID);
            Assert.True(loaded.GetPart<MaterialPart>().HasMaterialTag("Organic"));
            Assert.AreEqual(fresh.GetPart<ThermalPart>().FlameTemperature, loaded.GetPart<ThermalPart>().FlameTemperature);
            Assert.AreEqual(fresh.GetPart<ThermalPart>().HeatCapacity, loaded.GetPart<ThermalPart>().HeatCapacity);
            Assert.True(MaterialFieldActions.CanKindle(loaded));
        }

        [TestCase("Mushroom")] [TestCase("RawMeat")]
        public void AWarmDayCooksNothing_Counter(string raw) => Assert.AreEqual(raw, Heated(raw, 3, 60f).BlueprintName);

        [TestCase("DuneLurker")] [TestCase("CanopyStrangler")] [TestCase("Riverwarden")] [TestCase("OldRiverwarden")]
        public void WhatLiesInWaitDoesNotSnore(string creature)
            => Assert.AreEqual(0, Factory.CreateEntity(creature).GetPart<AIAmbushPart>().SleepParticleInterval);

        [Test] public void ASleeperStillDoes_Counter()
            => Assert.Greater(Factory.CreateEntity("SleepingTroll").GetPart<AIAmbushPart>().SleepParticleInterval, 0);
    }
}
