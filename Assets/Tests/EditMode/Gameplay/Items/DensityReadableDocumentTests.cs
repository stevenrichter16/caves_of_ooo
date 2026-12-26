using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class DensityReadableDocumentTests
    {
        private EntityFactory factory;
        private Entity actor;
        private Zone zone;

        [SetUp] public void Setup()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
            actor = factory.CreateEntity("Player");
            zone = new Zone("Documents.Test");
            Assert.IsTrue(zone.AddEntity(actor, 10, 10));
            ReadableDocumentCatalog.ResetForTests();
            MessageLog.Clear();
        }

        [TearDown] public void Cleanup()
        { ReadableDocumentCatalog.ResetForTests(); MessageLog.Clear(); }

        [TestCase("01")][TestCase("02")][TestCase("03")][TestCase("04")]
        [TestCase("05")][TestCase("06")][TestCase("07")][TestCase("08")]
        [TestCase("09")][TestCase("10")][TestCase("11")][TestCase("12")][TestCase("13")]
        public void FactoryBook_HasCompleteReadActionAndCanBeReread(string suffix)
        {
            var entry = ReadableDocumentCatalog.Get("codex-" + suffix);
            Assert.IsNotNull(entry);
            var book = factory.CreateEntity(entry.Blueprint);
            Assert.IsTrue(actor.GetPart<InventoryPart>().AddObject(book));
            var part = book.GetPart<ReadableDocumentPart>();
            Assert.IsNotNull(part);
            Assert.AreEqual(entry.Id, part.DocumentId);
            Assert.AreEqual(1, WorldInteractionSystem.GatherActions(book, actor)
                .Count(a => a.Command == "ReadDocument"));
            int hp = actor.GetStatValue("Hitpoints");
            int properties = actor.Properties.Count;
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(part.TryRead(actor, zone));
                string message = MessageLog.ConsumeAnnouncement();
                Assert.AreEqual(entry.Title + "\n\n" + entry.Text, message);
                Assert.Greater(message.Length, 150);
                Assert.IsTrue(actor.GetPart<InventoryPart>().Contains(book));
            }
            Assert.AreEqual(hp, actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(properties, actor.Properties.Count);
        }

        [Test] public void Catalog_HasThirteenCanonicalCopiesAndThreeDistinctLocalRecords()
        {
            // 13 canonical codex copies, 3 Marrowstye receiving records, and the place
            // documents that concerns send the player to read (W1: Gantry's two, Slip's wall;
            // W2: the tare-book, the lodging slate, the tenth survey; W3: the first cord, the counter ledger),
            // and the 15 wayside notes waysites leave in wild chunks (Docs/CHUNK-ACTIVITY.md §3.3).
            Assert.AreEqual(39, ReadableDocumentCatalog.All.Count);
            CollectionAssert.IsEmpty(ReadableDocumentCatalog.Validate());
            Assert.AreEqual(39, ReadableDocumentCatalog.All.Select(x => x.Id).Distinct().Count());
            Assert.AreEqual(39, ReadableDocumentCatalog.All.Select(x => x.Blueprint).Distinct().Count());
            string story = ReadableDocumentCatalog.All.Single(x => x.Blueprint == "Codex12").Text;
            StringAssert.Contains("No adult in Sill believes it.\n\nLong ago and downriver", story);
            StringAssert.DoesNotContain("the player", story);
            var canonical = Enumerable.Range(1, 13).Select(i => "Codex" + i.ToString("00")).ToArray();
            CollectionAssert.AreEquivalent(canonical.Concat(new[] { "CurationTransferDocket", "CurationDiscrepancyReport", "CurationAnnexPlacard",
                "GantryManifestCopy", "GantryTitheRoll", "SlipNameWall", "WellmeetTareBook", "WellmeetLodgingSlate", "LedgerSurveySheet", "FirstTentOathCord", "CounterLastLedger" })
                .Concat(DensityReadableDocumentAdversarialTests.WaysiteNotes), ReadableDocumentCatalog.All.Select(x => x.Blueprint));
            foreach (var entry in ReadableDocumentCatalog.All)
            {
                if (canonical.Contains(entry.Blueprint)) StringAssert.StartsWith("Lore/Codex/", entry.Source);
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Title));
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Source));
                Assert.Greater(entry.Text.Length, 100);
            }
        }

        [TestCase(0, true)][TestCase(1, true)][TestCase(2, false)][TestCase(8, false)]
        public void WorldRead_RequiresActualNearbyMembership(int distance, bool allowed)
        {
            var book = factory.CreateEntity("Codex01");
            Assert.IsTrue(zone.AddEntity(book, 10 + distance, 10));
            Assert.AreEqual(allowed, book.GetPart<ReadableDocumentPart>().TryRead(actor, zone));
            Assert.AreEqual(allowed, MessageLog.HasPendingAnnouncement);
            Assert.IsNotNull(zone.GetEntityCell(book));
        }

        [Test] public void RemovedBook_RefusesAfterActionMenuWasBuilt()
        {
            var book = factory.CreateEntity("Codex01");
            var inventory = actor.GetPart<InventoryPart>();
            Assert.IsTrue(inventory.AddObject(book));
            Assert.IsTrue(WorldInteractionSystem.GatherActions(book, actor).Any(a => a.Command == "ReadDocument"));
            inventory.RemoveObject(book);
            Assert.IsFalse(book.GetPart<ReadableDocumentPart>().TryRead(actor, zone));
            Assert.IsFalse(MessageLog.HasPendingAnnouncement);
        }

        [Test] public void OrdinaryItem_OffersNoDocumentAction()
        {
            var dagger = factory.CreateEntity("Dagger");
            Assert.IsFalse(WorldInteractionSystem.GatherActions(dagger, actor).Any(a => a.Command == "ReadDocument"));
        }

        [Test] public void UnknownDocument_RefusesWithoutInventingText()
        {
            var book = factory.CreateEntity("Codex01");
            Assert.IsTrue(actor.GetPart<InventoryPart>().AddObject(book));
            book.GetPart<ReadableDocumentPart>().DocumentId = "not-a-document";
            Assert.IsFalse(book.GetPart<ReadableDocumentPart>().TryRead(actor, zone));
            Assert.IsFalse(MessageLog.HasPendingAnnouncement);
        }

        [Test] public void InventoryAction_DispatchesReadAndLeavesOtherCommandsAlone()
        {
            var book = factory.CreateEntity("Codex01");
            Assert.IsTrue(actor.GetPart<InventoryPart>().AddObject(book));
            var e = GameEvent.New("InventoryAction");
            e.SetParameter("Actor", (object)actor); e.SetParameter("Zone", (object)zone);
            e.SetParameter("Command", "ReadDocument");
            Assert.IsFalse(book.FireEventAndRelease(e));
            Assert.IsTrue(MessageLog.HasPendingAnnouncement);
            MessageLog.Clear();
            e = GameEvent.New("InventoryAction"); e.SetParameter("Command", "NotRead");
            Assert.IsTrue(book.GetPart<ReadableDocumentPart>().HandleEvent(e)); e.Release();
            Assert.IsFalse(MessageLog.HasPendingAnnouncement);
        }
    }

    public sealed class StoredDocumentTests : FiftyWorldFixture
    {
        const string Tally = "WaysiteNoteDrover3";
        const string TallyId = "waysite-drover-3";
        NarrativeStatePart previous;
        NarrativeStatePart facts;

        [SetUp] public void BeginReading()
        {
            previous = NarrativeStatePart.Current;
            facts = NarrativeStatePart.Current = new NarrativeStatePart();
            Actor.SetTag("Player");
            var at = Zone.GetCell(11, 10);
            at.Explored = at.IsVisible = true;
            MessageLog.Clear();
        }

        [TearDown] public void FinishReading()
        {
            NarrativeStatePart.Current = previous;
            MessageLog.Clear();
        }

        IInventoryCommand Offer(Entity item, Entity holder)
            => ReadableDocumentPart.OfferStoredRead(Actor, Zone, holder, item);

        void Unread()
        {
            Assert.AreEqual(0, facts.GetFact(ReadableDocumentPart.ReadFact(TallyId)));
            Assert.False(MessageLog.HasPendingAnnouncement);
        }

        [TestCase("Sack", false)]
        [TestCase("CampBox", true)]
        [TestCase("BaseChest", true)]
        [TestCase("WovenBasket", true)]
        [TestCase("FieldSatchel", true)]
        public void ReadEveryPortableDocumentTwiceWithoutTakingIt(string blueprint, bool carried)
        {
            var holder = carried ? Carry(blueprint) : Place(blueprint);
            var bin = holder.GetPart<ContainerPart>();
            int portable = 0, fixedCount = 0;
            CollectionAssert.AreEquivalent(Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("ReadableDocument"))
                .Select(b => b.Name), ReadableDocumentCatalog.All.Select(d => d.Blueprint));
            foreach (var entry in ReadableDocumentCatalog.All)
            {
                var item = Factory.CreateEntity(entry.Blueprint);
                bool mobile = item.GetPart<PhysicsPart>().Takeable;
                Assert.True(bin.AddItem(item), entry.Blueprint);
                int weight = Pack.GetCarriedWeight(), tick = Clock.TickCount;
                if (!mobile)
                {
                    fixedCount++;
                    Assert.IsNull(Offer(item, holder), entry.Blueprint);
                }
                else
                {
                    portable++;
                    for (int attempt = 0; attempt < 2; ++attempt)
                    {
                        var read = Offer(item, holder);
                        Assert.NotNull(read, entry.Blueprint);
                        Assert.False(MessageLog.HasPendingAnnouncement);
                        var result = InventorySystem.ExecuteCommand(read, Actor, Zone);
                        Assert.True(result.Success, entry.Blueprint + " " + result.ErrorMessage);
                        Assert.AreEqual(entry.Title + "\n\n" + entry.Text, MessageLog.ConsumeAnnouncement());
                        Assert.AreEqual(1, facts.GetFact(ReadableDocumentPart.ReadFact(entry.Id)));
                        Assert.AreSame(item, bin.Contents.Single());
                        Assert.AreSame(holder, item.GetPart<PhysicsPart>().InInventory);
                        Assert.False(Pack.Contains(item));
                        Assert.AreEqual(weight, Pack.GetCarriedWeight());
                        Assert.AreEqual(tick, Clock.TickCount);
                    }
                }
                Assert.True(bin.RemoveItem(item));
            }
            Assert.AreEqual(30, portable);
            Assert.AreEqual(9, fixedCount);
        }

        [Test]
        public void EveryDocumentOnTheGroundReadsThroughTheFreeCommandIncludingFixedCopies()
        {
            foreach (var entry in ReadableDocumentCatalog.All)
            {
                var copy = Place(entry.Blueprint);
                var read = WorldInteractionSystem.GatherActions(copy, Actor).Single(a => a.Command == "ReadDocument");
                Assert.AreEqual(ActionTime.Free, read.Time, entry.Blueprint);
                Assert.True(Act(copy, read.Command), entry.Blueprint);
                Assert.AreEqual(entry.Title + "\n\n" + entry.Text, MessageLog.ConsumeAnnouncement());
                Assert.AreEqual(1, facts.GetFact(ReadableDocumentPart.ReadFact(entry.Id)));
                Assert.True(Zone.RemoveEntity(copy));
            }
        }

        [Test]
        public void AFullPackDoesNotBlockReadingOrTeachByPreview()
        {
            var holder = Place("Sack");
            var tally = Factory.CreateEntity(Tally);
            Assert.True(holder.GetPart<ContainerPart>().AddItem(tally));
            Pack.MaxWeight = 0;
            var read = Offer(tally, holder);
            Assert.NotNull(read);
            Unread();
            Assert.True(InventorySystem.ExecuteCommand(read, Actor, Zone).Success);
            Assert.AreEqual(1, facts.GetFact(ReadableDocumentPart.ReadFact(TallyId)));
            Assert.True(holder.GetPart<ContainerPart>().Contents.Contains(tally));
        }

        [TestCase("FireMoss")][TestCase("GodRecipeBook")]
        public void OtherItemsDoNotOfferAStory(string blueprint)
        {
            var holder = Place("Sack");
            var item = Factory.CreateEntity(blueprint);
            Assert.NotNull(item);
            Assert.True(holder.GetPart<ContainerPart>().AddItem(item));
            Assert.IsNull(Offer(item, holder));
            Unread();
        }

        [TestCase("pack")][TestCase("ground")][TestCase("hidden")][TestCase("page")][TestCase("moved")]
        public void InterruptingOrdinaryReadingNeverShowsTheStoryOrTeachesIt(string change)
        {
            var item = change == "pack" ? Carry(Tally) : Place(Tally);
            if (change == "pack" || change == "ground") FailAfter();
            else Actor.AddPart(new KindlingCallbackPart { Callback = () =>
            {
                if (change == "hidden") Zone.GetEntityCell(item).IsVisible = false;
                if (change == "page") item.GetPart<ReadableDocumentPart>().DocumentId = "codex-01";
                if (change == "moved") Zone.RemoveEntity(item);
            } });
            Assert.False(Act(item, "ReadDocument"));
            Unread();
        }

        [Test]
        public void StoredChoiceRechecksCustody([Values(false,true)] bool late,
            [Values("lock","hide","reserve","swap","alias","moved","changed","other","taken","list","owner","payload")] string change)
        {
            var holder = Place("Sack");
            var item = Factory.CreateEntity(Tally);
            var bin = holder.GetPart<ContainerPart>();
            Assert.True(bin.AddItem(item));
            var read = Offer(item, holder);
            Assert.NotNull(read);
            void Change()
            {
                switch (change)
                {
                    case "lock": bin.Locked = true; break;
                    case "hide": Zone.GetEntityCell(holder).IsVisible = false; break;
                    case "reserve": holder.AddPart(new LocalPorterReservationPart()); break;
                    case "swap": bin.Contents[0] = Factory.CreateEntity(Tally); break;
                    case "alias": Carry("FireMoss").ID = item.ID; break;
                    case "moved": Zone.RemoveEntity(holder); break;
                    case "changed": item.ID += "-changed"; break;
                    case "other": item.GetPart<PhysicsPart>().InInventory = Actor; break;
                    case "taken": bin.RemoveItem(item); Pack.AddObject(item); break;
                    case "list": bin.Contents = bin.Contents.ToList(); break;
                    case "owner": holder.ID += "-changed"; break;
                    case "payload": item.GetPart<ReadableDocumentPart>().DocumentId = "codex-01"; break;
                }
            }
            if (late) Actor.AddPart(new KindlingCallbackPart { Callback = Change });
            else Change();
            Assert.False(InventorySystem.ExecuteCommand(read, Actor, Zone).Success);
            Unread();
            Assert.AreEqual(0, facts.GetFact(ReadableDocumentPart.ReadFact("codex-01")));
            if (change == "taken") Assert.True(Pack.Contains(item));
        }
    }
}
