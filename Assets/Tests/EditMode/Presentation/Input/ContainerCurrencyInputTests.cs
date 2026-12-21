using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Tests
{
    public sealed class ContainerCurrencyInputTests : ContainerCurrencyFixture
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static object Call(object owner, string method, params object[] args) => owner.GetType().GetMethod(method,Hidden).Invoke(owner,args);
        static object Field(object owner,string name) => owner.GetType().GetField(name,Hidden|BindingFlags.Public).GetValue(owner);
        static void State(Gamepad pad,InputHandler input,GamepadState value)
        {
            InputSystem.QueueStateEvent(pad,value); InputSystem.Update();
            // Synthetic EditMode states do not advance Time.time.
            typeof(InputHandler).GetField("_lastMoveTime",Hidden).SetValue(input,-999f);
            typeof(InputHandler).GetField("_lastWaitTime",Hidden).SetValue(input,-999f); Call(input,"Update");
        }
        [TestCase("success")] [TestCase("locked")] [TestCase("overflow")] [TestCase("after")]
        public void ActualControllerContainerLootCreditsOnlyCommittedCoins(string condition)
        {
            var inputs=new InputTestFixture();inputs.Setup();
            try{using(var ui=new HotbarSaveFixture(true,false)){
                var pad=InputSystem.AddDevice<Gamepad>();pad.MakeCurrent();var manager=OverworldZoneManager.CreateDetached(Factory,64,true);manager.SetActiveZone(Zone);var coin=Coin();
                Clock.RestoreSavedState(17,true,Actor,new List<TurnManager.SavedTurnEntry>{new TurnManager.SavedTurnEntry{Entity=Actor,Energy=TurnManager.ActionThreshold}});
                ui.BindOld(GameSessionState.Capture("container-currency","native-confirmation",manager,Clock,Actor));
                var pickup=ui.Root.AddComponent<PickupUI>();ui.Input.PickupUI=pickup;State(pad,ui.Input,new GamepadState());Call(ui.Input,"OpenContainerLoot",Box,Contents);Assert.True(pickup.IsOpen);State(pad,ui.Input,new GamepadState());
                if(condition=="locked")Contents.Locked=true;if(condition=="overflow")TradeSystem.SetDrams(Actor,int.MaxValue);if(condition=="after")coin.AddPart(new Hook{Action=e=>throw new InvalidOperationException("native currency callback failure")});
                int tick=Clock.TickCount,energy=Clock.GetEnergy(Actor),purse=TradeSystem.GetDrams(Actor);State(pad,ui.Input,new GamepadState().WithButton(GamepadButton.South));bool success=condition=="success";
                Assert.AreEqual(success?purse+15:purse,TradeSystem.GetDrams(Actor));Assert.AreEqual(!success,Contents.Contents.Contains(coin));Assert.False(Pack.Objects.Contains(coin));Assert.AreEqual(success?0:3,coin.GetPart<StackerPart>().StackCount);Assert.AreEqual(!success,pickup.IsOpen);
                if(success){Assert.Greater(Clock.TickCount,tick);Assert.AreEqual(energy-TurnManager.ActionThreshold+(Clock.TickCount-tick)*Actor.GetStatValue("Speed",TurnManager.DefaultSpeed),Clock.GetEnergy(Actor));}else{Assert.AreEqual(tick,Clock.TickCount);Assert.AreEqual(energy,Clock.GetEnergy(Actor));}
                int after=TradeSystem.GetDrams(Actor);State(pad,ui.Input,new GamepadState().WithButton(GamepadButton.South));Assert.AreEqual(after,TradeSystem.GetDrams(Actor),"held confirm cannot mint again");
            }}finally{inputs.TearDown();}
        }
    }

    public sealed class EmptyCacheMemoryTests : ContainerCurrencyFixture
    {
        const string Report = "Empty when you last checked.";

        [SetUp]
        public void SeeNearbyStorage()
        {
            for (int x = 9; x <= 11; x++)
                for (int y = 9; y <= 11; y++)
                    Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = true;
        }

        void Open(Entity owner, List<Entity> supplied = null)
        {
            var host = new UnityEngine.GameObject("cache visit");
            try
            {
                var ui = host.AddComponent<PickupUI>();
                ui.PlayerEntity = Actor;
                ui.CurrentZone = Zone;
                ui.Open(supplied ?? owner.GetPart<ContainerPart>().Contents, owner);
                ui.Close();
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        void Check(Entity owner, bool expected, Entity observer = null)
        {
            var cell = Zone.GetEntityCell(owner);
            observer ??= Actor;
            var lines = new List<string>();
            StateReader.CollectMenuStatus(owner, Zone, cell, observer, lines);
            Assert.AreEqual(expected ? 1 : 0, lines.FindAll(x => x == Report).Count, owner.BlueprintName + " menu");
            var examine = owner.GetPart<ExaminablePart>();
            if (examine == null) return;
            Assert.AreEqual(expected, examine.BuildWorldExamineLine(Zone, cell, observer).Contains(Report), owner.BlueprintName + " quick");
            Assert.AreEqual(expected, ExamineDocumentBuilder.BuildWorld(owner, Zone, cell, observer)?.ToPlainText().Contains(Report) == true, owner.BlueprintName + " full");
        }

        [Test]
        public void OnlyTheActualVisitTeachesEmptinessAndAnUnseenRefillDoesNotAnnounceItself()
        {
            var other = Place("Chest", 10, 11);
            var stranger = Place("Player", 9, 10);
            Check(Box, false);
            Open(Box, new List<Entity>());
            Check(Box, false);
            Contents.Locked = true;
            Open(Box);
            Contents.Locked = false;
            Check(Box, false);
            Open(Box);
            Check(Box, true);
            Check(Box, false, stranger);
            Check(other, false);
            Zone.GetEntityCell(Box).IsVisible = false;
            Check(Box, false);
            Zone.GetEntityCell(Box).IsVisible = true;
            Coin();
            Check(Box, true);
            Open(Box);
            Check(Box, false);
        }

        [Test]
        public void OnlyACommittedLastTakeMarksTheCacheAndStoringClearsIt()
        {
            var food = Factory.CreateEntity("Starapple");
            Assert.True(Contents.AddItem(food));
            var coin = Coin();
            Assert.True(Take(food).Success);
            Check(Box, false);
            Assert.False(Take(coin, rollback: true).Success);
            Check(Box, false);
            Assert.True(Take(coin).Success);
            Check(Box, true);
            Contents.Locked = true;
            Assert.False(InventorySystem.ExecuteCommand(new PutInContainerCommand(Box, food), Actor, Zone).Success);
            Contents.Locked = false;
            Check(Box, true);
            Assert.True(InventorySystem.ExecuteCommand(new PutInContainerCommand(Box, food), Actor, Zone).Success);
            Check(Box, false);
        }

        [Test]
        public void EmptyBasketRefilledInThePackDoesNotKeepTheOldObservationOnTheGround()
        {
            var basket = Place("WovenBasket", 10, 11);
            Open(basket);
            Check(basket, true);
            Assert.True(Zone.RemoveEntity(basket));
            Assert.True(Pack.AddObject(basket));
            Assert.True(CarriedStorage.TryDeposit(Actor, basket, Carry("Starapple"), Zone, out string reason), reason);
            Assert.True(Pack.RemoveObject(basket));
            Assert.True(Zone.AddEntity(basket, 10, 11));
            Check(basket, false);
        }

        [Test]
        public void InspectingARefilledBasketInThePackRevisesTheLastVisitWithoutMovingAnItem()
        {
            var basket = Place("WovenBasket", 10, 11);
            var storage = basket.GetPart<ContainerPart>();
            Open(basket);
            var food = Factory.CreateEntity("Starapple");
            Assert.True(storage.AddItem(food));
            Check(basket, true);
            Assert.True(Zone.RemoveEntity(basket));
            Assert.True(Pack.AddObject(basket));
            Assert.True(CarriedStorage.TryBrowse(Actor, basket, out var current));
            Assert.AreSame(storage, current);
            var host = new UnityEngine.GameObject("pack visit");
            try
            {
                var ui = host.AddComponent<InventoryUI>();
                ui.PlayerEntity = Actor;
                ui.CurrentZone = Zone;
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                typeof(InventoryUI).GetMethod("Rebuild", flags).Invoke(ui, null);
                typeof(InventoryUI).GetMethod("SetStorageExpanded", flags).Invoke(ui, new object[] { basket, storage, true });
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
            Assert.True(Pack.RemoveObject(basket));
            Assert.True(Zone.AddEntity(basket, 10, 11));
            Assert.AreSame(food, storage.Contents[0]);
            Check(basket, false);
        }

        [Test]
        public void AllShippedStorageViewsRememberAnEmptyVisitOnlyWithActualAccess()
        {
            var seen = new HashSet<string>();
            foreach (string name in Factory.Blueprints.Keys)
            {
                if (!Factory.Blueprints[name].Parts.ContainsKey("Container")) continue;
                var owner = Factory.CreateEntity(name);
                if (owner?.GetPart<ContainerPart>() is not { } storage) continue;
                seen.Add(name);
                Assert.True(Zone.AddEntity(owner, 9, 10), name);
                Check(owner, false);
                storage.Locked = false;
                if (owner.GetPart<LockPart>() is { } key) key.IsLocked = false;
                storage.Contents.Clear();
                Open(owner);
                bool allowed = name != "CinderholdOilRecoveryTray" && !storage.IsLocked
                    && storage.AllowsCleanAccess && owner.GetPart<RenderPart>()?.Visible == true;
                Check(owner, allowed);
                Zone.RemoveEntity(owner);
            }
            Assert.True(seen.Contains("FreightBox"));
            Assert.AreEqual(42, seen.Count);
        }
    }
}
