using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class InventoryLedgerInteractionTests
    {
        private const string StowSelected = "stow_selected_carried_item";

        [TestCase("SpareIronKey", "FieldSatchel", 1)]
        [TestCase("HandSieve", "CampBox", 1)]
        [TestCase("SalvagedTimber", "BaseChest", 3)]
        public void SelectedItemStowsDirectlyInItsOnlyCarriedDestination(string blueprint, string vesselBlueprint, int count)
        {
            using var r = new Rig();
            var vessel = CarryForItemStow(r, vesselBlueprint);
            var item = CarryForItemStow(r, blueprint, count);
            var label = new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "keep handy" };
            item.AddPart(label);
            var contents = vessel.GetPart<ContainerPart>();
            Assert.True(CarriedStorage.CanDeposit(r.Player, vessel, item, r.UI.CurrentZone, out string reason), reason);
            int weight = r.Pack.GetCarriedWeight();
            r.Pack.MaxWeight = weight;
            string id = item.ID;

            r.Open();
            int stow = OpenItemStow(r, item);
            string text = ItemStowLabel(r, stow);
            Assert.That(text, Does.Contain("Stow in").And.Contain(vessel.GetDisplayName()).IgnoreCase);
            Assert.True(r.Labels().Any(line => line.Content.Contains(vessel.GetDisplayName())), "the real popup shows the destination");
            Assert.IsEmpty(contents.Contents);
            Assert.AreSame(r.Player, item.GetPart<PhysicsPart>().InInventory);
            SelectItemStowRow(r, stow);

            Assert.IsNull(Get(r.UI, "_itemActionPopup"));
            Assert.False((bool)Get(r.UI, "_ledgerCommandsOpen"));
            Assert.True(r.UI.IsOpen);
            Assert.AreSame(item, contents.Contents.Single());
            Assert.AreSame(vessel, item.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(id, item.ID);
            Assert.AreEqual(count, item.GetPart<StackerPart>()?.StackCount ?? 1);
            Assert.AreSame(label, item.GetPart<StorageLabelPart>());
            Assert.AreEqual(weight, r.Pack.GetCarriedWeight());
            Assert.False(r.UI.ConsumePendingEverydayTurn());

            Assert.True(CarriedStorage.TryWithdraw(r.Player, vessel, item, r.UI.CurrentZone, out reason), reason);
            Assert.True(r.UI.ReopenItemActionPopupFor(vessel));
            SelectItemStowRow(r, ActionIndex(r, "stow_in_carried_storage"));
            int bagFirst = LedgerStowIndex(r, item.GetDisplayName());
            r.ActivatePainted(r.FindHit("PopupRow", bagFirst));

            Assert.AreSame(item, contents.Contents.Single(), "the established bag-first action keeps the same physical result");
            Assert.AreSame(vessel, item.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(count, item.GetPart<StackerPart>()?.StackCount ?? 1);
            Assert.AreEqual(weight, r.Pack.GetCarriedWeight());
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void LabeledMatchingBagsCanBeDistinguishedAndCancelReturnsToTheSameItem()
        {
            using var r = new Rig();
            var first = CarryForItemStow(r, "FieldSatchel");
            var second = CarryForItemStow(r, "FieldSatchel");
            first.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 1, Text = "camp tools" });
            second.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 2, Text = "spare keys" });
            var item = CarryForItemStow(r, "SpareIronKey");
            var other = CarryForItemStow(r, "HandSieve");

            r.Open();
            int stow = OpenItemStow(r, item);
            Assert.That(ItemStowLabel(r, stow), Does.Contain("Stow in carried storage").IgnoreCase);
            SelectItemStowRow(r, stow);
            Assert.True((bool)Get(r.UI, "_ledgerCommandsOpen"));
            var matches = new[] { LedgerStowIndex(r, "camp tools"), LedgerStowIndex(r, "spare keys") };
            Assert.AreNotEqual(matches[0], matches[1]);
            Assert.True(r.Labels().Any(line => line.Content.Contains("camp tools")));
            Assert.True(r.Labels().Any(line => line.Content.Contains("spare keys")));

            Call(r.UI, "CancelLedgerPopup");
            Assert.False((bool)Get(r.UI, "_ledgerCommandsOpen"));
            Assert.AreSame(item, Get(Get(r.UI, "_itemActionPopup"), "Item"));
            Assert.True(r.Pack.Contains(item));
            Assert.True(r.Pack.Contains(other));
            Assert.IsEmpty(first.GetPart<ContainerPart>().Contents);
            Assert.IsEmpty(second.GetPart<ContainerPart>().Contents);
            Assert.False(r.UI.ConsumePendingEverydayTurn());

            SelectItemStowRow(r, ActionIndex(r, StowSelected));
            r.ActivatePainted(r.FindHit("PopupRow", LedgerStowIndex(r, "spare keys")));
            Assert.IsEmpty(first.GetPart<ContainerPart>().Contents);
            Assert.AreSame(item, second.GetPart<ContainerPart>().Contents.Single());
            Assert.AreSame(second, item.GetPart<PhysicsPart>().InInventory);
            Assert.True(r.Pack.Contains(other));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [TestCase("locked")]
        [TestCase("full")]
        [TestCase("set down")]
        public void AStaleStorageChoiceCannotMoveTheSelectedItemOrUseAnotherBag(string fault)
        {
            using var r = new Rig();
            var target = CarryForItemStow(r, "FieldSatchel");
            var other = CarryForItemStow(r, "CampBox");
            var item = CarryForItemStow(r, "SpareIronKey");
            var contents = target.GetPart<ContainerPart>();
            var sourcePhysics = item.GetPart<PhysicsPart>();

            r.Open();
            SelectItemStowRow(r, OpenItemStow(r, item));
            var quotedHit = r.FindHit("PopupRow", LedgerStowIndex(r, target.GetDisplayName()));
            if (fault == "locked") contents.Locked = true;
            else if (fault == "full")
            {
                contents.MaxItems = 1;
                Assert.True(contents.AddItem(r.Factory.CreateEntity("Starapple")));
            }
            else
            {
                Assert.True(r.Pack.RemoveObject(target));
                Assert.True(r.UI.CurrentZone.AddEntity(target, 10, 10));
            }
            Assert.False(CarriedStorage.CanDeposit(r.Player, target, item, r.UI.CurrentZone, out _));
            Assert.True(CarriedStorage.CanDeposit(r.Player, other, item, r.UI.CurrentZone, out _));
            int weight = r.Pack.GetCarriedWeight();
            r.ActivatePainted(quotedHit);

            Assert.AreSame(r.Player, sourcePhysics.InInventory);
            Assert.True(r.Pack.Contains(item));
            Assert.AreEqual(weight, r.Pack.GetCarriedWeight());
            Assert.IsFalse(contents.Contents.Contains(item));
            Assert.IsEmpty(other.GetPart<ContainerPart>().Contents);
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [TestCase("SpareIronKey", false)]
        [TestCase("SpareIronKey", true)]
        [TestCase("LiningClayParcel", false)]
        [TestCase("HandSieve", true)]
        public void ItemFirstStowRespectsCurrentStorageAndFreightEligibility(string blueprint, bool reserved)
        {
            using var r = new Rig();
            var locked = CarryForItemStow(r, "CampBox");
            var full = CarryForItemStow(r, "BaseChest");
            var eligible = CarryForItemStow(r, "FieldSatchel");
            locked.GetPart<ContainerPart>().Locked = true;
            var fullContents = full.GetPart<ContainerPart>();
            fullContents.MaxItems = 1;
            Assert.True(fullContents.AddItem(r.Factory.CreateEntity("Starapple")));
            var item = CarryForItemStow(r, blueprint);
            if (reserved) item.AddPart(new LocalPorterReservationPart());
            bool accepted = blueprint == "SpareIronKey" && !reserved;
            Assert.AreEqual(accepted, CarriedStorage.CanDeposit(r.Player, eligible, item, r.UI.CurrentZone, out _));
            Assert.False(CarriedStorage.CanDeposit(r.Player, locked, item, r.UI.CurrentZone, out _));
            Assert.False(CarriedStorage.CanDeposit(r.Player, full, item, r.UI.CurrentZone, out _));

            r.Open();
            Assert.True(r.UI.ReopenItemActionPopupFor(item));
            var offers = ItemStowIndices(r);
            Assert.AreEqual(accepted ? 1 : 0, offers.Length);
            if (accepted) Assert.That(ItemStowLabel(r, offers.Single()), Does.Contain(eligible.GetDisplayName()));
            Assert.AreSame(r.Player, item.GetPart<PhysicsPart>().InInventory);
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void TheEquippedItemsOrdinaryInventoryMenuCannotStowIt()
        {
            using var r = new Rig();
            var vessel = CarryForItemStow(r, "FieldSatchel");
            var dagger = CarryForItemStow(r, "Dagger");
            Assert.True(CarriedStorage.CanDeposit(r.Player, vessel, dagger, r.UI.CurrentZone, out _));
            Assert.True(InventorySystem.Equip(r.Player, dagger));
            var exactSlot = r.Pack.FindEquippedBodyPart(dagger);
            Assert.NotNull(exactSlot);
            Assert.False(CarriedStorage.CanDeposit(r.Player, vessel, dagger, r.UI.CurrentZone, out _));

            r.Open();
            Assert.True(r.UI.ReopenItemActionPopupFor(dagger));
            Assert.AreSame(dagger, Get(Get(r.UI, "_itemActionPopup"), "Item"));
            Assert.GreaterOrEqual(ActionIndex(r, "unequip"), 0);
            Assert.IsEmpty(ItemStowIndices(r));
            Assert.IsEmpty(vessel.GetPart<ContainerPart>().Contents);
            Assert.AreSame(exactSlot, r.Pack.FindEquippedBodyPart(dagger));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void ShippedLooseGoodsUseTheSameDepositRuleAsTheirItemFirstMenu()
        {
            using var r = new Rig();
            var vessel = CarryForItemStow(r, "FieldSatchel");
            var admitted = new List<string>();
            var untagged = new List<string>();
            var categories = new HashSet<string>(StringComparer.Ordinal);
            r.Open();
            foreach (string blueprint in r.Factory.Blueprints.Keys.OrderBy(name => name, StringComparer.Ordinal))
            {
                var item = r.Factory.CreateEntity(blueprint);
                if (item?.GetPart<PhysicsPart>() is not { Takeable: true }
                    || string.IsNullOrWhiteSpace(item.GetPart<RenderPart>()?.DisplayName) || !r.Pack.AddObject(item)) continue;
                if (CarriedStorage.CanDeposit(r.Player, vessel, item, r.UI.CurrentZone, out _))
                {
                    Assert.AreSame(r.Player, item.GetPart<PhysicsPart>().InInventory);
                    Assert.True(r.UI.ReopenItemActionPopupFor(item), blueprint);
                    Assert.That(ItemStowIndices(r), Has.Length.EqualTo(1), blueprint);
                    Assert.True(CarriedStorage.TryDeposit(r.Player, vessel, item, r.UI.CurrentZone, out string reason), blueprint + " " + reason);
                    Assert.AreSame(item, vessel.GetPart<ContainerPart>().Contents.Single(), blueprint);
                    int drams = TradeSystem.GetDrams(r.Player);
                    int count = item.GetPart<StackerPart>()?.StackCount ?? 1;
                    Assert.True(CarriedStorage.TryWithdraw(r.Player, vessel, item, r.UI.CurrentZone, out reason), blueprint + " " + reason);
                    if (blueprint == "GoldCoin")
                    {
                        Assert.AreEqual(drams + 5 * count, TradeSystem.GetDrams(r.Player));
                        Assert.False(r.Pack.Contains(item));
                        Assert.IsEmpty(vessel.GetPart<ContainerPart>().Contents);
                        continue;
                    }
                    Assert.AreEqual(drams, TradeSystem.GetDrams(r.Player), blueprint);
                    admitted.Add(blueprint);
                    if (!item.HasTag("Item")) untagged.Add(blueprint);
                    categories.Add(ItemCategory.GetCategory(item));
                }
                Assert.True(r.Pack.RemoveObject(item), blueprint);
            }
            TestContext.WriteLine($"{admitted.Count} admitted named goods through the item-first menu and native transfers across {categories.Count} categories: {string.Join(", ", categories.OrderBy(name => name))}.");
            TestContext.WriteLine($"{untagged.Count} of the accepted goods have no Item tag: {string.Join(", ", untagged)}.");
            Assert.That(admitted.Count, Is.GreaterThanOrEqualTo(100));
            CollectionAssert.IsSubsetOf(new[] { "Tools", "Materials", "Food", "Books", "Containers" }, categories);
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        private static Entity CarryForItemStow(Rig r, string blueprint, int count = 1)
        {
            var item = r.Factory.CreateEntity(blueprint);
            Assert.NotNull(item, blueprint);
            if (item.GetPart<StackerPart>() is { } stack) stack.StackCount = count;
            Assert.True(r.Pack.AddObject(item), blueprint);
            Assert.True(r.Pack.Contains(item), blueprint);
            return item;
        }

        private static int OpenItemStow(Rig r, Entity item)
        {
            Assert.True(r.UI.ReopenItemActionPopupFor(item));
            var offers = ItemStowIndices(r);
            Assert.That(offers, Has.Length.EqualTo(1), "the selected item offers one route into carried storage");
            return offers.Single();
        }

        private static int[] ItemStowIndices(Rig r) => ((IList)Get(Get(r.UI, "_itemActionPopup"), "Actions"))
            .Cast<object>().Select((action, index) => (action, index))
            .Where(row => (string)Get(row.action, "Command") == StowSelected).Select(row => row.index).ToArray();

        private static string ItemStowLabel(Rig r, int index)
            => (string)Get(((IList)Get(Get(r.UI, "_itemActionPopup"), "Actions"))[index], "Label");

        private static void SelectItemStowRow(Rig r, int index)
        {
            var popup = Get(r.UI, "_itemActionPopup");
            popup.GetType().GetField("CursorIndex", Members).SetValue(popup, index);
            Call(r.UI, "Render");
            r.ActivatePainted(r.FindHit("PopupRow", index));
        }

        private static int LedgerStowIndex(Rig r, string label) => r.Rows("_ledgerCommands").Cast<object>()
            .Select((command, index) => (command, index)).Single(row =>
                ((string)Get(row.command, "Label")).IndexOf(label, StringComparison.OrdinalIgnoreCase) >= 0).index;
    }
}
