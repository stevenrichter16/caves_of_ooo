using System.IO;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using Application = UnityEngine.Application;
using Random = System.Random;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// W4.2 (Docs/FELLING-W4-PLAN.md §3) — the grove rules with teeth.
    /// The sign's law (Lore/Codex/11): the seep is free (shipped and
    /// pinned in W4.1), eat nothing red (GroveRed — the best vital
    /// reagent in the game AND a brew-ruiner, per WORLD-INGREDIENTS),
    /// do not dig (RotChoir standing, immediate), and — implicit in
    /// what a grove IS — fire is a crime.
    ///
    /// <para>Zone ids here are REAL authored cells: GroveLaw reads the
    /// biome off the zone id, so "Overworld.0.0.0" (a G cell) is Choir
    /// ground and "Overworld.8.16.0" (Wellmeet's B cell) is not.</para>
    /// </summary>
    public class GroveLawTests
    {
        private static EntityFactory _factory;

        [OneTimeSetUp]
        public void LoadOnce()
        {
            _factory = new EntityFactory();
            _factory.LoadBlueprints(File.ReadAllText(Path.Combine(
                Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            HarvestablePart.Factory = _factory;
        }

        [OneTimeTearDown]
        public void TearDownOnce() => HarvestablePart.Factory = null;

        [SetUp]
        public void SetUp()
        {
            MessageLog.Clear();
            Diag.ResetAll();
            PlayerReputation.Reset();
        }

        [TearDown]
        public void TearDown() => PlayerReputation.Reset();

        private const string GroveZone = "Overworld.0.0.0";     // authored 'G'
        private const string BeatingZone = "Overworld.8.16.0";  // authored 'B' (Wellmeet's cell)

        private static Entity Player(Zone zone)
        {
            var p = new Entity { ID = "player", BlueprintName = "Player" };
            p.Tags["Player"] = "";
            p.Tags["Creature"] = "";
            p.AddPart(new RenderPart { DisplayName = "you" });
            p.AddPart(new InventoryPart());
            zone.AddEntity(p, 10, 10);
            return p;
        }

        private static void Harvest(Entity target, Entity actor, Zone zone)
        {
            var ev = GameEvent.New("InventoryAction");
            ev.SetParameter("Command", "Harvest");
            ev.SetParameter("Actor", (object)actor);
            ev.SetParameter("Zone", (object)zone);
            ev.SetParameter("Random", (object)new Random(3));
            target.FireEvent(ev);
            ev.Release();
        }

        private static int FactionRecords(string kind)
            => DiagQuery.Apply(new DiagQuery.Filter
            { Category = "faction", Kind = kind, Limit = 20 }).Records.Count;

        // ════════════════════════════════════════════════════════
        // Do not dig
        // ════════════════════════════════════════════════════════

        static string HarvestHint(Entity target, Entity actor) => WorldInteractionSystem.GatherActions(target, actor)
            .Find(a => a.Command == "Harvest")?.Hint;

        static string ReadLaw(Entity target, Entity actor, Zone zone)
        {
            var state = new System.Collections.Generic.List<string>();
            StateReader.Collect(target, true, zone, zone.GetEntityCell(target), actor, state);
            return string.Join(" ", state);
        }

        [TestCase(GroveZone, true)]
        [TestCase("Overworld.5.4.2", true)]
        [TestCase("Overworld.5.4.1", false)]
        [TestCase("Overworld.2.7.2", false)]
        [TestCase(BeatingZone, false)]
        public void EachMineralVeinPreviewsOnlyTheLocalDiggingCost(string id, bool applies)
        {
            int count = 0;
            foreach (var bp in _factory.Blueprints.Values)
            {
                if (!bp.Tags.ContainsKey("MineralVein")) continue;
                count++;
                var zone = new Zone(id);
                var actor = Player(zone);
                var vein = _factory.CreateEntity(bp.Name);
                Assert.True(zone.AddEntity(vein, 11, 10), bp.Name);
                var cell = zone.GetCell(11, 10);
                cell.IsVisible = cell.Explored = true;
                PlayerReputation.Set("RotChoir", 0);
                string hint = HarvestHint(vein, actor);
                if (applies)
                {
                    Assert.That(hint, Does.Contain("15").And.Contain("standing").And.Contain("Rot Choir"), bp.Name);
                    Assert.That(ReadLaw(vein, actor, zone), Does.Contain(hint), bp.Name);
                }
                else
                {
                    Assert.IsEmpty(hint ?? "", bp.Name);
                    Assert.That(ReadLaw(vein, actor, zone), Does.Not.Contain("standing"), bp.Name);
                }
                Assert.AreEqual(0, PlayerReputation.Get("RotChoir"));
                Assert.AreSame(cell, zone.GetEntityCell(vein));
                Assert.False(vein.GetPart<HarvestablePart>().Harvested);
                Harvest(vein, actor, zone);
                Assert.AreEqual(applies ? -15 : 0, PlayerReputation.Get("RotChoir"), bp.Name);
            }
            Assert.That(count, Is.GreaterThanOrEqualTo(4));
        }

        [TestCase(-195, "5 standing")]
        [TestCase(-200, "lowest")]
        [TestCase(150, "15 standing")]
        public void EvenAnEmptyDigPreviewsActualCostAtTheStandingFloor(int before, string expected)
        {
            var zone = new Zone(GroveZone);
            var actor = Player(zone);
            var vein = _factory.CreateEntity("PaleSaltVein");
            Assert.True(zone.AddEntity(vein, 11, 10));
            var cell = zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            vein.GetPart<HarvestablePart>().YieldChance = 0;
            PlayerReputation.Set("RotChoir", before);
            string hint = HarvestHint(vein, actor);
            Assert.That(hint, Does.Contain(expected));
            if (before < -185) Assert.That(hint, Does.Not.Contain("15"));
            Assert.AreEqual(before, PlayerReputation.Get("RotChoir"));
            Assert.Zero(FactionRecords("GroveDug"));
            Harvest(vein, actor, zone);
            Assert.True(vein.GetPart<HarvestablePart>().Harvested);
            Assert.AreEqual(System.Math.Max(before - 15, -200), PlayerReputation.Get("RotChoir"));
            Assert.AreEqual(1, FactionRecords("GroveDug"));
            Assert.That(ReadLaw(vein, actor, zone), Does.Not.Contain("Rot Choir"));
        }

        [TestCase("fog")] [TestCase("unexplored")] [TestCase("invisible")]
        [TestCase("plant")] [TestCase("npc")] [TestCase("missing viewer")] [TestCase("spent")]
        public void NoDigWarningWithoutAVisibleRelevantPlayerAction(string reason)
        {
            var zone = new Zone(GroveZone);
            var actor = Player(zone);
            if (reason == "npc") actor.Tags.Remove("Player");
            var source = _factory.CreateEntity(reason == "plant" ? "GroveRedGrowth" : "ChoirIronVein");
            Assert.True(zone.AddEntity(source, 11, 10));
            zone.GetCell(11, 10).IsVisible = reason != "fog";
            zone.GetCell(11, 10).Explored = reason != "unexplored";
            if (reason == "invisible") source.GetPart<RenderPart>().Visible = false;
            if (reason == "spent") source.GetPart<HarvestablePart>().Harvested = true;
            var viewer = reason == "missing viewer" ? null : actor;
            Assert.That(HarvestHint(source, viewer) ?? "", Does.Not.Contain("Rot Choir"));
            Assert.That(ReadLaw(source, viewer, zone), Does.Not.Contain("Rot Choir"));
            Assert.AreEqual(0, PlayerReputation.Get("RotChoir"));
        }

        [Test]
        public void DiggingAVein_OnChoirGround_CostsStanding()
        {
            var zone = new Zone(GroveZone);
            var player = Player(zone);
            var vein = _factory.CreateEntity("ChoirIronVein");
            zone.AddEntity(vein, 11, 10);

            Harvest(vein, player, zone);

            Assert.AreEqual(GroveLaw.DigRepLoss, PlayerReputation.Get("RotChoir"),
                "\"Do not dig.\" — the sign said so, plainly");
            Assert.AreEqual(1, FactionRecords("GroveDug"),
                "the act is recorded — the Choir never forgets");
        }

        [Test]
        public void TheSameDig_AnywhereElse_CostsNothing()
        {
            var zone = new Zone(BeatingZone);
            var player = Player(zone);
            var vein = _factory.CreateEntity("PaleSaltVein");
            zone.AddEntity(vein, 11, 10);

            Harvest(vein, player, zone);

            Assert.AreEqual(0, PlayerReputation.Get("RotChoir"),
                "the wasteland's salt is nobody's grief");
        }

        [Test]
        public void PickingTheRed_IsForaging_NotDigging()
        {
            // "Eat nothing red" is a WARNING to you, not a law with
            // teeth — the growth is at the edge where the sign can see
            // it, and nothing stops you picking it.
            var zone = new Zone(GroveZone);
            var player = Player(zone);
            var growth = _factory.CreateEntity("GroveRedGrowth");
            zone.AddEntity(growth, 11, 10);

            Harvest(growth, player, zone);

            Assert.AreEqual(0, PlayerReputation.Get("RotChoir"),
                "foraging is not digging; the warning is the label, not a fine");
            bool gotRed = false;
            foreach (var it in player.GetPart<InventoryPart>().Objects)
                if (it.BlueprintName == "GroveRed") gotRed = true;
            Assert.IsTrue(gotRed, "and the red is yours now, for whatever you think it is");
        }

        [Test]
        public void AnNpcDigging_IsNotThePlayersLedger()
        {
            var zone = new Zone(GroveZone);
            var npc = new Entity { ID = "npc", BlueprintName = "Villager" };
            npc.Tags["Creature"] = "";
            npc.AddPart(new RenderPart { DisplayName = "villager" });
            npc.AddPart(new InventoryPart());
            zone.AddEntity(npc, 10, 10);
            var vein = _factory.CreateEntity("GlowQuartzVein");
            zone.AddEntity(vein, 11, 10);

            Harvest(vein, npc, zone);

            Assert.AreEqual(0, PlayerReputation.Get("RotChoir"));
        }

        // ════════════════════════════════════════════════════════
        // Fire is a crime
        // ════════════════════════════════════════════════════════

        private Entity Ignitable(Zone zone, int x, int y)
        {
            // Mirrors MaterialPrimitivesPhaseATests' proven fixture: a
            // Hitpoints stat, Combustibility on the 0-1 scale, defaults
            // elsewhere. FlameTemperature 100 so a modest pulse crosses
            // it without tripping the |delta|>200 thermal-shock branch.
            var e = new Entity { ID = "kindling" + x, BlueprintName = "Kindling" };
            e.Statistics["Hitpoints"] = new Stat { Owner = e, Name = "Hitpoints", BaseValue = 100, Min = 0, Max = 100 };
            e.AddPart(new RenderPart { DisplayName = "kindling" });
            e.AddPart(new MaterialPart { Combustibility = 0.8f, MaterialTagsRaw = "Organic,Flammable" });
            e.AddPart(new ThermalPart { FlameTemperature = 100f, HeatCapacity = 1.0f });
            zone.AddEntity(e, x, y);
            return e;
        }

        private static void Heat(Entity target, Entity source, Zone zone, float joules)
        {
            var ev = GameEvent.New("ApplyHeat");
            ev.SetParameter("Joules", (object)joules);
            ev.SetParameter("Radiant", (object)false);
            ev.SetParameter("Source", (object)source);
            ev.SetParameter("Zone", (object)zone);
            target.FireEvent(ev);
            ev.Release();
        }

        [Test]
        public void SettingAFire_OnChoirGround_IsACrime()
        {
            var zone = new Zone(GroveZone);
            var player = Player(zone);
            var kindling = Ignitable(zone, 11, 10);

            Heat(kindling, player, zone, 150f);

            Assert.IsTrue(kindling.HasEffect<BurningEffect>(), "setup: it caught");
            Assert.AreEqual(GroveLaw.FireRepLoss, PlayerReputation.Get("RotChoir"),
                "fire, in a grove — the single fastest way to be remembered");
            Assert.AreEqual(1, FactionRecords("GroveBurned"));
        }

        [Test]
        public void TheSameFire_AnywhereElse_IsJustFire()
        {
            var zone = new Zone(BeatingZone);
            var player = Player(zone);
            var kindling = Ignitable(zone, 11, 10);

            Heat(kindling, player, zone, 150f);

            Assert.IsTrue(kindling.HasEffect<BurningEffect>());
            Assert.AreEqual(0, PlayerReputation.Get("RotChoir"),
                "the wasteland burns without witnesses");
        }

        [Test]
        public void FireSpread_ChargesOnlyTheArson()
        {
            // Propagation events carry the BURNING ENTITY as source —
            // not the player — so a spreading blaze is one crime, not
            // one per tile it eats.
            var zone = new Zone(GroveZone);
            Player(zone);
            var first = Ignitable(zone, 11, 10);
            var second = Ignitable(zone, 12, 10);

            Heat(second, first, zone, 150f);   // the fire itself spreads

            Assert.IsTrue(second.HasEffect<BurningEffect>());
            Assert.AreEqual(0, PlayerReputation.Get("RotChoir"),
                "the spread is the fire's doing; the Choir charged the hand, once");
        }

        // ════════════════════════════════════════════════════════
        // Eat nothing red — the reagent itself
        // ════════════════════════════════════════════════════════

        [Test]
        public void GroveRed_IsTheBestVitalReagent_AndABrewRuiner()
        {
            // WORLD-INGREDIENTS.md:46, shipped exactly: vital:3 toxic:1,
            // value 18, and the flavor line word for word. The
            // folk-warning as brew-math.
            var red = _factory.CreateEntity("GroveRed");
            var reagent = red.GetPart<ReagentPart>();
            Assert.IsNotNull(reagent, "the red is a reagent");

            int vital = 0, toxic = 0;
            foreach (var p in reagent.GetProperties())
            {
                if (p.Property == BrewProperties.Vital) vital = p.Potency;
                if (p.Property == BrewProperties.Toxic) toxic = p.Potency;
            }
            Assert.AreEqual(3, vital, "astonishing health");
            Assert.AreEqual(1, toxic, "and it ruins every brew");
            Assert.AreEqual(18, red.GetPart<CommercePart>().Value,
                "somebody always pays for astonishing health");
            StringAssert.Contains("grown from everyone the grove has ever loved",
                reagent.FlavorText, "the flavor line as designed");
        }

        [Test]
        public void TheDigLaw_HasARealTemptation_InTheWorld()
        {
            // Reachability audit finding (RED pre-fix): veins spawned
            // only underground and in Beating salt pans — NO vein
            // existed on Grovelands surface, so the dig law shipped
            // with no reachable trigger. The fen now surfaces choir
            // iron rarely; this proves the whole chain END TO END in a
            // real authored fen zone: the vein generates, the player
            // digs it, the Choir charges.
            int veinsSeen = 0;
            bool chainProven = false;
            for (int seed = 0; seed < 20 && !chainProven; seed++)
            {
                var zone = new Zone(GroveZone);   // authored 'G' cell — real Choir ground
                for (int x = 1; x < Zone.Width - 1; x++)
                    for (int y = 1; y < Zone.Height - 1; y++)
                    {
                        var g = _factory.CreateEntity("Grass");
                        if (g != null) zone.AddEntity(g, x, y);
                    }
                new GrovelandsFormationBuilder { Override = Formation.TendrilFen }
                    .BuildZone(zone, _factory, new Random(seed));

                Entity vein = null;
                foreach (var e in zone.GetAllEntities())
                    if (e.BlueprintName == "ChoirIronVein") vein = e;
                if (vein == null) continue;
                veinsSeen++;

                PlayerReputation.Reset();
                var player = Player(zone);
                // The generated vein can be far from the fixture's default spawn.
                // Approach its cell before testing the actual dig-law consequence.
                var at = zone.GetEntityPosition(vein);
                Cell approach = null;
                for (int dx = -1; dx <= 1 && approach == null; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var candidate = zone.GetCell(at.x + dx, at.y + dy);
                        if (candidate != null && !candidate.BlocksMovement()) { approach = candidate; break; }
                    }
                if (approach == null) continue;
                zone.RemoveEntity(player);
                Assert.IsTrue(zone.AddEntity(player, approach.X, approach.Y));
                Harvest(vein, player, zone);
                chainProven = PlayerReputation.Get("RotChoir") == GroveLaw.DigRepLoss;
            }
            Assert.Greater(veinsSeen, 0,
                "twenty fens and no iron — the law has no temptation again");
            Assert.IsTrue(chainProven,
                "generate, dig, be remembered — the whole chain, in a real zone");
        }

        [Test]
        public void TheRedGrowth_GrowsAtGroveEdges()
        {
            // Sited by the Grove routine (edge ring) and the fen banks.
            var zone = new Zone("Overworld.2.2.0");
            for (int x = 1; x < Zone.Width - 1; x++)
                for (int y = 1; y < Zone.Height - 1; y++)
                {
                    var g = _factory.CreateEntity("Grass");
                    if (g != null) zone.AddEntity(g, x, y);
                }
            int total = 0;
            for (int seed = 0; seed < 8; seed++)
            {
                var z = new Zone("Overworld.2.2.0");
                for (int x = 1; x < Zone.Width - 1; x++)
                    for (int y = 1; y < Zone.Height - 1; y++)
                    {
                        var g = _factory.CreateEntity("Grass");
                        if (g != null) z.AddEntity(g, x, y);
                    }
                new GrovelandsFormationBuilder { Override = Formation.Grove }
                    .BuildZone(z, _factory, new Random(seed));
                foreach (var e in z.GetAllEntities())
                    if (e.BlueprintName == "GroveRedGrowth") total++;
            }
            Assert.Greater(total, 0, "the red grows where the sign can see it");
        }

        // ════════════════════════════════════════════════════════════
        //   W5.7 — the law reaches everything the Choir IS
        // ════════════════════════════════════════════════════════════

        [Test]
        public void BurningTheCathedral_IsACrimeToo()
        {
            // Close-out hypothesis H7 — the z != 0 gate meant torching
            // the Deepest Cathedral's own substrate billed NOTHING
            // while a campfire in a surface grove billed −40. The
            // Deepest Cathedral is (5,4); its floor is z=2.
            var zone = new Zone("Overworld.5.4.2");
            var player = Player(zone);
            var tendril = new Entity { ID = "t", BlueprintName = "ChoirTendril" };
            zone.AddEntity(tendril, 11, 10);

            int before = PlayerReputation.Get("RotChoir");
            GroveLaw.OnIgnite(player, tendril, zone);
            Assert.AreEqual(GroveLaw.FireRepLoss,
                PlayerReputation.Get("RotChoir") - before,
                "fire in the vault is fire in the grove");
        }

        [Test]
        public void TheDescentIsNotChoirGround()
        {
            // Counter-check: only the CATHEDRAL floor joins the law.
            // The descent above it (z=1) is bare rock; the drowned
            // sima's floor belongs to the frogs, not the Choir.
            Assert.IsFalse(GroveLaw.IsChoirGround(new Zone("Overworld.5.4.1")),
                "the shaft is not the vault");
            Assert.IsFalse(GroveLaw.IsChoirGround(new Zone("Overworld.2.7.2")),
                "Ginmere's floor is a sima, not a cathedral");
            Assert.IsTrue(GroveLaw.IsChoirGround(new Zone("Overworld.5.4.2")),
                "and the vault itself IS choir ground");
        }

    }
}
