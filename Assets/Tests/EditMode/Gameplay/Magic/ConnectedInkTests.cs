using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class MeasuredGrimoireInkTests : FiftyWorldFixture
    {
        private const string Ink = "iron-gall-ink";
        private const string Measured = "ReinkGrimoire|measured|";
        private const string Bottle = "BottleWritingInk|";

        [TestCase(1)]
        [TestCase(3)]
        public void OldVialCanBottleOneExactUnitWithItsLabelAndNoWalletCredit(int count)
        {
            var legacy = Carry("InkVial");
            legacy.GetPart<StackerPart>().StackCount = count;
            legacy.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "for the road" });
            int ink = RentalSystem.GetInk(Actor), drams = TradeSystem.GetDrams(Actor);
            var row = Actions(legacy).Single(action => action.Command.StartsWith(Bottle, StringComparison.Ordinal));
            Assert.That(row.Display, Does.Contain("25 blots"));
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.True(Act(legacy, row.Command));
            Assert.That(Count("InkVial"), Is.EqualTo(count - 1));
            Assert.False(Act(legacy, row.Command));
            var vial = Pack.Objects.Single(item => item.BlueprintName == "WritingInkVial");
            Assert.That(Units(vial), Is.EqualTo(25));
            Assert.That(vial.GetPart<LiquidVesselPart>().LiquidId, Is.EqualTo(Ink));
            Assert.That(vial.GetPart<StorageLabelPart>()?.Text, Is.EqualTo("for the road"));
            Assert.That(vial.GetPart<StorageLabelPart>()?.ColorIndex, Is.EqualTo(3));
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(ink));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(drams));
            Assert.False(Act(vial, "UseInkVial"));
            if (count > 1)
            {
                Assert.True(Act(legacy, "UseInkVial"));
                Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(ink + 25));
            }
        }

        [Test]
        public void ChangedDenominationCannotUseAnEarlierBottlingQuote()
        {
            var legacy = Carry("InkVial");
            string command = Choice(legacy, Bottle);
            legacy.GetPart<InkVialPart>().InkAmount = 10;
            Assert.False(Act(legacy, command));
            Assert.False(Actions(legacy).Any(action => action.Command.StartsWith(Bottle, StringComparison.Ordinal)));
            Assert.That(Count("InkVial"), Is.EqualTo(1));
            Assert.That(Count("WritingInkVial"), Is.Zero);
        }

        [Test]
        public void AReservedShipmentVialCannotUseAnEarlierBottlingQuote()
        {
            var legacy = Carry("InkVial");
            string command = Choice(legacy, Bottle);
            legacy.AddPart(new LocalPorterReservationPart { Ledger = Actor, OrderID = "booked" });
            Assert.False(Act(legacy, command));
            Assert.False(Actions(legacy).Any(action => action.Command.StartsWith(Bottle, StringComparison.Ordinal)));
            Assert.That(Count("InkVial"), Is.EqualTo(1));
            Assert.That(Count("WritingInkVial"), Is.Zero);
        }

        [Test]
        public void OldVialSwapRefundsOnlyAfterRevokingTheMovedOutput()
        {
            var legacy = Carry("InkVial");
            legacy.GetPart<StackerPart>().StackCount = 3;
            var chest = Place("Chest", 10, 11).GetPart<ContainerPart>();
            var move = new StoreNewVial { Pack = Pack, Chest = chest };
            Actor.AddPart(move);
            Assert.False(Act(legacy, Choice(legacy, Bottle)));
            Assert.True(move.Stored);
            Assert.That(chest.Contents, Is.Empty);
            Assert.That(Count("WritingInkVial"), Is.Zero);
            Assert.That(Count("InkVial"), Is.EqualTo(3));
        }

        [Test]
        public void OldWalletActionCannotSpendTheReservedRemainderDuringBottling()
        {
            var legacy = Carry("InkVial");
            legacy.GetPart<StackerPart>().StackCount = 3;
            var probe = new NestedWalletUse { Vial = legacy };
            Actor.AddPart(probe);
            int before = RentalSystem.GetInk(Actor);
            Assert.That(Act(legacy, Choice(legacy, Bottle)), Is.True);
            Assert.That(probe.Attempted, Is.True);
            Assert.That(Count("InkVial"), Is.EqualTo(2));
            Assert.That(Count("WritingInkVial"), Is.EqualTo(1));
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(before));
        }

        private sealed class NestedWalletUse : Part
        {
            internal Entity Vial;
            internal bool Attempted;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "AfterInventoryAction" || Attempted) return true;
                Attempted = true;
                var use = GameEvent.New("InventoryAction");
                use.SetParameter("Actor", ParentEntity);
                use.SetParameter("Command", "UseInkVial");
                return Vial.FireEventAndRelease(use);
            }
        }

        [TestCase(9, 12, 10, 7)]
        [TestCase(0, 12, 2, 2)]
        [TestCase(0, 25, 5, 0)]
        [TestCase(0, 30, 5, 5)]
        public void ReinkingSpendsOnlyWholeDosesFromTheSelectedVessel(int before, int volume, int after, int remaining)
        {
            var book = Carry("ShatteredRimeGrimoire");
            var charge = book.GetPart<GrimoireChargePart>();
            charge.Charges = before;
            var flask = Flask(volume, Ink, Math.Max(12, volume));
            var other = Flask(11, Ink);
            var row = Actions(book).Single(action => action.Command.StartsWith(Measured, StringComparison.Ordinal)
                && action.Command.EndsWith("|" + Id(flask), StringComparison.Ordinal));
            Assert.That(row.Display, Does.Contain((volume - remaining) + " blots"));
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.True(Act(book, row.Command));
            Assert.That(charge.Charges, Is.EqualTo(after));
            Assert.That(Units(flask), Is.EqualTo(remaining));
            Assert.That(flask.GetPart<LiquidVesselPart>().LiquidId, Is.EqualTo(remaining > 0 ? Ink : ""));
            Assert.That(Units(other), Is.EqualTo(11));
            Assert.True(Pack.Objects.Contains(flask));
            Assert.False(Act(book, row.Command));
            var saved = PartRoundTripHelper.RoundTripEntityViaTokenGraph(flask).GetPart<LiquidVesselPart>();
            Assert.That(saved.Volume, Is.EqualTo(remaining));
            Assert.That(saved.LiquidId, Is.EqualTo(remaining > 0 ? Ink : ""));
        }

        [Test]
        public void MixedAndShortVesselsRefuseAndTheExactMeasureSurvivesCancellation()
        {
            var book = Carry("ShatteredRimeGrimoire");
            var charge = book.GetPart<GrimoireChargePart>();
            charge.Charges = 9;
            var wrong = Flask(12, "bog-mire");
            var shortFlask = Flask(4, Ink);
            Assert.False(Actions(book).Any(action => action.Command.StartsWith(Measured, StringComparison.Ordinal)));
            var exact = Flask(8, Ink);
            string command = Choice(book, Measured);
            FailAfter();
            Assert.False(Act(book, command));
            Assert.That(charge.Charges, Is.EqualTo(9));
            Assert.That(Units(exact), Is.EqualTo(8));
            Assert.That(Units(shortFlask), Is.EqualTo(4));
            Assert.That(Units(wrong), Is.EqualTo(12));
        }

        [TestCase("StormAnvilGrimoire")]
        [TestCase("HangingBoltGrimoire")]
        [TestCase("RenderedSteamGrimoire")]
        [TestCase("ScaldingVeilGrimoire")]
        [TestCase("FulminationGrimoire")]
        [TestCase("ShatteredRimeGrimoire")]
        [TestCase("StillHeartGrimoire")]
        [TestCase("VerdigrisBloomGrimoire")]
        [TestCase("HollowCoinGrimoire")]
        [TestCase("SunderingWordGrimoire")]
        [TestCase("BloodletterLedgerGrimoire")]
        public void EachChargedGrimoireAcceptsOneMeasuredDose(string blueprint)
        {
            var book = Carry(blueprint);
            var charge = book.GetPart<GrimoireChargePart>();
            charge.Charges = 9;
            var source = Flask(6, Ink);
            Assert.True(Act(book, Choice(book, Measured)));
            Assert.That(charge.Charges, Is.EqualTo(10));
            Assert.That(Units(source), Is.EqualTo(1));
            Assert.False(Actions(book).Any(action => action.Command.StartsWith(Measured, StringComparison.Ordinal)));
        }

        [TestCase("LiquidFlask")]
        [TestCase("TonicFlask")]
        [TestCase("ClayFlask")]
        [TestCase("GreybladderCup")]
        public void AnyOrdinaryVesselWithRoomForOneDoseCanPay(string blueprint)
        {
            var book = Carry("ShatteredRimeGrimoire");
            book.GetPart<GrimoireChargePart>().Charges = 9;
            var source = Carry(blueprint);
            var liquid = source.GetPart<LiquidVesselPart>();
            liquid.LiquidId = Ink;
            liquid.Volume = Math.Min(liquid.Capacity, 5);
            bool fits = liquid.Volume == 5;
            var rows = Actions(book).Where(action => action.Command.StartsWith(Measured, StringComparison.Ordinal)).ToArray();
            Assert.That(rows.Length, Is.EqualTo(fits ? 1 : 0));
            if (fits)
            {
                Assert.True(Act(book, rows[0].Command));
                Assert.That(liquid.Volume, Is.Zero);
                Assert.That(liquid.LiquidId, Is.Empty);
            }
        }

        [Test]
        public void MeasuredDeskBatchTransfersAndReinksThroughAnOrdinaryFlask()
        {
            var desk = DeskReady();
            Assert.True(Act(desk, Choice(desk, "PrepareBotanicalMeasuredInk")));
            var vial = Pack.Objects.Single(item => item.BlueprintName == "WritingInkVial");
            Assert.That(Units(vial), Is.EqualTo(25));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(7));
            Assert.That(Count("InkVial") + Count("SootrootPulp") + Count("PitchpodResin"), Is.Zero);
            Assert.False(Act(vial, "UseInkVial"));
            var flask = Flask(0);
            Assert.True(Act(vial, Choice(vial, "TransferLiquid|")));
            Assert.That(Units(flask), Is.EqualTo(12));
            Assert.That(Units(vial), Is.EqualTo(13));
            var book = Carry("ShatteredRimeGrimoire");
            book.GetPart<GrimoireChargePart>().Charges = 9;
            Assert.True(Act(book, Choice(book, Measured, a => a.Command.EndsWith("|" + Id(flask), StringComparison.Ordinal))));
            Assert.That(book.GetPart<GrimoireChargePart>().Charges, Is.EqualTo(10));
            Assert.That(Units(flask), Is.EqualTo(7));
            Assert.That(Units(vial), Is.EqualTo(13));
        }

        [Test]
        public void ActualWorldMenuPreparesMeasuredInkAndPaysOneTurn()
        {
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            using var ui = new HotbarSaveFixture(true, false);
            var desk = DeskReady();
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.SetActiveZone(Zone);
            Actor.GetStat("Speed").BaseValue = 100;
            Clock.RestoreSavedState(17, true, Actor, new System.Collections.Generic.List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold } });
            ui.BindOld(GameSessionState.Capture("measured-desk", "native-menu", manager, Clock, Actor));
            var menu = ui.Root.AddComponent<WorldActionMenuUI>();
            ui.Input.WorldActionMenuUI = menu;
            var state = typeof(InputHandler).GetField("_worldActionMenuReturnState", hidden);
            state.SetValue(ui.Input, Enum.Parse(state.FieldType, "Normal"));
            var cell = Zone.GetEntityCell(desk);
            typeof(InputHandler).GetMethod("OpenWorldActionMenuFor", hidden).Invoke(ui.Input, new object[] { desk, cell, false });
            var rows = (System.Collections.Generic.List<InventoryAction>)typeof(WorldActionMenuUI).GetField("_actions", hidden).GetValue(menu);
            var action = rows.Single(row => row.Command == "PrepareBotanicalMeasuredInk");
            typeof(InputHandler).GetMethod("ExecuteWorldActionSelection", hidden).Invoke(ui.Input, new object[] { action, desk, cell, false });
            Assert.That(Clock.TickCount, Is.EqualTo(27));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(7));
            Assert.That(Units(Pack.Objects.Single(item => item.BlueprintName == "WritingInkVial")), Is.EqualTo(25));
        }

        [Test]
        public void InterruptedDeskCannotLeaveARefundedBatchInSomeoneElsesContainer()
        {
            var desk = DeskReady();
            var chest = Place("Chest", 10, 11).GetPart<ContainerPart>();
            var move = new StoreNewVial { Pack = Pack, Chest = chest };
            Actor.AddPart(move);
            Assert.False(Act(desk, Choice(desk, "PrepareBotanicalMeasuredInk")));
            Assert.True(move.Stored);
            Assert.That(chest.Contents.Any(item => item.BlueprintName == "WritingInkVial"), Is.False);
            Assert.That(Count("WritingInkVial"), Is.Zero);
            Assert.That(Count("SootrootPulp"), Is.EqualTo(2));
            Assert.That(Count("PitchpodResin"), Is.EqualTo(1));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(10));
        }

        private sealed class StoreNewVial : Part
        {
            internal InventoryPart Pack;
            internal ContainerPart Chest;
            internal bool Stored;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && !Stored)
                {
                    var vial = Pack.Objects.Single(item => item.BlueprintName == "WritingInkVial");
                    Stored = Pack.RemoveObject(vial) && Chest.AddItem(vial);
                }
                return true;
            }
        }

        private Entity DeskReady()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone(MarrowstyeCompositionPlan.ZoneID);
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            var worker = Place("CurationJuniorIndexer", 12, 10);
            var desk = Place("BotanicalInkDesk", 11, 10);
            Assert.True(desk.GetPart<BotanicalInkDeskPart>().Configure(Zone, worker));
            Carry("SootrootPulp"); Carry("SootrootPulp"); Carry("PitchpodResin");
            TradeSystem.SetDrams(Actor, 10);
            return desk;
        }
    }

    public abstract class ConnectedInkFixture
    {
        protected const string Reink="ReinkGrimoire", Prepare="PrepareBotanicalInk";
        protected Zone Zone; protected Entity Actor,Book,Worker,Desk; protected EntityFactory Factory;
        protected GrimoireChargePart Charges; protected InventoryPart Pack=>Actor.GetPart<InventoryPart>();
        EntityFactory previous;
        [SetUp] public void SetUp()
        {
            previous=SeedPart.Factory; Factory=new EntityFactory();
            Factory.LoadBlueprints(@"{""Objects"":[{""Name"":""InkVial"",""Parts"":[{""Name"":""Physics"",""Params"":[{""Key"":""Takeable"",""Value"":""true""},{""Key"":""Weight"",""Value"":""1""}]},{""Name"":""Stacker"",""Params"":[{""Key"":""MaxStack"",""Value"":""20""}]},{""Name"":""InkVial""},{""Name"":""Render"",""Params"":[{""Key"":""DisplayName"",""Value"":""ink vial""}]}],""Tags"":[{""Key"":""Item"",""Value"":""true""}]}]}");
            SeedPart.Factory=Factory; Zone=new Zone(MarrowstyeCompositionPlan.ZoneID);
            Actor=Make("Player",false);Actor.SetTag("Player");Actor.SetTag("Creature");
            Actor.AddPart(new InventoryPart());Actor.AddPart(new StatusEffectsPart());
            Actor.Statistics["Hitpoints"]=new Stat{Owner=Actor,BaseValue=40,Max=40};
            Assert.True(Zone.AddEntity(Actor,4,4));TradeSystem.SetDrams(Actor,10);
            Book=Supply("TestGrimoire");Book.AddPart(new GrimoirePart{SkillClassName="Rites_ShatteredRime"});
            Charges=new GrimoireChargePart{Charges=3,MaxCharges=10,ChargesPerVial=5};Book.AddPart(Charges);
            Worker=Make("CurationJuniorIndexer",false);Worker.SetTag("Creature");Worker.AddPart(new BrainPart());
            Worker.Statistics["Hitpoints"]=new Stat{Owner=Worker,BaseValue=20,Max=20};
            Assert.True(Zone.AddEntity(Worker,6,4));TradeSystem.SetDrams(Worker,7);
            Desk=Make("BotanicalInkDesk",false);Assert.True(Zone.AddEntity(Desk,5,4));
            MessageLog.Clear();
        }
        [TearDown] public void TearDown(){SeedPart.Factory=previous;OutputProbe.Callback=null;}
        protected static Entity Make(string blueprint,bool takeable)
        {
            var e=new Entity{ID=Guid.NewGuid().ToString("N"),BlueprintName=blueprint};
            e.AddPart(new PhysicsPart{Takeable=takeable,Weight=1});e.AddPart(new RenderPart{DisplayName=blueprint});
            if(takeable)e.SetTag("Item");return e;
        }
        protected Entity Supply(string blueprint,int count=1)
        {
            var e=Make(blueprint,true);if(blueprint!="TestGrimoire")e.AddPart(new StackerPart{StackCount=count,MaxStack=20});
            if(blueprint=="InkVial")e.AddPart(new InkVialPart());
            Assert.True(Pack.AddObject(e));return e;
        }
        protected bool Act(Entity target,string command)=>InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target,command),Actor,Zone).Success;
        protected int Units(string blueprint)=>Pack.Objects.Where(e=>e.BlueprintName==blueprint).Sum(e=>e.GetPart<StackerPart>()?.StackCount??1);
        protected Part ConfigureDesk()
        {
            var type=typeof(Entity).Assembly.GetType("CavesOfOoo.Core.BotanicalInkDeskPart");
            Assert.NotNull(type,"The public ink desk must implement the proposed physical processing action.");
            var part=(Part)Activator.CreateInstance(type);Desk.AddPart(part);
            var configure=type.GetMethod("Configure",BindingFlags.Public|BindingFlags.Instance);
            Assert.NotNull(configure,"The generated desk binds its actual worker and zone.");
            configure.Invoke(part,new object[]{Zone,Worker});return part;
        }
        protected void Ingredients(){Supply("SootrootPulp",2);Supply("PitchpodResin");}
        protected void Probe(Action<Entity> callback)
        {
            OutputProbe.Callback=callback;Factory.RegisterPartType<OutputProbe>("ConnectedInkOutputProbe");
            Factory.Blueprints["InkVial"].Parts["ConnectedInkOutputProbe"]=new System.Collections.Generic.Dictionary<string,string>();
        }
        public sealed class OutputProbe:Part{public static Action<Entity> Callback;public override bool HandleEvent(GameEvent e){if(e.ID=="ObjectCreated")Callback?.Invoke(ParentEntity);return true;}}
        public sealed class CancelBefore:Part{public override bool HandleEvent(GameEvent e)=>e.ID!="BeforeInventoryAction";}
        public sealed class FailAfter:Part{public override bool HandleEvent(GameEvent e){if(e.ID=="AfterInventoryAction")throw new InvalidOperationException("connected ink rollback probe");return true;}}
    }

    public sealed class ConnectedInkTests:ConnectedInkFixture
    {
        [Test] public void OneCarriedVialRefillsOnlyTheSelectedBook()
        {
            Supply("InkVial",2);var other=Supply("OtherBook");var ink=new GrimoireChargePart{Charges=1};other.AddPart(ink);
            int rental=RentalSystem.GetInk(Actor);Assert.True(Act(Book,Reink));
            Assert.AreEqual(8,Charges.Charges);Assert.AreEqual(1,ink.Charges);Assert.AreEqual(1,Units("InkVial"));Assert.AreEqual(rental,RentalSystem.GetInk(Actor));
        }
        [Test] public void NearFullBookSpendsOneVialForTheDisplayedCappedGain()
        {Charges.Charges=9;Supply("InkVial");Assert.True(Act(Book,Reink));Assert.AreEqual(10,Charges.Charges);Assert.AreEqual(0,Units("InkVial"));Assert.False(Act(Book,Reink));}
        [Test] public void ReinkMenuPreviewsExactGainAndOneVialCost()
        {
            Charges.Charges=9;Supply("InkVial");var actions=new InventoryActionList();var e=GameEvent.New("GetInventoryActions");
            e.SetParameter("Actor",Actor);e.SetParameter("Actions",actions);e.SetParameter("Zone",Zone);Book.FireEvent(e);e.Release();
            var action=actions.Actions.SingleOrDefault(a=>a.Name=="Reink"&&!a.IsDisabled);Assert.NotNull(action);
            StringAssert.Contains("1",action.Display);StringAssert.Contains("ink",action.Display.ToLowerInvariant());Assert.AreEqual(9,Charges.Charges);
        }

        [TestCase("StormAnvilGrimoire")]
        [TestCase("HangingBoltGrimoire")]
        [TestCase("RenderedSteamGrimoire")]
        [TestCase("ScaldingVeilGrimoire")]
        [TestCase("FulminationGrimoire")]
        [TestCase("ShatteredRimeGrimoire")]
        [TestCase("StillHeartGrimoire")]
        [TestCase("VerdigrisBloomGrimoire")]
        [TestCase("HollowCoinGrimoire")]
        [TestCase("SunderingWordGrimoire")]
        [TestCase("BloodletterLedgerGrimoire")]
        public void AuthoredGrimoireReadsAndQuotesItsActualChargeAndOneWholeVial(string blueprint)
        {
            var authored = new EntityFactory();
            authored.LoadBlueprints(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
            var grimoire = authored.CreateEntity(blueprint);
            Assert.NotNull(grimoire, blueprint);
            Assert.True(Pack.AddObject(grimoire));
            var charge = grimoire.GetPart<GrimoireChargePart>();
            Assert.That(charge.MaxCharges, Is.EqualTo(10));
            Assert.That(charge.ChargesPerVial, Is.EqualTo(5));
            charge.Charges = 0;

            var missing = ReinkRows(grimoire).Single();
            Assert.True(missing.IsDisabled);
            Assert.That(missing.DisabledReason, Does.Contain("ink vial").IgnoreCase);
            Assert.That(charge.Charges, Is.Zero);

            var vial = authored.CreateEntity("InkVial");
            var stack = vial.GetPart<StackerPart>();
            stack.StackCount = 3;
            Assert.True(Pack.AddObject(vial));
            int rentalInk = RentalSystem.GetInk(Actor);
            foreach (var (before, after) in new[] { (0, 5), (9, 10) })
            {
                charge.Charges = before;
                int count = stack.StackCount;
                AssertReadout(before);
                var offered = ReinkRows(grimoire).Single(row => !row.IsDisabled);
                Assert.That(offered.Hint, Does.Match($@"(?i){before}/10\s*(?:to|->|→)\s*{after}/10")
                    .And.Match(@"(?i)\b(?:1|one)\s+(?:(?:whole|entire)\s+)?ink vial\b"));
                Assert.That(charge.Charges, Is.EqualTo(before));
                Assert.That(stack.StackCount, Is.EqualTo(count));

                Assert.True(Act(grimoire, offered.Command));
                Assert.That(charge.Charges, Is.EqualTo(after));
                Assert.That(Pack.Objects.Single(item => item.BlueprintName == "InkVial"), Is.SameAs(vial));
                Assert.That(stack.StackCount, Is.EqualTo(count - 1));
                Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(rentalInk));
                Assert.That(Charges.Charges, Is.EqualTo(3), "The other carried book is untouched.");
                AssertReadout(after);
            }

            Assert.False(ReinkRows(grimoire).Any(row => !row.IsDisabled));
            Assert.That(stack.StackCount, Is.EqualTo(1));

            void AssertReadout(int expected)
            {
                var document = ExamineDocumentBuilder.BuildInventory(grimoire, Actor);
                Assert.NotNull(document);
                Assert.That(document.ToPlainText(), Does.Contain($"Ink charges: {expected}/10"));
            }
        }

        [Test]
        public void AQuotedVialCannotBeReplacedByAnotherCarriedStack()
        {
            var quotedVial = Supply("InkVial", 2);
            var quoted = ReinkRows(Book).Single(row => !row.IsDisabled);
            Assert.True(Pack.RemoveObject(quotedVial));
            Assert.True(Zone.AddEntity(quotedVial, 4, 4));
            var otherVial = Supply("InkVial");
            int rentalInk = RentalSystem.GetInk(Actor);

            Assert.False(Act(Book, quoted.Command));
            Assert.That(Charges.Charges, Is.EqualTo(3));
            Assert.That(quotedVial.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(Zone.GetEntityCell(quotedVial), Is.SameAs(Zone.GetCell(4, 4)));
            Assert.That(Pack.Objects.Single(item => item.BlueprintName == "InkVial"), Is.SameAs(otherVial));
            Assert.That(otherVial.GetPart<StackerPart>().StackCount, Is.EqualTo(1));

            var fresh = ReinkRows(Book).Single(row => !row.IsDisabled);
            Assert.True(Act(Book, fresh.Command));
            Assert.That(Charges.Charges, Is.EqualTo(8));
            Assert.That(Units("InkVial"), Is.Zero);
            Assert.That(quotedVial.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(rentalInk));
        }

        private InventoryAction[] ReinkRows(Entity grimoire) => InventorySystem.GetActions(Actor, grimoire)
            .Where(action => action.Name == "Reink").ToArray();

        [Test] public void MissingVialOrFullBookRefusesWithoutChangingEitherWallet()
        {Assert.False(Act(Book,Reink));Supply("InkVial");Charges.Charges=10;Assert.False(Act(Book,Reink));Assert.AreEqual(1,Units("InkVial"));Assert.AreEqual(10,TradeSystem.GetDrams(Actor));}
        [TestCase(-1,10,5)][TestCase(11,10,5)][TestCase(0,0,5)][TestCase(1,10,0)][TestCase(1,10,-1)]
        public void MalformedBookRefusesWithoutNormalizingItsPayload(int value,int maximum,int perVial)
        {Charges.Charges=value;Charges.MaxCharges=maximum;Charges.ChargesPerVial=perVial;Supply("InkVial");Assert.False(Act(Book,Reink));Assert.AreEqual(value,Charges.Charges);Assert.AreEqual(1,Units("InkVial"));}
        [Test] public void PositiveConfiguredVialAmountIsRespected()
        {Charges.ChargesPerVial=2;Supply("InkVial");Assert.True(Act(Book,Reink));Assert.AreEqual(5,Charges.Charges);}
        [Test] public void RefillArithmeticCannotOverflowPastTheBookCeiling()
        {Assert.AreEqual(7,Charges.Refill(int.MaxValue));Assert.AreEqual(10,Charges.Charges);}
        [Test] public void GroundBookCannotBorrowTheActorsVial()
        {Supply("InkVial");Assert.True(Pack.RemoveObject(Book));Assert.True(Zone.AddEntity(Book,4,4));Assert.False(Act(Book,Reink));Assert.AreEqual(3,Charges.Charges);Assert.AreEqual(1,Units("InkVial"));}
        [Test] public void CancellationAndOuterFailureRestoreBookAndExactVialOwner()
        {
            var vial=Supply("InkVial");var veto=new CancelBefore();Actor.AddPart(veto);Assert.False(Act(Book,Reink));Actor.RemovePart(veto);
            var fail=new FailAfter();Actor.AddPart(fail);Assert.False(Act(Book,Reink));Assert.AreEqual(3,Charges.Charges);Assert.AreEqual(1,Units("InkVial"));Assert.AreSame(Actor,vial.GetPart<PhysicsPart>().InInventory);
            Actor.RemovePart(fail);Assert.True(Act(Book,Reink));Assert.AreEqual(8,Charges.Charges);
        }
        [Test] public void LastVialCannotAlsoPayTheExistingRentalInkAction()
        {var vial=Supply("InkVial");int before=RentalSystem.GetInk(Actor);Assert.True(Act(Book,Reink));Assert.False(Act(vial,"UseInkVial"));Assert.AreEqual(before,RentalSystem.GetInk(Actor));}
        [Test] public void ExistingRentalInkUseStillGivesTwentyFiveAndCannotAlsoReink()
        {var vial=Supply("InkVial");int before=RentalSystem.GetInk(Actor);Assert.True(Act(vial,"UseInkVial"));Assert.AreEqual(before+25,RentalSystem.GetInk(Actor));Assert.False(Act(Book,Reink));Assert.AreEqual(3,Charges.Charges);}
        [Test] public void OuterTransactionRollbackRestoresEvenAfterSuccessfulCommandExecution()
        {
            Supply("InkVial");var tx=new InventoryTransaction();var command=new PerformInventoryActionCommand(Book,Reink);
            Assert.True(command.Execute(new InventoryContext(Actor,Zone),tx).Success);Assert.AreEqual(8,Charges.Charges);tx.Rollback();
            Assert.AreEqual(3,Charges.Charges);Assert.AreEqual(1,Units("InkVial"));Assert.True(Act(Book,Reink));
        }
    }

    public sealed class ConnectedInkDeskTests:ConnectedInkFixture
    {
        [Test]
        public void TheDeskPreviewsLiveIngredientsFeeAndOneVialBeforeAnyPayment()
        {
            ConfigureDesk();
            Supply("SootrootPulp");
            var shortBill = WorldInteractionSystem.GatherActions(Desk, Actor).Single(row => row.Name == "PrepareInk");
            Assert.True(shortBill.IsDisabled);
            StringAssert.Contains("2 sootroot pulp (1 available)", shortBill.DisabledReason);
            StringAssert.Contains("1 pitchpod resin (0 available)", shortBill.DisabledReason);
            StringAssert.Contains("3 drams (10 carried)", shortBill.DisabledReason);
            StringAssert.Contains("1 ink vial", shortBill.DisabledReason);

            Supply("SootrootPulp");
            Supply("PitchpodResin");
            var ready = WorldInteractionSystem.GatherActions(Desk, Actor).Single(row => row.Name == "PrepareInk");
            Assert.False(ready.IsDisabled);
            Assert.That(ready.Command, Is.EqualTo(Prepare));
            StringAssert.Contains("2 sootroot pulp (2 available)", ready.Hint);
            StringAssert.Contains("1 pitchpod resin (1 available)", ready.Hint);
            StringAssert.Contains("1 ink vial", ready.Hint);
            Assert.That(Units("SootrootPulp"), Is.EqualTo(2));
            Assert.That(Units("PitchpodResin"), Is.EqualTo(1));
            Assert.That(Units("InkVial"), Is.Zero);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(10));
            Assert.That(TradeSystem.GetDrams(Worker), Is.EqualTo(7));
        }

        [Test]
        public void AReservedBillDoesNotCountAsAvailableOrLoseItsExactPulp()
        {
            ConfigureDesk();
            var pulp = Supply("SootrootPulp", 2);
            var reserved = new LocalPorterReservationPart();
            pulp.AddPart(reserved);
            Supply("PitchpodResin");
            var blocked = WorldInteractionSystem.GatherActions(Desk, Actor).Single(row => row.Name == "PrepareInk");
            Assert.True(blocked.IsDisabled);
            StringAssert.Contains("2 sootroot pulp (0 available)", blocked.DisabledReason);
            Assert.False(Act(Desk, Prepare));
            Assert.That(pulp.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(pulp.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(10));
            pulp.RemovePart(reserved);
            Assert.True(Act(Desk, Prepare));
        }

        [TestCase("attendant", "attendant")]
        [TestCase("currency", "fee")]
        [TestCase("output", "usable ink")]
        public void TheSameServiceRefusalAppearsBeforeSelectionAndAtExecution(string failure, string reason)
        {
            ConfigureDesk();
            Ingredients();
            if (failure == "attendant") Assert.True(Zone.MoveEntity(Worker, 10, 10));
            if (failure == "currency") TradeSystem.SetDrams(Actor, 2);
            if (failure == "output") Factory.Blueprints.Remove("InkVial");

            var row = WorldInteractionSystem.GatherActions(Desk, Actor).Single(action => action.Name == "PrepareInk");
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason, Does.Contain(reason));
            Assert.That(row.DisabledReason, Does.Contain("1 ink vial"));
            Assert.False(Act(Desk, Prepare));
            Assert.That(Units("SootrootPulp"), Is.EqualTo(2));
            Assert.That(Units("PitchpodResin"), Is.EqualTo(1));
            Assert.That(Units("InkVial"), Is.Zero);
            Assert.That(TradeSystem.GetDrams(Worker), Is.EqualTo(7));
        }

        [Test] public void ActualIngredientsBecomeOneVialAndTheFeeReachesTheBoundWorker()
        {ConfigureDesk();Ingredients();Assert.True(Act(Desk,Prepare));Assert.AreEqual(0,Units("SootrootPulp"));Assert.AreEqual(0,Units("PitchpodResin"));Assert.AreEqual(1,Units("InkVial"));Assert.AreEqual(7,TradeSystem.GetDrams(Actor));Assert.AreEqual(10,TradeSystem.GetDrams(Worker));}
        [TestCase("SootrootPulp")][TestCase("PitchpodResin")]
        public void MissingIngredientRefusesWithoutCurrencyOrPartialConsumption(string missing)
        {ConfigureDesk();Ingredients();foreach(var item in Pack.Objects.Where(e=>e.BlueprintName==missing).ToArray())Pack.RemoveObject(item);Assert.False(Act(Desk,Prepare));Assert.AreEqual(0,Units("InkVial"));Assert.AreEqual(10,TradeSystem.GetDrams(Actor));Assert.AreEqual(7,TradeSystem.GetDrams(Worker));}
        [Test] public void PoorPlayerAndFullWorkerWalletBothRefuseAtomically()
        {ConfigureDesk();Ingredients();TradeSystem.SetDrams(Actor,2);Assert.False(Act(Desk,Prepare));Assert.AreEqual(2,Units("SootrootPulp"));TradeSystem.SetDrams(Actor,10);TradeSystem.SetDrams(Worker,int.MaxValue);Assert.False(Act(Desk,Prepare));Assert.AreEqual(1,Units("PitchpodResin"));Assert.AreEqual(0,Units("InkVial"));}
        [Test] public void DeadOrDistantWorkerCannotSupplyTheService()
        {ConfigureDesk();Ingredients();Worker.GetStat("Hitpoints").BaseValue=0;Assert.False(Act(Desk,Prepare));Worker.GetStat("Hitpoints").BaseValue=20;Assert.True(Zone.MoveEntity(Worker,10,10));Assert.False(Act(Desk,Prepare));Assert.AreEqual(2,Units("SootrootPulp"));}
        [Test] public void IngredientStacksCanBeSeparateAndUnrelatedGoodsRemain()
        {ConfigureDesk();var a=Supply("SootrootPulp");var b=Supply("SootrootPulp");Supply("PitchpodResin",2);var other=Supply("FireClay",3);Assert.True(Act(Desk,Prepare));Assert.AreEqual(0,Units("SootrootPulp"));Assert.AreEqual(1,Units("PitchpodResin"));Assert.AreEqual(3,other.GetPart<StackerPart>().StackCount);}
        [Test] public void OuterFailureRestoresInputsMergedInkAndBothWallets()
        {ConfigureDesk();Ingredients();var ink=Supply("InkVial",4);Actor.AddPart(new FailAfter());Assert.False(Act(Desk,Prepare));Assert.AreEqual(2,Units("SootrootPulp"));Assert.AreEqual(1,Units("PitchpodResin"));Assert.AreEqual(4,ink.GetPart<StackerPart>().StackCount);Assert.AreEqual(10,TradeSystem.GetDrams(Actor));Assert.AreEqual(7,TradeSystem.GetDrams(Worker));}
        [Test] public void MissingOutputDefinitionRefusesBeforePayment()
        {ConfigureDesk();Ingredients();Factory.Blueprints.Remove("InkVial");Assert.False(Act(Desk,Prepare));Assert.AreEqual(2,Units("SootrootPulp"));Assert.AreEqual(10,TradeSystem.GetDrams(Actor));}
        [Test] public void UnconfiguredDeskCannotBorrowAnyNearbyIndexer()
        {ConfigureDesk();var part=Desk.Parts.Single(p=>p.Name=="BotanicalInkDesk");Desk.RemovePart(part);var type=part.GetType();Desk.AddPart((Part)Activator.CreateInstance(type));Ingredients();Assert.False(Act(Desk,Prepare));Assert.AreEqual(0,Units("InkVial"));}
        [Test] public void OuterTransactionCanRollBackTheCompleteService()
        {ConfigureDesk();Ingredients();var tx=new InventoryTransaction();var command=new PerformInventoryActionCommand(Desk,Prepare);Assert.True(command.Execute(new InventoryContext(Actor,Zone),tx).Success);tx.Rollback();Assert.AreEqual(2,Units("SootrootPulp"));Assert.AreEqual(1,Units("PitchpodResin"));Assert.AreEqual(0,Units("InkVial"));Assert.AreEqual(10,TradeSystem.GetDrams(Actor));Assert.AreEqual(7,TradeSystem.GetDrams(Worker));}
    }
}
