using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class PackedLoanReturnTests : SecondExplorationFixture
    {
        private const string ReturnPrefix = "ReturnRental|";
        private static readonly string[] BakedLoans =
        {
            "LoanerDagger", "LoanerSpear", "LoanerLongsword", "QuillholdLoanWardGleam", "QuillholdLoanDryingBreeze"
        };

        [Test]
        public void AuthoredRentableCatalogMatchesThePackedReturnCases()
        {
            CollectionAssert.AreEquivalent(BakedLoans, Factory.Blueprints.Values
                .Where(blueprint => blueprint.Tags.ContainsKey("Rentable")).Select(blueprint => blueprint.Name));
            var field = Desk();
            OpenRack(field);
            CollectionAssert.AreEquivalent(new[] { "HandSieve", "Scraper" }, field.GetPart<InventoryPart>().Objects
                .Where(IsRackTool).Select(item => item.BlueprintName));
            EnterShoreFixture();
            var shore = Desk();
            OpenRack(shore);
            CollectionAssert.AreEquivalent(new[] { "KnotflaxCastNet" }, shore.GetPart<InventoryPart>().Objects
                .Where(IsRackTool).Select(item => item.BlueprintName));
        }

        [TestCase("LoanerDagger", "FieldSatchel")]
        [TestCase("LoanerSpear", "CampBox")]
        [TestCase("LoanerLongsword", "BaseChest")]
        [TestCase("QuillholdLoanWardGleam", "FieldSatchel")]
        [TestCase("QuillholdLoanDryingBreeze", "BaseChest")]
        [TestCase("HandSieve", "BaseChest")]
        [TestCase("Scraper", "CampBox")]
        [TestCase("KnotflaxCastNet", "FieldSatchel")]
        public void SelectedPackedLoanReturnsTheExactItemAndRefundsOnce(string blueprint, string vesselBlueprint)
        {
            if (blueprint == "KnotflaxCastNet") EnterShoreFixture();
            var desk = Desk(blueprint.StartsWith("QuillholdLoan", StringComparison.Ordinal));
            var original = Borrow(desk, blueprint);
            var vessel = Carry(vesselBlueprint);
            var kept = Carry("Starapple");
            Deposit(vessel, original);
            Deposit(vessel, kept);
            var contents = vessel.GetPart<ContainerPart>();
            var stock = desk.GetPart<InventoryPart>();
            int ink = RentalSystem.GetInk(Actor), drams = TradeSystem.GetDrams(Actor);
            int refund = Refund(original);
            int weight = Pack.GetCarriedWeight(), itemWeight = InventoryPart.GetItemWeight(original);
            Pack.MaxWeight = weight;
            var row = ReturnOffer(desk);
            Assert.That(row.Display, Does.Contain($"+{refund} Ink"));
            Assert.That(row.Display, Does.Contain(original.GetDisplayName()).IgnoreCase);
            Assert.False(stock.Objects.Contains(original), "preview leaves the exact loan in its named storage");
            CollectionAssert.AreEqual(new[] { original, kept }, contents.Contents);

            Assert.True(Act(desk, row.Command));
            CollectionAssert.AreEqual(new[] { kept }, contents.Contents);
            Assert.AreSame(vessel, kept.GetPart<PhysicsPart>().InInventory);
            Assert.True(Pack.Objects.Contains(vessel));
            Assert.False(Pack.Objects.Contains(original));
            Assert.AreEqual(weight - itemWeight, Pack.GetCarriedWeight());
            Assert.AreSame(desk, original.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, stock.Objects.Count(item => ReferenceEquals(item, original)));
            Assert.IsNull(original.GetPart<RentalPart>());
            Assert.AreEqual(ink + refund, RentalSystem.GetInk(Actor));
            Assert.AreEqual(drams, TradeSystem.GetDrams(Actor));
            Assert.False(Act(desk, row.Command));
            Assert.AreEqual(ink + refund, RentalSystem.GetInk(Actor));
            if (IsRackTool(original))
            {
                Assert.AreSame(original, stock.Objects.Single(item => item.BlueprintName == blueprint && IsRackTool(item)));
                Assert.True(RentalSystem.IsRentable(original));
                CollectionAssert.DoesNotContain(TradeSystem.GetTraderStock(desk), original);
            }
        }

        [TestCase("locked")]
        [TestCase("set down")]
        [TestCase("merchant's pack")]
        [TestCase("different carried vessel")]
        [TestCase("changed refund")]
        [TestCase("wrong lessor")]
        [TestCase("veto")]
        public void CapturedPackedReturnCannotSpendAfterCustodyOrTermsChange(string change)
        {
            var desk = Desk();
            var loan = Borrow(desk, "LoanerDagger");
            var rental = loan.GetPart<RentalPart>();
            var vessel = Carry("CampBox");
            Deposit(vessel, loan);
            var originalContents = vessel.GetPart<ContainerPart>();
            var expectedVessel = vessel;
            var row = ReturnOffer(desk);
            int ink = RentalSystem.GetInk(Actor);
            switch (change)
            {
                case "locked": originalContents.Locked = true; break;
                case "set down":
                    Assert.True(Pack.RemoveObject(vessel));
                    Assert.True(Zone.AddEntity(vessel, 10, 11));
                    break;
                case "merchant's pack":
                    var merchant = Place("Merchant", 10, 11);
                    Assert.True(Pack.RemoveObject(vessel));
                    Assert.True(merchant.GetPart<InventoryPart>().AddObject(vessel));
                    break;
                case "different carried vessel":
                    expectedVessel = Carry("FieldSatchel");
                    Assert.True(CarriedStorage.TryWithdraw(Actor, vessel, loan, Zone, out string reason), reason);
                    Deposit(expectedVessel, loan);
                    break;
                case "changed refund": rental.InkPaid += 2; break;
                case "wrong lessor": rental.LessorBlueprintName = "QuillholdLoanShelf"; break;
                case "veto": FailAfter(); break;
            }

            if (change == "locked" || change == "set down" || change == "merchant's pack" || change == "wrong lessor")
                Assert.False(Actions(desk).Any(IsReturn), "no exact return should be offered from this source");
            Assert.False(Act(desk, row.Command));
            Assert.AreEqual(ink, RentalSystem.GetInk(Actor));
            Assert.AreSame(expectedVessel, loan.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(loan, expectedVessel.GetPart<ContainerPart>().Contents.Single());
            Assert.AreSame(rental, loan.GetPart<RentalPart>());
            Assert.False(desk.GetPart<InventoryPart>().Objects.Contains(loan));
        }

        [Test]
        public void OrdinaryQuartermasterDialogueReturnsAPackedWeaponOnce()
        {
            var desk = Desk();
            var loan = Borrow(desk, "LoanerDagger");
            var vessel = Carry("FieldSatchel");
            Deposit(vessel, loan);
            int ink = RentalSystem.GetInk(Actor), refund = Refund(loan);
            OpenQuartermaster(desk, "Return");
            Assert.True(ConversationManager.SelectChoice(FindChoice(choice => choice.GetAction("ReturnRentals") != null)));

            Assert.IsEmpty(vessel.GetPart<ContainerPart>().Contents);
            Assert.AreSame(desk, loan.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(loan.GetPart<RentalPart>());
            Assert.AreEqual(ink + refund, RentalSystem.GetInk(Actor));
            Assert.True(ConversationManager.SelectChoice(FindChoice(choice => choice.Target == "Return")));
            Assert.True(ConversationManager.SelectChoice(FindChoice(choice => choice.GetAction("ReturnRentals") != null)));
            Assert.AreEqual(ink + refund, RentalSystem.GetInk(Actor));
        }

        [Test]
        public void RegionalQuoteRechecksExactCarriedStorageAndReturnsToADifferentRack()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            var lendingZone = manager.GetZone(TallyCompositionPlan.ZoneID);
            var receivingZone = manager.GetZone(TineCompositionPlan.ZoneID);
            var lender = Quartermaster(lendingZone);
            var receiver = Quartermaster(receivingZone);
            StandAt(manager, lendingZone, lender);
            OpenQuartermaster(lender, "FieldTools");
            var loan = lender.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "HandSieve"
                && IsRackTool(item));
            Assert.True(ConversationManager.SelectChoice(FindChoice(choice => choice.GetAction("RentItem") == "HandSieve")));
            Assert.True(Pack.Objects.Contains(loan));
            ConversationManager.EndConversation();
            var vessel = Carry("CampBox");
            Deposit(vessel, loan);
            int ink = RentalSystem.GetInk(Actor), refund = Refund(loan);

            StandAt(manager, receivingZone, receiver);
            OpenQuartermaster(receiver, "Return");
            int quoted = FindChoice(choice => choice.GetAction("ReturnRentals") != null);
            Assert.That(ConversationManager.VisibleChoices[quoted].Text, Does.Contain($"+{refund} Ink"));
            vessel.GetPart<ContainerPart>().Locked = true;
            Assert.True(ConversationManager.SelectChoice(quoted));
            Assert.AreEqual("Return", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(ink, RentalSystem.GetInk(Actor));
            Assert.AreSame(vessel, loan.GetPart<PhysicsPart>().InInventory);
            vessel.GetPart<ContainerPart>().Locked = false;
            ConversationManager.EndConversation();
            OpenQuartermaster(receiver, "Return");
            Assert.True(ConversationManager.SelectChoice(FindChoice(choice => choice.GetAction("ReturnRentals") != null)));

            Assert.AreSame(receiver, loan.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(loan.GetPart<RentalPart>());
            var returnedStock = receiver.GetPart<InventoryPart>().Objects.Where(IsRackTool);
            Assert.AreSame(loan, returnedStock.Single(item => item.BlueprintName == "HandSieve"));
            Assert.True(returnedStock.Any(item => item.BlueprintName == "KnotflaxCastNet"));
            Assert.IsEmpty(vessel.GetPart<ContainerPart>().Contents);
            Assert.AreEqual(ink + refund, RentalSystem.GetInk(Actor));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BulkReturnKeepsTheSecondLoanWhenTheFirstRefundChangesItsQuote(bool moveSecondLoan)
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            var zone = manager.GetZone(TallyCompositionPlan.ZoneID);
            var desk = Quartermaster(zone);
            StandAt(manager, zone, desk);
            var first = Borrow(desk, "LoanerDagger");
            var second = Borrow(desk, "LoanerSpear");
            var firstVessel = Carry("FieldSatchel");
            var secondVessel = Carry("CampBox");
            var otherVessel = Carry("BaseChest");
            Deposit(firstVessel, first);
            Deposit(secondVessel, second);
            int ink = RentalSystem.GetInk(Actor), firstRefund = Refund(first);
            var secondRental = second.GetPart<RentalPart>();
            int originallyPaid = secondRental.InkPaid;
            var probe = new FirstInkCredit
            {
                OnCredit = () =>
                {
                    if (moveSecondLoan)
                    {
                        Assert.True(secondVessel.GetPart<ContainerPart>().RemoveItem(second));
                        Assert.True(otherVessel.GetPart<ContainerPart>().AddItem(second));
                    }
                    else secondRental.InkPaid += 2;
                }
            };
            Actor.AddPart(probe);

            OpenQuartermaster(desk, "Return");
            int quote = FindChoice(choice => choice.GetAction("ReturnRentals") != null);
            Assert.That(ConversationManager.VisibleChoices[quote].Text, Does.Contain("Return 2 loans"));
            Assert.True(ConversationManager.SelectChoice(quote));

            Assert.True(probe.Fired);
            Assert.AreEqual(ink + firstRefund, RentalSystem.GetInk(Actor));
            Assert.IsEmpty(firstVessel.GetPart<ContainerPart>().Contents);
            Assert.AreSame(desk, first.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(first.GetPart<RentalPart>());
            var stock = desk.GetPart<InventoryPart>();
            Assert.True(stock.Objects.Contains(first));
            Assert.False(stock.Objects.Contains(second));
            var expectedVessel = moveSecondLoan ? otherVessel : secondVessel;
            Assert.AreSame(expectedVessel, second.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(second, expectedVessel.GetPart<ContainerPart>().Contents.Single());
            Assert.AreSame(secondRental, second.GetPart<RentalPart>());
            Assert.AreEqual(originallyPaid + (moveSecondLoan ? 0 : 2), secondRental.InkPaid);

            ConversationManager.EndConversation();
            OpenQuartermaster(desk, "Return");
            int secondRefund = Refund(second);
            quote = FindChoice(choice => choice.GetAction("ReturnRentals") != null);
            Assert.That(ConversationManager.VisibleChoices[quote].Text, Does.Contain("Return 1 loan").And.Contain($"+{secondRefund} Ink"));
            Assert.True(ConversationManager.SelectChoice(quote));
            Assert.AreEqual(ink + firstRefund + secondRefund, RentalSystem.GetInk(Actor));
            Assert.IsEmpty(expectedVessel.GetPart<ContainerPart>().Contents);
            Assert.AreSame(desk, second.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(second.GetPart<RentalPart>());
        }

        [TearDown]
        public void CloseQuartermasterConversation()
        {
            ConversationManager.EndConversation();
            ConversationLoader.Reset();
        }

        private Entity Desk(bool book = false) => book ? Place("QuillholdLoanShelf") : Provider("RentalDeskPart", "Quartermaster");

        private Entity Borrow(Entity desk, string blueprint)
        {
            var stock = desk.GetPart<InventoryPart>();
            bool rack = blueprint == "HandSieve" || blueprint == "Scraper" || blueprint == "KnotflaxCastNet";
            Entity item;
            if (rack)
            {
                OpenRack(desk);
                item = stock.Objects.Single(entry => entry.BlueprintName == blueprint && IsRackTool(entry));
            }
            else
            {
                item = Factory.CreateEntity(blueprint);
                Assert.True(stock.AddObject(item));
            }

            Assert.True(RentalSystem.IsRentable(item));
            Assert.True(desk.HasPart<LoanShelfPart>() ? Act(desk, "BorrowVolume|" + Id(item)) : RentalSystem.TryRent(Actor, desk, item));
            Assert.True(Pack.Objects.Contains(item));
            Assert.IsFalse(stock.Objects.Contains(item));
            return item;
        }

        private void Deposit(Entity vessel, Entity item)
        {
            Assert.True(CarriedStorage.TryDeposit(Actor, vessel, item, Zone, out string reason), reason);
            Assert.True(CarriedStorage.IsCarried(Actor, vessel));
            Assert.False(Pack.Objects.Contains(item));
            Assert.AreSame(vessel, item.GetPart<PhysicsPart>().InInventory);
        }

        private InventoryAction ReturnOffer(Entity desk) => Actions(desk).Single(IsReturn);

        private static bool IsReturn(InventoryAction action)
            => !action.IsDisabled && action.Command?.StartsWith(ReturnPrefix, StringComparison.Ordinal) == true;

        private static bool IsRackTool(Entity item) => item.HasTag("FieldToolLoan");

        private static int Refund(Entity item) => (int)Math.Floor(item.GetPart<RentalPart>().InkPaid * RentalSystem.REFUND_FRACTION);

        private void OpenRack(Entity desk)
        {
            var seedRack = typeof(RentalDeskPart).GetMethod("OpenFieldRack", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(seedRack);
            seedRack.Invoke(null, new object[] { desk, Factory });
        }

        private void EnterShoreFixture()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone(TineCompositionPlan.ZoneID);
            SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, 10, 10));
        }

        private static Entity Quartermaster(Zone zone)
            => zone.GetReadOnlyEntities().Single(entity => entity.BlueprintName == "Quartermaster");

        private void StandAt(OverworldZoneManager manager, Zone zone, Entity desk)
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = zone;
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            var counter = zone.GetEntityCell(desk);
            Assert.True(zone.AddEntity(Actor, counter.X, counter.Y + 1));
        }

        private void OpenQuartermaster(Entity desk, string target)
        {
            var authored = Resources.Load<TextAsset>("Content/Conversations/Quartermaster");
            Assert.NotNull(authored);
            ConversationLoader.LoadFromJson(authored.text, authored.name);
            Assert.True(ConversationManager.StartConversation(desk, Actor));
            Assert.True(ConversationManager.SelectChoice(FindChoice(choice => choice.Target == target)));
            Assert.AreEqual(target, ConversationManager.CurrentNode.ID);
        }

        private static int FindChoice(Func<ChoiceData, bool> predicate) => ConversationManager.VisibleChoices
            .Select((choice, index) => (choice, index)).Single(row => predicate(row.choice)).index;

        private sealed class FirstInkCredit : Part
        {
            public Action OnCredit;
            public bool Fired;

            public override bool HandleEvent(GameEvent e)
            {
                if (!Fired && e.ID == "IntPropertyChanged" && e.GetStringParameter("Name") == RentalSystem.INK_PROP)
                {
                    Fired = true;
                    OnCredit();
                }
                return true;
            }
        }
    }
}
