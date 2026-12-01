using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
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
