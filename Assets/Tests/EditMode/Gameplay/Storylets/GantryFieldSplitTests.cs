using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GantryFieldSplitTests
    {
        private const string Command = "GantrySplitSand";
        private const string Gantry = "Overworld.7.8.0";
        private const string Manifest = "gantry.manifest";
        private HotbarSaveFixture scope;
        private OverworldZoneManager world;
        private EntityFactory factory;
        private Entity player, sack, recipient;
        private RegionalRequestPart request;
        private RegionalSituationDefinition job;
        private Zone field;

        [SetUp]
        public void SetUp()
        {
            scope = new HotbarSaveFixture(false, false);
            CinderholdCompositionTests.LoadLoot();
            factory = GrovelandsCompositionTests.Factory();
            world = OverworldZoneManager.CreateDetached(factory, 64);
            player = factory.CreateEntity("Player");
            StoryletPart.Current = new StoryletPart();
            StoryletPart.LocalPlayer = player;
            NarrativeStatePart.Current = new NarrativeStatePart();
            MorrowfastContent.EnsureRegistered();
            job = RegionalSituations.Find("wellmeet-filters");
            var town = world.GetZone(job.RecipientZoneId);
            recipient = town.GetReadOnlyEntities().Single(e => e.GetPart<RegionalRequestPart>()?.DefinitionId == job.Id);
            request = recipient.GetPart<RegionalRequestPart>();
            StandBy(recipient);
            Assert.IsTrue(request.TryAct(player, town, "accept"));
            field = world.GetZone(job.SourceZoneId);
            sack = field.GetReadOnlyEntities().Single(e => e.ID == RegionalSituations.SourceId(job, world.WorldSeed));
            StandBy(sack);
            NarrativeStatePart.Current.SetFact(ConcernRegistry.ApproachFact(Manifest), 1);
            NarrativeStatePart.Current.SetFact(ReadableDocumentPart.ReadFact("gantry-manifest"), 1);
            world.SettlementManager.SetCondition(Gantry, "Gantry.ManifestEntered", true);
        }

        [TearDown]
        public void TearDown()
        {
            scope?.Dispose();
            LootTableRegistry.ResetForTests();
        }

        private void StandBy(Entity target)
        {
            var zone = world.CachedZones.Values.Single(z => z.GetEntityCell(target) != null);
            var at = zone.GetEntityCell(target);
            var open = CinderholdCompositionTests.Neighbors(at.X, at.Y).Select(p => zone.GetCell(p.x, p.y))
                .First(c => c != null && !c.BlocksMovement());
            world.ActiveZone?.RemoveEntity(player);
            Assert.IsTrue(zone.AddEntity(player, open.X, open.Y));
            world.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            at.IsVisible = at.Explored = true;
        }

        private bool Offered() => WorldInteractionSystem.GatherCellActions(sack, field.GetEntityCell(sack), player)
            .Any(row => row.Command == Command && !row.IsDisabled);
        private bool Split() => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(sack, Command), player, field).Success;
        private static int Units(Entity holder, string blueprint) => holder.GetPart<InventoryPart>().Objects
            .Where(item => item.BlueprintName == blueprint).Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);

        [TestCase("declined")]
        [TestCase("five")]
        [TestCase("conflicting-count")]
        [TestCase("missing-document")]
        [TestCase("missing-place-backing")]
        [TestCase("hidden")]
        [TestCase("remote")]
        [TestCase("carried")]
        [TestCase("unaccepted")]
        [TestCase("paid")]
        [TestCase("retired-claim")]
        [TestCase("dead-merchant")]
        [TestCase("transplanted-part")]
        [TestCase("doubled-cargo")]
        [TestCase("swapped-cargo")]
        public void InvalidRegimeOrPhysicalClaimCannotSplit(string invalid)
        {
            string act = "regional:" + request.InstanceId;
            var cell = field.GetEntityCell(sack);
            switch (invalid)
            {
                case "declined": NarrativeStatePart.Current.ClearFact(ConcernRegistry.ApproachFact(Manifest)); break;
                case "five":
                    world.SettlementManager.SetCondition(Gantry, "Gantry.ManifestEntered", false);
                    world.SettlementManager.SetCondition(Gantry, "Gantry.ShortCountSigned", true);
                    NarrativeStatePart.Current.SetFact(ConcernRegistry.ApproachFact(Manifest), 2);
                    NarrativeStatePart.Current.SetFact(ConcernRegistry.DoneFact(Manifest, "sign"), 1);
                    break;
                case "conflicting-count": world.SettlementManager.SetCondition(Gantry, "Gantry.ShortCountSigned", true); break;
                case "missing-document": NarrativeStatePart.Current.ClearFact(ReadableDocumentPart.ReadFact("gantry-manifest")); break;
                case "missing-place-backing": world.SettlementManager.SetCondition(Gantry, "Gantry.ManifestEntered", false); break;
                case "hidden": cell.IsVisible = false; break;
                case "remote": StandBy(recipient); break;
                case "carried": Assert.IsTrue(InventorySystem.ExecuteCommand(new PickupCommand(sack),player,field).Success); break;
                case "unaccepted": request.Accepted = false; break;
                case "paid": player.IntProperties["RegionalSituationComplete:" + request.InstanceId] = 1; break;
                case "retired-claim": Assert.IsTrue(StoryletPart.Current.CloseAct(act)); break;
                case "dead-merchant": recipient.GetStat("Hitpoints").BaseValue = 0; break;
                case "transplanted-part": request.RecipientId = "another-merchant"; break;
                case "doubled-cargo":
                case "swapped-cargo":
                    var clone = sack.CloneForStack();
                    clone.ID = sack.ID;
                    if (invalid == "swapped-cargo") Assert.IsTrue(field.RemoveEntity(sack));
                    Assert.IsTrue(field.AddEntity(clone, cell.X, cell.Y));
                    if (invalid == "swapped-cargo") sack = clone;
                    break;
            }
            Assert.IsFalse(Offered());
            int sand = Units(player,"SilverSand");
            var note = RegionalSituationNotes.Read(player).Single();
            Assert.IsFalse(Split());
            Assert.AreEqual(sand, Units(player,"SilverSand"));
            Assert.AreEqual(note, RegionalSituationNotes.Read(player).Single());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SameParcelDroppedElsewhereInFieldCannotSplitUntilItReturnsToBank(bool legacy)
        {
            if (legacy)
            {
                var handling = sack.GetPart<RegionalCargoPart>();
                handling.BankX = handling.BankY = -1;
            }
            var bank = field.GetEntityCell(sack);
            Assert.IsTrue(Offered());
            Assert.IsTrue(InventorySystem.ExecuteCommand(new PickupCommand(sack),player,field).Success);
            var clearing = field.GetCell(bank.X + 8,bank.Y);
            field.RemoveEntity(player);
            Assert.IsTrue(field.AddEntity(player,clearing.X,clearing.Y));
            clearing.IsVisible = clearing.Explored = true;
            Assert.IsTrue(InventorySystem.ExecuteCommand(new DropCommand(sack),player,field).Success);
            Assert.IsFalse(Offered());
            Assert.IsFalse(Split());
            Assert.IsTrue(InventorySystem.ExecuteCommand(new PickupCommand(sack),player,field).Success);
            field.RemoveEntity(player);
            Assert.IsTrue(field.AddEntity(player,bank.X,bank.Y));
            Assert.IsTrue(InventorySystem.ExecuteCommand(new DropCommand(sack),player,field).Success);
            Assert.IsTrue(Offered());
            Assert.IsTrue(Split());
        }

        [Test]
        public void MissingSecondPoundRestoresExistingPackStackAndSeal()
        {
            var pack = player.GetPart<InventoryPart>();
            var existing = factory.CreateEntity("SilverSand");
            Assert.IsTrue(pack.AddObject(existing));
            pack.MaxWeight = pack.GetCarriedWeight() + 1;
            var bank = field.GetEntityCell(sack);
            var note = RegionalSituationNotes.Read(player).Single();
            Assert.IsFalse(Offered());
            Assert.IsFalse(Split());
            Assert.That(pack.Objects.Single(e => e.BlueprintName == "SilverSand"), Is.SameAs(existing));
            Assert.AreEqual(1, Units(player, "SilverSand"));
            Assert.AreSame(bank, field.GetEntityCell(sack));
            Assert.IsTrue(request.Accepted);
            Assert.AreEqual(note, RegionalSituationNotes.Read(player).Single());
        }

        private sealed class InterceptSplit : IInventoryCommand
        {
            private readonly PerformInventoryActionCommand split;
            private readonly Action intervene;
            internal InterceptSplit(Entity target, Action intervene)
            {
                split = new PerformInventoryActionCommand(target,Command);
                this.intervene = intervene;
            }
            public string Name => "TestInterveningSandClaim";
            public InventoryValidationResult Validate(InventoryContext context) => split.Validate(context);
            public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction tx)
            {
                var staged = split.Execute(context,tx);
                Assert.IsTrue(staged.Success);
                intervene();
                return staged;
            }
        }

        [TestCase("move")]
        [TestCase("ledger")]
        [TestCase("recipient")]
        public void LastMomentChangeRollsBackUnitsWithoutUndoingIndependentAction(string change)
        {
            var pack = player.GetPart<InventoryPart>();
            Assert.IsTrue(pack.AddObject(factory.CreateEntity("SilverSand")));
            var bank = field.GetEntityCell(sack);
            var originalNote = RegionalSituationNotes.Read(player).Single();
            var command = new InterceptSplit(sack, () =>
            {
                if (change == "move") StandBy(recipient);
                else if (change == "ledger") StoryletPart.Current.RefuseAct("regional:" + request.InstanceId);
                else world.CachedZones[job.RecipientZoneId].RemoveEntity(recipient);
            });
            Assert.IsFalse(InventorySystem.ExecuteCommand(command,player,field).Success);
            Assert.AreSame(bank, field.GetEntityCell(sack));
            Assert.AreEqual(1, Units(player,"SilverSand"));
            Assert.AreEqual(originalNote, RegionalSituationNotes.Read(player).Single());
            Assert.IsFalse(request.Completed);
            if (change == "recipient") Assert.IsNull(world.CachedZones[job.RecipientZoneId].GetEntityCell(recipient));
            if (change == "move") Assert.IsNotNull(world.CachedZones[job.RecipientZoneId].GetEntityCell(player));
            if (change == "ledger") Assert.That(StoryletPart.Current.GetClosure("regional:" + request.InstanceId).State, Is.EqualTo(ClosureState.Refused));
        }

        [Test]
        public void SavedOriginalSplitsOnceAndClosedRequestCannotRearmAfterReload()
        {
            var state = new Entity { ID = "world" };
            state.AddPart(StoryletPart.Current);
            state.AddPart(NarrativeStatePart.Current);
            void Reload()
            {
                var saved = GameSessionState.Capture("gantry-sand","test",world,null,player,world:state);
                using var stream = new MemoryStream();
                saved.Save(new SaveWriter(stream));
                stream.Position = 0;
                var loaded = GameSessionState.Load(new SaveReader(stream,factory));
                state = loaded.World;
                StoryletPart.Current = state.GetPart<StoryletPart>();
                NarrativeStatePart.Current = state.GetPart<NarrativeStatePart>();
                player = loaded.Player;
                StoryletPart.LocalPlayer = player;
                world = loaded.ZoneManager;
                field = world.CachedZones[job.SourceZoneId];
                world.SetActiveZone(field);
                SettlementRuntime.ActiveZone = field;
                var town = world.CachedZones[job.RecipientZoneId];
                recipient = town.GetReadOnlyEntities().Single(e => e.GetPart<RegionalRequestPart>()?.DefinitionId == job.Id);
                request = recipient.GetPart<RegionalRequestPart>();
            }
            string id = sack.ID;
            Reload();
            sack = field.GetReadOnlyEntities().Single(e => e.ID == id);
            StandBy(sack);
            Assert.IsTrue(Offered());
            Assert.IsTrue(Split());
            string note = RegionalSituationNotes.Read(player).Single();
            Reload();
            Assert.IsFalse(field.GetReadOnlyEntities().Any(e => e.ID == id));
            Assert.AreEqual(2, Units(player, "SilverSand"));
            Assert.That(StoryletPart.Current.GetClosure("regional:" + request.InstanceId)?.State, Is.EqualTo(ClosureState.Closed));
            StandBy(recipient);
            Assert.IsFalse(request.TryAct(player, world.CachedZones[job.RecipientZoneId], "deliver"));
            Assert.IsFalse(request.TryAct(player, world.CachedZones[job.RecipientZoneId], "accept"));
            Assert.That(RegionalSituationNotes.Read(player).Single(), Is.EqualTo(note));
        }

        [Test]
        public void OriginalGroundSackSplitsWithoutFullPickupAndSettlesWithoutWages()
        {
            var pack = player.GetPart<InventoryPart>();
            pack.MaxWeight = pack.GetCarriedWeight() + 2;
            int sand = Units(player, "SilverSand"), stock = Units(recipient, "SilverSand");
            int clay = Units(player, "FireClay"), purse = TradeSystem.GetDrams(player);
            Assert.That(Offered(), Is.True, "Backing six and accepting the contract should expose the split on the actual visible field parcel.");
            Assert.IsTrue(Split());
            Assert.AreEqual(sand + 2, Units(player, "SilverSand"));
            Assert.AreEqual(stock, Units(recipient, "SilverSand"));
            Assert.AreEqual(clay, Units(player, "FireClay"));
            Assert.AreEqual(purse, TradeSystem.GetDrams(player));
            Assert.IsNull(field.GetEntityCell(sack));
            Assert.IsFalse(request.Accepted);
            Assert.IsTrue(request.Completed);
            Assert.That(RegionalSituationNotes.Read(player).Single(), Does.Contain("split"));
            Assert.IsFalse(Split());
        }
    }
}
