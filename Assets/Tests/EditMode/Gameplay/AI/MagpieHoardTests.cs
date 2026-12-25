using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class MagpieHoardTests
    {
        DensityPetRetrievalTests.LogScope log;
        DensityLootTestScope scope;
        Zone zone;
        Entity bird, watcher;
        BrainPart brain;
        List<string> messages;

        [SetUp]
        public void Open()
        {
            log = new DensityPetRetrievalTests.LogScope();
            scope = new DensityLootTestScope();
            zone = new Zone("roost");
            bird = scope.Factory.CreateEntity("Magpie");
            watcher = scope.Factory.CreateEntity("Player");
            brain = bird.GetPart<BrainPart>();
            brain.CurrentZone = zone;
            brain.Rng = new Random(7);
            brain.StartingCellX = brain.StartingCellY = 10;
            Assert.True(zone.AddEntity(watcher, 11, 12));
            Assert.True(zone.AddEntity(bird, 10, 10));
            messages = new List<string>();
            MessageLog.OnMessage = messages.Add;
        }

        [TearDown]
        public void Close()
        {
            scope?.Dispose();
            log?.Dispose();
        }

        void Turn() => DensityPetRetrievalTests.Turn(bird);

        Entity Place(string blueprint, int x = 13)
        {
            var item = scope.Factory.CreateEntity(blueprint);
            Assert.True(zone.AddEntity(item, x, 10));
            return item;
        }

        [TestCase("GoldCoin", "seen")]
        [TestCase("GoldCoin", "unseen")]
        [TestCase("GoldCoin", "hidden item")]
        [TestCase("GoldCoin", "hidden bird")]
        [TestCase("SpareIronKey", "seen")]
        public void AGlintFromTheBedroll(string kind, string view)
        {
            // Start on an occupied bedroll as in the field. Leave the real
            // chance, idle and homeward movement in control of what follows.
            var bed = Place("Bedroll", 10);
            for (int x = 5; x <= 17; x++)
                for (int y = 6; y <= 15; y++)
                {
                    var cell = zone.GetCell(x, y);
                    cell.Explored = true;
                    cell.IsVisible = view != "unseen";
                }
            var offer = IdleQueryEvent.QueryOffer(bed, bird);
            Assert.NotNull(offer);
            brain.PushGoal(new DelegateGoal(offer.Action, offer.Cleanup, offer.TargetX, offer.TargetY));
            for (int i = 0; i < 3 && !bird.HasEffect<SittingEffect>(); i++) Turn();
            Assert.AreSame(bed, bird.GetEffect<SittingEffect>()?.Furniture);
            Assert.True(bed.GetPart<BedPart>().Occupied);
            var item = Place(kind);
            if (view == "hidden item") zone.GetEntityCell(item).IsVisible = false;
            if (view == "hidden bird") bird.GetPart<RenderPart>().Visible = false;
            int money = TradeSystem.GetDrams(watcher), purse = TradeSystem.GetDrams(bird);
            messages.Clear();
            bool left = false, returned = false;
            for (int i = 0; i < 100; i++)
            {
                Turn();
                if (zone.GetEntityPosition(bird) != (10, 10)) left = true;
                else if (left && zone.GetEntityCell(item) == null) { returned = true; break; }
            }
            Assert.False(messages.Any(s => s.Contains("You pocket")), string.Join(" / ", messages));
            Assert.True(returned);
            Assert.False(bed.GetPart<BedPart>().Occupied);
            Assert.True(bird.GetPart<InventoryPart>().Objects.Contains(item));
            Assert.AreSame(bird, item.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(purse, TradeSystem.GetDrams(bird));
            Assert.AreEqual(money, TradeSystem.GetDrams(watcher));
            Assert.AreEqual(view == "seen" ? 1 : 0,
                messages.Count(s => s.Contains(item.GetDisplayName()) && s.Contains("magpie")), string.Join(" / ", messages));
            if (view != "seen") Assert.False(messages.Any(s => s.Contains(item.GetDisplayName())));
            var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(bird);
            var saved = copy.GetPart<InventoryPart>().Objects.Single(o => o.ID == item.ID);
            Assert.AreEqual(kind, saved.BlueprintName);
            Assert.AreSame(copy, saved.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("IronKey")]
        [TestCase("StillleafKey")]
        [TestCase("LeatherBoots")]
        [TestCase("wall")]
        [TestCase("far")]
        [TestCase("reserved")]
        [TestCase("invisible")]
        [TestCase("in pack")]
        public void IgnoreWhatCannotBeSpottedOrTaken(string reason)
        {
            string kind = reason is "IronKey" or "StillleafKey" or "LeatherBoots" ? reason : "GoldCoin";
            var item = Place(kind, reason == "far" ? 21 : 13);
            if (reason == "wall") Place("Wall", 11);
            if (reason == "reserved") item.AddPart(new CommercialLotPart { OrderID = "sold", MayChangeHands = true });
            if (reason == "invisible") item.GetPart<RenderPart>().Visible = false;
            if (reason == "in pack")
            {
                Assert.True(zone.RemoveEntity(item));
                Assert.True(watcher.GetPart<InventoryPart>().AddObject(item));
            }
            bird.GetPart<AIHoarderPart>().Chance = 100;
            AIBoredEvent.Check(bird);
            Assert.IsNull(brain.FindGoal<GoFetchGoal>());
            var nearer = Place("GoldCoin", 10);
            AIBoredEvent.Check(bird);
            Assert.AreSame(nearer, brain.FindGoal<GoFetchGoal>()?.Item);
        }

        [TestCase("other floor", false)]
        [TestCase("wall upstairs", false)]
        [TestCase("wall below", true)]
        public void ACollectorLooksOnItsOwnFloor(string view, bool sees)
        {
            var layout = new UpperLevelLayout();
            Assert.True(layout.TryAddSurface(9, 10, UpperSupport.Solid));
            for (int x = 10; x <= 13; x++) Assert.True(layout.TryAddSurface(x, 10, UpperSupport.Span));
            Assert.True(layout.TryAddStair(9, 11, 9, 10));
            Assert.True(zone.TryInstallUpperLevel(layout));
            if (view != "other floor")
            {
                Assert.True(zone.RemoveEntity(bird));
                Assert.True(zone.AddEntity(bird, 10, 10, WalkLevel.Upper));
                Assert.True(zone.AddEntity(scope.Factory.CreateEntity("Wall"), 11, 10,
                    view == "wall below" ? WalkLevel.Ground : WalkLevel.Upper));
            }
            var item = scope.Factory.CreateEntity("GoldCoin");
            Assert.True(zone.AddEntity(item, 13, 10, WalkLevel.Upper));
            bird.GetPart<AIHoarderPart>().Chance = 100;
            AIBoredEvent.Check(bird);
            Assert.AreEqual(sees ? item : null, brain.FindGoal<GoFetchGoal>()?.Item);
        }

        sealed class Intervene : Part
        {
            public Action Change;
            public bool Called;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeforeBeingPickedUp") return true;
                Called = true;
                Change?.Invoke();
                return Change != null;
            }
        }

        [TestCase("veto")]
        [TestCase("too heavy")]
        [TestCase("lost shine")]
        [TestCase("taken back")]
        [TestCase("moved")]
        public void AFailedPickupIsQuietAndLeavesOneOwner(string reason)
        {
            var item = Place("GoldCoin", 10);
            var pack = bird.GetPart<InventoryPart>();
            var hook = new Intervene();
            int purse = TradeSystem.GetDrams(bird);
            if (reason == "lost shine") hook.Change = () => item.Tags.Remove("Shiny");
            if (reason == "moved") hook.Change = () =>
            {
                zone.RemoveEntity(item);
                zone.AddEntity(item, 18, 10);
            };
            if (reason == "too heavy") pack.MaxWeight = 0;
            else if (reason != "taken back") item.AddPart(hook);
            brain.PushGoal(new GoFetchGoal(item, true));
            if (reason == "taken back")
            {
                Assert.True(zone.RemoveEntity(item));
                Assert.True(watcher.GetPart<InventoryPart>().AddObject(item));
            }
            Turn();
            Assert.AreEqual(reason is "veto" or "lost shine" or "moved", hook.Called);
            Assert.False(pack.Objects.Contains(item));
            Assert.AreEqual(purse, TradeSystem.GetDrams(bird));
            if (reason == "taken back")
            {
                Assert.True(watcher.GetPart<InventoryPart>().Objects.Contains(item));
                Assert.AreSame(watcher, item.GetPart<PhysicsPart>().InInventory);
                Assert.IsNull(zone.GetEntityCell(item));
            }
            else
            {
                Assert.AreEqual(reason == "moved" ? (18, 10) : (10, 10), zone.GetEntityPosition(item));
                Assert.IsNull(item.GetPart<PhysicsPart>().InInventory);
            }
            Assert.False(messages.Any(s => s.Contains("gold") || s.Contains("You can't carry")), string.Join(" / ", messages));
        }
    }
}
