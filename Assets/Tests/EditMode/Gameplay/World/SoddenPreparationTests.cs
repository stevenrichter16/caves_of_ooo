using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public abstract class SoddenPreparationFixture
    {
        protected Zone Zone;
        protected Entity Actor, Worker, Bench;
        protected SoddenPreparationPart Service;
        protected EntityFactory Factory;
        protected InventoryPart Pack => Actor.GetPart<InventoryPart>();
        protected StatusEffectsPart Status => Actor.GetPart<StatusEffectsPart>();
        EntityFactory previous;
        [SetUp] public void SetUp()
        {
            previous = SeedPart.Factory;
            Factory = new EntityFactory();
            Factory.RegisterPartType<SoddenDressingPart>("SoddenDressing");
            Factory.LoadBlueprints(@"{""Objects"":[{""Name"":""SoddenFieldDressing"",""Parts"":[{""Name"":""Physics"",""Params"":[{""Key"":""Takeable"",""Value"":""true""},{""Key"":""Weight"",""Value"":""1""}]},{""Name"":""Stacker"",""Params"":[{""Key"":""MaxStack"",""Value"":""20""}]},{""Name"":""SoddenDressing""},{""Name"":""Render"",""Params"":[{""Key"":""DisplayName"",""Value"":""sodden field dressing""}]}],""Tags"":[{""Key"":""Item"",""Value"":""true""}]}]}");
            SeedPart.Factory = Factory;
            Zone = new Zone("Overworld.15.7.0");
            Actor = Make("Player", false); Actor.SetTag("Player"); Actor.SetTag("Creature");
            Actor.AddPart(new InventoryPart()); Actor.AddPart(new StatusEffectsPart());
            Actor.Statistics["Hitpoints"] = new Stat { Owner = Actor, BaseValue = 20, Max = 40 };
            Assert.True(Zone.AddEntity(Actor, 4, 4)); TradeSystem.SetDrams(Actor, 10);
            Worker = Make("PeatCutter", false); Worker.SetTag("Creature");
            Worker.AddPart(new BrainPart()); Worker.AddPart(new InventoryPart()); Worker.AddPart(new StatusEffectsPart());
            Worker.AddPart(new ConversationPart { ConversationID = "PeatCutter_1" });
            Worker.Statistics["Hitpoints"] = new Stat { Owner = Worker, BaseValue = 20, Max = 20 };
            Assert.True(Zone.AddEntity(Worker, 6, 4)); TradeSystem.SetDrams(Worker, 7);
            Bench = Make("SoddenDressingBench", false);
            Bench.AddPart(new ExaminablePart { Text = "A dressing bench with a cloth clamp and a bitter-leaf press." });
            Bench.AddPart(new CompositionPart { MaterialsRaw = "Wood" });
            Bench.AddPart(new RepairablePart { RecipeId = "timber-dressing-bench", Repaired = true });
            Service = new SoddenPreparationPart(); Bench.AddPart(Service);
            Assert.True(Zone.AddEntity(Bench, 5, 4)); Reveal();
            Assert.True(Service.Configure(Zone, Worker)); Diag.ResetAll(); MessageLog.Clear();
        }
        [TearDown] public void TearDown() { SeedPart.Factory = previous; OutputProbe.Callback = null; ConversationManager.EndConversation(); ConversationLoader.Reset(); AsciiFxBus.Clear(); }
        protected void Reveal()
        {
            foreach (var owner in new[] { Actor, Worker, Bench })
            { var cell = Zone.GetEntityCell(owner); cell.IsVisible = true; cell.Explored = true; }
        }
        protected static Entity Make(string blueprint, bool takeable)
        {
            var e = new Entity { ID = Guid.NewGuid().ToString("N"), BlueprintName = blueprint };
            e.AddPart(new PhysicsPart { Takeable = takeable, Weight = 1 });
            e.AddPart(new RenderPart { DisplayName = blueprint, Visible = true });
            if (takeable) e.SetTag("Item"); return e;
        }
        protected Entity Supply(string blueprint, int count = 1)
        {
            var e = Make(blueprint, true); e.AddPart(new StackerPart { StackCount = count, MaxStack = 20 });
            if (blueprint == "SoddenFieldDressing") e.AddPart(new SoddenDressingPart());
            Assert.True(Pack.AddObject(e)); return e;
        }
        protected void Ingredients(int count = 1) { Supply("SumpsievePad", count); Supply("KnotflaxCord", count); }
        protected bool Act(Entity target, string command) => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command), Actor, Zone).Success;
        protected bool Prepare() => Act(Bench, SoddenPreparationPart.PrepareCommand);
        protected int Units(string blueprint) => Pack.Objects.Where(e => e.BlueprintName == blueprint).Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
        protected int Records(string category, string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = category, Kind = kind, Limit = 100 }).Records.Count;
        protected void Probe(Action<Entity> callback)
        {
            OutputProbe.Callback = callback; Factory.RegisterPartType<OutputProbe>("SoddenOutputProbe");
            Factory.Blueprints["SoddenFieldDressing"].Parts["SoddenOutputProbe"] = new System.Collections.Generic.Dictionary<string, string>();
        }
        public sealed class OutputProbe : Part
        { public static Action<Entity> Callback; public override bool HandleEvent(GameEvent e) { if (e.ID == "ObjectCreated") Callback?.Invoke(ParentEntity); return true; } }
        public sealed class FailAfter : Part
        { public override bool HandleEvent(GameEvent e) { if (e.ID == "AfterInventoryAction") throw new InvalidOperationException("sodden rollback probe"); return true; } }
        public sealed class CancelBefore : Part { public override bool HandleEvent(GameEvent e) => e.ID != "BeforeInventoryAction"; }
        public sealed class AfterProbe : Part
        { public Action Callback; public override bool HandleEvent(GameEvent e) { if (e.ID == "AfterInventoryAction") Callback?.Invoke(); return true; } }
    }

    public sealed class SoddenPreparationTests : SoddenPreparationFixture
    {
        [Test] public void ConfigureNamesTheActualKeeperAndCannotRebindAnExistingService()
        {
            Assert.AreEqual("Sella, dressing keeper", Worker.GetPart<RenderPart>().DisplayName);
            Assert.False(Service.Configure(Zone, null)); Assert.AreSame(Worker, Service.Worker);
            Assert.False(Service.Configure(Zone, Worker)); Assert.AreEqual(Worker.ID, Service.WorkerID);
        }
        [Test] public void KeeperServiceConversationBindingSurvivesNativeSaveWithoutReconfiguration()
        {
            Assert.AreEqual("SoddenSella_1", Worker.GetPart<ConversationPart>().ConversationID);
            using (var stream = new MemoryStream())
            {
                var writer = new SaveWriter(stream); writer.WriteEntityReference(Bench); writer.WriteQueuedEntityBodies(); stream.Position = 0;
                var reader = new SaveReader(stream, null); var bench = reader.ReadEntityReference(); reader.ReadEntityBodies();
                Assert.AreEqual("SoddenSella_1", bench.GetPart<SoddenPreparationPart>().Worker.GetPart<ConversationPart>().ConversationID);
            }
        }
        [Test] public void KeeperConversationExplainsActualServiceRouteAndUnresolvedBodyTradeWithoutRewards()
        {
            ConversationLoader.Reset(); var data = ConversationLoader.Get("SoddenSella_1");
            Assert.NotNull(data, "Sella needs her actual service conversation in native Resources."); Assert.AreEqual(4, data.Nodes.Count);
            foreach (var node in data.Nodes)
            {
                Assert.IsNotEmpty(node.Text);
                foreach (var choice in node.Choices)
                {
                    Assert.True(choice.Target == "End" || data.GetNode(choice.Target) != null);
                    Assert.True(choice.Actions == null || choice.Actions.Count == 0, "Talking never grants supplies, payment or quest state.");
                    Assert.True(choice.Predicates == null || choice.Predicates.Count == 0, "The optional service lead does not require a quest.");
                }
            }
            Assert.True(ConversationManager.StartConversation(Worker, Actor));
            foreach (var target in new[] { "Supplies", "Route", "Bodies" })
            {
                int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == target); Assert.That(index, Is.GreaterThanOrEqualTo(0));
                Assert.True(ConversationManager.SelectChoice(index)); Assert.AreEqual(target, ConversationManager.CurrentNode.ID);
                Assert.True(ConversationManager.SelectChoice(0)); Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            }
            StringAssert.Contains("one sumpsieve pad", data.GetNode("Supplies").Text.ToLowerInvariant());
            StringAssert.Contains("one knotflax cord", data.GetNode("Supplies").Text.ToLowerInvariant());
            StringAssert.Contains("two drams", data.GetNode("Supplies").Text.ToLowerInvariant());
            StringAssert.Contains("two salvaged timber", data.GetNode("Supplies").Text.ToLowerInvariant());
            StringAssert.Contains("north", data.GetNode("Route").Text.ToLowerInvariant()); StringAssert.Contains("east", data.GetNode("Route").Text.ToLowerInvariant());
            string directions = data.GetNode("Route").Text;
            StringAssert.DoesNotContain("timber remains", directions, "Dismantling the frame is permanent and the keeper cannot see it.");
            StringAssert.Contains("locker", directions);
            StringAssert.Contains("cord", directions);
            StringAssert.Contains("Concord", data.GetNode("Bodies").Text);
            Assert.AreEqual(0, Pack.Objects.Count); Assert.AreEqual(10, TradeSystem.GetDrams(Actor)); Assert.AreEqual(7, TradeSystem.GetDrams(Worker));
        }
        private string ShelterGreeting()
        {
            Assert.True(ConversationManager.StartConversation(Worker, Actor));
            try
            {
                string text = ConversationManager.CurrentText;
                Assert.AreEqual(text, ConversationManager.CurrentText);
                return text;
            }
            finally { ConversationManager.EndConversation(); }
        }

        private void AtShelter(Action visit)
        {
            var old = SettlementRuntime.ActiveZone;
            try
            {
                var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
                manager.SetActiveZone(Zone);
                SettlementRuntime.ActiveZone = Zone;
                Assert.True(Zone.MoveEntity(Actor, 5, 5));
                Reveal();
                visit();
            }
            finally { SettlementRuntime.ActiveZone = old; }
        }

        [Test] public void SellaDistinguishesAWorkingBenchFromABrokenOneWithoutAssumingWhoBracedIt()
        {
            AtShelter(() =>
            {
                var hp = Actor.GetStat("Hitpoints");
                hp.BaseValue = hp.Max;
                var repair = Bench.GetPart<RepairablePart>();
                repair.Repaired = false;
                string broken = ShelterGreeting();
                repair.Repaired = true;
                string sound = ShelterGreeting();
                Assert.AreNotEqual(broken, sound);
                Assert.That(broken, Does.Match("(?i)timber|haft|brace|split|broken|legs"));
                Assert.That(sound, Does.Match("(?i)bench|dressings?|cord|pad"));
                var authored = ConversationLoader.Get("SoddenSella_1").GetStartNode().Text;
                Service.WorkerID = "another-worker";
                Assert.AreEqual(authored, ShelterGreeting(), "A familiar name cannot establish ownership of this bench.");
            });
        }

        [Test] public void SellaNoticesLostHealthEvenWhenNothingIsBleeding()
        {
            AtShelter(() =>
            {
                var hp = Actor.GetStat("Hitpoints");
                hp.BaseValue = hp.Max;
                string healthy = ShelterGreeting();
                hp.BaseValue = 20;
                string hurt = ShelterGreeting();
                Assert.AreNotEqual(healthy, hurt);
                Assert.AreEqual(20, Actor.GetStatValue("Hitpoints"));
                Assert.AreEqual(10, TradeSystem.GetDrams(Actor));
                Assert.AreEqual(7, TradeSystem.GetDrams(Worker));
            });
        }

        [Test] public void SellaPointsToPortableCareForAnActiveBleedAtABrokenBench()
        {
            AtShelter(() =>
            {
                Bench.GetPart<RepairablePart>().Repaired = false;
                var cord = Supply("KnotflaxCord");
                string hurt = ShelterGreeting();
                var bleed = new BleedingEffect();
                Assert.True(Status.ApplyEffect(bleed));
                string bleeding = ShelterGreeting();
                Assert.AreNotEqual(hurt, bleeding);
                Assert.That(bleeding, Does.Match("(?i)bandage|cord"));
                Assert.AreSame(bleed, Status.GetEffect<BleedingEffect>());
                Assert.That(Pack.Objects, Does.Contain(cord));
                Assert.AreEqual(10, TradeSystem.GetDrams(Actor));
                bleed.Duration = 0;
                Assert.AreEqual(hurt, ShelterGreeting(), "An expired effect may remain attached until cleanup.");
            });
        }

        [Test] public void ActorlessDressingMenuDoesNotThrowOrConsume()
        {
            var dressing = Supply("SoddenFieldDressing");
            Assert.False(WorldInteractionSystem.GatherActions(dressing).Any(a => a.Command == SoddenDressingPart.ApplyCommand));
            Assert.AreEqual(1, Units("SoddenFieldDressing"));
        }
        [Test] public void RepairedBenchMakesOneActualDressingAndPaysItsAssignedWorker()
        {
            Ingredients(2); Assert.True(Prepare());
            Assert.AreEqual(1, Units("SumpsievePad")); Assert.AreEqual(1, Units("KnotflaxCord")); Assert.AreEqual(1, Units("SoddenFieldDressing"));
            Assert.AreEqual(8, TradeSystem.GetDrams(Actor)); Assert.AreEqual(9, TradeSystem.GetDrams(Worker));
            Assert.AreEqual(1, Records("furniture", "SoddenPrepared"));
            Assert.True(Prepare()); Assert.False(Prepare()); Assert.AreEqual(2, Units("SoddenFieldDressing"));
            Assert.AreEqual(6, TradeSystem.GetDrams(Actor)); Assert.AreEqual(11, TradeSystem.GetDrams(Worker));
        }
        [Test] public void BrokenBenchCannotPrepareAndRepairRestoresLastingUse()
        {
            Ingredients(); Bench.GetPart<RepairablePart>().Repaired = false;
            Assert.False(Prepare()); Assert.AreEqual(1, Units("SumpsievePad")); Assert.AreEqual(10, TradeSystem.GetDrams(Actor));
            Supply("SalvagedTimber", 2); Assert.True(Act(Bench, RepairablePart.RepairCommand));
            Assert.True(Bench.GetPart<RepairablePart>().Repaired); Assert.AreEqual(0, Units("SalvagedTimber")); Assert.True(Prepare());
        }
        [TestCase("SumpsievePad")][TestCase("KnotflaxCord")]
        public void MissingIngredientNeverPartlyConsumesOrPays(string missing)
        {
            Ingredients(); foreach (var item in Pack.Objects.Where(e => e.BlueprintName == missing).ToArray()) Pack.RemoveObject(item);
            Assert.False(Prepare()); Assert.AreEqual(0, Units("SoddenFieldDressing")); Assert.AreEqual(10, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(7, TradeSystem.GetDrams(Worker)); Assert.AreEqual(1, Units(missing == "SumpsievePad" ? "KnotflaxCord" : "SumpsievePad"));
            Assert.AreEqual(1, Records("furniture", "SoddenPreparationRejected"));
        }
        [Test] public void QueriesNeverConsumeOrCreateAndMissingActorIsSafe()
        {
            Ingredients(); Assert.True(WorldInteractionSystem.GatherActions(Bench, Actor).Any(a => a.Command == SoddenPreparationPart.PrepareCommand));
            Assert.False(WorldInteractionSystem.GatherActions(Bench).Any(a => a.Command == SoddenPreparationPart.PrepareCommand));
            StringAssert.Contains("sumpsieve", UseGuides.SectionText(Bench, Zone, Zone.GetEntityCell(Bench), Actor));
            Assert.AreEqual(1, Units("SumpsievePad")); Assert.AreEqual(0, Units("SoddenFieldDressing")); Assert.AreEqual(10, TradeSystem.GetDrams(Actor));
        }

        AnnouncementDocument ExamineBench() => ExamineDocumentBuilder.BuildWorld(Bench, Zone, Zone.GetEntityCell(Bench), Actor);

        [Test]
        public void DressingBenchReaderExplainsWhyThePortableAndCombinedTreatmentsDiffer()
        {
            Ingredients();
            var document = ExamineBench();
            var overview = document.Sections.Single(section => section.Heading == "How to use");
            Assert.That(overview.Text, Does.Contain("Prepare dressing").And.Contain("ordinary poison and bleeding together")
                .And.Contain("1 sumpsieve pad").And.Contain("1 knotflax cord").And.Contain("2 drams")
                .And.Not.Contain("bandage"));
            var notes = document.Sections.Single(section => section.Heading == "Use notes");
            Assert.That(notes.DetailsOnly, Is.True);
            string copy = notes.Text.ToLowerInvariant();
            Assert.That(copy, Does.Match(@"sumpsieve pad[^.!?\n]*gas poison"));
            Assert.That(copy, Does.Match(@"bandage[^.!?\n]*bleeding|bleeding[^.!?\n]*bandage"));
            Assert.That(overview.Text, Does.Contain("one action"));
            var service = WorldInteractionSystem.GatherActions(Bench, Actor)
                .Single(a => a.Command == SoddenPreparationPart.PrepareCommand);
            Assert.That(service.Display, Does.Contain("1 sumpsieve pad").And.Contain("1 knotflax cord").And.Contain("2 drams"));
            Assert.That(Units("SumpsievePad"), Is.EqualTo(1));
            Assert.That(Units("KnotflaxCord"), Is.EqualTo(1));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(10));
        }

        [TestCase("cord", "Missing knotflax cord")]
        [TestCase("pad", "Missing sumpsieve pad")]
        [TestCase("poor", "You need 2 drams")]
        [TestCase("full-keeper", "The keeper cannot accept payment")]
        [TestCase("aliased-pad", "Missing sumpsieve pad")]
        public void DressingQuoteAndExamineShareTheSameImmediateBlocker(string condition, string reason)
        {
            if (condition != "cord") Supply("KnotflaxCord");
            if (condition != "pad")
            {
                var pad = Supply("SumpsievePad");
                if (condition == "aliased-pad") Supply("Unrelated").ID = pad.ID;
            }
            if (condition == "poor") TradeSystem.SetDrams(Actor, 1);
            if (condition == "full-keeper") TradeSystem.SetDrams(Worker, int.MaxValue);
            var before = Pack.Objects.ToArray();
            int playerDrams = TradeSystem.GetDrams(Actor), workerDrams = TradeSystem.GetDrams(Worker);
            Probe(_ => Assert.Fail("An availability check created output."));

            var row = WorldInteractionSystem.GatherActions(Bench, Actor).Single(action => action.Name == "SoddenPreparation");
            Assert.That(row.IsDisabled, Is.True);
            Assert.That(row.Command, Is.Not.EqualTo(SoddenPreparationPart.PrepareCommand));
            Assert.That(row.DisabledReason, Does.Contain(reason));
            Assert.That(ExamineBench().Sections.Single(section => section.Heading == "How to use").Text, Does.Contain(reason));
            CollectionAssert.AreEqual(before, Pack.Objects);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(playerDrams));
            Assert.That(TradeSystem.GetDrams(Worker), Is.EqualTo(workerDrams));
            Assert.That(Records("furniture", "SoddenPreparationRejected"), Is.Zero);
        }

        [Test]
        public void MissingOrUnseenKeeperGivesASingleNondisclosingExamineMessage()
        {
            Ingredients();
            Zone.GetEntityCell(Worker).IsVisible = false;
            string hidden = ExamineBench().Sections.Single(section => section.Heading == "How to use").Text;
            Assert.That(hidden, Does.Contain("The dressing service is unavailable").And.Not.Contain("Sella"));
            Assert.That(WorldInteractionSystem.GatherActions(Bench, Actor).Any(a => a.Name == "SoddenPreparation"), Is.False);
            Assert.That(Zone.RemoveEntity(Worker), Is.True);
            Assert.That(ExamineBench().Sections.Single(section => section.Heading == "How to use").Text, Is.EqualTo(hidden));
            Assert.That(Zone.MoveEntity(Actor, 2, 4), Is.True);
            string away = ExamineBench().Sections.Single(section => section.Heading == "How to use").Text;
            Assert.That(away, Does.Contain("you are not beside it").And.Not.Contain("The dressing service is unavailable"));
        }

        [Test]
        public void BrokenBenchKeepsItsActualRepairBillAndSalvageDirectionAboveTheRecipeNotes()
        {
            Bench.GetPart<RepairablePart>().Repaired = false;
            var document = ExamineBench();
            Assert.That(document.Sections.First().Heading, Is.EqualTo("Needs repair"));
            Assert.That(document.Sections.First().Text, Does.Contain("2 salvaged timber").And.Contain("rough field haft"));
            var use = document.Sections.Single(section => section.Heading == "How to use");
            Assert.That(use.Text, Does.Contain("Brace the dressing bench").And.Contain("two stretches east"));
            Assert.That(WorldInteractionSystem.GatherActions(Bench, Actor).Any(a => a.Name == "SoddenPreparation"), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExactSuppliesGiveEitherPortableTreatmentsOrOneCombinedApplication(bool useService)
        {
            Factory.LoadBlueprints(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
            var pad = Factory.CreateEntity("SumpsievePad");
            var cord = Factory.CreateEntity("KnotflaxCord");
            Assert.True(Pack.AddObject(pad));
            Assert.True(Pack.AddObject(cord));
            Assert.True(Status.ApplyEffect(new PoisonedEffect()));
            Assert.True(Status.ApplyEffect(new PoisonedByGasEffect { Duration = 5 }));
            Assert.True(Status.ApplyEffect(new BleedingEffect()));
            int hp = Actor.GetStatValue("Hitpoints");

            if (useService)
            {
                Assert.True(Prepare());
                var dressing = Pack.Objects.Single(e => e.BlueprintName == "SoddenFieldDressing");
                var apply = InventorySystem.GetActions(Actor, dressing).Single(a => a.Command == SoddenDressingPart.ApplyCommand);
                Assert.True(Act(dressing, apply.Command));
                Assert.False(Status.HasEffect<PoisonedEffect>());
                Assert.False(Status.HasEffect<BleedingEffect>());
                Assert.True(Status.HasEffect<PoisonedByGasEffect>());
                Assert.That(Units("SoddenFieldDressing"), Is.Zero);
            }
            else
            {
                Bench.GetPart<RepairablePart>().Repaired = false;
                Assert.False(Prepare());
                var applyPad = InventorySystem.GetActions(Actor, pad).Single(a => a.Command == "ApplyTonic");
                Assert.True(Act(pad, applyPad.Command));
                Assert.False(Status.HasEffect<PoisonedEffect>());
                Assert.False(Status.HasEffect<PoisonedByGasEffect>());
                Assert.True(Status.HasEffect<BleedingEffect>());
                var makeBandage = InventorySystem.GetActions(Actor, cord).Single(a => a.Command == "PrepareRecipe|bandage");
                Assert.True(Act(cord, makeBandage.Command));
                var bandage = Pack.Objects.Single(e => e.BlueprintName == "KnotflaxBandage");
                var applyBandage = InventorySystem.GetActions(Actor, bandage).Single(a => a.Command == "ApplyTonic");
                Assert.True(Act(bandage, applyBandage.Command));
                Assert.False(Status.HasEffect<BleedingEffect>());
                Assert.That(Units("KnotflaxBandage"), Is.Zero);
            }

            Assert.That(Units("SumpsievePad"), Is.Zero);
            Assert.That(Units("KnotflaxCord"), Is.Zero);
            Assert.That(Actor.GetStatValue("Hitpoints"), Is.EqualTo(hp));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(useService ? 8 : 10));
            Assert.That(TradeSystem.GetDrams(Worker), Is.EqualTo(useService ? 9 : 7));
        }

        [Test] public void OuterFailureRestoresExactInputsOutputStackAndBothPurses()
        {
            Ingredients(); var output = Supply("SoddenFieldDressing", 3); Actor.AddPart(new FailAfter());
            Assert.False(Prepare()); Assert.AreEqual(1, Units("SumpsievePad")); Assert.AreEqual(1, Units("KnotflaxCord"));
            Assert.AreEqual(3, output.GetPart<StackerPart>().StackCount); Assert.AreSame(Actor, output.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(10, TradeSystem.GetDrams(Actor)); Assert.AreEqual(7, TradeSystem.GetDrams(Worker)); Assert.AreEqual(0, Records("furniture", "SoddenPrepared"));
        }
        [Test] public void NativeSaveGraphKeepsRepairAndExactWorkerBinding()
        {
            Ingredients(); Assert.True(Prepare());
            using (var stream = new MemoryStream())
            {
                var writer = new SaveWriter(stream); writer.WriteEntityReference(Actor); writer.WriteEntityReference(Bench); writer.WriteEntityReference(Worker); writer.WriteQueuedEntityBodies(); stream.Position = 0;
                var reader = new SaveReader(stream, null); var actor = reader.ReadEntityReference(); var bench = reader.ReadEntityReference(); var worker = reader.ReadEntityReference(); reader.ReadEntityBodies();
                Assert.AreSame(worker, bench.GetPart<SoddenPreparationPart>().Worker); Assert.True(bench.GetPart<RepairablePart>().Repaired);
                Actor = actor; Bench = bench; Worker = worker; Service = bench.GetPart<SoddenPreparationPart>();
                Zone = new Zone("Overworld.15.7.0"); Assert.True(Zone.AddEntity(Actor, 4, 4)); Assert.True(Zone.AddEntity(Bench, 5, 4)); Assert.True(Zone.AddEntity(Worker, 6, 4)); Reveal();
                Ingredients(); Assert.True(Prepare()); Assert.AreEqual(6, TradeSystem.GetDrams(Actor)); Assert.AreEqual(2, Units("SoddenFieldDressing"));
            }
        }
        [TestCase(true, false)][TestCase(false, true)][TestCase(true, true)]
        public void DressingConsumesOneForActualOrdinaryPoisonOrBleedingWithoutHealing(bool poison, bool bleed)
        {
            var dressing = Supply("SoddenFieldDressing", 2);
            if (poison) Status.ApplyEffect(new PoisonedEffect()); if (bleed) Status.ApplyEffect(new BleedingEffect());
            Status.ApplyEffect(new PoisonedByGasEffect { Duration = 5 }); Status.ApplyEffect(new FungalInfectionEffect { Duration = 20 });
            Assert.True(Act(dressing, SoddenDressingPart.ApplyCommand)); Assert.AreEqual(1, Units("SoddenFieldDressing"));
            Assert.False(Status.HasEffect<PoisonedEffect>()); Assert.False(Status.HasEffect<BleedingEffect>());
            Assert.True(Status.HasEffect<PoisonedByGasEffect>()); Assert.True(Status.HasEffect<FungalInfectionEffect>()); Assert.AreEqual(20, Actor.GetStatValue("Hitpoints"));
            Assert.False(Act(dressing, SoddenDressingPart.ApplyCommand)); Assert.AreEqual(1, Units("SoddenFieldDressing")); Assert.AreEqual(1, Records("event", "SoddenDressingApplied"));
        }
        [Test] public void DressingRollbackRestoresSameEffectsAndOnlyTheConsumedUnit()
        {
            var dressing = Supply("SoddenFieldDressing", 2); var poison = new PoisonedEffect(9); var bleed = new BleedingEffect(17);
            Status.ApplyEffect(poison); Status.ApplyEffect(bleed); Actor.AddPart(new FailAfter());
            Assert.False(Act(dressing, SoddenDressingPart.ApplyCommand)); Assert.AreEqual(2, Units("SoddenFieldDressing"));
            Assert.AreSame(poison, Status.GetEffect<PoisonedEffect>()); Assert.AreSame(bleed, Status.GetEffect<BleedingEffect>());
            Assert.AreEqual(9, poison.Duration); Assert.AreEqual(17, bleed.SaveTarget); Assert.AreEqual(0, Records("event", "SoddenDressingApplied"));
        }
    }
}
