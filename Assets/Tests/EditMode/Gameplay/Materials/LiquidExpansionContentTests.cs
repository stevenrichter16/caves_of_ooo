using System.IO;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// LX.2 — Qud-liquid expansion (lava/gel/sap/honey), JSON-only.
    ///
    /// Two layers:
    ///   1. CONTENT-SHAPE (RED→GREEN): read each shipped JSON file from
    ///      disk and assert its wired knobs. RED before the files exist
    ///      (File.Exists false → Assert.Fail) — a real, compile-able,
    ///      observable failure, not a compressed step.
    ///   2. BEHAVIOR pins + counter-checks: inline JSON mirroring the
    ///      file content, exercising the already-shipped LQ.5/LQ.6
    ///      engine (lava ticks Heat + amps Electric + −HeatRes; gel
    ///      amps Electric; sap/honey −Agility(/−DV) net-zero on
    ///      removal). These prove the data wires to real behavior with
    ///      zero new engine code (the LQ.6 "expand by data" thesis).
    ///
    /// Test discipline (plan §B1): bare Entity + inline JSON for
    /// behavior; the content layer reads the real Resources files via
    /// Application.dataPath (EditMode → the project Assets folder).
    /// </summary>
    public class LiquidExpansionContentTests
    {
        private const string DefDir =
            "Resources/Content/Data/LiquidDefinitions";

        [SetUp]
        public void Setup()
        {
            MessageLog.Clear();
            Diag.ResetAll();
        }

        [TearDown]
        public void TearDown() => LiquidRegistry.ResetForTests();

        private static LiquidDefinition LoadFromFile(string id)
        {
            string path = Path.Combine(
                UnityEngine.Application.dataPath, DefDir, id + ".json");
            Assert.IsTrue(File.Exists(path),
                $"Shipped liquid JSON missing: Assets/{DefDir}/{id}.json");
            LiquidRegistry.InitializeFromJsonSources(
                new[] { File.ReadAllText(path) });
            var def = LiquidRegistry.Get(id);
            Assert.IsNotNull(def, $"{id}.json failed to parse/register.");
            return def;
        }

        // ── Content-shape (RED before the files exist) ────────────

        [Test]
        public void Lava_Json_HasExpectedWiredKnobs()
        {
            var d = LoadFromFile("lava");
            Assert.AreEqual(90, d.Conductivity, "lava Conductivity");
            Assert.AreEqual(0, d.Combustibility, "lava Combustibility");
            Assert.IsNotNull(d.PerTurnDamage, "lava PerTurnDamage present");
            Assert.AreEqual(8, d.PerTurnDamage.Amount, "lava tick amount");
            Assert.AreEqual("Heat", d.PerTurnDamage.Type, "lava tick type");
            Assert.IsNotNull(d.ResistanceModifiers, "lava ResistanceModifiers");
            Assert.AreEqual(1, d.ResistanceModifiers.Count);
            Assert.AreEqual("HeatResistance", d.ResistanceModifiers[0].Stat);
            Assert.AreEqual(-25, d.ResistanceModifiers[0].Delta);
            Assert.AreEqual("lava-covered", d.Adjective);
        }

        [Test]
        public void Gel_Json_IsPureConductor()
        {
            var d = LoadFromFile("gel");
            Assert.AreEqual(100, d.Conductivity, "gel Conductivity");
            Assert.AreEqual(0, d.Combustibility);
            Assert.IsTrue(d.StatModifiers == null || d.StatModifiers.Count == 0,
                "gel has NO StatModifiers (pure conductor)");
            Assert.IsTrue(d.ResistanceModifiers == null || d.ResistanceModifiers.Count == 0);
            Assert.AreEqual("gel-covered", d.Adjective);
        }

        [Test]
        public void Sap_Json_IsFlammableWithAgilityDebuff()
        {
            var d = LoadFromFile("sap");
            Assert.AreEqual(70, d.Combustibility, "sap Combustibility");
            Assert.AreEqual(0, d.Conductivity, "sap is NOT conductive");
            Assert.AreEqual(250, d.FlameTemperature);
            Assert.IsNotNull(d.StatModifiers);
            Assert.AreEqual(1, d.StatModifiers.Count);
            Assert.AreEqual("Agility", d.StatModifiers[0].Stat);
            Assert.AreEqual(-2, d.StatModifiers[0].Delta);
            Assert.AreEqual("sap-covered", d.Adjective);
        }

        [Test]
        public void Honey_Json_IsFlammableWithAgilityAndDvDebuff()
        {
            var d = LoadFromFile("honey");
            Assert.AreEqual(60, d.Combustibility, "honey Combustibility");
            Assert.AreEqual(25, d.Adsorbence);
            Assert.IsNotNull(d.StatModifiers);
            Assert.AreEqual(2, d.StatModifiers.Count);
            var byStat = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var m in d.StatModifiers) byStat[m.Stat] = m.Delta;
            Assert.AreEqual(-2, byStat["Agility"], "honey Agility");
            Assert.AreEqual(-3, byStat["DV"], "honey DV");
            Assert.AreEqual("honey-covered", d.Adjective);
        }

        // ── Behavior fixture ──────────────────────────────────────

        private static Entity MakeCreature()
        {
            var e = new Entity { ID = "c", BlueprintName = "C" };
            e.Tags["Creature"] = "";
            void S(string n, int v) => e.Statistics[n] =
                new Stat { Owner = e, Name = n, BaseValue = v, Min = -200, Max = 400 };
            S("Hitpoints", 400); S("Toughness", 10);
            S("Agility", 14); S("DV", 6);
            S("HeatResistance", 0); S("ElectricResistance", 0);
            e.AddPart(new RenderPart { DisplayName = "c" });
            e.AddPart(new StatusEffectsPart());
            return e;
        }

        private static int Hit(Entity c, int amount, string attr)
        {
            int before = c.GetStatValue("Hitpoints");
            var d = new Damage(amount);
            if (!string.IsNullOrEmpty(attr)) d.AddAttribute(attr);
            CombatSystem.ApplyDamage(c, d, source: null, zone: null);
            return before - c.GetStatValue("Hitpoints");
        }

        private static void InitInline() => LiquidRegistry.Initialize(@"{
          ""Liquids"": [
            { ""Id"":""lava"", ""Adjective"":""lava-covered"", ""Conductivity"":90,
              ""Fluidity"":15, ""Evaporativity"":0,
              ""PerTurnDamage"":{ ""Amount"":8, ""Type"":""Heat"" },
              ""ResistanceModifiers"":[ { ""Stat"":""HeatResistance"", ""Delta"":-25 } ] },
            { ""Id"":""gel"", ""Adjective"":""gel-covered"", ""Conductivity"":100,
              ""Fluidity"":5, ""Evaporativity"":1 },
            { ""Id"":""sap"", ""Adjective"":""sap-covered"", ""Combustibility"":70,
              ""Fluidity"":3, ""Evaporativity"":1,
              ""StatModifiers"":[ { ""Stat"":""Agility"", ""Delta"":-2 } ] },
            { ""Id"":""honey"", ""Adjective"":""honey-covered"", ""Combustibility"":60,
              ""Fluidity"":10, ""Evaporativity"":1,
              ""StatModifiers"":[ { ""Stat"":""Agility"", ""Delta"":-2 },
                                  { ""Stat"":""DV"", ""Delta"":-3 } ] }
          ]
        }");

        // ── Behavior pins ─────────────────────────────────────────

        private static void TickCoat(LiquidCoveredEffect coat, Entity c, Zone zone)
        {
            var context = GameEvent.New("BeginTakeAction");
            context.SetParameter("Zone", (object)zone);
            MessageLog.Clear();
            try { coat.OnTurnStart(c, context); }
            finally { context.Release(); }
        }

        [TestCase("acid")]
        [TestCase("bog-mire")]
        [TestCase("lava")]
        [TestCase("choir-wort")]
        [TestCase("iron-gall-ink")]
        [TestCase("convalessence")]
        public void CoatingReportsActualChangeOnlyToWitnesses(string id)
        {
            var def = LoadFromFile(id);
            var zone = new Zone("bank");
            var c = MakeCreature();
            c.GetStat("Hitpoints").BaseValue = 300;
            zone.AddEntity(c, 2, 2);
            var coat = new LiquidCoveredEffect(id, 90);
            Assert.True(c.ApplyEffect(coat, null, zone));
            foreach (bool visible in new[] { false, true })
            {
                zone.GetCell(2, 2).IsVisible = visible;
                int before = c.GetStatValue("Hitpoints");
                TickCoat(coat, c, zone);
                int delta = c.GetStatValue("Hitpoints") - before;
                Assert.AreEqual(System.Math.Sign(-def.PerTurnDamage.Amount), System.Math.Sign(delta));
                string line = delta > 0 ? $"c recovers {delta} HP from {def.DisplayName}."
                    : $"c takes {-delta} damage from the {def.DisplayName} coating.";
                Assert.AreEqual(visible ? 1 : 0, MessageLog.GetMessages().FindAll(m => m == line).Count);
                if (!visible) Assert.IsEmpty(MessageLog.GetMessages());
            }
        }

        private static void AllLiquids()
        {
            string[] paths = Directory.GetFiles(Path.Combine(UnityEngine.Application.dataPath, DefDir), "*.json");
            LiquidRegistry.InitializeFromJsonSources(System.Array.ConvertAll(paths, File.ReadAllText));
        }

        [TestCase(9, false)]
        [TestCase(10, false)]
        [TestCase(11, true)]
        public void FreshWaterReportsTheActualSurface(int added, bool replaced)
        {
            AllLiquids();
            var c = MakeCreature();
            c.SetTag("Player");
            var old = new LiquidCoveredEffect("bog-mire", 10);
            Assert.True(c.ApplyEffect(old));
            MessageLog.Clear();
            Assert.True(c.ApplyEffect(new LiquidCoveredEffect("water", added)));
            Assert.AreSame(old, c.GetEffect<LiquidCoveredEffect>());
            Assert.AreEqual(replaced ? "water" : "bog-mire", old.LiquidId);
            Assert.AreEqual(10 + added, old.Amount);
            Assert.AreEqual(replaced, c.HasEffect<WetEffect>());
            StringAssert.Contains(replaced ? "Water replaces the bog mire coating on you." : "Too little water. You are still coated in bog mire.", string.Join(" ", MessageLog.GetRecent(8)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyObservedChangesAreAnnouncedAcrossShippedLiquids(bool visible)
        {
            AllLiquids();
            foreach (var path in Directory.GetFiles(Path.Combine(UnityEngine.Application.dataPath, DefDir), "*.json"))
            foreach (var def in UnityEngine.JsonUtility.FromJson<LiquidDefinitionCollection>(File.ReadAllText(path)).Liquids)
            {
                Assert.NotNull(LiquidRegistry.Get(def.Id), def.Id);
                var zone = new Zone("bank");
                var c = MakeCreature();
                zone.AddEntity(c, 2, 2);
                zone.GetCell(2, 2).IsVisible = visible;
                var first = def.Id == "bog-mire" ? "honey" : "bog-mire";
                Assert.True(c.ApplyEffect(new LiquidCoveredEffect(first, 4), null, zone), def.Id);
                MessageLog.Clear();
                Assert.True(c.ApplyEffect(new LiquidCoveredEffect(def.Id, 6), null, zone), def.Id);
                var coat = c.GetEffect<LiquidCoveredEffect>();
                Assert.AreEqual(def.Id, coat.LiquidId);
                Assert.AreEqual(10, coat.Amount);
                if (visible) StringAssert.Contains(def.DisplayName.ToLowerInvariant() + " replaces the ",
                    string.Join(" ", MessageLog.GetRecent(10)).ToLowerInvariant(), def.Id);
                Assert.AreEqual(visible ? 1 : 0, MessageLog.GetRecent(10).FindAll(l => l.Contains(" replaces the ")).Count, def.Id);
                Assert.True(c.ApplyEffect(new LiquidCoveredEffect(def.Id, 18), null, zone));
                Assert.AreEqual(28, coat.Amount);
                Assert.AreEqual(visible ? 1 : 0, MessageLog.GetRecent(10).FindAll(l => l.Contains(" replaces the ")).Count, def.Id);
            }
        }

        [TestCase("early", 4)]
        [TestCase("early", 6)]
        [TestCase("late", 4)]
        [TestCase("late", 6)]
        [TestCase("original", 0)]
        public void OnlyRemoveTheLightThatCameWithIchorAfterContinue(string when, int radius)
        {
            AllLiquids();
            var c = MakeCreature();
            Assert.True(c.ApplyEffect(new LiquidCoveredEffect("lantern-beetle-ichor", 5)));
            void Replace(Entity wearer)
            {
                Assert.True(wearer.RemovePart(wearer.GetPart<LightSourcePart>()));
                Assert.False(wearer.GetEffect<LiquidCoveredEffect>().AddedLightSource);
                wearer.AddPart(new LightSourcePart { Radius = radius, LightColor = "&Y" });
            }
            if (when == "early") Replace(c);
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(c);
            if (when == "late") Replace(loaded);
            Assert.True(loaded.ApplyEffect(new LiquidCoveredEffect("water", 20)));
            Assert.AreEqual(radius, loaded.GetPart<LightSourcePart>()?.Radius ?? 0);
        }

        [TestCase("none")]
        [TestCase("existing")]
        [TestCase("replacement")]
        public void IchorLightBelongsOnlyToTheDominantCoating(string mode)
        {
            AllLiquids();
            var c = MakeCreature();
            var own = new LightSourcePart { Radius = 4 };
            if (mode == "existing") c.AddPart(own);
            Assert.True(c.ApplyEffect(new LiquidCoveredEffect("honey", 3)));
            Assert.True(c.ApplyEffect(new LiquidCoveredEffect("lantern-beetle-ichor", 8)));
            var coat = c.GetEffect<LiquidCoveredEffect>();
            Assert.AreEqual(mode != "existing", coat.AddedLightSource);
            var light = c.GetPart<LightSourcePart>();
            Assert.NotNull(light);
            if (mode == "replacement")
            {
                c.RemovePart(light);
                c.AddPart(own);
            }
            Assert.True(c.ApplyEffect(new LiquidCoveredEffect("water", 20)));
            Assert.False(coat.AddedLightSource);
            Assert.AreSame(mode == "none" ? null : own, c.GetPart<LightSourcePart>());
        }

        [Test]
        public void ResinUsesHealthAtReplacementAndForgetsItWhenDisplaced()
        {
            AllLiquids();
            var c = MakeCreature();
            var hp = c.GetStat("Hitpoints");
            Assert.True(c.ApplyEffect(new LiquidCoveredEffect("honey", 3)));
            hp.BaseValue = 350;
            Assert.True(c.ApplyEffect(new LiquidCoveredEffect("felling-counter-resin", 25)));
            var coat = c.GetEffect<LiquidCoveredEffect>();
            Assert.AreEqual(350, coat.RewindSnapshotHp);
            hp.BaseValue = 336;
            coat.OnTurnEnd(c);
            Assert.AreEqual(350, hp.BaseValue);
            Assert.True(c.ApplyEffect(new LiquidCoveredEffect("bog-mire", 60)));
            Assert.AreEqual(-1, coat.RewindSnapshotHp);
            hp.BaseValue = 312;
            Assert.True(c.ApplyEffect(new LiquidCoveredEffect("felling-counter-resin", 100)));
            Assert.AreEqual(312, coat.RewindSnapshotHp);
            coat.OnTurnEnd(c);
            Assert.AreEqual(312, hp.BaseValue);
        }

        [Test]
        public void ShippedCoatingCoverageIncludesEveryChangingLiquid()
        {
            var changing = new System.Collections.Generic.List<string>();
            foreach (var path in Directory.GetFiles(Path.Combine(UnityEngine.Application.dataPath, DefDir), "*.json"))
            {
                var data = UnityEngine.JsonUtility.FromJson<LiquidDefinitionCollection>(File.ReadAllText(path));
                foreach (var def in data.Liquids)
                {
                    if ((def.PerTurnDamage?.Amount ?? 0) != 0) { changing.Add(def.Id); continue; }
                    LiquidRegistry.Initialize(File.ReadAllText(path));
                    var c = MakeCreature();
                    c.Tags["Player"] = "";
                    var coat = new LiquidCoveredEffect(def.Id, 90);
                    TickCoat(coat, c, null);
                    Assert.IsEmpty(MessageLog.GetMessages(), def.Id);
                    Assert.AreEqual(400, c.GetStatValue("Hitpoints"), def.Id);
                }
            }
            CollectionAssert.AreEquivalent(new[] { "acid", "bog-mire", "lava", "choir-wort",
                "iron-gall-ink", "convalessence" }, changing);
        }

        [TestCase(399, 0, 1)]
        [TestCase(397, 2, 1)]
        [TestCase(400, 0, 0)]
        [TestCase(398, 2, 0)]
        public void ConvalessenceReportsOnlyTheVisibleGain(int start, int bonus, int gain)
        {
            LoadFromFile("convalessence");
            var c = MakeCreature();
            c.Tags["Player"] = "";
            c.GetPart<RenderPart>().DisplayName = "you";
            var hp = c.GetStat("Hitpoints");
            hp.BaseValue = start;
            hp.Bonus = bonus;
            var coat = new LiquidCoveredEffect("convalessence", 20);
            Assert.True(c.ApplyEffect(coat));
            TickCoat(coat, c, null);
            Assert.AreEqual(400, hp.Value);
            if (gain == 0) Assert.IsEmpty(MessageLog.GetMessages());
            else CollectionAssert.AreEqual(new[] { "You recover 1 HP from convalessence." }, MessageLog.GetMessages());
            TickCoat(coat, c, null);
            Assert.IsEmpty(MessageLog.GetMessages());
        }

        [TestCase("acid", "AcidResistance")]
        [TestCase("lava", "HeatResistance")]
        public void ResistedCoatingHasNoFalseInjury(string id, string resistance)
        {
            LoadFromFile(id);
            var c = MakeCreature();
            c.Tags["Player"] = "";
            var coat = new LiquidCoveredEffect(id, 20);
            Assert.True(c.ApplyEffect(coat));
            c.Statistics[resistance] = new Stat { Name = resistance, Owner = c, BaseValue = 100, Max = 200 };
            TickCoat(coat, c, null);
            Assert.AreEqual(400, c.GetStatValue("Hitpoints"));
            Assert.IsEmpty(MessageLog.GetMessages());
        }

        private sealed class CoatingDeath : Part
        {
            public override string Name => "CoatingDeath";
            public Entity Killer;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "Died") Killer = e.GetParameter<Entity>("Killer");
                return true;
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LethalCoatingKeepsCreditWithoutRevealingAnUnseenSource(bool visible)
        {
            LoadFromFile("iron-gall-ink");
            var c = MakeCreature();
            c.GetStat("Hitpoints").BaseValue = 1;
            c.GetStat("Hitpoints").Min = 0;
            var death = new CoatingDeath();
            c.AddPart(death);
            var author = MakeCreature();
            author.ID = "author";
            author.GetPart<RenderPart>().DisplayName = "distant scribe";
            var zone = new Zone("bank");
            zone.AddEntity(c, 2, 2);
            zone.AddEntity(author, 3, 2);
            zone.GetCell(2, 2).IsVisible = visible;
            zone.GetCell(3, 2).IsVisible = false;
            var coat = new LiquidCoveredEffect("iron-gall-ink", 15) { SourceActorId = author.ID };
            Assert.True(c.ApplyEffect(coat, author, zone));
            TickCoat(coat, c, zone);
            Assert.AreSame(author, death.Killer);
            var lines = MessageLog.GetMessages();
            Assert.False(lines.Exists(m => m.Contains("scribe")));
            if (visible)
            {
                int injury = lines.IndexOf("c takes 1 damage from the iron-gall ink coating.");
                Assert.GreaterOrEqual(injury, 0);
                Assert.Greater(lines.FindIndex(m => m.Contains("killed by iron-gall ink!")), injury);
            }
            else Assert.IsEmpty(lines);
        }

        [Test]
        public void Lava_TicksHeat_OnTurnStart()
        {
            InitInline();
            var c = MakeCreature();
            var coat = new LiquidCoveredEffect("lava", 30);
            c.ApplyEffect(coat);
            int before = c.GetStatValue("Hitpoints");
            coat.OnTurnStart(c, GameEvent.New("BeginTakeAction"));
            Assert.Less(c.GetStatValue("Hitpoints"), before,
                "Lava coat must tick Heat damage each turn (PerTurnDamage).");
        }

        [Test]
        public void Lava_AmplifiesElectric_AndLowersHeatResistance()
        {
            InitInline();
            var lava = MakeCreature();
            lava.ApplyEffect(new LiquidCoveredEffect("lava", 30));
            Assert.Greater(Hit(lava, 20, "Electric"),
                Hit(MakeCreature(), 20, "Electric"),
                "Lava (Conductivity 90) must amplify Electric.");

            var lava2 = MakeCreature();
            lava2.ApplyEffect(new LiquidCoveredEffect("lava", 30));
            Assert.Greater(Hit(lava2, 40, "Heat"), Hit(MakeCreature(), 40, "Heat"),
                "Lava's −25 HeatResistance must make Heat hit harder.");
        }

        [Test]
        public void Gel_AmplifiesElectric_NoStatChange()
        {
            InitInline();
            var gel = MakeCreature();
            gel.ApplyEffect(new LiquidCoveredEffect("gel", 30));
            Assert.Greater(Hit(gel, 20, "Electric"),
                Hit(MakeCreature(), 20, "Electric"),
                "Gel (Conductivity 100) must amplify Electric.");
            Assert.AreEqual(14, gel.GetStatValue("Agility"),
                "Gel has no StatModifiers — Agility unchanged.");
            Assert.AreEqual("", gel.GetPart<StatusEffectsPart>()
                .GetEffect<LiquidCoveredEffect>().AppliedModsRaw);
        }

        [Test]
        public void Sap_ReducesAgility_NetZeroOnRemoval_NoElectric()
        {
            InitInline();
            var c = MakeCreature();
            var fx = c.GetPart<StatusEffectsPart>();
            fx.ApplyEffect(new LiquidCoveredEffect("sap", 30));
            Assert.AreEqual(12, c.GetStatValue("Agility"), "sap −2 Agility (14→12)");
            // Counter-check: sap is NOT conductive.
            Assert.AreEqual(20, Hit(c, 20, "Electric"),
                "Sap must NOT touch Electric (Conductivity 0).");
            fx.RemoveEffect<LiquidCoveredEffect>();
            Assert.AreEqual(14, c.GetStatValue("Agility"), "net-zero on removal");
        }

        [Test]
        public void Honey_ReducesAgilityAndDV_NetZeroOnRemoval()
        {
            InitInline();
            var c = MakeCreature();
            var fx = c.GetPart<StatusEffectsPart>();
            fx.ApplyEffect(new LiquidCoveredEffect("honey", 30));
            Assert.AreEqual(12, c.GetStatValue("Agility"), "honey −2 Agility");
            Assert.AreEqual(3, c.GetStatValue("DV"), "honey −3 DV (6→3)");
            fx.RemoveEffect<LiquidCoveredEffect>();
            Assert.AreEqual(14, c.GetStatValue("Agility"));
            Assert.AreEqual(6, c.GetStatValue("DV"));
        }

        // ── Counter / adversarial ─────────────────────────────────

        [Test]
        public void Water_DoesNotTick_CounterTo_LavaTick()
        {
            // Counter-check for Lava_TicksHeat: a no-PerTurnDamage
            // liquid must be tick-silent (a buggy always-tick impl
            // would fail this).
            LiquidRegistry.Initialize(@"{ ""Liquids"":[
              { ""Id"":""water"", ""Adjective"":""wet"", ""FireDampen"":40,
                ""Fluidity"":30, ""Evaporativity"":20 } ] }");
            var c = MakeCreature();
            var coat = new LiquidCoveredEffect("water", 30);
            c.ApplyEffect(coat);
            int before = c.GetStatValue("Hitpoints");
            coat.OnTurnStart(c, GameEvent.New("BeginTakeAction"));
            Assert.AreEqual(before, c.GetStatValue("Hitpoints"),
                "Water (no PerTurnDamage) must NOT tick.");
        }

        [Test]
        public void Sap_OnCreatureWithoutAgility_NoCrash_NoRecord()
        {
            InitInline();
            var bare = new Entity { ID = "wisp", BlueprintName = "wisp" };
            bare.Tags["Creature"] = "";
            bare.Statistics["Hitpoints"] =
                new Stat { Owner = bare, Name = "Hitpoints", BaseValue = 10 };
            bare.AddPart(new StatusEffectsPart());
            Assert.DoesNotThrow(() =>
                bare.ApplyEffect(new LiquidCoveredEffect("sap", 30)));
            Assert.AreEqual("", bare.GetPart<StatusEffectsPart>()
                .GetEffect<LiquidCoveredEffect>().AppliedModsRaw,
                "absent Agility → nothing recorded, nothing to reverse");
        }

        [Test]
        public void Lava_RegistryResetMidCoat_RemoveStillNetsZero()
        {
            InitInline();
            var c = MakeCreature();
            var fx = c.GetPart<StatusEffectsPart>();
            fx.ApplyEffect(new LiquidCoveredEffect("lava", 30));
            Assert.AreEqual(-25, c.GetStatValue("HeatResistance"),
                "lava −25 HeatResistance applied");
            LiquidRegistry.ResetForTests();
            fx.RemoveEffect<LiquidCoveredEffect>();
            Assert.AreEqual(0, c.GetStatValue("HeatResistance"),
                "reversal reads AppliedModsRaw, exact even after registry reset");
        }
    }
}
