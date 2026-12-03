using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabRinseSupplyTests : FiftyWorldFixture
    {
        // Staged ground and carried supplies from the archived seed-65 Duelist.
        // Held-place admission, spell targeting, liquid transfer and acid exposure all run normally.
        OverworldZoneManager manager;
        Entity clean, brine, torch, still;
        int startTick, turns;

        [SetUp]
        public void PrepareFieldSupplies()
        {
            SkillRegistry.ResetForTests();
            var shipped = UnityEngine.Resources.Load<UnityEngine.TextAsset>(StartingBuildRegistry.ResourcePath);
            var duelist = UnityEngine.JsonUtility.FromJson<StartingBuildFile>(shipped.text).Builds.Single(b => b.Id == "duelist");
            var build = StartingBuildService.Apply(Actor, Factory, duelist);
            Assert.True(build.Success, string.Join("; ", build.Errors));
            Actor.GetStat("Experience").BaseValue = LevelingSystem.XPToNextLevel(1) + LevelingSystem.XPToNextLevel(2) + 147;
            LevelingSystem.CheckLevelUp(Actor, Zone);
            Assert.AreEqual(2, Actor.GetStatValue("SP"));
            Assert.AreEqual(16, Actor.GetStatValue("Strength"));
            Assert.AreEqual(14, Actor.GetStatValue("Toughness"));
            // The historical character predates the current level-up health rule.
            Actor.GetStat("Hitpoints").Max = Actor.GetStat("Hitpoints").BaseValue = 42;
            clean = Flask(1);
            brine = Flask(12, "brine");
            still = Carry("CampStill");
            torch = Carry("Torch");
            torch.GetPart<FuelPart>().FuelMass = 42;
            Assert.True(torch.GetPart<TorchLightPart>().ControlledFlameActive);
            manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            string site = Enumerable.Range(0, WorldMap.Width * WorldMap.Height).Select(i => WorldMap.ToZoneID(i % WorldMap.Width, i / WorldMap.Width, 0))
                .First(id => HeldPlaceZones.Classify(manager, id) == HeldPlaceZoneClass.WildSurface);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone(site);
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            for (int x = 8; x <= 13; x++)
                for (int y = 8; y <= 12; y++)
                    Place("Grass", x, y);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { site, Zone } }, site, new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = Zone;
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            Place("StoneWall", 10, 8);
            Place("AcidPool", 11, 10);
            Place("AcidPool", 12, 10);
            Clock.AddEntity(Actor);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            startTick = Clock.TickCount;
            turns = 0;
        }

        [TearDown] public void ResetRegistry() => SkillRegistry.ResetForTests();

        int Acid => Actor.GetEffect<LiquidCoveredEffect>() is { LiquidId: "acid" } coat ? coat.Amount : 0;
        int Hp => Actor.GetStatValue("Hitpoints");
        void Pay(string action)
        {
            int before = Clock.TickCount;
            Clock.EndTurn(Actor, Zone);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            MaterialSimSystem.TickMaterialEntities(Zone);
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            Assert.Greater(Clock.TickCount, before);
            turns++;
            TestContext.WriteLine($"RINSE {action} turn={turns} tick={Clock.TickCount} hp={Hp} acid={Acid} wet={Actor.GetEffect<WetEffect>()?.Moisture ?? 0} clean={Units(clean)} brine={Units(brine)} torchFuel={torch.GetPart<FuelPart>().FuelMass}");
        }

        void PutDown(Entity item)
        {
            var result = InventorySystem.ExecuteCommand(new DropCommand(item), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.AreSame(Zone.GetEntityCell(Actor), Zone.GetEntityCell(item));
            Pay("drop " + item.BlueprintName);
        }

        Entity FreshSource(bool conjure)
        {
            if (!conjure) return Place("WaterPuddle", 10, 9);
            Assert.True(BuySkillAction.Execute(Actor, "HydromancySkill", expectedCost: 1).Succeeded);
            Assert.True(BuySkillAction.Execute(Actor, "Hydromancy_ConjureWater", expectedCost: 1).Succeeded);
            var skills = Actor.GetPart<SkillsPart>();
            Assert.True(skills.TryRouteSkillCommand("CommandConjureWater", Zone, new Random(65), 0, -1,
                Zone.GetEntityCell(Actor), null, Hydromancy_ConjureWater.RANGE, out _));
            var active = Actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skills.GetSkill("Hydromancy_ConjureWater").ActivatedAbilityID);
            Assert.AreEqual(Hydromancy_ConjureWater.COOLDOWN, active.CooldownRemaining);
            Pay("cast Conjure Water toward the wall");
            return Zone.GetCell(10, 9).Objects.Single(e => e.BlueprintName == "WaterPuddle");
        }

        void FillFromSource(Entity source)
        {
            var pool = source.GetPart<LiquidPoolPart>();
            Assert.AreEqual("water", pool.LiquidId);
            int before = pool.Volume, old = Units(clean);
            var command = Choice(clean, "FillLiquidVessel|", a => a.Command.Split('|')[1] == Id(source));
            Assert.True(Act(clean, command));
            Assert.AreEqual(Units(clean) - old, before - pool.Volume);
            Assert.AreEqual(clean.GetPart<LiquidVesselPart>().Capacity, Units(clean));
            Assert.AreEqual(12, Units(brine));
            TestContext.WriteLine($"FILL source={source.ID} original={before} remaining={pool.Volume} flask={old}->{Units(clean)}");
            Pay("fill same partly full clean flask");
        }

        void Distil()
        {
            var options = Actions(still);
            var setDown = options.SingleOrDefault(a => a.Name == "SetDownFixture" && !a.IsDisabled && a.ActsOnCell(10, 11));
            Assert.NotNull(setDown, string.Join(", ", options.Select(a => a.Display + " " + a.DisabledCode)));
            Assert.True(Act(still, setDown.Command));
            Assert.AreEqual((10, 11), Zone.GetEntityPosition(still));
            Pay("install carried camp still on dry ground");
            PutDown(torch);
            Assert.False(Actions(still).Any(a => a.Name == "DistillBrine" && !a.IsDisabled), "needs an empty receiver");
            Assert.True(Act(clean, Pour(clean, true, 9, 10)));
            Pay("pour the only clean measure west");
            Assert.AreEqual(1, PoolUnits(9, 10));
            var distil = Actions(still).Single(a => a.Name == "DistillBrine" && !a.IsDisabled
                && a.Command.Split('|')[1] == Id(brine) && a.Command.Split('|')[2] == Id(clean) && a.Command.Split('|')[3] == Id(torch));
            float fuel = torch.GetPart<FuelPart>().FuelMass;
            Assert.True(Act(still, distil.Command));
            Assert.AreEqual(5f, fuel - torch.GetPart<FuelPart>().FuelMass, 0.001f, "five fuel for processing, separate from subsequent burning");
            Assert.AreEqual(2, Units(clean));
            Assert.AreEqual(8, Units(brine));
            TestContext.WriteLine($"DISTIL fuel={fuel}->{torch.GetPart<FuelPart>().FuelMass}, brine=12->8, clean=0->2");
            Pay("distil four brine into two clean water");
        }

        void AssertSavedSupplies(Entity source, bool knowsConjure)
        {
            string file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".sav.gz");
            try
            {
                using (var stream = File.Create(file))
                using (var gzip = new GZipStream(stream, CompressionMode.Compress))
                    GameSessionState.Capture("rinse", "supply", manager, Clock, Actor, world: TurnManager.World).Save(new SaveWriter(gzip));
                var reload = SaveGameService.LoadState(file, Factory);
                var saved = reload.Player;
                var stock = saved.GetPart<InventoryPart>().Objects;
                Assert.AreEqual(Clock.TickCount, reload.TurnManager.TickCount);
                Assert.AreEqual(Hp, saved.GetStatValue("Hitpoints"));
                Assert.AreEqual(Actor.GetStatValue("SP"), saved.GetStatValue("SP"));
                Assert.AreEqual(knowsConjure, saved.GetPart<SkillsPart>().GetSkill("Hydromancy_ConjureWater") != null);
                Assert.AreEqual(Units(clean), Units(stock.Single(item => item.ID == clean.ID)));
                Assert.AreEqual(Units(brine), Units(stock.Single(item => item.ID == brine.ID)));
                var ground = reload.ZoneManager.ActiveZone.GetReadOnlyEntities();
                var savedTorch = stock.Concat(ground).Single(item => item.ID == torch.ID);
                Assert.AreEqual(torch.GetPart<FuelPart>().FuelMass, savedTorch.GetPart<FuelPart>().FuelMass, 0.001f);
                if (source != null)
                    Assert.AreEqual(109, ground.Single(entity => entity.ID == source.ID).GetPart<LiquidPoolPart>().Volume);
            }
            finally { if (File.Exists(file)) File.Delete(file); }
        }

        [TestCase("bank", 0)]
        [TestCase("conjure", 2)]
        [TestCase("fresh pool", 1)]
        [TestCase("distil", 4)]
        public void SameDuelistCanRinseOnlyWithTwoCleanMeasuresInOneVessel(string policy, int expectedPreparation)
        {
            Entity source = null;
            if (policy == "conjure" || policy == "fresh pool")
            {
                source = FreshSource(policy == "conjure");
                FillFromSource(source);
            }
            else if (policy == "distil") Distil();
            int prep = turns;
            Assert.AreEqual(expectedPreparation, prep);
            for (int n = 0; n < 2; n++)
            {
                Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
                Assert.Greater(Acid, 0, "physical entry into ordinary sixty-volume acid");
                Pay("enter next acid pool");
            }
            int dose = Acid, stock = Units(clean), priorHp = Hp;
            Assert.AreEqual(25, dose, "coating at the next real input boundary");
            Assert.AreEqual(36, priorHp);
            bool offered = Actions(clean).Any(a => a.Name == "RinseAcid" && !a.IsDisabled);
            Assert.False(Actions(brine).Any(a => a.Name == "RinseAcid" && !a.IsDisabled));
            Assert.AreEqual(policy != "bank", offered);
            if (offered)
            {
                string row = Choice(clean, "RinseAcid|", a => a.Command.Split('|')[8] == Id(Actor));
                Assert.True(Act(clean, row));
                Assert.AreEqual(Math.Max(0, dose - 20), Acid);
                Assert.AreEqual(stock - 2, Units(clean));
                Assert.AreEqual(1f, Actor.GetEffect<WetEffect>().Moisture);
                TestContext.WriteLine($"WASH dose={dose}->{Acid}, clean={stock}->{Units(clean)}, hp={Hp}");
            }
            Assert.AreEqual(priorHp, Hp, "the selected action has no immediate healing");
            Pay(offered ? "rinse self" : "wait with one clean and twelve brine");
            Pay("wait one more turn");
            Assert.Zero(Acid);
            Assert.AreEqual(priorHp, Hp, "waiting and rinsing finish at equal health on this crossing");
            Assert.AreEqual(offered, Actor.GetEffect<WetEffect>() != null);
            Assert.AreEqual((prep + 4) * 10, Clock.TickCount - startTick);
            Assert.AreEqual(policy == "distil" ? 34.9f : 42f, torch.GetPart<FuelPart>().FuelMass, 0.001f);
            Assert.AreEqual(prep + 4, turns);
            Assert.AreEqual(policy == "conjure" ? 0 : 2, Actor.GetStatValue("SP"));
            Assert.AreEqual(policy == "distil" ? 8 : 12, Units(brine));
            Assert.AreEqual(policy == "bank" ? 1 : policy == "distil" ? 0 : 10, Units(clean));
            if (source != null) Assert.AreEqual(109, source.GetPart<LiquidPoolPart>().Volume, "finite original source persists after extraction and exposure");
            AssertSavedSupplies(source, policy == "conjure");
            TestContext.WriteLine($"END policy={policy} preparation={prep} paid={turns} ticks={Clock.TickCount - startTick} decisionHp={priorHp} dose={dose} finalHp={Hp} clean={Units(clean)} brine={Units(brine)} pool={source?.GetPart<LiquidPoolPart>().Volume} torchFuel={torch.GetPart<FuelPart>().FuelMass}");
        }
    }
}
