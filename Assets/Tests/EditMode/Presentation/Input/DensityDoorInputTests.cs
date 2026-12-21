using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Tests
{
    public sealed class DensityDoorInputTests : ShortcutFixture
    {
        [TestCase("SealedLibraryDoor", "StillleafKey", "Normal")]
        [TestCase("LockedDoor", "IronKey", "LookMode")]
        [TestCase("LockedChest", "IronKey", "Normal")]
        public void WorldMenuUnlockCostsOneActionAndKeepsTheKey(string blueprint, string keyName, string returnState)
        {
            var target = Item(blueprint);
            Assert.True(Zone.AddEntity(target, 11, 10));
            var key = Give(Player, keyName);
            var container = target.GetPart<ContainerPart>();
            if (container != null) container.Locked = true;
            var input = MakeInput();
            State(input, "_inputState", "WorldActionMenuOpen");
            State(input, "_worldActionMenuReturnState", returnState);
            var turns = input.TurnManager;
            int energy = turns.GetEnergy(Player), tick = turns.TickCount;
            var cell = Zone.GetEntityCell(target);
            var row = WorldMenuLayout.Target(target, cell, Player).Find(action => action.Command == "Unlock");
            Assert.NotNull(row);

            Call(input, "ExecuteWorldActionSelection", row, target, cell, false);

            Assert.False(target.GetPart<LockPart>().IsLocked);
            Assert.False(target.GetPart<PhysicsPart>().Solid);
            Assert.True(Inventory.Contains(key));
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            if (container != null) Assert.True(container.IsLocked, "An independent container seal still holds.");
            Assert.AreEqual(energy - TurnManager.ActionThreshold + (turns.TickCount - tick) * Player.GetStatValue("Speed", 100),
                turns.GetEnergy(Player), "Unlocking from the menu should cost the same as bumping.");
            Assert.AreEqual(returnState, Get(input, "_inputState").ToString());
        }

        [TestCase("lost key")]
        [TestCase("moved nearby")]
        [TestCase("already unlocked")]
        public void StaleWorldMenuUnlockLeavesLockCollisionAndTimeAlone(string change)
        {
            var target = Item("LockedDoor");
            Assert.True(Zone.AddEntity(target, 11, 10));
            var key = Give(Player, "IronKey");
            var input = MakeInput();
            State(input, "_inputState", "WorldActionMenuOpen");
            State(input, "_worldActionMenuReturnState", "LookMode");
            var cell = Zone.GetEntityCell(target);
            var row = WorldMenuLayout.Target(target, cell, Player).Find(action => action.Command == "Unlock");
            Assert.NotNull(row);
            if (change == "lost key") Assert.True(Inventory.RemoveObject(key));
            if (change == "moved nearby") Assert.True(Zone.MoveEntity(target, 11, 11));
            if (change == "already unlocked") target.GetPart<LockPart>().IsLocked = false;
            int energy = input.TurnManager.GetEnergy(Player), tick = input.TurnManager.TickCount;

            Call(input, "ExecuteWorldActionSelection", row, target, cell, false);

            Assert.AreEqual(change != "already unlocked", target.GetPart<LockPart>().IsLocked);
            Assert.True(target.GetPart<PhysicsPart>().Solid, "A stale unlock must not clear an existing obstruction.");
            Assert.AreEqual(energy, input.TurnManager.GetEnergy(Player));
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual("LookMode", Get(input, "_inputState").ToString());
        }

        [TestCase(true)] [TestCase(false)]
        public void SuccessfulBumpUnlockCostsOneActionAndNeverAlsoStrikes(bool breakable)
        {
            Player.RemovePart(Player.GetPart<BitLockerPart>());
            var door=Item("LockedDoor");var structure=door.GetPart<DestructiblePart>();structure.Hardness=0;
            if(!breakable)door.RemovePart(door.GetPart<DestructiblePart>());
            Assert.True(Zone.AddEntity(door,11,10));Give(Player,"IronKey");
            var input=MakeInput();int hp=structure.HP,energy=input.TurnManager.GetEnergy(Player),tick=input.TurnManager.TickCount;
            Press(Key.D,()=>Call(input,"Update"));
            Assert.False(door.GetPart<LockPart>().IsLocked);Assert.AreEqual((10,10),Zone.GetEntityPosition(Player));
            Assert.AreEqual(hp,structure.HP,"Unlocking must never fall through to bump-to-break on the same press.");
            Assert.AreEqual(energy-TurnManager.ActionThreshold+(input.TurnManager.TickCount-tick)*Player.GetStatValue("Speed",100),input.TurnManager.GetEnergy(Player));
            Assert.Greater(input.TurnManager.TickCount,tick,"Unlock must be a paid ordinary action even without a destruction fallback.");
        }
        [Test]public void MissingKeyUnbreakableControlRemainsStationaryAndFree()
        {
            Player.RemovePart(Player.GetPart<BitLockerPart>());var door=Item("LockedDoor");door.RemovePart(door.GetPart<DestructiblePart>());Assert.True(Zone.AddEntity(door,11,10));
            var input=MakeInput();int energy=input.TurnManager.GetEnergy(Player),tick=input.TurnManager.TickCount;
            Press(Key.D,()=>Call(input,"Update"));Assert.True(door.GetPart<LockPart>().IsLocked);Assert.AreEqual((10,10),Zone.GetEntityPosition(Player));Assert.AreEqual(tick,input.TurnManager.TickCount);Assert.AreEqual(energy,input.TurnManager.GetEnergy(Player));
        }
        [Test]public void OrdinaryBreakableBlockerStillTakesOneStrike()
        {
            Player.RemovePart(Player.GetPart<BitLockerPart>());var target=Item("LockedDoor");target.RemovePart(target.GetPart<LockPart>());target.GetPart<DestructiblePart>().Hardness=0;Assert.True(Zone.AddEntity(target,11,10));
            var input=MakeInput();int hp=target.GetPart<DestructiblePart>().HP,tick=input.TurnManager.TickCount;
            Press(Key.D,()=>Call(input,"Update"));Assert.Less(target.GetPart<DestructiblePart>().HP,hp);Assert.AreEqual((10,10),Zone.GetEntityPosition(Player));Assert.Greater(input.TurnManager.TickCount,tick);
        }
        InputHandler MakeInput()
        {
            var input=Component<InputHandler>();input.PlayerEntity=Player;input.CurrentZone=Zone;input.MoveRepeatDelay=0;Set(input,"_lastMoveTime",-999f);
            var turns=new TurnManager();turns.AddEntity(Player);turns.ProcessUntilPlayerTurn();input.TurnManager=turns;return input;
        }
    }
}
