using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CavesOfOoo.Tests
{
    public sealed class DensityLockedContainerInputTests : ShortcutFixture
    {
        [Test]
        public void OpeningAnEmptyChestSelectsTheFirstItemYouCanStore()
        {
            var chest = Item("Chest");
            Assert.True(Zone.AddEntity(chest, 11, 10));
            var timber = Give(Player, "SalvagedTimber");
            var input = OpenChest(chest, ledger: true);
            Assert.That(chest.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.True(Inventory.Contains(timber));
            Press(Key.Enter, input.PickupUI.HandleInput);
            Assert.That(chest.GetPart<ContainerPart>().Contents, Does.Contain(timber));
            Assert.True(input.PickupUI.IsOpen);
        }

        [Test]
        public void StorageGroupsBothSidesAndOnlyItemRowsCanTransfer()
        {
            var chest = Item("Chest");
            var container = chest.GetPart<ContainerPart>();
            Assert.True(Zone.AddEntity(chest, 11, 10));
            Assert.True(container.AddItem(Item("Dagger")));
            var timber = Give(Player, "SalvagedTimber");
            var tonic = Give(Player, "HealingTonic");
            var input = OpenChest(chest, ledger: true);

            bool Shows(string category) => input.PickupUI.GetComponentsInChildren<Text>().Any(label => label.text == category);
            Assert.True(Shows(ItemCategory.MeleeWeapons));
            Press(Key.RightArrow, input.PickupUI.HandleInput);
            Assert.True(Shows(ItemCategory.Tonics));
            Assert.True(Shows(ItemCategory.Materials));
            Press(Key.DownArrow, input.PickupUI.HandleInput);
            Press(Key.Enter, input.PickupUI.HandleInput);
            Assert.That(container.Contents, Does.Contain(timber));
            Assert.False(Shows(ItemCategory.Materials), "The heading is removed when its last item is stored.");
            Assert.True(Inventory.Contains(tonic));

            Press(Key.A, input.PickupUI.HandleInput);
            Assert.That(container.Contents, Does.Contain(tonic));
            Press(Key.LeftArrow, input.PickupUI.HandleInput);
            Assert.True(Shows(ItemCategory.MeleeWeapons));
            Assert.True(Shows(ItemCategory.Tonics));
            Assert.True(Shows(ItemCategory.Materials));
            Press(Key.B, input.PickupUI.HandleInput);
            Assert.True(Inventory.Contains(tonic), "The shortcut refers to the second item, not the second heading.");
            Assert.That(container.Contents, Does.Contain(timber));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OpenStorageLetsThePlayerDepositFromTheirPack(bool alreadyStocked)
        {
            var chest = Item("Chest");
            var container = chest.GetPart<ContainerPart>();
            if (alreadyStocked) Assert.True(container.AddItem(Item("Dagger")));
            Assert.True(Zone.AddEntity(chest, 11, 10));
            var item = Give(Player, "SalvagedTimber");
            var input = OpenChest(chest, ledger: true);

            Assert.True(input.PickupUI.IsOpen, "An empty chest must open so the player can fill it.");
            Assert.True(input.PickupUI.GetComponentsInChildren<Text>()
                .Any(label => label.text.Contains("Store from pack")), "The store tab must be visible on both empty and stocked chests.");
            Press(Key.RightArrow, input.PickupUI.HandleInput);
            Press(Key.Enter, input.PickupUI.HandleInput);
            Assert.That(container.Contents, Does.Contain(item));
            Assert.False(Inventory.Contains(item));
            Assert.True(input.PickupUI.IsOpen);

            Press(Key.LeftArrow, input.PickupUI.HandleInput);
            if (alreadyStocked) Press(Key.DownArrow, input.PickupUI.HandleInput);
            Press(Key.Enter, input.PickupUI.HandleInput);
            Assert.True(Inventory.Contains(item));
            Assert.False(container.Contents.Contains(item));
        }

        [TestCase("locked")]
        [TestCase("moved")]
        [TestCase("full")]
        public void StaleOrFullStorageRefusesWithoutRemovingTheItem(string fault)
        {
            var chest = Item("Chest");
            Assert.True(Zone.AddEntity(chest, 11, 10));
            var container = chest.GetPart<ContainerPart>();
            var item = Give(Player, "SalvagedTimber");
            var input = OpenChest(chest);
            Assert.True(input.PickupUI.IsOpen);
            Press(Key.RightArrow, input.PickupUI.HandleInput);

            if (fault == "locked") container.Locked = true;
            else if (fault == "moved") Assert.True(Zone.MoveEntity(chest, 11, 11));
            else container.MaxItems = 0;
            Press(Key.Enter, input.PickupUI.HandleInput);
            Assert.That(container.Contents, Is.Empty);
            Assert.True(Inventory.Contains(item));
            Assert.True(input.PickupUI.IsOpen);
        }

        private InputHandler OpenChest(Entity chest, bool ledger = false)
        {
            var input = Component<InputHandler>();
            input.PlayerEntity = Player;
            input.CurrentZone = Zone;
            input.PickupUI = Component<PickupUI>();
            input.PickupUI.Tilemap = Tiles();
            input.PickupUI.PopupCamera = OutsideCamera();
            Set(input.PickupUI, "UseLedgerView", ledger);
            State(input, "_worldActionMenuReturnState", "Normal");
            State(input, "_inputState", "WorldActionMenuOpen");
            var action = WorldInteractionSystem.GatherActions(chest, Player).Single(a => a.Command == "OpenContainer");
            Call(input, "ExecuteWorldActionSelection", action, chest, Zone.GetEntityCell(chest), false);
            return input;
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void StaleOpenSelectionCannotRevealEitherKindOfLockedContainer(bool partLock, bool legacyLock)
        {
            var chest = Item("LockedChest");
            var container = chest.GetPart<ContainerPart>();
            var keyLock = chest.GetPart<LockPart>();
            keyLock.IsLocked = false;
            container.Locked = false;
            var item = Item("Dagger");
            Assert.IsTrue(container.AddItem(item));
            Assert.IsTrue(Zone.AddEntity(chest, 11, 10));
            var action = WorldInteractionSystem.GatherActions(chest, Player)
                .Single(a => a.Command == "OpenContainer");

            // Simulate a lock changing while the previously gathered menu is open.
            keyLock.IsLocked = partLock;
            container.Locked = legacyLock;
            var input = Component<InputHandler>();
            input.PlayerEntity = Player;
            input.CurrentZone = Zone;
            input.PickupUI = Component<PickupUI>();
            input.PickupUI.Tilemap = Tiles();
            input.PickupUI.PopupCamera = OutsideCamera();
            State(input, "_worldActionMenuReturnState", "Normal");
            State(input, "_inputState", "WorldActionMenuOpen");
            Call(input, "ExecuteWorldActionSelection", action, chest, Zone.GetEntityCell(chest), false);

            bool locked = partLock || legacyLock;
            Assert.AreEqual(!locked, input.PickupUI.IsOpen,
                "A stale menu must obey the current authoritative lock.");
            Assert.AreEqual(locked ? "Normal" : "PickupOpen", Get(input, "_inputState").ToString());
            Assert.AreSame(item, container.Contents.Single());
            Assert.IsFalse(Inventory.Contains(item));
            Assert.AreEqual(partLock, keyLock.IsLocked);
            Assert.AreEqual(legacyLock, container.Locked);
        }
    }
}
