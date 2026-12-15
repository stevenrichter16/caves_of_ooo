using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CavesOfOoo.Tests
{
    public sealed class RentalInspectionTests : ShortcutFixture
    {
        private Entity desk;
        private DialogueUI ui;

        private Entity OpenRack(string blueprint, string node = "Wares", int ink = 200, int limit = -1)
        {
            var authored = Resources.Load<TextAsset>("Content/Conversations/Quartermaster");
            ConversationLoader.LoadFromJson(authored.text, authored.name);
            Zone.RemoveEntity(Player);
            Zone = new Zone(node == "ShoreTools" ? TineCompositionPlan.ZoneID : TallyCompositionPlan.ZoneID);
            desk = Item("Quartermaster");
            Assert.True(Zone.AddEntity(Player, 10, 10));
            Assert.True(Zone.AddEntity(desk, 11, 10));
            Inventory.MaxWeight = limit;
            RentalSystem.SetInk(Player, ink);
            var loan = Item(blueprint);
            if (node != "Wares")
            {
                desk.SetTag(node == "ShoreTools" ? "FishingNetRack" : "FieldToolRack");
                loan.SetTag("FieldToolLoan");
                loan.SetTag("Rentable");
                if (loan.GetPart<StackerPart>() is StackerPart stack) stack.MaxStack = 1;
            }
            Assert.True(desk.GetPart<InventoryPart>().AddObject(loan));
            Assert.True(ConversationManager.StartConversation(desk, Player));
            int link = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == node);
            Assert.That(link, Is.GreaterThanOrEqualTo(0));
            Assert.True(ConversationManager.SelectChoice(link));
            ui = Component<DialogueUI>();
            Set(ui, "UseLedgerView", true);
            ui.PlayerEntity = Player;
            ui.CurrentZone = Zone;
            ui.Open();
            Press(Key.Space, ui.HandleInput);
            int row = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.GetAction("RentItem") == blueprint);
            Assert.That(row, Is.GreaterThanOrEqualTo(0));
            for (int i = 0; i < row; ++i) Press(Key.DownArrow, ui.HandleInput);
            return loan;
        }

        private string Screen => string.Join("\n", ui.GetComponentsInChildren<Text>(false)
            .Where(label => label.isActiveAndEnabled).Select(label => label.text));

        [TestCase("LoanerDagger", "Wares", "1d4")]
        [TestCase("LoanerSpear", "Wares", "1d6+1")]
        [TestCase("LoanerLongsword", "Wares", "1d8+1")]
        [TestCase("HandSieve", "FieldTools", "packet")]
        [TestCase("Scraper", "FieldTools", "Scrape")]
        [TestCase("KnotflaxCastNet", "ShoreTools", "fish rings")]
        [TestCase("KnotflaxCastNet", "FieldTools", "fish rings")]
        [TestCase("HandSieve", "ShoreTools", "packet")]
        [TestCase("Scraper", "ShoreTools", "Scrape")]
        public void ReviewThenCancelOrPayForTheSameCopy(string blueprint, string node, string detail)
        {
            var loan = OpenRack(blueprint, node);
            int cost = RentalSystem.GetRentalCost(loan, Player, desk);
            int row = (int)Get(ui, "_cursorIndex");
            Assert.That(Screen, Does.Contain("F1"));
            Press(Key.F1, ui.HandleInput);
            Assert.That(Screen, Does.Contain(detail).And.Contain($"{InventoryPart.GetItemWeight(loan)} lb")
                .And.Contain($"Rent for {cost} Ink").And.Contain($"{cost / 2} Ink back"));
            Assert.That(RentalSystem.GetInk(Player), Is.EqualTo(200));
            Assert.True(desk.GetPart<InventoryPart>().Contains(loan));
            Press(Key.Escape, ui.HandleInput);
            Assert.True(ui.IsOpen);
            Assert.AreEqual(row, Get(ui, "_cursorIndex"));
            Assert.AreEqual(node, ConversationManager.CurrentNode.ID);
            Press(Key.Enter, ui.HandleInput);
            Assert.AreEqual(200, RentalSystem.GetInk(Player));
            Assert.That(Screen, Does.Contain("Back").And.Contain(detail));
            Press(Key.Enter, ui.HandleInput);
            Assert.That(RentalSystem.GetInk(Player), Is.EqualTo(200 - cost));
            Assert.AreSame(Player, loan.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(cost, loan.GetPart<RentalPart>().InkPaid);
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
        }

        [TestCase(0, -1, "Ink short")]
        [TestCase(200, 4, "1 lb")]
        public void ReviewRemainsFreeWhenTheLoanIsUnavailable(int ink, int limit, string reason)
        {
            var item = OpenRack("LoanerSpear", ink: ink, limit: limit);
            Press(Key.Enter, ui.HandleInput);
            Assert.That(Screen, Does.Contain("1d6+1").And.Contain(reason).And.Not.Contain("Rent for"));
            Press(Key.Enter, ui.HandleInput);
            Assert.True(ui.IsOpen);
            Assert.AreEqual(1, Get(ui, "_cursorIndex"));
            Assert.AreEqual(ink, RentalSystem.GetInk(Player));
            Assert.True(desk.GetPart<InventoryPart>().Contains(item));
        }

        [TestCase("replacement")]
        [TestCase("stats")]
        [TestCase("condition")]
        [TestCase("price")]
        [TestCase("walk away")]
        [TestCase("pack full")]
        [TestCase("refresh")]
        public void ChangingAReviewedLoanNeverChargesOrSubstitutes(string change)
        {
            var item = OpenRack("LoanerSpear");
            Press(Key.B, ui.HandleInput);
            Assert.AreEqual(200, RentalSystem.GetInk(Player));
            var stock = desk.GetPart<InventoryPart>();
            switch (change)
            {
                case "replacement":
                    Assert.True(stock.RemoveObject(item));
                    Give(desk, "LoanerSpear");
                    break;
                case "condition": Assert.True(item.ApplyEffect(new BrokenEffect())); break;
                case "stats": item.GetPart<MeleeWeaponPart>().PenBonus++; break;
                case "price": item.GetPart<CommercePart>().Value *= 2; break;
                case "walk away": Assert.True(Zone.MoveEntity(Player, 15, 10)); break;
                case "pack full": Inventory.MaxWeight = 4; break;
                case "refresh": ConversationManager.RefreshVisibleChoices(); break;
            }
            Press(Key.Enter, ui.HandleInput);
            Assert.AreEqual(200, RentalSystem.GetInk(Player));
            Assert.AreEqual("Wares", ConversationManager.CurrentNode.ID);
            Assert.False(Inventory.Objects.Any(i => i.BlueprintName == "LoanerSpear"));
            Assert.That(Screen, Does.Contain("changed").Or.Contain("reach"));
        }

        [Test]
        public void TheOtherChoicesStillNavigateNormally()
        {
            OpenRack("LoanerLongsword");
            Press(Key.DownArrow, ui.HandleInput);
            Press(Key.F1, ui.HandleInput);
            Assert.AreEqual("Wares", ConversationManager.CurrentNode.ID);
            Press(Key.Enter, ui.HandleInput);
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(200, RentalSystem.GetInk(Player));
        }
    }
}
