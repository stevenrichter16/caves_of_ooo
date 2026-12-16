using System;
using System.Globalization;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class MachineTorchReadoutTests
    {
        EntityFactory factory; Entity actor, torch; InventoryPart pack; Zone zone;
        [SetUp] public void Setup()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            actor = new Entity { ID = "torch-reader-player" }; actor.SetTag("Player");
            pack = new InventoryPart(); actor.AddPart(pack); actor.AddPart(new PhysicsPart()); actor.AddPart(new StatusEffectsPart());
            actor.Statistics["Hitpoints"] = new Stat { Owner = actor, Name = "Hitpoints", BaseValue = 20, Max = 20 };
            zone = new Zone("TorchReadout"); zone.AddEntity(actor, 10, 10);
            torch = factory.CreateEntity("Torch"); Assert.True(pack.AddObject(torch));
        }
        string Read() => torch.GetPart<ExaminablePart>().BuildExamineLine();
        void Hold() => Assert.True(pack.Equip(torch, "Hand"));
        void Tick() { var e = GameEvent.New("EndTurn"); e.SetParameter("Zone", (object)zone); actor.FireEventAndRelease(e); }

        [TestCase("Torch", "torch")]
        [TestCase("WickrushCandle", "wickrush candle")]
        public void ToolFlameActionsNameTheActualItem(string blueprint, string name)
        {
            var item = factory.CreateEntity(blueprint);
            Assert.True(zone.AddEntity(item, 11, 10));
            var cell = zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            var light = item.GetPart<LightSourcePart>();
            light.Enabled = true;
            Assert.AreEqual("extinguish " + name, WorldInteractionSystem.GatherActions(item, actor)
                .Single(row => row.Command == "ExtinguishTorch").Display);
            light.Enabled = false;
            Assert.That(WorldInteractionSystem.GatherActions(item, actor)
                .Single(row => row.Name == "Light" && !row.IsDisabled).Display, Does.StartWith("light " + name + " with torch"));
        }

        [Test] public void ActualHeldTick_ShowsFuelAndTheControlledFlameHorizon()
        {
            Hold(); Tick();
            StringAssert.Contains("Fuel: 49.7/50 per torch", Read());
            StringAssert.Contains("Controlled flame: Lit", Read());
            StringAssert.Contains("Flame remaining: about 166 turns", Read());
            StringAssert.Contains("extinguish", Read()); StringAssert.Contains("put it in your pack", Read());
            StringAssert.Contains("25 fuel", Read());
        }
        [Test] public void OrdinaryExtinguish_UpdatesReaderWithoutConsumingFuel()
        {
            Hold(); Tick(); Assert.True(InventorySystem.PerformAction(actor, torch, "ExtinguishTorch", zone));
            StringAssert.Contains("Controlled flame: Out", Read());
            StringAssert.Contains("Fuel: 49.7/50 per torch", Read());
            StringAssert.Contains("Flame remaining: 0 turns", Read());
        }
        [Test] public void StowedStack_ReportsPerTorchAndExplainsSuspendedConsumption()
        {
            torch.GetPart<StackerPart>().StackCount = 4; Tick();
            StringAssert.Contains("Fuel: 50/50 per torch", Read());
            StringAssert.Contains("Flame remaining: about 167 turns when held or set down", Read());
            StringAssert.Contains("gives no light and uses no fuel per turn", Read());
            StringAssert.DoesNotContain("200", Read());
        }
        [TestCase("Torch")]
        [TestCase("WickrushCandle")]
        public void LightAndFuelFollowTheSameItemOutOfAndBackIntoThePack(string blueprint)
        {
            Assert.True(pack.RemoveObject(torch));
            var item = factory.CreateEntity(blueprint);
            item.GetPart<LightSourcePart>().Enabled = true;
            item.GetPart<ThermalPart>().Temperature = 450f;
            Assert.True(pack.AddObject(item));
            var fuel = item.GetPart<FuelPart>();
            float start = fuel.FuelMass;
            zone.AmbientLevel = 0;
            var map = new LightMap();
            void CheckLight(bool lit)
            {
                map.Compute(zone);
                Assert.AreEqual(lit, map.GetBrightness(10, 10) > map.AmbientLevel);
            }
            CheckLight(false); Tick();
            Assert.AreEqual(start, fuel.FuelMass);
            Assert.True(pack.Equip(item, "Hand"));
            CheckLight(true); Tick();
            Assert.AreEqual(start - fuel.BurnRate, fuel.FuelMass, .0001f);
            Assert.True(pack.Unequip("Hand"));
            CheckLight(false); Tick();
            Assert.AreEqual(start - fuel.BurnRate, fuel.FuelMass, .0001f);
            Assert.True(pack.RemoveObject(item));
            Assert.True(zone.AddEntity(item, 10, 10));
            CheckLight(true); MaterialSimSystem.TickMaterialEntities(zone);
            Assert.AreEqual(start - 2 * fuel.BurnRate, fuel.FuelMass, .0001f);
        }

        [TestCase("Torch")]
        [TestCase("WickrushCandle")]
        public void LitToolsExplainLightSeparatelyFromIgnitionInBothReaders(string blueprint)
        {
            Assert.True(pack.RemoveObject(torch));
            var item = factory.CreateEntity(blueprint);
            item.GetPart<LightSourcePart>().Enabled = true;
            item.GetPart<ThermalPart>().Temperature = 450f;
            Assert.True(pack.AddObject(item));
            Assert.True(ItemExamineService.TryDescribeEquipmentSections(item, out var sections));
            var section = sections.Single(s => s.Heading == "Flame and fuel");
            StringAssert.Contains("no light", section.OverviewText);
            StringAssert.Contains("hand or pack", section.OverviewText);
            StringAssert.Contains("gives no light and uses no fuel per turn", section.Text);
            Assert.True(pack.RemoveObject(item));
            Assert.True(zone.AddEntity(item, 10, 10));
            var world = item.GetPart<ExaminablePart>().BuildWorldExamineLine(zone, zone.GetCell(10, 10), actor);
            StringAssert.Contains("gives light and burns fuel", world);
            StringAssert.Contains("Hold it or set it down to relight", world);
            if (blueprint == "WickrushCandle") StringAssert.DoesNotContain("torch", world.ToLowerInvariant());
        }

        [TestCase("PeatlanternCup")] [TestCase("ChoirwickBranch")]
        [TestCase("CloudwickTuft")] [TestCase("LampveinFan")]
        public void PassiveHandLightsDoNotInheritFlameAdvice(string blueprint)
        {
            var item = factory.CreateEntity(blueprint);
            Assert.True(item.HasPart<LightSourcePart>() && !item.HasPart<TorchLightPart>());
            Assert.False(ItemExamineService.TryDescribeEquipmentSections(item, out var sections)
                && sections.Any(s => s.Heading == "Flame and fuel"));
        }

        [Test] public void OutOrBurningLightDoesNotPromiseAStoredFlame()
        {
            var light = torch.GetPart<LightSourcePart>();
            light.Enabled = false;
            StringAssert.DoesNotContain("gives light and burns fuel", Read());
            light.Enabled = true;
            Assert.True(torch.ApplyEffect(new BurningEffect(1, null, new System.Random(1))));
            StringAssert.DoesNotContain("uses no fuel per turn", Read());
            StringAssert.Contains("Set ablaze - burning", Read());
        }

        [Test] public void LooseWorldReader_UsesSameLiveFuel()
        {
            pack.RemoveObject(torch); zone.AddEntity(torch, 11, 10); MaterialSimSystem.TickMaterialEntities(zone);
            var text = torch.GetPart<ExaminablePart>().BuildWorldExamineLine(zone, zone.GetCell(11, 10), actor);
            StringAssert.Contains("Fuel: 49.7/50 per torch", text);
        }
        [TestCase(0.35f, true)] [TestCase(0.36f, false)]
        public void WetOwner_UsesActualSuppressionThreshold(float moisture, bool lit)
        {
            Hold(); torch.ApplyEffect(new WetEffect(moisture));
            StringAssert.Contains(lit ? "Controlled flame: Lit" : "Controlled flame: Out (wet)", Read());
            StringAssert.Contains(lit ? "Flame remaining: about 167 turns" : "Flame remaining: 0 turns (wet)", Read());
            StringAssert.DoesNotContain("of burning.", Read());
        }

        [TestCase("Torch", "torch", 50)]
        [TestCase("WickrushCandle", "wickrush candle", 24)]
        public void PortableLightReadersAgreeOnTheLastFuelTickAndOnWetSuppression(string blueprint, string name, int capacity)
        {
            var item = factory.CreateEntity(blueprint);
            Assert.True(zone.AddEntity(item, 11, 10));
            var cell = zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            item.GetPart<FuelPart>().FuelMass = 0.25f;
            item.GetPart<ThermalPart>().Temperature = 450f;
            item.GetPart<LightSourcePart>().Enabled = true;
            string fuel = $"Fuel: 0.25/{capacity} per {name}";
            Check("Flame remaining: about 1 turn");

            if (!item.HasPart<StatusEffectsPart>()) item.AddPart(new StatusEffectsPart());
            Assert.True(item.ApplyEffect(new WetEffect(0.36f)));
            Assert.True(item.GetPart<ThermalPart>().IsAflame, "Residual heat is not the controlled flame.");
            Check("Flame remaining: 0 turns (wet)");

            cell.IsVisible = false;
            Assert.False(LookQueryService.BuildSnapshot(actor, zone, cell.X, cell.Y).DetailLines.Any(IsFuelOrFlame));
            Assert.False(WorldActionMenuUI.BuildStatusLinesFor(item, cell, zone, actor).Any(IsFuelOrFlame));

            void Check(string flame)
            {
                var expected = new[] { fuel, flame };
                Assert.AreEqual(string.Join("\n", expected), CellStatusReadout.FuelLine(item));
                CollectionAssert.AreEqual(expected, LookQueryService.BuildSnapshot(actor, zone, cell.X, cell.Y).DetailLines.Where(IsFuelOrFlame));
                CollectionAssert.AreEqual(expected, WorldActionMenuUI.BuildStatusLinesFor(item, cell, zone, actor).Where(IsFuelOrFlame));
                string quick = item.GetPart<ExaminablePart>().BuildWorldExamineLine(zone, cell, actor);
                CollectionAssert.AreEqual(expected, quick.Split('\n').Where(IsFuelOrFlame));
                var document = ExamineDocumentBuilder.BuildWorld(item, zone, cell, actor);
                CollectionAssert.AreEqual(expected, document.Sections.SelectMany(section => section.Text.Split('\n')).Where(IsFuelOrFlame));
                StringAssert.Contains("put it in your pack", quick);
                Assert.AreEqual(0.25f, item.GetPart<FuelPart>().FuelMass);
            }
        }

        [Test] public void FullUnlitWickrushCandleHasFuelButNoCurrentFlame()
        {
            var candle = factory.CreateEntity("WickrushCandle");
            Assert.AreEqual("Fuel: 24/24 per wickrush candle\nFlame remaining: 0 turns", CellStatusReadout.FuelLine(candle));
        }

        static bool IsFuelOrFlame(string line) => line.StartsWith("Fuel:", StringComparison.Ordinal)
            || line.StartsWith("Flame remaining:", StringComparison.Ordinal);
        [Test] public void WetBearer_DoesNotInventWetTorch()
        { Hold(); actor.ApplyEffect(new WetEffect(1)); StringAssert.Contains("Controlled flame: Lit", Read()); }
        [Test] public void FrozenOwner_IsDisclosed()
        { Hold(); torch.ApplyEffect(new FrozenEffect()); StringAssert.Contains("Controlled flame: Out (frozen)", Read()); }
        [Test] public void EmptyFuel_IsDisclosedWithoutMutatingEnabledLight()
        {
            Hold(); torch.GetPart<FuelPart>().FuelMass = 0;
            StringAssert.Contains("Fuel: 0/50 per torch", Read()); StringAssert.Contains("Controlled flame: Out (no fuel)", Read());
            Assert.True(torch.GetPart<LightSourcePart>().Enabled);
        }
        [Test] public void TinyPositiveFuel_IsNotRoundedToZero()
        { torch.GetPart<FuelPart>().FuelMass = 0.0001f; StringAssert.Contains("Fuel: 0.0001/50 per torch", Read()); }
        [Test] public void AccumulatedTickNoise_DoesNotLeakIntoDisplayedFuel()
        { torch.GetPart<FuelPart>().FuelMass = 47.0000076f; StringAssert.Contains("Fuel: 47/50 per torch", Read()); }
        [Test] public void LiveCapacityAndInvariantDecimals_AreUsed()
        {
            var before = CultureInfo.CurrentCulture;
            try { CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); torch.GetPart<FuelPart>().MaxFuel = 80; torch.GetPart<FuelPart>().FuelMass = 12.5f;
                StringAssert.Contains("Fuel: 12.5/80 per torch", Read()); }
            finally { CultureInfo.CurrentCulture = before; }
        }
        [TestCase("Fuel")] [TestCase("Thermal")] [TestCase("LightSource")]
        public void MissingRequiredPart_DoesNotInventReading(string name)
        { torch.RemovePart(torch.GetPart(name)); StringAssert.Contains("Light reading unavailable", Read()); }
        [TestCase("Fuel")] [TestCase("Thermal")] [TestCase("LightSource")] [TestCase("TorchLight")]
        public void ForeignPart_DoesNotBorrowState(string name)
        { torch.GetPart(name).ParentEntity = new Entity(); StringAssert.Contains("Light reading unavailable", Read()); }
        [TestCase("negative")] [TestCase("overfull")] [TestCase("nan")] [TestCase("infinite")]
        [TestCase("capacity")] [TestCase("rate")] [TestCase("temperature")] [TestCase("flame")]
        public void MalformedState_ReportsUnavailableWithoutRepair(string fault)
        {
            var fuel = torch.GetPart<FuelPart>(); var heat = torch.GetPart<ThermalPart>();
            switch (fault) {
                case "negative": fuel.FuelMass = -1; break; case "overfull": fuel.FuelMass = 51; break;
                case "nan": fuel.FuelMass = float.NaN; break; case "infinite": fuel.MaxFuel = float.PositiveInfinity; break;
                case "capacity": fuel.MaxFuel = 0; break; case "rate": fuel.BurnRate = float.NaN; break;
                case "temperature": heat.Temperature = float.NaN; break; case "flame": heat.FlameTemperature = float.PositiveInfinity; break;
            }
            StringAssert.Contains("Light reading unavailable", Read());
        }
        [Test] public void MissingCandleFuelDoesNotCallItATorch()
        {
            var candle = factory.CreateEntity("WickrushCandle");
            candle.RemovePart(candle.GetPart<FuelPart>());
            string line = candle.GetPart<ExaminablePart>().BuildExamineLine();
            StringAssert.Contains("Light reading unavailable", line);
            StringAssert.DoesNotContain("torch", line.ToLowerInvariant());
        }
        [Test] public void OtherFuelOwners_DoNotGainTorchInstructions()
        {
            var item = factory.CreateEntity("Dagger"); item.AddPart(new FuelPart());
            string line = item.GetPart<ExaminablePart>().BuildExamineLine();
            // Since 63f11fb9d every fuel-bearing thing states its fuel (Fuel: n left, about t turns once you light it), so the line itself is expected; what a non-torch must never gain is the
            // torch's own reading and instructions.
            StringAssert.Contains("Fuel:", line, "every fuel owner says how much it has");
            StringAssert.DoesNotContain("lamp oil", line); StringAssert.DoesNotContain("Controlled flame", line); StringAssert.DoesNotContain("Light reading", line);
        }
        [Test] public void ControlledOut_PreservesSeparateDestructiveFireAffliction()
        {
            Hold(); Assert.True(InventorySystem.PerformAction(actor, torch, "ExtinguishTorch", zone));
            torch.ApplyEffect(new BurningEffect(1, null, new System.Random(1)));
            StringAssert.Contains("Controlled flame: Out", Read());
            StringAssert.Contains("Set ablaze - burning", Read());
            Assert.True(torch.HasEffect<BurningEffect>());
        }
        [Test] public void RepeatedRead_PreservesFuelHeatLightEffectsCustodyAndTime()
        {
            Hold(); Tick(); var wet = new WetEffect(0.5f); torch.ApplyEffect(wet);
            var fuel = torch.GetPart<FuelPart>(); var heat = torch.GetPart<ThermalPart>(); var light = torch.GetPart<LightSourcePart>();
            float f = fuel.FuelMass, t = heat.Temperature; bool enabled = light.Enabled; long? tick = TurnManager.Active?.TickCount;
            for (int i = 0; i < 20; i++) Read();
            Assert.AreEqual(f, fuel.FuelMass); Assert.AreEqual(t, heat.Temperature); Assert.AreEqual(enabled, light.Enabled);
            Assert.AreSame(wet, torch.GetEffect<WetEffect>()); Assert.AreSame(torch, pack.EquippedItems["Hand"]);
            Assert.False(pack.Objects.Contains(torch)); Assert.AreEqual(tick, TurnManager.Active?.TickCount);
        }
        [Test] public void SavedFuelAndOutState_ProduceSameReaderAfterRoundtrip()
        {
            Hold(); Tick(); Assert.True(InventorySystem.PerformAction(actor, torch, "ExtinguishTorch", zone));
            var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(actor);
            var saved = copy.GetPart<InventoryPart>().EquippedItems["Hand"];
            Assert.AreEqual(Read(), saved.GetPart<ExaminablePart>().BuildExamineLine());
            StringAssert.Contains("Fuel: 49.7/50 per torch", saved.GetPart<ExaminablePart>().BuildExamineLine());
        }

        [TestCase("Torch", .57f, true)]
        [TestCase("Torch", .35f, false)]
        [TestCase("Torch", .27f, false)]
        [TestCase("WickrushCandle", .57f, true)]
        [TestCase("WickrushCandle", .35f, false)]
        [TestCase("WickrushCandle", .27f, false)]
        public void LightPreviewMatchesBothPortableLights(string blueprint, float moisture, bool blocked)
        {
            var target = factory.CreateEntity(blueprint);
            Assert.True(zone.AddEntity(target, 11, 10));
            var fire = factory.CreateEntity("Campfire");
            Assert.True(zone.AddEntity(fire, 9, 10));
            foreach (var cell in new[] { zone.GetEntityCell(target), zone.GetEntityCell(fire) })
                cell.IsVisible = cell.Explored = true;
            target.GetPart<LightSourcePart>().Enabled = false;
            target.GetPart<ThermalPart>().Temperature = 25f;
            Assert.True(target.ApplyEffect(new WetEffect(moisture)));
            var wet = target.GetEffect<WetEffect>();
            wet.Moisture = moisture;
            var row = WorldInteractionSystem.GatherActions(target, actor).Single(a => a.Name == "Light");
            Assert.AreEqual(blocked, row.IsDisabled);
            Assert.That(EffectDescriber.Describe(wet), Does.Contain(blocked ? "35%" : "Dry enough"));
            if (blocked) Assert.That(row.DisabledReason, Does.Contain("35%"));
            Assert.AreEqual(blocked, !InventorySystem.PerformAction(actor, target, "LightTorch", zone));
            Assert.AreEqual(!blocked, target.GetPart<TorchLightPart>().ControlledFlameActive);
        }

        [TestCase(.01f, false, false)]
        [TestCase(.20f, false, false)]
        [TestCase(.2001f, true, false)]
        [TestCase(.27f, true, false)]
        [TestCase(.35f, true, false)]
        [TestCase(.3501f, true, true)]
        [TestCase(.57f, true, true)]
        public void LightPreviewSeparatesHeatAndIncomingShockOnOrdinaryWetObjects(float moisture, bool shock, bool suppress)
        {
            var wet = new WetEffect(moisture);
            var text = EffectDescriber.Describe(wet);
            Assert.That(text, Does.Not.Contain("douses flame").And.Not.Contain("Dry enough"));
            Assert.AreEqual(shock, text.ToLowerInvariant().Contains("shock"), text);
            Assert.AreEqual(suppress, text.Contains("ignition"), text);
        }

        [TestCase("Torch")]
        [TestCase("WickrushCandle")]
        public void LightPreviewFromPackExplainsWhereToHoldAnUnlitItem(string blueprint)
        {
            var item = factory.CreateEntity(blueprint);
            item.GetPart<LightSourcePart>().Enabled = false;
            Assert.True(pack.AddObject(item));
            var row = InventorySystem.GetActions(actor, item).Single(a => a.Name == "Light");
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason, Does.Contain("Hold").And.Contain("ground"));
            Assert.False(InventorySystem.PerformAction(actor, item, "LightTorch", zone));
        }

    }
}
