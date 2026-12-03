using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class MorrowfastBridgeBayActionTests : FiftyWorldFixture
    {
        const string Lift = MorrowfastBridgeBay.LiftCommand, Relay = MorrowfastBridgeBay.RelayCommand;
        Entity bridge;
        OverworldZoneManager manager;
        MorrowfastPropPart Bay => bridge.GetPart<MorrowfastPropPart>();
        int Boards => Pack.Objects.Where(e => e.BlueprintName == "SalvagedTimber").Sum(e => e.GetPart<StackerPart>().StackCount);

        [SetUp] public void EnterWestBank()
        {
            manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            var town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            Assert.That(Zone.TryTransferEntityTo(Actor, town, 23, 14), Is.True);
            Zone = town;
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            Bind();
        }

        void Bind()
        {
            bridge = MorrowfastSceneRuntime.FindOwner(Zone, "western-footbridge");
            FieldOfView.Compute(Zone, Zone.GetEntityCell(Actor).X, Zone.GetEntityCell(Actor).Y, 12);
        }

        void Reload()
        {
            using var stream = new MemoryStream();
            GameSessionState.Capture("bay-test", "test", manager, Clock, Actor, world: TurnManager.World).Save(new SaveWriter(stream));
            stream.Position = 0;
            var state = GameSessionState.Load(new SaveReader(stream, Factory));
            manager = state.ZoneManager; Zone = manager.ActiveZone; Actor = state.Player; Clock = state.TurnManager;
            SettlementRuntime.ActiveZone = Zone;
            Bind();
        }

        [Test] public void ThreeLiftAndRelayCyclesAcrossReloadNeverCreateExtraWood()
        {
            var old = Carry("SalvagedTimber"); string oldId = old.ID;
            for (int i = 0; i < 3; i++)
            {
                var lift = WorldInteractionSystem.GatherCellActions(bridge, Zone.GetEntityCell(bridge), Actor).Single(a => a.Command == Lift);
                Assert.That(lift.Time, Is.EqualTo(ActionTime.OneAction));
                Assert.That(lift.Display, Does.Contain("both lanes"));
                Assert.That(ChooseRow(lift, 24, 14), Is.True);
                Assert.That(Boards, Is.EqualTo(4)); Assert.That(Act(bridge, Lift), Is.False);
                Reload(); Assert.That(Bay.MiddleBayLifted, Is.True); Assert.That(Boards, Is.EqualTo(4));
                var row = WorldInteractionSystem.GatherCellActions(bridge, Zone.GetEntityCell(bridge), Actor).Single(a => a.Command == Relay);
                Assert.That(ChooseRow(row, 24, 14), Is.True);
                Assert.That(Bay.MiddleBayLifted, Is.False); Assert.That(Boards, Is.EqualTo(1));
                Assert.That(Pack.Objects.Single(e => e.BlueprintName == "SalvagedTimber").ID, Is.EqualTo(oldId));
                Assert.That(Act(bridge, Relay), Is.False);
            }
        }

        [Test] public void OccupiedBayAndFullPackShowRealRefusals()
        {
            var load = Place("HealingTonic", 24, 13);
            Assert.That(Actions(bridge).Single(a => a.Name == Lift).DisabledReason, Does.Contain("clear"));
            Assert.That(Act(bridge, Lift), Is.False);
            Assert.That(Zone.RemoveEntity(load), Is.True);
            Pack.MaxWeight = Pack.GetCarriedWeight() + 2;
            Assert.That(Actions(bridge).Single(a => a.Name == Lift).DisabledReason, Does.Contain("room"));
            Assert.That(Act(bridge, Lift), Is.False);
            Assert.That(Boards, Is.Zero); Assert.That(Bay.MiddleBayLifted, Is.False);
        }

        [Test] public void LateRefusalRestoresEachDirectionAndLeavesExistingStackAlone()
        {
            var original = Carry("SalvagedTimber");
            FailAfter();
            Assert.That(Act(bridge, Lift), Is.False); Assert.That(Boards, Is.EqualTo(1)); Assert.That(Bay.MiddleBayLifted, Is.False);
            Actor.RemovePart(Actor.GetPart<FiftyWorldThrowAfterPart>());
            Assert.That(Act(bridge, Lift), Is.True);
            FailAfter();
            Assert.That(Act(bridge, Relay), Is.False); Assert.That(Boards, Is.EqualTo(4)); Assert.That(Bay.MiddleBayLifted, Is.True);
            Assert.That(Pack.Objects.Single(e => e.BlueprintName == "SalvagedTimber"), Is.SameAs(original));
        }

        [Test] public void StaleLiftAndRelayRefuseAfterARealCarrierEntersTheBay()
        {
            var entrant = Factory.CreateEntity("Villager");
            var intrusion = new BayIntrusionPart { Callback = () => Assert.That(Zone.AddEntity(entrant, 24, 13), Is.True) };
            Actor.AddPart(intrusion);
            Assert.That(Act(bridge, Lift), Is.False); Assert.That(Bay.MiddleBayLifted, Is.False); Assert.That(Boards, Is.Zero);
            Assert.That(Zone.GetEntityCell(entrant), Is.SameAs(Zone.GetCell(24, 13)));
            Assert.That(Zone.RemoveEntity(entrant), Is.True); Actor.RemovePart(intrusion);
            Assert.That(Act(bridge, Lift), Is.True);
            Actor.AddPart(intrusion);
            Assert.That(Act(bridge, Relay), Is.False); Assert.That(Bay.MiddleBayLifted, Is.True); Assert.That(Boards, Is.EqualTo(3));
        }

        [Test] public void CallbackCannotLiftTwiceOrRemoveTheWholeClaimedBridge()
        {
            bool? nested = null, removed = null;
            Actor.AddPart(new BayIntrusionPart { Callback = () => { nested = Act(bridge, Lift); removed = Bay.TryRemove(Actor, Zone); } });
            Assert.That(Act(bridge, Lift), Is.True); Assert.That(nested, Is.False); Assert.That(removed, Is.False);
            Assert.That(Boards, Is.EqualTo(3));
            Assert.That(Zone.MoveEntity(Actor, 22, 13), Is.True);
            Assert.That(Bay.TryRemove(Actor, Zone), Is.True);
            Assert.That(Act(bridge, Relay), Is.False); Assert.That(Boards, Is.EqualTo(3));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LateIndependentBoardQuantitySurvivesARefusedAction(bool beginLifted)
        {
            var old = Carry("SalvagedTimber");
            var stack = old.GetPart<StackerPart>();
            if (beginLifted) Assert.That(Act(bridge, Lift), Is.True);
            int initial = Boards;
            Actor.AddPart(new BayIntrusionPart { Callback = () => stack.StackCount += 2 });
            Assert.That(Act(bridge, beginLifted ? Relay : Lift), Is.False);
            Assert.That(Bay.MiddleBayLifted, Is.EqualTo(beginLifted));
            Assert.That(Boards, Is.EqualTo(initial + 2));
        }

        [TestCase(23)]
        [TestCase(25)]
        public void VisibleAnchorOffersTheNormalWorldMenuFromEitherEnd(int fromX)
        {
            if (fromX != 23) Assert.That(Zone.MoveEntity(Actor, fromX, 14), Is.True);
            Bind();
            var target = WorldInteractionSystem.ResolveTarget(Zone.GetCell(24, 14), Actor);
            var actions = WorldInteractionSystem.GatherCellActions(target, Zone.GetCell(24, 14), Actor);
            Assert.That(target, Is.SameAs(bridge));
            var row = actions.Single(a => a.Command == Lift);
            Assert.That(ChooseRow(row, 24, 14), Is.True);
            Assert.That(Bay.DescribeState(new DescribeContext { Owner = bridge, Viewer = Actor, Zone = Zone }), Does.Contain("stringers"));
            Assert.That(CellMenu(24, 14).Any(a => a.Command == Relay), Is.True);
        }

        [Test] public void TheReaderOnlyNamesTheVisibleWorkersActualCargo()
        {
            var counter = Zone.GetCell(22, 14).Objects.Single(e => e.ID == WestBankProduceOrderPart.PostID);
            var work = counter.GetPart<WestBankProduceOrderPart>();
            var worker = work.Courier;
            var here = Zone.GetEntityCell(worker);
            var buyer = MorrowfastSceneRuntime.FindOwner(Zone, "southern-food-vendor");
            var order = buyer.GetPart<MerchantPickupPart>();
            var fish = Factory.CreateEntity("LakePerch");
            // Controlled order fields isolate disclosure; freight integration books and pays through the real menus.
            Assert.That(worker.GetPart<InventoryPart>().AddObject(fish), Is.True);
            order.Seller = Actor; order.Worker = worker; order.Cargo = fish; order.Escrow = 7; order.Phase = MerchantPickupPhase.Carrying;
            worker.GetPart<MerchantPickupCarrierPart>().Buyer = buyer;
            var context = new DescribeContext { Owner = bridge, Viewer = Actor, Zone = Zone };
            here.IsVisible = here.Explored = true;
            Assert.That(Bay.DescribeState(context), Does.Contain("7 drams").And.Contain("break her crossing"));
            here.IsVisible = false;
            Assert.That(Bay.DescribeState(context), Does.Not.Contain("Mira"));
            Assert.That(Zone.MoveEntity(worker, 26, 14), Is.True);
            Zone.GetEntityCell(worker).IsVisible = Zone.GetEntityCell(worker).Explored = true;
            Assert.That(Bay.DescribeState(context), Does.Contain("buyer’s side"));
            worker.GetPart<InventoryPart>().RemoveObject(fish);
            Assert.That(Bay.DescribeState(context), Does.Not.Contain("Mira"));
        }

        [Test] public void BrokenStockAndImpostorOwnersCannotRebuild()
        {
            Assert.That(Act(bridge, Lift), Is.True);
            var board = Pack.Objects.Single(e => e.BlueprintName == "SalvagedTimber");
            board.ApplyEffect(new BrokenEffect());
            Assert.That(Actions(bridge).Single(a => a.Name == Relay).DisabledReason, Does.Contain("three sound"));
            Assert.That(Act(bridge, Relay), Is.False);
            var fake = Factory.CreateEntity("SalvagedTimber"); fake.ID = bridge.ID;
            fake.AddPart(new MorrowfastPropPart { ComponentId = "western-footbridge", MiddleBayLifted = true });
            Assert.That(Zone.AddEntity(fake, 22, 13), Is.True);
            Assert.That(Act(fake, Relay), Is.False); Assert.That(Act(bridge, Relay), Is.False);
            Assert.That(Boards, Is.EqualTo(3)); Assert.That(Bay.MiddleBayLifted, Is.True);
        }
    }

    public sealed class BayIntrusionPart : Part
    {
        public Action Callback;
        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "AfterInventoryAction") { var once = Callback; Callback = null; once?.Invoke(); Callback = once; }
            return true;
        }
    }
}
