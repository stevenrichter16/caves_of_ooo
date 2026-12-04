using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// BrewingService — validation, atomic consumption + rollback, output
    /// creation, discovery recording, and "alchemy" diag emission. Fixture
    /// mirrors TinkeringServiceTests: embedded blueprints + embedded rules,
    /// registry reset in Setup/TearDown.
    /// </summary>
    public class BrewingServiceTests
    {
        private const string TestRulesJson = @"{
            ""Rules"": [
                { ""ID"":""r_burn"", ""RequireAll"":""heat combustible"", ""Effect"":""Burning"", ""Form"":""Coating"", ""Priority"":10,
                  ""Description"":""Heat meets fuel — it catches fire."" },
                { ""ID"":""r_acid"", ""RequireAll"":""corrosive"", ""Effect"":""Acidic"", ""Form"":""Tonic"", ""Priority"":5 },
                { ""ID"":""r_mend"", ""RequireAll"":""vital"", ""Effect"":""Healing"", ""Form"":""Tonic"", ""Priority"":5 }
            ]
        }";

        private const string TestBlueprintsJson = @"{
  ""Objects"": [
    {
      ""Name"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Physics"", ""Params"": [
          { ""Key"": ""Takeable"", ""Value"": ""true"" },
          { ""Key"": ""Weight"", ""Value"": ""1"" }
        ]},
        { ""Name"": ""Render"", ""Params"": [
          { ""Key"": ""DisplayName"", ""Value"": ""item"" },
          { ""Key"": ""RenderString"", ""Value"": ""?"" },
          { ""Key"": ""ColorString"", ""Value"": ""&y"" }
        ]}
      ],
      ""Stats"": [],
      ""Tags"": [ { ""Key"": ""Item"", ""Value"": """" } ]
    },
    {
      ""Name"": ""BrewedTonic"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Render"", ""Params"": [
          { ""Key"": ""DisplayName"", ""Value"": ""strange brew"" },
          { ""Key"": ""RenderString"", ""Value"": ""!"" },
          { ""Key"": ""ColorString"", ""Value"": ""&M"" }
        ]},
        { ""Name"": ""Tonic"", ""Params"": [ { ""Key"": ""Drink"", ""Value"": ""true"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": [ { ""Key"": ""Item"", ""Value"": """" } ]
    },
    {
      ""Name"": ""InertSludge"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Render"", ""Params"": [
          { ""Key"": ""DisplayName"", ""Value"": ""inert sludge"" },
          { ""Key"": ""RenderString"", ""Value"": ""~"" },
          { ""Key"": ""ColorString"", ""Value"": ""&K"" }
        ]}
      ],
      ""Stats"": [],
      ""Tags"": [ { ""Key"": ""Item"", ""Value"": """" } ]
    },
    {
      ""Name"": ""FireMoss"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Render"", ""Params"": [ { ""Key"": ""DisplayName"", ""Value"": ""fire-moss"" } ] },
        { ""Name"": ""Reagent"", ""Params"": [ { ""Key"": ""PropertiesRaw"", ""Value"": ""heat:2"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": [ { ""Key"": ""Item"", ""Value"": """" } ]
    },
    {
      ""Name"": ""LampOil"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Render"", ""Params"": [ { ""Key"": ""DisplayName"", ""Value"": ""lamp oil"" } ] },
        { ""Name"": ""Reagent"", ""Params"": [ { ""Key"": ""PropertiesRaw"", ""Value"": ""combustible:3, viscous:1"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": [ { ""Key"": ""Item"", ""Value"": """" } ]
    },
    {
      ""Name"": ""InertPebble"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Render"", ""Params"": [ { ""Key"": ""DisplayName"", ""Value"": ""inert pebble"" } ] },
        { ""Name"": ""Reagent"", ""Params"": [ { ""Key"": ""PropertiesRaw"", ""Value"": ""bitter:1"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": [ { ""Key"": ""Item"", ""Value"": """" } ]
    },
    {
      ""Name"": ""BlastPowder"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Render"", ""Params"": [ { ""Key"": ""DisplayName"", ""Value"": ""blast powder"" } ] },
        { ""Name"": ""Reagent"", ""Params"": [ { ""Key"": ""PropertiesRaw"", ""Value"": ""volatile:2"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": [ { ""Key"": ""Item"", ""Value"": """" } ]
    },
    {
      ""Name"": ""VitalRoot"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Render"", ""Params"": [ { ""Key"": ""DisplayName"", ""Value"": ""vital root"" } ] },
        { ""Name"": ""Reagent"", ""Params"": [ { ""Key"": ""PropertiesRaw"", ""Value"": ""vital:2"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": [ { ""Key"": ""Item"", ""Value"": """" } ]
    },
    {
      ""Name"": ""PlainRock"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Render"", ""Params"": [ { ""Key"": ""DisplayName"", ""Value"": ""plain rock"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": [ { ""Key"": ""Item"", ""Value"": """" } ]
    }
  ]
}";

        /// <summary>Factory variant with NO BrewedTonic blueprint — used to force the creation-failure rollback path.</summary>
        private const string BlueprintsWithoutBrewJson = @"{
  ""Objects"": [
    {
      ""Name"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Physics"", ""Params"": [ { ""Key"": ""Takeable"", ""Value"": ""true"" } ] },
        { ""Name"": ""Render"", ""Params"": [ { ""Key"": ""DisplayName"", ""Value"": ""item"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": []
    },
    {
      ""Name"": ""FireMoss"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Reagent"", ""Params"": [ { ""Key"": ""PropertiesRaw"", ""Value"": ""heat:2"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": []
    },
    {
      ""Name"": ""LampOil"",
      ""Inherits"": ""Item"",
      ""Parts"": [
        { ""Name"": ""Reagent"", ""Params"": [ { ""Key"": ""PropertiesRaw"", ""Value"": ""combustible:3"" } ] }
      ],
      ""Stats"": [],
      ""Tags"": []
    }
  ]
}";

        [SetUp]
        public void Setup()
        {
            MessageLog.Clear();
            Diag.ResetAll();
            BrewRuleRegistry.ResetForTests();
            BrewRuleRegistry.InitializeFromJson(TestRulesJson);
        }

        [TearDown]
        public void TearDown()
        {
            BrewRuleRegistry.ResetForTests();
        }

        private static EntityFactory CreateFactory(string blueprintsJson = TestBlueprintsJson)
        {
            var factory = new EntityFactory();
            factory.LoadBlueprints(blueprintsJson);
            return factory;
        }

        internal static Entity GiveEmptyBrewFlasks(Entity actor, int count = 20)
        {
            var flask = new Entity { BlueprintName = "TestBrewFlask", ID = System.Guid.NewGuid().ToString() };
            flask.AddPart(new PhysicsPart { Takeable = true });
            flask.AddPart(new LiquidVesselPart());
            if (count > 1) flask.AddPart(new StackerPart { StackCount = count, MaxStack = count });
            Assert.True(actor.GetPart<InventoryPart>().AddObject(flask));
            return flask;
        }

        private static Entity CreateCrafter(bool withFlasks = true)
        {
            var crafter = new Entity { ID = "crafter", BlueprintName = "Player" };
            crafter.AddPart(new RenderPart { DisplayName = "crafter" });
            crafter.AddPart(new InventoryPart());
            if (withFlasks) GiveEmptyBrewFlasks(crafter);
            return crafter;
        }

        private static Entity GiveItem(Entity crafter, EntityFactory factory, string blueprint)
        {
            Entity item = factory.CreateEntity(blueprint);
            Assert.IsNotNull(item, $"fixture blueprint '{blueprint}' must exist");
            Assert.IsTrue(crafter.GetPart<InventoryPart>().AddObject(item));
            return item;
        }

        // ════════════════ Happy path ════════════════

        [TestCase(false)]
        [TestCase(true)]
        public void ACoatingBrewNeedsAnEmptyFlaskAndSpendsJustOne(bool filledFlask)
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter(withFlasks: false);
            var moss = GiveItem(crafter, factory, "FireMoss");
            var oil = GiveItem(crafter, factory, "LampOil");
            var pack = crafter.GetPart<InventoryPart>();
            if (filledFlask)
            {
                var filled = GiveEmptyBrewFlasks(crafter, 1).GetPart<LiquidVesselPart>();
                filled.Volume = 1;
                filled.LiquidId = "water";
            }
            Assert.False(BrewingService.TryBrew(crafter, factory, new[] { moss, oil }, out _, out _, out var reason));
            StringAssert.Contains("empty flask", reason);
            Assert.True(pack.Contains(moss) && pack.Contains(oil));
            var empties = GiveEmptyBrewFlasks(crafter, 2);
            Assert.True(BrewingService.TryBrew(crafter, factory, new[] { moss, oil }, out var output, out _, out reason), reason);
            Assert.True(pack.Contains(output));
            Assert.AreEqual(1, empties.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void VesselLimitedBatchKeepsItsUnspentReagent()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter(withFlasks: false);
            var moss = GiveItem(crafter, factory, "FireMoss");
            var oil = GiveItem(crafter, factory, "LampOil");
            moss.AddPart(new StackerPart { StackCount = 3 });
            oil.AddPart(new StackerPart { StackCount = 3 });
            GiveEmptyBrewFlasks(crafter, 2);
            Assert.True(BrewingService.TryBrewBatch(crafter, factory, new[] { moss, oil }, 3,
                out _, out _, out int count, out var reason));
            Assert.AreEqual(2, count);
            StringAssert.Contains("empty flasks", reason);
            Assert.AreEqual(1, moss.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, oil.GetPart<StackerPart>().StackCount);
        }

        private static EntityFactory CreateAuthoredBrewFactory()
        {
            var blueprints = Resources.Load<TextAsset>("Content/Blueprints/Objects");
            var rules = Resources.Load<TextAsset>("Content/Data/Alchemy/BrewRules");
            Assert.NotNull(blueprints);
            Assert.NotNull(rules);
            BrewRuleRegistry.InitializeFromJson(rules.text);
            return CreateFactory(blueprints.text);
        }

        [Test]
        public void GroundShellAliasedIntoPackCannotPayForBrew()
        {
            var factory = CreateAuthoredBrewFactory();
            var crafter = CreateCrafter(withFlasks: false);
            var pack = crafter.GetPart<InventoryPart>();
            var frost = GiveItem(crafter, factory, "FrostLichen");
            var zone = new Zone("brew-shell-custody");
            var shell = factory.CreateEntity("ClayFlask");
            Assert.True(zone.AddEntity(shell, 11, 10));
            pack.Objects.Add(shell); // Stale list reference to a still-ground flask.

            AssertShellRefusal(crafter, factory, frost);
            Assert.AreSame(zone.GetCell(11, 10), zone.GetEntityCell(shell));
            Assert.Null(shell.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DuplicateShellIdentityCannotPayForBrew(bool sameReference)
        {
            var factory = CreateAuthoredBrewFactory();
            var crafter = CreateCrafter(withFlasks: false);
            var pack = crafter.GetPart<InventoryPart>();
            var frost = GiveItem(crafter, factory, "FrostLichen");
            var shell = GiveItem(crafter, factory, "ClayFlask");
            if (sameReference)
                pack.Objects.Add(shell);
            else
                GiveItem(crafter, factory, "TonicFlask").ID = shell.ID;

            AssertShellRefusal(crafter, factory, frost);
            Assert.AreSame(crafter, shell.GetPart<PhysicsPart>().InInventory);
        }

        private static void AssertShellRefusal(Entity crafter, EntityFactory factory, Entity reagent)
        {
            var pack = crafter.GetPart<InventoryPart>();
            var prior = pack.Objects.ToArray();
            var reagents = new[] { reagent };
            var preview = BrewingService.PreviewBrew(reagents);
            Assert.True(preview.IsValid);
            int shells = PreviewShellCount(crafter);
            int batch = PreviewBatchCount(crafter, reagents, preview);

            bool brewed = BrewingService.TryBrew(crafter, factory, reagents, out var output, out _, out var reason);

            Assert.False(brewed, "no dose may be brewed from a shell with ambiguous custody");
            Assert.Null(output);
            Assert.AreEqual(BrewingService.MissingVessel, reason);
            CollectionAssert.AreEqual(prior, pack.Objects, "no exact input changes and no dose appears");
            Assert.Zero(shells, "the reader counts only shells with unambiguous custody");
            Assert.Zero(batch, "the preview must agree with execution");
        }

        private static int PreviewShellCount(Entity crafter)
            => (int)typeof(BrewingService).GetMethod("VesselCount", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { crafter });

        private static int PreviewBatchCount(Entity crafter, IReadOnlyList<Entity> reagents, BrewPreview preview)
            => (int)typeof(BrewingService).GetMethod("GetMaxBatchCount", BindingFlags.Static | BindingFlags.NonPublic,
                    null, new[] { typeof(Entity), typeof(IReadOnlyList<Entity>), typeof(BrewPreview) }, null)
                .Invoke(null, new object[] { crafter, reagents, preview });

        [TestCase(false)]
        [TestCase(true)]
        public void MendleafAndHeartrootKeepOneHealingRollFromChosenMixToRestoredDose(bool thrown)
        {
            var factory = CreateAuthoredBrewFactory();
            var crafter = CreateCrafter(withFlasks: false);
            crafter.Tags["Creature"] = "";
            crafter.AddPart(new PhysicsPart());
            crafter.Statistics["Strength"] = new Stat { Name = "Strength", Owner = crafter, BaseValue = 22, Max = 50 };
            crafter.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", Owner = crafter, BaseValue = 10, Max = 100 };
            var zone = new Zone("tonic-trip");
            Assert.True(zone.AddEntity(crafter, 5, 5));
            var leaf = GiveItem(crafter, factory, "MendleafSprig");
            var root = GiveItem(crafter, factory, "CandyHeartRoot");
            Assert.True(CraftingMarkPart.Toggle(leaf));
            Assert.True(CraftingMarkPart.Toggle(root));
            var picks = CraftingMarkPart.CollectMarked(crafter).Reagents;
            var preview = BrewingService.PreviewBrew(picks);

            Assert.That(preview.DisplayName, Is.EqualTo("mending tonic"));
            Assert.That(preview.Effects.Select(e => e.Property + ":" + e.Potency), Is.EqualTo(new[] { "Healing:2" }));
            string readout = string.Join(" ", BrewMenuReadout.Lines(crafter));
            Assert.That(readout, Does.Contain("2d4").And.Contain("strongest").IgnoreCase);
            Assert.False(BrewingService.TryBrew(crafter, factory, picks, out _, out _, out var missing));
            Assert.That(missing, Does.Contain("flask").IgnoreCase);
            var shell = factory.CreateEntity("ClayFlask");
            Assert.True(zone.AddEntity(shell, 7, 5));
            Assert.True(MovementSystem.TryMove(crafter, zone, 1, 0));
            Assert.True(MovementSystem.TryMove(crafter, zone, 1, 0));
            Assert.True(InventorySystem.Pickup(crafter, shell, zone));
            Assert.True(MovementSystem.TryMove(crafter, zone, -1, 0));
            Assert.True(MovementSystem.TryMove(crafter, zone, -1, 0));
            picks = CraftingMarkPart.CollectMarked(crafter).Reagents;
            Assert.That(picks, Is.EquivalentTo(new[] { leaf, root }));
            Assert.True(BrewingService.TryBrew(crafter, factory, picks, out var brew, out _, out var reason), reason);
            var knowledge = crafter.GetPart<BrewKnowledgePart>();
            Assert.True(knowledge.Knows("brew_mending"));
            Assert.True(knowledge.Knows("brew_snack"));

            Assert.That(brew.GetDisplayName(), Is.EqualTo(preview.DisplayName));
            Assert.That(brew.GetPart<TonicPart>().Healing, Is.EqualTo("2d4"));
            Assert.True(TonicExamineService.TryDescribeDetails(brew, out var details));
            Assert.That(details, Does.Contain("2d4"));
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(crafter);
            var restored = loaded.GetPart<InventoryPart>().Objects.Single(item => item.ID == brew.ID);
            Assert.That(restored.GetDisplayName(), Is.EqualTo(brew.GetDisplayName()));
            Assert.That(restored.GetPart<TonicPart>().Healing, Is.EqualTo("2d4"));
            Assert.True(TonicExamineService.TryDescribeDetails(restored, out var after));
            Assert.AreEqual(details, after);

            var restoredZone = new Zone("tonic-delivery");
            Assert.True(restoredZone.AddEntity(loaded, 5, 5));
            var patient = loaded;
            MessageLog.Clear();
            if (thrown)
            {
                patient = new Entity { ID = "patient", BlueprintName = "Villager" };
                patient.Tags["Creature"] = "";
                patient.AddPart(new PhysicsPart { Solid = true });
                patient.AddPart(new RenderPart { DisplayName = "patient" });
                patient.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", Owner = patient, BaseValue = 10, Max = 100 };
                Assert.True(restoredZone.AddEntity(patient, 7, 5));
                var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(restored, 7, 5, new MaximumHealingDice()), loaded, restoredZone);
                Assert.True(result.Success, result.ErrorMessage);
                Assert.That(patient.GetStatValue("Hitpoints"), Is.EqualTo(18), "Two maximum d4s in a single splash.");
            }
            else
            {
                Assert.True(InventorySystem.PerformAction(loaded, restored, "ApplyTonic", restoredZone));
            }
            Assert.That(patient.GetStatValue("Hitpoints") - 10, Is.InRange(2, 8));
            Assert.That(MessageLog.GetRecent(40).Count(line => line.Contains(" heals ") || line.StartsWith("You heal ")), Is.EqualTo(1));
            Assert.False(loaded.GetPart<InventoryPart>().Objects.Contains(restored));
        }

        private sealed class MaximumHealingDice : System.Random
        {
            public MaximumHealingDice() : base(12) { }
            public override int Next(int minValue, int maxValue)
                => minValue == 1 && maxValue == 5 ? 4 : base.Next(minValue, maxValue);
        }

        [Test]
        public void StrongerSecondHealingContributionKeepsIndependentAcidAndBothDiscoveries()
        {
            var factory = CreateAuthoredBrewFactory();
            var actor = CreateCrafter();
            var root = GiveItem(actor, factory, "CandyHeartRoot");
            var acid = GiveItem(actor, factory, "AcidCrust");
            // Exercise a second, stronger match with the actual mending, snack and acid rules.
            acid.GetPart<ReagentPart>().PropertiesRaw = "corrosive:1, sweet:4";
            var ingredients = new[] { root, acid };
            var preview = BrewingService.PreviewBrew(ingredients);
            Assert.That(preview.Effects.Select(e => e.Property + ":" + e.Potency),
                Is.EquivalentTo(new[] { "Healing:4", "Acidic:1" }));
            Assert.True(BrewingService.TryBrew(actor, factory, ingredients, out var item, out _, out var reason), reason);
            Assert.That(item.GetPart<TonicPart>().Healing, Is.EqualTo("4d4"));
            Assert.That(item.GetPart<BrewItemPart>().GetEffects().Single().Property, Is.EqualTo("Acidic"));
            Assert.That(actor.GetPart<BrewKnowledgePart>().GetDiscoveredRules(),
                Is.EquivalentTo(new[] { "brew_mending", "brew_snack", "brew_acid" }));
        }

        [TestCase("LiquidFlask", "MendleafSprig", "Tonic")]
        [TestCase("TonicFlask", "ShamblerSporeSac", "Throwable")]
        [TestCase("ClayFlask", "FrostLichen", "Coating")]
        [TestCase("GreybladderCup", "PitchpodResin", "Coating")]
        [TestCase(null, "EmberFruit", "Food")]
        public void AuthoredBrewUsesCompatibleShellOnlyForLiquid(string vesselBlueprint, string reagentBlueprint, string form)
        {
            var factory = CreateAuthoredBrewFactory();
            var crafter = CreateCrafter(withFlasks: false);
            var pack = crafter.GetPart<InventoryPart>();
            var reagent = GiveItem(crafter, factory, reagentBlueprint);
            var shell = vesselBlueprint != null ? GiveItem(crafter, factory, vesselBlueprint) : null;
            var reagents = new[] { reagent };
            var preview = BrewingService.PreviewBrew(reagents);

            Assert.True(preview.IsValid);
            Assert.AreEqual(form, preview.Form);
            Assert.AreEqual(shell != null ? 1 : 0, PreviewShellCount(crafter));
            Assert.AreEqual(1, PreviewBatchCount(crafter, reagents, preview));
            Assert.True(BrewingService.TryBrew(crafter, factory, reagents, out var output, out var result, out var reason), reason);
            Assert.AreEqual(form, result.Form);
            Assert.True(pack.Contains(output));
            Assert.False(pack.Contains(reagent));
            if (shell != null)
            {
                Assert.False(pack.Contains(shell));
                Assert.Null(shell.GetPart<PhysicsPart>().InInventory);
            }
            else
            {
                var food = output.GetPart<TonicPart>();
                Assert.True(food.PreparedFood);
                Assert.False(food.HasThrowablePayload());
            }
        }

        [Test]
        public void Brew_FireMossPlusLampOil_CreatesBurningCoating_ConsumesReagents()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var moss = GiveItem(crafter, factory, "FireMoss");
            var oil = GiveItem(crafter, factory, "LampOil");

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity> { moss, oil },
                out Entity brew, out BrewResult result, out string reason);

            Assert.IsTrue(ok, reason);
            Assert.AreEqual(BrewOutcomeKind.Brew, result.Kind);
            Assert.IsNotNull(brew);

            var inventory = crafter.GetPart<InventoryPart>();
            Assert.IsTrue(inventory.Contains(brew), "the brew must land in the crafter's inventory.");
            Assert.IsFalse(inventory.Contains(moss), "fire-moss must be consumed.");
            Assert.IsFalse(inventory.Contains(oil), "lamp oil must be consumed.");

            var brewPart = brew.GetPart<BrewItemPart>();
            Assert.IsNotNull(brewPart, "a status-effect brew must carry BrewItemPart.");
            StringAssert.Contains("Burning", brewPart.EffectsRaw);
            StringAssert.Contains("burning", brew.GetDisplayName(),
                "the brew must self-describe its effect in its name.");
        }

        [Test]
        public void Brew_HealingRule_MapsToTonicHealingDice_NotStatusEffect()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var root = GiveItem(crafter, factory, "VitalRoot");

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity> { root },
                out Entity brew, out BrewResult result, out string reason);

            Assert.IsTrue(ok, reason);
            Assert.AreEqual(BrewOutcomeKind.Brew, result.Kind);

            var tonic = brew.GetPart<TonicPart>();
            Assert.IsNotNull(tonic);
            Assert.AreEqual("2d4", tonic.Healing,
                "vital:2 must become instant healing dice 2d4 via the Healing mapping.");
            Assert.IsNull(brew.GetPart<BrewItemPart>(),
                "a pure-healing brew has no status entries, so no BrewItemPart.");
        }

        // ════════════════ Non-brew outcomes ════════════════

        [Test]
        public void InertMix_ProducesSludgeItem_ConsumesReagent()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var pebble = GiveItem(crafter, factory, "InertPebble");

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity> { pebble },
                out Entity produced, out BrewResult result, out string reason);

            Assert.IsTrue(ok, reason);
            Assert.AreEqual(BrewOutcomeKind.InertSludge, result.Kind);
            Assert.IsNotNull(produced);
            Assert.AreEqual("InertSludge", produced.BlueprintName);
            Assert.IsFalse(crafter.GetPart<InventoryPart>().Contains(pebble),
                "failed experiments still consume the reagents.");
        }

        [Test]
        public void VolatileAlone_Mishap_ConsumesReagent_ProducesNothing()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var powder = GiveItem(crafter, factory, "BlastPowder");

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity> { powder },
                out Entity produced, out BrewResult result, out string reason);

            Assert.IsTrue(ok, reason);
            Assert.AreEqual(BrewOutcomeKind.Mishap, result.Kind);
            Assert.IsNull(produced, "a mishap yields no item.");
            Assert.IsFalse(crafter.GetPart<InventoryPart>().Contains(powder));
        }

        // ════════════════ Validation — nothing consumed on rejection ════════════════

        [Test]
        public void UnownedReagent_Rejected_NothingConsumed()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var oil = GiveItem(crafter, factory, "LampOil");
            Entity strayMoss = factory.CreateEntity("FireMoss"); // never added to inventory

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity> { strayMoss, oil },
                out _, out _, out string reason);

            Assert.IsFalse(ok);
            StringAssert.Contains("own", reason);
            Assert.IsTrue(crafter.GetPart<InventoryPart>().Contains(oil),
                "rejection must consume nothing.");
        }

        [Test]
        public void NonReagentItem_Rejected()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var rock = GiveItem(crafter, factory, "PlainRock");

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity> { rock },
                out _, out _, out string reason);

            Assert.IsFalse(ok);
            StringAssert.Contains("not a reagent", reason);
            Assert.IsTrue(crafter.GetPart<InventoryPart>().Contains(rock));
        }

        [Test]
        public void SameEntityPassedTwice_Rejected()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var moss = GiveItem(crafter, factory, "FireMoss");

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity> { moss, moss },
                out _, out _, out string reason);

            Assert.IsFalse(ok);
            StringAssert.Contains("twice", reason);
            Assert.IsTrue(crafter.GetPart<InventoryPart>().Contains(moss));
        }

        [Test]
        public void EmptySelection_Rejected()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity>(),
                out _, out _, out string reason);

            Assert.IsFalse(ok);
            Assert.IsNotEmpty(reason);
        }

        // ════════════════ Atomicity ════════════════

        [Test]
        public void MissingBrewBlueprint_RollsBack_ReagentsRestored()
        {
            // Factory lacks BrewedTonic → creation fails AFTER consumption —
            // the rollback must restore every consumed reagent.
            var factory = CreateFactory(BlueprintsWithoutBrewJson);
            var crafter = CreateCrafter();
            var moss = GiveItem(crafter, factory, "FireMoss");
            var oil = GiveItem(crafter, factory, "LampOil");

            // The missing blueprint is the POINT of this test — expect the
            // factory's error log or Unity's runner fails the test on it
            // (first live run finding; precedent PlayerBuilderTests).
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error,
                "EntityFactory: unknown blueprint 'BrewedTonic'");

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity> { moss, oil },
                out Entity produced, out _, out string reason);

            Assert.IsFalse(ok);
            Assert.IsNull(produced);
            StringAssert.Contains("BrewedTonic", reason);

            var inventory = crafter.GetPart<InventoryPart>();
            Assert.IsTrue(inventory.Contains(moss), "rollback must restore fire-moss.");
            Assert.IsTrue(inventory.Contains(oil), "rollback must restore lamp oil.");
        }

        [Test]
        public void StackedReagent_ConsumesOneUnit_ItemStaysInInventory()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var moss = GiveItem(crafter, factory, "FireMoss");
            moss.AddPart(new StackerPart { StackCount = 2 });
            var oil = GiveItem(crafter, factory, "LampOil");

            bool ok = BrewingService.TryBrew(
                crafter, factory, new List<Entity> { moss, oil },
                out _, out _, out string reason);

            Assert.IsTrue(ok, reason);
            Assert.IsTrue(crafter.GetPart<InventoryPart>().Contains(moss),
                "a stacked reagent stays in inventory after consuming one unit.");
            Assert.AreEqual(1, moss.GetPart<StackerPart>().StackCount);
        }

        // ════════════════ Discovery + diag ════════════════

        [Test]
        public void Discovery_FirstBrewDiscoversRule_RepeatDoesNot()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();

            var moss1 = GiveItem(crafter, factory, "FireMoss");
            var oil1 = GiveItem(crafter, factory, "LampOil");
            BrewingService.TryBrew(crafter, factory, new List<Entity> { moss1, oil1 },
                out _, out _, out string reason1);

            var knowledge = crafter.GetPart<BrewKnowledgePart>();
            Assert.IsNotNull(knowledge, "the service must auto-attach the knowledge part.");
            Assert.IsTrue(knowledge.Knows("r_burn"), reason1);

            var moss2 = GiveItem(crafter, factory, "FireMoss");
            var oil2 = GiveItem(crafter, factory, "LampOil");
            BrewingService.TryBrew(crafter, factory, new List<Entity> { moss2, oil2 },
                out _, out _, out _);

            var discovered = DiagQuery.Apply(new DiagQuery.Filter
            {
                Category = "alchemy",
                Kind = "BrewDiscovered",
                Limit = 10
            }).Records;
            Assert.AreEqual(1, discovered.Count,
                "r_burn must be recorded as discovered exactly once across two brews.");
        }

        [Test]
        public void Diag_BrewResolved_EmittedWithOutcomeAndRules()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var moss = GiveItem(crafter, factory, "FireMoss");
            var oil = GiveItem(crafter, factory, "LampOil");

            BrewingService.TryBrew(crafter, factory, new List<Entity> { moss, oil },
                out _, out _, out _);

            var records = DiagQuery.Apply(new DiagQuery.Filter
            {
                Category = "alchemy",
                Kind = "BrewResolved",
                Limit = 5
            }).Records;
            Assert.AreEqual(1, records.Count, "a successful brew must emit BrewResolved.");
            StringAssert.Contains("Brew", records[0].PayloadJson);
            StringAssert.Contains("r_burn", records[0].PayloadJson);
        }

        [Test]
        public void Diag_BrewRejected_EmittedOnValidationFailure()
        {
            var factory = CreateFactory();
            var crafter = CreateCrafter();
            var rock = GiveItem(crafter, factory, "PlainRock");

            BrewingService.TryBrew(crafter, factory, new List<Entity> { rock },
                out _, out _, out _);

            var records = DiagQuery.Apply(new DiagQuery.Filter
            {
                Category = "alchemy",
                Kind = "BrewRejected",
                Limit = 5
            }).Records;
            Assert.AreEqual(1, records.Count, "a rejected brew must emit BrewRejected with the reason.");
            StringAssert.Contains("reagent", records[0].PayloadJson);
        }
    }
}
