using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Tests
{
    public sealed class CampFixtureBumpInputTests : LookKeyFixture
    {
        Entity Box(int x=11,int y=10,bool playerHeld=true)
        {
            Diag.ResetAll();Diag.SetChannel("movement",true);
            var box=Item("CampBox");
            box.GetPart<PhysicsPart>().Solid=true;
            box.GetPart<PhysicsPart>().Takeable=false;
            if(playerHeld) {
                box.AddPart(new InstallablePart { Mode=InstallablePart.Portable, State=InstallablePart.Installed });
                box.AddPart(new InstallationMarkerPart { Origin=HeldFixtureActions.PlayerOrigin, InstallationId="player:"+box.ID, RetainZone=true });
                box.SetTag("Owned","true");
            }
            Assert.True(Zone.AddEntity(box,x,y));return box;
        }
        [TestCase(1,0,Key.D)] [TestCase(-1,0,Key.A)]
        [TestCase(0,1,Key.S)] [TestCase(0,-1,Key.W)]
        public void RealMovementBumpKeepsOwnedInstalledBoxAndCostsNoTurn(int dx,int dy,Key key)
        {
            var box=Box(10+dx,10+dy);var child=Item("Dagger");
            Assert.True(box.GetPart<ContainerPart>().AddItem(child));
            var input=Input();int hp=box.GetPart<DestructiblePart>().HP;
            int tick=input.TurnManager.TickCount,energy=input.TurnManager.GetEnergy(Player);
            Press(key,()=>Tick(input));
            Assert.AreEqual(hp,box.GetPart<DestructiblePart>().HP,"Movement must not spend the player's own camp box.");
            CollectionAssert.Contains(Zone.GetCell(10+dx,10+dy).Objects,box);Assert.AreEqual((10,10),Zone.GetEntityPosition(Player));
            CollectionAssert.Contains(box.GetPart<ContainerPart>().Contents,child);
            Assert.AreEqual(tick,input.TurnManager.TickCount);Assert.AreEqual(energy,input.TurnManager.GetEnergy(Player));
            StringAssert.Contains("deliberately break",string.Join("|",MessageLog.GetRecent(3)));
            Assert.True(Diag.Snapshot(50).Any(r=>r.Kind=="CampFixtureBumpBlocked"));
        }
        [TestCase("generated")] [TestCase("handed-over")] [TestCase("loose")] [TestCase("owned-tag-only")]
        public void UnheldStorageKeepsItsContentsOnAMovementBump(string state)
        {
            var box=Box(playerHeld:state!="owned-tag-only");
            if(state=="owned-tag-only")box.SetTag("Owned","true");
            else if(state=="generated")box.GetPart<InstallationMarkerPart>().Origin="Generated";
            else if(state=="handed-over"){box.RemovePart(box.GetPart<InstallationMarkerPart>());box.Tags.Remove("Owned");}
            else box.GetPart<InstallablePart>().State=InstallablePart.Loose;
            AssertStorageBlocksMovement(box, Key.D);
        }

        [TestCase(1, 0, Key.RightArrow)]
        [TestCase(-1, 0, Key.LeftArrow)]
        [TestCase(0, 1, Key.DownArrow)]
        [TestCase(0, -1, Key.UpArrow)]
        public void FirstStepAndHeldDirectionLeaveAnOrdinaryCrateIntact(int dx, int dy, Key direction)
        {
            var crate = Item("Crate");
            Assert.True(Zone.AddEntity(crate, 10 + dx, 10 + dy));
            AssertStorageBlocksMovement(crate, direction);
        }

        void AssertStorageBlocksMovement(Entity crate, Key direction)
        {
            var contents = crate.GetPart<ContainerPart>();
            var item = Item("Dagger");
            Assert.True(contents.AddItem(item));
            var input = Input();
            var cell = Zone.GetEntityCell(crate);
            int hp = crate.GetPart<DestructiblePart>().HP;
            int tick = input.TurnManager.TickCount;
            int energy = input.TurnManager.GetEnergy(Player);

            Press(direction, () => Tick(input));
            string hint = MessageLog.GetLast();
            Assert.That(hint, Does.Contain("Press C").And.Contain("Break"));
            AssertIntact();
            for (int repeat = 0; repeat < 3; repeat++)
            {
                AssertHeld(direction);
                Tick(input);
                AssertIntact();
            }
            Assert.AreEqual(1, MessageLog.GetRecent(10).Count(message => message == hint));

            void AssertIntact()
            {
                Assert.AreSame(cell, Zone.GetEntityCell(crate));
                Assert.AreEqual(hp, crate.GetPart<DestructiblePart>().HP);
                CollectionAssert.AreEqual(new[] { item }, contents.Contents);
                Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
                Assert.AreEqual(tick, input.TurnManager.TickCount);
                Assert.AreEqual(energy, input.TurnManager.GetEnergy(Player));
                Assert.AreEqual("Normal", Mode(input));
            }
        }

        [Test]
        public void SteppingIntoASandstoneWallStillStrikesItAndTakesATurn()
        {
            var wall = Item("SandstoneWall");
            AssertPaidStructuralBump(wall);
        }

        [TestCase("corpse")]
        [TestCase("liquid source")]
        public void AContainerExcludedFromTheStorageViewRetainsItsStructuralBump(string excludedKind)
        {
            var blocker = Item("Crate");
            if (excludedKind == "corpse")
                blocker.SetTag("Corpse", "true");
            else
                blocker.AddPart(new ContainedLiquidSourcePart());
            AssertPaidStructuralBump(blocker);
        }

        void AssertPaidStructuralBump(Entity blocker)
        {
            Assert.True(Zone.AddEntity(blocker, 11, 10));
            var input = Input();
            int hp = blocker.GetPart<DestructiblePart>().HP;
            int tick = input.TurnManager.TickCount;
            Press(Key.RightArrow, () => Tick(input));
            Assert.Less(blocker.GetPart<DestructiblePart>().HP, hp);
            Assert.Greater(input.TurnManager.TickCount, tick);
        }

        [Test]
        public void AnOrdinaryCrateCanStillBeBrokenFromItsInteractionMenu()
        {
            var crate = Item("Crate");
            Assert.True(Zone.AddEntity(crate, 11, 10));
            var cell = Zone.GetEntityCell(crate);
            cell.Explored = cell.IsVisible = true;
            var input = Input();
            var menu = input.WorldActionMenuUI = Component<WorldActionMenuUI>();
            int hp = crate.GetPart<DestructiblePart>().HP;
            int tick = input.TurnManager.TickCount;
            Press(Key.C, () => Tick(input));
            Press(Key.RightArrow, () => Tick(input));
            Assert.AreSame(crate, menu.SelectedTarget);
            Assert.AreEqual("WorldActionMenuOpen", Mode(input));
            int rows = WorldInteractionSystem.GatherCellActions(crate, cell, Player).Count;
            for (int i = 0; i < rows && menu.HighlightedAction?.Command != DestructiblePart.BreakCommand; i++)
                Press(Key.DownArrow, () => Tick(input));
            Assert.AreEqual(DestructiblePart.BreakCommand, menu.HighlightedAction?.Command);
            Press(Key.Enter, () => Tick(input));
            Assert.Less(crate.GetPart<DestructiblePart>().HP, hp);
            Assert.Greater(input.TurnManager.TickCount, tick);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
        }
        [Test]
        public void ExplicitBreakRowStillExistsAndDirectStructuralDamageStillWorks()
        {
            var box=Box();var rows=new InventoryActionList();
            var ev=GameEvent.New("GetInventoryActions");ev.SetParameter("Actor",Player);ev.SetParameter("Zone",Zone);ev.SetParameter("Actions",rows);
            box.FireEventAndRelease(ev);
            Assert.True(rows.Actions.Any(r=>r.Command==DestructiblePart.BreakCommand));
            int hp=box.GetPart<DestructiblePart>().HP;
            DestructionSystem.Damage(box,1,Player,Zone);Assert.AreEqual(hp-1,box.GetPart<DestructiblePart>().HP);
        }
        [Test]
        public void InstalledPlayerFixtureWithoutOwnedTagRemainsProtectedLikeLegacyMarkers()
        {
            var box=Box();box.Tags.Remove("Owned");var input=Input();int hp=box.GetPart<DestructiblePart>().HP;
            Press(Key.D,()=>Tick(input));Assert.AreEqual(hp,box.GetPart<DestructiblePart>().HP);
        }
    }
}

