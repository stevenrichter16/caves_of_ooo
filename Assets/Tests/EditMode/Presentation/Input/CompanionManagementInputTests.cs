using System;
using System.Reflection;
using System.Linq;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Tests
{
    public sealed class CompanionManagementInputTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        readonly InputTestFixture devices = new InputTestFixture();
        HotbarSaveFixture scope;
        InputHandler input;
        WorldActionMenuUI menu;
        Gamepad pad;
        Entity player, follower;
        Zone zone;
        [SetUp] public void SetUp()
        {
            devices.Setup(); scope = new HotbarSaveFixture(true, false);
            input = scope.Input; player = input.PlayerEntity; zone = input.CurrentZone;
            player.SetTag("Creature"); player.AddPart(new PhysicsPart { Solid = true });
            player.AddPart(new BrainPart { CurrentZone = zone }); player.AddPart(new RenderPart { DisplayName = "you" });
            follower = new Entity { ID = "menu-companion", BlueprintName = "Companion" };
            follower.SetTag("Creature"); follower.AddPart(new PhysicsPart { Solid = true });
            follower.AddPart(new RenderPart { DisplayName = "companion" });
            player.AddPart(new InventoryPart()); follower.AddPart(new InventoryPart());
            var body = new Body(); body.SetBody(AnatomyFactory.CreateHumanoid()); follower.AddPart(body);
            follower.AddPart(new BrainPart { CurrentZone = zone }); follower.AddPart(new StatusEffectsPart());
            follower.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 20, Max = 20 };
            Assert.True(zone.AddEntity(follower, 4, 4));
            Assert.True(follower.ApplyEffect(new RecruitedEffect(player), player, zone));
            for(int y=3;y<=5;y++)for(int x=3;x<=5;x++)zone.GetCell(x,y).IsVisible=zone.GetCell(x,y).Explored=true;
            menu = scope.Root.AddComponent<WorldActionMenuUI>(); input.WorldActionMenuUI = menu;
            pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent(); State(new GamepadState());
        }
        [TearDown] public void TearDown() { scope?.Dispose(); devices.TearDown(); }
        void State(GamepadState state)
        {
            InputSystem.QueueStateEvent(pad, state); InputSystem.Update();
            // EditMode state updates do not advance Time.time. Each synthetic
            // gesture represents a later input opportunity, as in the native
            // controller gameplay fixture; preserve the production rate gate.
            typeof(InputHandler).GetField("_lastMoveTime", Private).SetValue(input, -999f);
            Call("Update");
        }
        object Call(string method, params object[] args) => typeof(InputHandler).GetMethod(method, Private).Invoke(input, args);
        void Open(bool controller)
        {
            State(new GamepadState());
            if (controller) State(new GamepadState { leftStick = Vector2.right, leftTrigger = 1 }.WithButton(GamepadButton.South));
            else Call("InteractInDirection", 1, 0);
            Assert.True(menu.IsOpen); Assert.AreSame(follower, menu.SelectedTarget);
            State(new GamepadState());
        }
        void Confirm()
        {
            State(new GamepadState().WithButton(GamepadButton.South));
            Assert.False(menu.IsOpen, "Native A must execute and close the actual menu.");
            State(new GamepadState());
        }
        Entity Carry(Entity owner, bool gear = false, string id = "menu-supplies", int count = 1)
        {
            var item = new Entity { ID = id, BlueprintName = id };
            if (count > 1) item.AddPart(new StackerPart { StackCount = count });
            item.AddPart(new RenderPart { DisplayName = "supplies" }); item.AddPart(new PhysicsPart { Takeable = true, Weight = 2 });
            if (gear) item.AddPart(new EquippablePart { Slot = "Hand" });
            Assert.True(owner.GetPart<InventoryPart>().AddObject(item)); return item;
        }
        void Select(string prefix)
        {
            var row = WorldInteractionSystem.GatherActions(follower, player).FirstOrDefault(a => a.Command.StartsWith(prefix, StringComparison.Ordinal));
            Assert.NotNull(row, "A current real companion menu choice must exist."); menu.RestoreHighlight(row); Assert.AreEqual(row.Command, menu.HighlightedAction.Command);
        }
        void AssertCost(int tick,int energy,int speed,int actions)
        {
            Assert.AreEqual(speed,input.TurnManager.GetSpeed(player));
            long spent=(long)(input.TurnManager.TickCount-tick)*speed+energy-input.TurnManager.GetEnergy(player);
            Assert.AreEqual((long)actions*TurnManager.ActionThreshold,spent,"Exact energy accounting must show one committed action, not one scheduler tick.");
        }
        [TestCase(false)] [TestCase(true)] public void NearbyPackGiveUsesNativeConfirmationAndOnePaidAction(bool controller)
        {
            var item = Carry(player); int tick=input.TurnManager.TickCount, energy=input.TurnManager.GetEnergy(player), speed=input.TurnManager.GetSpeed(player);
            Open(controller); Select("CompanionGive|"); Confirm();
            Assert.Contains(item,follower.GetPart<InventoryPart>().Objects); Assert.False(player.GetPart<InventoryPart>().Objects.Contains(item));
            AssertCost(tick,energy,speed,1);
        }
        [Test] public void FullPacksLeaveOrdersAccessibleAndGroupOnlyRepeatedChoices()
        {
            var cell = zone.GetEntityCell(follower);
            var empty = WorldMenuLayout.Target(follower, cell, player);
            foreach (string title in new[] { "give to companion", "retrieve from companion", "companion gear" })
                Assert.False(empty.Any(r => WorldInteractionSystem.ToolGroupHeading(r.Command) == title));
            for (int i = 0; i < 48; ++i)
                Carry(player, id: "field|" + i, count: i == 47 ? 3 : 1);
            Carry(follower, true, "sword");
            Carry(follower, true, "knife");
            Carry(follower, id: "apple", count: 2);

            var root = WorldMenuLayout.Target(follower, cell, player);
            Assert.True(root.Any(r => r.Command == "CompanionPack"));
            Assert.True(root.Any(r => r.Command == CompanionOrders.StayCommand));
            Assert.True(root.Any(r => r.Command == "CompanionStepAside"));
            var raw = WorldInteractionSystem.GatherActions(follower, player);
            var managed = raw.Where(r => r.Command.StartsWith("Companion", StringComparison.Ordinal)
                && r.Command.Contains("|")).Select(r => r.Command).ToArray();
            Assert.False(root.Any(r => managed.Contains(r.Command)));
            var visible = new System.Collections.Generic.List<string>();
            foreach (string title in new[] { "give to companion", "retrieve from companion", "companion gear" })
            {
                var group = root.Single(r => WorldInteractionSystem.ToolGroupHeading(r.Command) == title);
                var rows = WorldMenuLayout.Children(cell, player, title, follower, false);
                Assert.AreEqual(WorldInteractionSystem.ToolGroupBackPrefix + title, rows.Last().Command);
                StringAssert.Contains("(" + (rows.Count - 1) + ")", group.Display);
                visible.AddRange(rows.Take(rows.Count - 1).Select(r => r.Command));
                if (title == "give to companion")
                {
                    Assert.AreEqual(49, rows.Count);
                    Assert.AreEqual(48, rows.Take(48).Select(r => (r.Display, r.WorldMenuAside)).Distinct().Count());
                    Assert.True(rows.Any(r => r.Display.Contains("x3") || r.WorldMenuAside?.Contains("x3") == true));
                }
            }
            CollectionAssert.AreEquivalent(managed, visible);
            follower.GetEffect<RecruitedEffect>().Dismiss(player);
            Assert.AreEqual(1, WorldMenuLayout.Children(cell, player, "give to companion", follower, false).Count);
        }

        [TestCase(false)] [TestCase(true)]
        public void GroupedGiveRestoresHighlightOnBackThenChecksExactStackBeforePaying(bool changeQuantity)
        {
            var first = Carry(player, id: "first");
            var second = Carry(player, id: "c|two", count: 3);
            var group = WorldMenuLayout.Target(follower, zone.GetEntityCell(follower), player)
                .Single(r => WorldInteractionSystem.ToolGroupHeading(r.Command) == "give to companion");
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(player), speed = input.TurnManager.GetSpeed(player);
            void Press(GamepadButton button)
            {
                State(new GamepadState().WithButton(button));
                State(new GamepadState());
            }
            Open(true);
            menu.RestoreHighlight(group);
            Press(GamepadButton.South);
            Assert.AreEqual("give to companion", menu.ToolGroupHeading);
            Press(GamepadButton.East);
            Assert.True(menu.IsOpen);
            Assert.AreEqual(group.Command, menu.HighlightedAction.Command);
            Press(GamepadButton.South);
            Select("CompanionGive|" + Uri.EscapeDataString(second.ID) + "|3");
            AssertCost(tick, energy, speed, 0);
            if (changeQuantity) second.GetPart<StackerPart>().StackCount = 2;
            Confirm();
            Assert.Contains(first, player.GetPart<InventoryPart>().Objects);
            Assert.Contains(second, (changeQuantity ? player : follower).GetPart<InventoryPart>().Objects);
            AssertCost(tick, energy, speed, changeQuantity ? 0 : 1);
        }

        [TestCase(false)] [TestCase(true)]
        public void PageAFullPackThenPickTheMarkedStackWithTheUsualKeys(bool stale)
        {
            var items = Enumerable.Range(0, 44)
                .Select(i => Carry(player, id: "kit-" + i.ToString("D2"), count: i == 42 ? 3 : 1)).ToArray();
            foreach (var item in items) item.GetPart<RenderPart>().DisplayName = "bundle " + item.ID;
            items[43].GetPart<RenderPart>().DisplayName = "woven net";
            var marked = items[42];
            marked.GetPart<RenderPart>().DisplayName = "willow haft";
            marked.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Willow's fetch stick" });
            var cell = zone.GetEntityCell(follower);
            var group = WorldMenuLayout.Target(follower, cell, player)
                .Single(r => WorldInteractionSystem.ToolGroupHeading(r.Command) == "give to companion");
            var entries = WorldMenuLayout.Children(cell, player, "give to companion", follower, false);
            Assert.AreEqual(45, entries.Count);
            Assert.AreEqual("CompanionGive|" + marked.ID + "|3", entries[42].Command);
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(player), speed = input.TurnManager.GetSpeed(player);
            menu.UseLedgerView = true;
            Open(true);
            menu.RestoreHighlight(group);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            Assert.AreEqual("give to companion", menu.ToolGroupHeading);
            State(new GamepadState { rightStick = Vector2.down });
            State(new GamepadState());
            Assert.AreEqual(entries[12].Command, menu.HighlightedAction.Command);
            Assert.True(menu.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.Contains("Right stick")));
            State(new GamepadState { rightStick = Vector2.up });
            State(new GamepadState());
            Assert.AreEqual(entries[0].Command, menu.HighlightedAction.Command);

            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            void Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                InputSystem.Update();
                typeof(InputHandler).GetField("_lastMoveTime", Private).SetValue(input, -999f);
                Call("Update");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                Call("Update");
            }
            Press(Key.End);
            Assert.AreEqual(entries[44].Command, menu.HighlightedAction.Command);
            Press(Key.UpArrow);
            Press(Key.UpArrow);
            Assert.AreEqual(entries[42].Command, menu.HighlightedAction.Command);
            StringAssert.Contains("Willow's fetch stick", menu.HighlightedAction.Display);
            AssertCost(tick, energy, speed, 0);
            if (stale) marked.GetPart<StackerPart>().StackCount--;
            Press(Key.Enter);
            Assert.False(menu.IsOpen);
            Assert.Contains(marked, (stale ? player : follower).GetPart<InventoryPart>().Objects);
            Assert.AreEqual(stale ? 0 : 1, follower.GetPart<InventoryPart>().Objects.Count);
            Assert.AreEqual(stale ? 44 : 43, player.GetPart<InventoryPart>().Objects.Count);
            AssertCost(tick, energy, speed, stale ? 0 : 1);
        }

        [Test] public void PackReaderIsFreeAndStaleTransferIsFree()
        {
            var item=Carry(player); int tick=input.TurnManager.TickCount, energy=input.TurnManager.GetEnergy(player), speed=input.TurnManager.GetSpeed(player);
            Open(true); Select("CompanionPack"); Confirm(); Assert.AreEqual(tick,input.TurnManager.TickCount);
            Assert.True(MessageLog.HasPendingAnnouncement); MessageLog.ConsumeAnnouncement();
            Open(true); Select("CompanionGive|"); follower.GetEffect<RecruitedEffect>().Dismiss(player); Confirm();
            Assert.Contains(item,player.GetPart<InventoryPart>().Objects); Assert.AreEqual(tick,input.TurnManager.TickCount);
        }
        [Test] public void DeliberateGearSelectionUsesActualSlotAndPaysOnce()
        {
            var item=Carry(follower,true); int tick=input.TurnManager.TickCount, energy=input.TurnManager.GetEnergy(player), speed=input.TurnManager.GetSpeed(player);
            Open(true); Select("CompanionEquip|"); Confirm();
            Assert.True(InventorySystem.IsEquipped(follower,item)); AssertCost(tick,energy,speed,1);
        }
        [TestCase(false)] [TestCase(true)] public void StepAsidePaysOnlyAfterSuccessfulVoluntaryMovement(bool veto)
        {
            int tick=input.TurnManager.TickCount,energy=input.TurnManager.GetEnergy(player),speed=input.TurnManager.GetSpeed(player); var before=zone.GetEntityPosition(follower);
            Open(true); Select("CompanionStepAside"); if(veto) follower.AddPart(new VetoMove()); Confirm();
            Assert.AreEqual(!veto,zone.GetEntityPosition(follower)!=before); AssertCost(tick,energy,speed,veto?0:1);
        }
        [TestCase("CompanionPack", false)] [TestCase("CompanionPack", true)]
        [TestCase("CompanionCompare|", false)] [TestCase("CompanionCompare|", true)]
        public void RealReaderOpensAndReturnsToItsOrdinaryOrLookContextWithoutPaying(string command, bool looking)
        {
            var item=Carry(follower,true);
            var reader=scope.Root.AddComponent<AnnouncementUI>();input.AnnouncementUI=reader;
            int tick=input.TurnManager.TickCount,energy=input.TurnManager.GetEnergy(player),speed=input.TurnManager.GetSpeed(player);
            if(looking)
            {
                var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
                void KeyPress(Key key)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));InputSystem.Update();
                    typeof(InputHandler).GetField("_lastMoveTime",Private).SetValue(input,-999f);Call("Update");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();
                    typeof(InputHandler).GetField("_lastMoveTime",Private).SetValue(input,-999f);Call("Update");
                }
                KeyPress(Key.L);Assert.AreEqual("LookMode",HotbarSaveFixture.Get(input,"_inputState").ToString());
                KeyPress(Key.RightArrow);KeyPress(Key.Enter);
                Assert.True(menu.IsOpen);Assert.AreSame(follower,menu.SelectedTarget);
                Assert.AreEqual("LookMode",HotbarSaveFixture.Get(input,"_worldActionMenuReturnState").ToString());
            }
            else Open(true);
            Select(command);Confirm();
            Assert.True(reader.IsOpen,"The real announcement reader must open; a queued sidebar log is insufficient.");
            Assert.AreEqual("AnnouncementOpen",HotbarSaveFixture.Get(input,"_inputState").ToString());
            StringAssert.Contains(command=="CompanionPack"?"companion pack":"Equipment comparison",string.Join(" ",reader.VisibleLines));
            Assert.False(MessageLog.HasPendingAnnouncement);AssertCost(tick,energy,speed,0);
            State(new GamepadState().WithButton(GamepadButton.East));State(new GamepadState());
            Assert.False(reader.IsOpen);Assert.AreEqual(looking?"LookMode":"Normal",HotbarSaveFixture.Get(input,"_inputState").ToString());
            Assert.Contains(item,follower.GetPart<InventoryPart>().Objects);AssertCost(tick,energy,speed,0);
        }
        public sealed class VetoMove : Part { public override string Name=>"CompanionMenuVetoMove"; public override bool HandleEvent(GameEvent e)=>e.ID!="BeforeMove"; }
    }
}
