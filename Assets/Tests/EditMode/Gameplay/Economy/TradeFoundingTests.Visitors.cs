using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        IEnumerable<Entity> Callers() => world.Parts.OfType<RoadVisitSchedulePart>().Select(s => s.Traveler);

        RoadTravelerPart Caller(string road) => world.Parts.OfType<RoadVisitSchedulePart>()
            .Single(s => s.ID == road).Traveler.GetPart<RoadTravelerPart>();

        int Departure(Entity resident) => world.Parts.OfType<RoadVisitSchedulePart>()
            .Single(s => s.Traveler == resident).NextTick;

        void LeaveVisitor(Zone away)
        {
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
        }

        static string DescribeVisit(Entity e)
        {
            var p = e.GetPart<RoadTravelerPart>();
            var at = e.SpatialZone?.GetEntityCell(e);
            var trip = e.GetPart<JourneyPart>();
            return $"{p.RoadID} {p.Started}/{p.Returned} {p.Result} bought {p.Bought} " +
                $"{e.SpatialZone?.ZoneID} ({at?.X},{at?.Y}) {trip?.Cursor} {trip?.LastStep.Outcome}";
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HearThePorterOnlyWhereAnAudibleStepWasMade(bool felt)
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            clock.AdvanceClock(190);
            var porter = service.Worker;
            var trip = porter.GetPart<JourneyPart>();
            var surface = porter.SpatialZone;
            Assert.AreEqual(WorldMap.ToZoneID(10, 9, 0), surface.ZoneID);
            var step = trip.Next.Value;
            if (felt)
                Assert.True(surface.AddEntity(scope.Factory.CreateEntity("HushStripLaid"), step.X, step.Y));
            var town = service.Home.SpatialZone;
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, town, 39, 11));
            map.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            var up = WorldMapTraversal.Ascend(player, town, map);
            Assert.True(up.Success);
            var atlas = up.NewZone;
            map.SetActiveZone(atlas);
            SettlementRuntime.ActiveZone = atlas;
            int areas = map.CachedZones.Count;
            bool Heard() => WorldMapTravelCostPart.HeardOnThisStep(player, atlas.GetEntityCell(player));
            Assert.False(Heard(), "Someone in the next area must not announce a step here.");
            var lines = new List<string>();
            MessageLog.OnMessage += lines.Add;
            try
            {
                Assert.True(MovementSystem.TryMove(player, atlas, 0, -1));
            }
            finally { MessageLog.OnMessage -= lines.Add; }
            Assert.AreEqual(200, clock.TickCount);
            Assert.AreEqual(areas, map.CachedZones.Count);
            Assert.True(trip.LastStep.Relocated);
            Assert.AreEqual(step, trip.Current);
            Assert.AreEqual(step, trip.LastStep.Actual);
            Assert.AreEqual(!felt, porter.GetIntProperty(Noise.Property, -1) == trip.LastStep.Tick);
            Assert.AreEqual(!felt, Heard());
            var at = atlas.GetEntityCell(player);
            Assert.AreEqual(felt ? 0 : 1, lines.Count(s =>
                s == $"Footsteps below [{at.X},{at.Y}]. Press > to descend."), string.Join("\n", lines));
            var previous = player.GetPart<WorldMapPart>();
            previous.LastZoneIDOnSurface = surface.ZoneID;
            previous.LastZoneX = 8;
            previous.LastZoneY = 8;
            Assert.False(Heard(), "The last surface position takes precedence over the default.");
            // Check the listening edge with a genuine saved surface position.
            // Avoid testing a fallback when the proposed position is occupied.
            previous.LastZoneY = step.Y;
            foreach (int range in new[] { 10, 11 })
            {
                previous.LastZoneX = step.X - range;
                if (!surface.CanPlaceOnLevel(player, previous.LastZoneX, step.Y, WalkLevel.Ground))
                    previous.LastZoneX = step.X + range;
                Assert.True(surface.CanPlaceOnLevel(player, previous.LastZoneX, step.Y, WalkLevel.Ground));
                Assert.AreEqual(!felt && range == 10, Heard(), $"listening from {range} squares away");
            }
            previous.LastZoneIDOnSurface = town.ZoneID;
            clock.AdvanceClock(10);
            Assert.True(trip.LastStep.Relocated);
            Assert.True(Heard(), "The next step was on open ground.");
            Assert.False(WorldMapTravelCostPart.HeardOnThisStep(player, atlas.GetCell(at.X + 1, at.Y)));

            // The last audible step is still recent at the next turn, but
            // a porter waiting behind an obstruction hasn't just moved.
            var next = trip.Next.Value;
            var obstruction = scope.Factory.CreateEntity("SandstoneWall");
            Assert.True(surface.AddEntity(obstruction, next.X, next.Y));
            clock.AdvanceClock(10);
            Assert.False(trip.LastStep.Relocated);
            Assert.True(Noise.Recent(porter, 10));
            Assert.False(Heard());
            surface.RemoveEntity(obstruction);
            var down = WorldMapTraversal.Descend(player, atlas, map);
            Assert.True(down.Success);
            Assert.AreSame(surface, down.NewZone);
            Assert.LessOrEqual(SpatialQuery.Distance(surface, player, porter), 6);
            Assert.False(WorldMapTravelCostPart.HeardOnThisStep(player, at));
            Assert.AreEqual(areas, map.CachedZones.Count);
        }


        [Test]
        public void TheSameRoadCoatAndPackAppearOnFootAndInTheReader()
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            using var view = new CavesOfOoo.Rendering.FlatPixelGreyboxCatalog();
            var coat = UnityEngine.Resources.Load<UnityEngine.Texture2D>(
                CavesOfOoo.Rendering.FlatPixelOpeningArtCatalog.CastResourcePath);
            Assert.NotNull(coat);
            UnityEngine.Sprite carrier = null;
            void Check(Entity actor, bool pack)
            {
                var area = actor.SpatialZone;
                var cell = area.GetEntityCell(actor);
                cell.Explored = cell.IsVisible = true;
                Assert.True(view.TryResolvePresentation(area, cell.X, cell.Y, out var art));
                Assert.AreSame(actor, art.Owner);
                Assert.True(art.NativeForeground, actor.GetDisplayName());
                Assert.True(view.TryGetPresentationSubjectSprite(area, actor, cell.X, cell.Y, out var face, out _));
                Assert.AreSame(art.ForegroundTile.sprite, face);
                Assert.AreEqual(new UnityEngine.Rect(0, 0, 16, 24), face.rect);
                if (pack)
                {
                    Assert.AreNotSame(coat, face.texture);
                    carrier ??= face;
                    Assert.AreSame(carrier, face);
                }
                else Assert.AreSame(coat, face.texture);
                cell.IsVisible = false;
                if (view.TryResolvePresentation(area, cell.X, cell.Y, out var memory))
                    Assert.AreNotSame(actor, memory.Owner, "No remembered road users.");
                cell.IsVisible = true;
            }
            foreach (var visitor in Callers()) Check(visitor, visitor.GetPart<RoadTravelerPart>().Kind == RoadPurpose.Market);
            Check(service.Worker, true);
            var active = Caller(TradeFounding.RationRoad).ParentEntity;
            clock.AdvanceClock(Departure(active) + 240);
            Assert.NotNull(active.GetPart<JourneyPart>());
            Check(active, true);
            Reload();
            Check(Caller(TradeFounding.RationRoad).ParentEntity, true);
            Assert.NotNull(carrier);
            var owned = carrier.texture;
            view.Dispose();
            Assert.True(carrier == null && owned == null);
            Assert.True(coat != null);
        }

        [Test]
        public void NeitherAnOfficerNorAReskinBorrowsThePortersPack()
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            using var cast = new CavesOfOoo.Rendering.FlatPixelSharedResidentsCatalog();
            var porter = Caller(TradeFounding.OilRoad).ParentEntity;
            var friend = Caller(TradeFounding.SaltRoad).ParentEntity;
            var roster = world.GetPart<WatchCommissionPart>().Roster;
            Assert.IsNotEmpty(roster);
            foreach (var guard in roster) Assert.False(cast.TryResolve(guard, out _));
            Assert.False(cast.TryResolve(scope.Factory.CreateEntity("Creature"), out _));
            Assert.False(cast.TryResolve(scope.Factory.CreateEntity("GleanersPorter"), out _));
            using var missing = new CavesOfOoo.Rendering.FlatPixelSharedResidentsCatalog(null, null);
            foreach (var actor in new[] { porter, friend })
            {
                Assert.False(missing.TryResolve(actor, out _));
                var render = actor.GetPart<RenderPart>();
                Assert.True(cast.TryResolve(actor, out var tile));
                render.Visible = false;
                Assert.False(cast.TryResolve(actor, out _));
                render.Visible = true;
                var color = render.ColorString;
                render.ColorString = "&M";
                Assert.False(cast.TryResolve(actor, out _));
                render.ColorString = color;
                render.DisplayName = "A new name";
                Assert.True(cast.TryResolve(actor, out var second));
                Assert.AreSame(tile, second);
                actor.GetPart<RoadTravelerPart>().ParentEntity = new Entity();
                Assert.False(cast.TryResolve(actor, out _));
            }
        }

        [Test]
        public void BothSidesOfTheVisitCanBeSaved()
        {
            Assert.IsEmpty(SavedPartContractReader.Hygiene(typeof(RoadTravelerPart)));
            Assert.IsEmpty(SavedPartContractReader.Hygiene(typeof(RoadVisitSchedulePart)));
        }

        [Test]
        public void ActualVisitsHavePlacesToStartAndReturnWithoutStoppingFreight()
        {
            Open(64, false, 50, true, renewable: true, visitors: true);
            var lanes = RoadVisitRoute.Lanes(world.GetPart<EstablishedRoadPart>());
            var callers = Callers().ToList();
            Assert.AreEqual(6, callers.Distinct().Count(), string.Join("\n", callers.Select(DescribeVisit)));
            var each = callers.Select(e => e.GetPart<RoadTravelerPart>()).ToList();
            Assert.AreEqual(2, each.Count(p => p.Kind == RoadPurpose.Visit));
            Assert.AreEqual(2, each.Count(p => p.Kind == RoadPurpose.Market));
            Assert.AreEqual(2, each.Count(p => p.Kind == RoadPurpose.Shopping));
            foreach (var e in callers)
            {
                Assert.False(lanes.Contains(CargoRoutePlanner.Point(e.SpatialZone.GetEntityCell(e))));
                var home = e.GetPart<RoadTravelerPart>();
                Assert.That(home.HomeX, Is.InRange(1, Zone.Width - 2));
                Assert.That(home.HomeY, Is.InRange(1, Zone.Height - 2));
                Assert.True(e.HasPart<RoadsideVisitorPart>());
                Assert.AreEqual(e.GetStat("Hitpoints").Max, e.GetStatValue("Hitpoints"),
                    "The default creature health cap must not make a healthy visitor eligible for care.");
                Assert.False(e.HasPart<JourneyPart>());
            }
            long purse = Money();
            clock.AdvanceClock(2 * WorldClock.DayLengthTicks - 1);
            string state = string.Join("\n", callers.Select(DescribeVisit)) + "\n" + Report();
            TestContext.WriteLine(state);
            Assert.AreEqual(purse, Money(), state);
            foreach (var p in each)
            {
                Assert.AreEqual(1, p.Started, state);
                Assert.AreEqual(1, p.Returned, state);
                Assert.IsNull(p.ParentEntity.GetPart<JourneyPart>(), state);
                Assert.False(WorkerCalendarPart.Booked(p.ParentEntity), state);
                Assert.AreEqual(p.Home, p.ParentEntity.SpatialZone.ZoneID, state);
                Assert.AreEqual((p.HomeX, p.HomeY), p.ParentEntity.SpatialZone.GetEntityPosition(p.ParentEntity), state);
                if (p.Kind == RoadPurpose.Visit) Assert.AreEqual(VisitResult.Met, p.Result, state);
                if (p.Kind == RoadPurpose.Market) Assert.AreEqual(VisitResult.AtMarket, p.Result, state);
            }
            foreach (var shopper in each.Where(p => p.Kind == RoadPurpose.Shopping))
            {
                Assert.AreEqual(1, shopper.Bought, state);
                Assert.AreEqual(VisitResult.Bought, shopper.Result, state);
            }
            Assert.True(world.Parts.OfType<TradeServicePart>().All(s => s.Departures == 1), state);
            Assert.AreEqual(1, world.GetPart<BarterCircuitPart>().Departures, state);
        }

        [TestCase(TradeFounding.IntakeRoad, "a friend laugh", "price of reeds", "Marrowstye")]
        [TestCase(TradeFounding.SaltRoad, "a new song", "out of verses", "Wellmeet")]
        public void TwoSidesOfAVisitRequireTheseTwoFriendsTogether(string road, string guestLine, string hostLine, string home)
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var guest = Caller(road);
            var actor = guest.ParentEntity;
            var host = guest.Host;
            Assert.AreSame(guest.Host, Caller(road == TradeFounding.SaltRoad
                ? TradeFounding.IntakeRoad : TradeFounding.SaltRoad).Host);
            clock.AdvanceClock(Departure(actor));
            for (int i = 0; i < 120 && guest.LastVisit < 0; i++) clock.AdvanceClock(50);
            Assert.AreEqual(VisitResult.Met, guest.Result, DescribeVisit(actor));
            Assert.Greater(guest.LeaveAt, WorldClock.CurrentTick);
            var away = player.SpatialZone;
            try
            {
                foreach (var script in new[] { "FriendlyNPCs", "Shopkeepers" })
                    ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                        $"Resources/Content/Conversations/{script}.json")));

                var at = Meet(actor);
                var counter = host.SpatialZone.GetEntityCell(host);
                counter.IsVisible = counter.Explored = true;
                string Account() => RoadReadout.Inspect(player, actor, at);
                Assert.That(Account(), Does.Contain(guestLine));
                Assert.True(ConversationManager.StartConversation(actor, player));
                Assert.That(ConversationManager.CurrentText, Does.Contain(guestLine));
                ConversationManager.EndConversation();
                counter.IsVisible = false;
                Assert.That(Account(), Does.Not.Contain(guestLine));
                counter.IsVisible = true;
                var health = host.GetStat("Hitpoints");
                int before = health.BaseValue;
                health.BaseValue = 0;
                Assert.That(Account(), Does.Not.Contain(guestLine));
                health.BaseValue = before;
                Assert.That(Account(), Does.Contain(guestLine));

                void BothSides()
                {
                    Meet(host);
                    var place = actor.SpatialZone.GetEntityCell(actor);
                    place.IsVisible = place.Explored = true;
                    Assert.True(ConversationManager.StartConversation(host, player));
                    string welcome = ConversationManager.CurrentText;
                    Assert.That(welcome, Does.Contain(home).And.Contain(hostLine));
                    var choices = ConversationManager.VisibleChoices.Select(c => c.Text).ToArray();
                    Assert.That(choices, Does.Contain("Where do you get your goods?"));
                    place.IsVisible = false;
                    Assert.That(ConversationManager.CurrentText, Does.Not.Contain(hostLine));
                    CollectionAssert.AreEqual(choices, ConversationManager.VisibleChoices.Select(c => c.Text));
                    place.IsVisible = true;
                    var render = actor.GetPart<RenderPart>();
                    render.Visible = false;
                    Assert.That(ConversationManager.CurrentText, Does.Not.Contain(hostLine));
                    render.Visible = true;
                    Assert.AreEqual(welcome, ConversationManager.CurrentText);
                    ConversationManager.EndConversation();
                }
                BothSides();
                LeaveVisitor(away);
                Reload();
                guest = Caller(road);
                actor = guest.ParentEntity;
                host = guest.Host;
                away = player.SpatialZone;
                BothSides();
                LeaveVisitor(away);
                clock.AdvanceClock(guest.LeaveAt - WorldClock.CurrentTick + 50);
                Meet(host);
                Assert.True(ConversationManager.StartConversation(host, player));
                Assert.That(ConversationManager.CurrentText, Does.Not.Contain(hostLine));
                ConversationManager.EndConversation();
                Assert.That(RoadReadout.Inspect(player, actor, Meet(actor)),
                    Does.Contain("I saw my friend").And.Not.Contain(guestLine));
            }
            finally
            {
                ConversationManager.EndConversation();
                ConversationLoader.Reset();
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void APanelAtHomeCanSettleANeedWithoutRewritingTheLastTrip(bool alreadyTried)
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var errand = Caller(TradeFounding.FirstRoad);
            var binder = errand.ParentEntity;
            if (alreadyTried)
            {
                var veto = new MerchantBeforeTradeProbe { Veto = true, Callback = () => { } };
                binder.AddPart(veto);
                clock.AdvanceClock(23999);
                binder.RemovePart(veto);
                Assert.AreEqual(VisitResult.Declined, errand.Result, DescribeVisit(binder));
                Assert.AreEqual(1, errand.Returned);
            }
            int past = errand.LastVisit;
            var at = Meet(binder);
            string Account() => RoadReadout.Inspect(player, binder, at);
            Assert.That(Account(), Does.Contain("Sill").And.Contain("timber wall panel"));
            var panel = scope.Factory.CreateEntity(errand.Goods);
            Assert.True(player.GetPart<InventoryPart>().AddObject(panel));
            Assert.True(TradeSystem.SellToTrader(player, binder, panel, out var refusal), refusal);
            Assert.That(Account(), Does.Contain("timber wall panel now").And.Not.Contain("walk").And.Not.Contain("deal"));
            Assert.AreSame(binder, panel.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(0, errand.Bought);
            Assert.AreEqual(past, errand.LastVisit);
            Assert.AreEqual(alreadyTried ? 1 : 0, errand.Started);
        }

        [Test]
        public void APlayerMarkCanFollowTheSamePackOverTheTownBoundary()
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var visitor = Caller(TradeFounding.RationRoad);
            var actor = visitor.ParentEntity;
            var away = player.SpatialZone;
            TradeSystem.SetDrams(player, 100);
            for (int i = 0; i < 60 && actor.SpatialZone.ZoneID == visitor.Home; i++)
                clock.AdvanceClock(50);
            string place = actor.SpatialZone.ZoneID;
            Assert.AreNotEqual(visitor.Home, place);
            Assert.AreNotEqual(visitor.Destination, place);
            Meet(actor);
            var pad = scope.Factory.CreateEntity("SumpsievePad");
            Assert.True(player.GetPart<InventoryPart>().AddObject(pad));
            const string label = "For the road";
            Assert.True(StorageLabels.Begin(player, pad).Commit(StorageLabelMode.Text, 2, 0, label));
            string item = pad.ID;
            string owner = actor.ID;
            int total = TradeSystem.GetDrams(player) + TradeSystem.GetDrams(actor);
            Assert.True(TradeSystem.SellToTrader(player, actor, pad, out string refusal), refusal);
            Assert.AreSame(actor, pad.GetPart<PhysicsPart>().InInventory);
            Assert.True(TradeSystem.GetTraderStock(actor).Contains(pad));
            LeaveVisitor(away);
            Reload();
            visitor = Caller(TradeFounding.RationRoad);
            actor = visitor.ParentEntity;
            Assert.AreEqual(owner, actor.ID);
            Assert.AreEqual(place, actor.SpatialZone.ZoneID);

            for (int i = 0; i < 100 && visitor.LastVisit < 0; i++) clock.AdvanceClock(50);
            Assert.AreEqual(VisitResult.AtMarket, visitor.Result, DescribeVisit(actor));
            Assert.AreEqual(visitor.Destination, actor.SpatialZone.ZoneID);
            Assert.AreEqual(1, visitor.Started);
            Meet(actor);
            var offered = TradeSystem.GetTraderStock(actor).Single(i => i.ID == item);
            Assert.AreEqual(label, StorageLabels.MarkText(offered));
            Assert.AreSame(actor, offered.GetPart<PhysicsPart>().InInventory);
            Assert.False(player.GetPart<InventoryPart>().Objects.Any(o => o.ID == item));
            Assert.AreEqual(total, TradeSystem.GetDrams(player) + TradeSystem.GetDrams(actor));
            Assert.True(TradeSystem.BuyFromTrader(player, actor, offered, out refusal), refusal);
            Assert.AreSame(player, offered.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(total, TradeSystem.GetDrams(player) + TradeSystem.GetDrams(actor));
            Assert.False(TradeSystem.GetTraderStock(actor).Any(o => o.ID == item));
        }

        [TestCase(52, 42, true)]
        [TestCase(26, 26, false)]
        [TestCase(0, 0, false)]
        public void APersonalBuyerOffersLocalValueWithinThePurse(int available, int expected, bool compose)
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var errand = Caller(TradeFounding.SpikeRoad);
            var buyer = errand.ParentEntity;
            var item = scope.Factory.CreateEntity(errand.Goods);
            Assert.True(player.GetPart<InventoryPart>().AddObject(item));
            Meet(buyer);
            int purse = TradeSystem.GetDrams(buyer);
            int mine = TradeSystem.GetDrams(player);
            Assert.AreEqual(52, purse);
            Assert.AreEqual(42, CommercialExchange.Price(buyer, item, 1));
            var hold = new CavesOfOoo.Core.Inventory.InventoryTransaction();
            try
            {
                if (available < purse)
                    Assert.True(WorkEscrowPart.TryHold(buyer, "already-promised", purse - available, hold));
                Assert.AreEqual(available > 0, ConversationManager.CanTrade(buyer, player));
                if (available == 0)
                {
                    Assert.False(TradeSystem.SellToTrader(player, buyer, item));
                    Assert.AreSame(player, item.GetPart<PhysicsPart>().InInventory);
                }
                else
                {
                    Assert.AreEqual(expected, TradeSystem.GetSellPrice(item, TradeSystem.GetTradePerformance(player), buyer));
                    var offer = new BarterDeal(player, buyer);
                    Assert.AreEqual(expected, offer.QuoteLine(item, false, 1));
                    if (compose)
                    {
                        Assert.True(offer.SetGive(item, 1));
                        Assert.AreEqual(expected, offer.DramsToPlayer);
                        Assert.True(Barter.TryDeal(offer, out var refusal), refusal);
                    }
                    else Assert.True(TradeSystem.SellToTrader(player, buyer, item, out var reason), reason);
                    Assert.AreSame(buyer, item.GetPart<PhysicsPart>().InInventory);
                    Assert.False(ConversationManager.CanTrade(buyer, player));
                    Assert.False(TradeSystem.GetTraderStock(buyer).Contains(item));
                }
                Assert.AreEqual(available - expected, WorkEscrowPart.Spendable(buyer));
            }
            finally { hold.Rollback(); }
            Assert.AreEqual(purse - expected, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(mine + expected, TradeSystem.GetDrams(player));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OfferTheBinderOnePanelFromThePackAndRecheckThePurse(bool composed)
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var errand = Caller(TradeFounding.FirstRoad);
            var binder = errand.ParentEntity;
            Meet(binder);
            var pack = player.GetPart<InventoryPart>();
            for (int i = 0; i < 2; i++) Assert.True(pack.AddObject(scope.Factory.CreateEntity(errand.Goods)));
            int mine = TradeSystem.GetDrams(player);
            int Carried() => pack.Objects.Count(o => o.BlueprintName == errand.Goods);
            Assert.AreEqual(2, Carried());
            var go = new GameObject("Personal sale");
            var screen = go.AddComponent<CavesOfOoo.Rendering.TradeUI>();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            int Value(string name) => (int)screen.GetType().GetField(name, flags).GetValue(screen);
            void Press(string method) => screen.GetType().GetMethod(method, flags).Invoke(screen, null);
            void Review()
            {
                if (composed) Assert.True(screen.DealKey(KeyCode.O));
                else
                {
                    Press("ShowConfirmation");
                    Assert.AreEqual(1, Value("_confirmStockCount"));
                }
                Assert.True((bool)screen.GetType().GetField("_confirmActive", flags).GetValue(screen));
            }
            void Accept()
            {
                if (composed) screen.ConfirmPendingDeal();
                else Press("ConfirmTrade");
            }
            try
            {
                screen.PlayerEntity = player;
                screen.CurrentZone = player.SpatialZone;
                screen.Open(binder);
                Assert.AreEqual(1, Value("_panel"));
                if (composed)
                {
                    Assert.True(screen.DealKey(KeyCode.D));
                    Assert.True(screen.DealKey(KeyCode.Return));
                }
                Review();
                Assert.AreEqual(2, Carried());
                Assert.AreEqual(8, TradeSystem.GetDrams(binder));
                TradeSystem.SetDrams(binder, 2);
                Accept();
                Assert.AreEqual(2, Carried(), "The old offer was for three.");
                Assert.AreEqual(mine, TradeSystem.GetDrams(player));
                Review();
                Accept();
                Assert.AreEqual(1, Carried());
                Assert.Zero(TradeSystem.GetDrams(binder));
                Assert.AreEqual(mine + 2, TradeSystem.GetDrams(player));
                Assert.False(ConversationManager.CanTrade(binder, player));
                Assert.IsEmpty(TradeSystem.GetTraderStock(binder));
                screen.Close();
                Meet(errand.Host);
                screen.CurrentZone = player.SpatialZone;
                screen.Open(errand.Host);
                Assert.Zero(Value("_panel"));
            }
            finally
            {
                screen.Close();
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TheWoodcutterCanAskInTownBeforeGettingToTheCounter()
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var errand = Caller(TradeFounding.SpikeRoad);
            var buyer = errand.ParentEntity;
            clock.AdvanceClock(Departure(buyer));
            for (int i = 0; i < 240 && buyer.SpatialZone.ZoneID != errand.Destination; i++) clock.AdvanceClock(10);
            Assert.AreEqual(errand.Destination, buyer.SpatialZone.ZoneID, DescribeVisit(buyer));
            Assert.AreEqual(VisitResult.Outward, errand.Result);
            Assert.AreEqual(-1, errand.LastVisit);
            var text = RoadReadout.Inspect(player, buyer, Meet(buyer));
            Assert.That(text, Does.Contain("came to Cinderhold for a cinderhook axe head").And.Not.Contain("I'll try"));
            Assert.That(text, Does.Contain("one to sell?"));
        }

        [Test]
        public void VisitingIsNoGuaranteeOfFindingAFriend()
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var guest = Caller(TradeFounding.IntakeRoad);
            var traveler = guest.ParentEntity;
            clock.AdvanceClock(Departure(traveler) + 50);
            Assert.AreEqual(1, guest.Started);
            Assert.AreEqual(VisitResult.Outward, guest.Result);
            guest.Host.SpatialZone.RemoveEntity(guest.Host);
            Assert.AreEqual(-1, guest.LastVisit);
            clock.AdvanceClock(8500);
            Assert.AreEqual(VisitResult.Absent, guest.Result, DescribeVisit(traveler));
            Assert.Greater(guest.LastVisit, 2350);
            Assert.AreEqual(1, guest.Returned);
            Assert.AreEqual(guest.Home, traveler.SpatialZone.ZoneID);
            Assert.That(RoadReadout.Inspect(player, traveler, Meet(traveler)), Does.Contain("missed my friend"));
        }

        [Test]
        public void AnOutingThatWouldOverrunThePublishedDepartureMustWait()
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var binder = Caller(TradeFounding.FirstRoad);
            var resident = binder.ParentEntity;
            var appointment = world.Parts.OfType<RoadVisitSchedulePart>().Single(s => s.Traveler == resident);
            appointment.NextTick = 17500;
            clock.AdvanceClock(17501);
            Assert.AreEqual(0, binder.Started);
            Assert.False(WorkerCalendarPart.Booked(resident));
            Assert.False(resident.HasPart<JourneyPart>());
            Assert.AreEqual(17500 + appointment.Interval, appointment.NextTick);
            for (int i = 2; i <= 4; i++)
            {
                clock.AdvanceClock(service.NextTick - clock.TickCount);
                Assert.AreEqual(i, service.Departures, Report());
                Assert.AreEqual(0, binder.Started);
            }
        }

        [Test]
        public void ADelayedShopperMustLeaveTheDoorwayFreeForTheNextShift()
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var binder = Caller(TradeFounding.FirstRoad);
            var visitor = binder.ParentEntity;
            // Arrange a late departure so the carrier is already back from
            // Gantry when the shopper tries to approach Sill's single counter.
            world.Parts.OfType<RoadVisitSchedulePart>().Single(s => s.Traveler == visitor).NextTick = 16950;
            clock.AdvanceClock(16951);
            Assert.AreEqual(1, binder.Started);
            int cash = TradeSystem.GetDrams(visitor);
            clock.AdvanceClock(21500 - clock.TickCount);
            Assert.AreEqual(VisitResult.TurnedBack, binder.Result, DescribeVisit(visitor));
            Assert.IsEmpty(visitor.GetPart<JourneyPart>().RequiredVisits);
            Assert.True(WorkerCalendarPart.Booked(visitor));
            TestContext.WriteLine(DescribeVisit(visitor) + "\n" + Report());
            Reload();
            binder = Caller(TradeFounding.FirstRoad);
            int opening = service.NextTick;
            clock.AdvanceClock(opening - clock.TickCount);
            Assert.AreEqual(2, service.Departures, Report());
            Assert.AreEqual(opening, service.LastTick);
            // The buyer has to walk home even though no purchase took place.
            Assert.AreEqual(1, binder.Returned, DescribeVisit(binder.ParentEntity));
            Assert.AreEqual(VisitResult.TurnedBack, binder.Result);
            Assert.AreEqual(-1, binder.LastVisit);
            Assert.False(binder.ParentEntity.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == binder.Goods));
            Assert.AreEqual(0, binder.Bought);
            Assert.AreEqual(cash, TradeSystem.GetDrams(binder.ParentEntity));
            Assert.AreEqual(binder.Home, binder.ParentEntity.SpatialZone.ZoneID);
            Assert.False(WorkerCalendarPart.Booked(binder.ParentEntity));
        }

        [Test]
        public void SellToABinderOnTheRoadWithoutSellingThePanelTwice()
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var errand = Caller(TradeFounding.FirstRoad);
            var traveler = errand.ParentEntity;
            var away = player.SpatialZone;
            var shelf = traveler.GetPart<InventoryPart>();
            clock.AdvanceClock(Departure(traveler));
            for (int i = 0; i < 35 && traveler.SpatialZone.ZoneID == errand.Home; i++) clock.AdvanceClock(50);
            Assert.AreNotEqual(errand.Home, traveler.SpatialZone.ZoneID, DescribeVisit(traveler));
            Assert.AreNotEqual(errand.Destination, traveler.SpatialZone.ZoneID, DescribeVisit(traveler));
            var at = Meet(traveler);
            Assert.That(RoadReadout.Inspect(player, traveler, at), Does.Contain("Sill").And.Contain("timber wall panel"));
            var panel = scope.Factory.CreateEntity(errand.Goods);
            var spare = scope.Factory.CreateEntity(errand.Goods);
            var torch = scope.Factory.CreateEntity("Torch");
            var bag = player.GetPart<InventoryPart>();
            Assert.True(bag.AddObject(torch));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, torch));
            Assert.True(bag.AddObject(panel));
            Assert.True(bag.AddObject(spare));
            int purse = TradeSystem.GetDrams(traveler), mine = TradeSystem.GetDrams(player);
            Assert.True(ConversationManager.CanTrade(traveler, player));
            var ask = new BarterDeal(player, traveler);
            Assert.True(ask.SetGive(panel, 1) && ask.SetGive(spare, 1));
            Assert.AreEqual("single_purchase", ask.Refusal());
            Assert.False(Barter.TryDeal(ask, out var why));
            Assert.That(why, Does.Contain("one"));
            Assert.AreEqual(purse, TradeSystem.GetDrams(traveler));
            Assert.AreEqual(mine, TradeSystem.GetDrams(player));
            Assert.True(ask.SetGive(spare, 0) && ask.SetGive(panel, 0));
            Assert.True(TradeSystem.SellToTrader(player, traveler, panel, out var refusal), refusal);
            int left = TradeSystem.GetDrams(traveler);
            Assert.Less(left, purse);
            Assert.AreEqual(mine + purse - left, TradeSystem.GetDrams(player));
            Assert.Contains(panel, shelf.Objects.ToList());
            Assert.That(RoadReadout.Inspect(player, traveler, at), Does.Contain("timber wall panel on the way"));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, spare));
            Assert.False(TradeSystem.GetTraderStock(traveler).Contains(panel));
            Assert.False(TradeSystem.BuyFromTrader(player, traveler, panel));
            LeaveVisitor(away);
            string name = traveler.ID;
            int cursor = traveler.GetPart<JourneyPart>().Cursor;
            Reload();
            errand = Caller(TradeFounding.FirstRoad);
            traveler = errand.ParentEntity;
            Assert.AreEqual(name, traveler.ID);
            Assert.AreEqual(cursor, traveler.GetPart<JourneyPart>().Cursor);
            Assert.AreSame(service.Home, errand.Host);
            clock.AdvanceClock(24000 - clock.TickCount);
            Assert.AreEqual(VisitResult.Supplied, errand.Result, DescribeVisit(traveler));
            Assert.AreEqual(1, errand.Returned);
            Assert.AreEqual(0, errand.Spent);
            Assert.AreEqual(left, TradeSystem.GetDrams(traveler));
            Assert.AreEqual(panel.ID, traveler.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == errand.Goods).ID);
            clock.AdvanceClock(16000);
            Assert.AreEqual(1, errand.Started);
            Assert.AreEqual(6, Callers().Distinct().Count());
        }

        [TestCase("paid")]
        [TestCase("player got there first")]
        [TestCase("short of money")]
        [TestCase("veto")]
        public void ARealCounterCanFillOrRefuseAWoodcuttersOrder(string action)
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var errand = Caller(TradeFounding.SpikeRoad);
            var traveler = errand.ParentEntity;
            var host = errand.Host;
            var lot = CommercialStock.Read(host, errand.Goods).FindLot(1);
            Assert.NotNull(lot);
            int price = CommercialExchange.Price(host, lot, 1);
            Assert.Greater(price, 1);
            Assert.False(traveler.SpatialZone.GetReadOnlyEntitiesWithPart<TraderPart>().Any(e =>
                TradeSystem.GetTraderStock(e).Any(i => i.BlueprintName == errand.Goods)));

            TradeSystem.SetDrams(player, 1000);
            clock.AdvanceClock(10800);
            for (int i = 0; i < 25 && traveler.SpatialZone.ZoneID == errand.Home; i++) clock.AdvanceClock(50);
            Assert.AreNotEqual(errand.Home, traveler.SpatialZone.ZoneID, DescribeVisit(traveler));
            Assert.AreNotEqual(errand.Destination, traveler.SpatialZone.ZoneID, DescribeVisit(traveler));
            int vetoes = 0;
            var expected = VisitResult.Bought;
            if (action == "player got there first")
            {
                var away = player.SpatialZone;
                Meet(host);
                Assert.True(TradeSystem.BuyFromTrader(player, host, lot, out string why), why);
                Assert.AreSame(player, lot.GetPart<PhysicsPart>().InInventory);
                LeaveVisitor(away);
                var at = Meet(traveler);
                // No knowledge of a sale in another place.
                var account = RoadReadout.Inspect(player, traveler, at);
                Assert.That(account, Does.Contain("cinderhook").And.Contain("Cinderhold").And.Not.Contain("None to spare"));
                LeaveVisitor(away);
                expected = VisitResult.Unavailable;
            }
            else if (action == "short of money")
            {
                TradeSystem.SetDrams(traveler, price - 1);
                expected = VisitResult.TooDear;
            }
            else if (action == "veto")
            {
                traveler.AddPart(new MerchantBeforeTradeProbe { Veto = true, Callback = () => vetoes++ });
                expected = VisitResult.Declined;
            }
            var trip = traveler.GetPart<JourneyPart>();
            // The smith spends money on other work during the outward walk.
            // Measure both wallets across the visit itself.
            for (int i = 0; i < 2500 && trip.PendingVisit < 0; i++) clock.AdvanceClock(1);
            Assert.That(trip.PendingVisit, Is.GreaterThanOrEqualTo(0));
            int buyer = TradeSystem.GetDrams(traveler), seller = TradeSystem.GetDrams(host);
            long total = Money();
            for (int i = 0; i < 100 && errand.LastVisit < 0; i++) clock.AdvanceClock(1);
            TestContext.WriteLine($"VISIT {errand.LastVisit} counter {seller} to {TradeSystem.GetDrams(host)}");
            Assert.AreEqual(seller + (expected == VisitResult.Bought ? price : 0), TradeSystem.GetDrams(host));
            clock.AdvanceClock(16000 - clock.TickCount);
            var state = DescribeVisit(traveler);
            Assert.AreEqual(expected, errand.Result, state);
            Assert.AreEqual(1, errand.Returned, state);
            Assert.Greater(errand.LastVisit, 10800, state);
            Assert.AreEqual(action == "veto" ? 1 : 0, vetoes, state);
            Assert.AreEqual(total, Money(), state);
            int paid = expected == VisitResult.Bought ? price : 0;
            Assert.AreEqual(paid, errand.Spent, state);
            Assert.AreEqual(buyer - paid, TradeSystem.GetDrams(traveler), state);
            Assert.AreSame(paid > 0 ? traveler : expected == VisitResult.Unavailable ? player : host,
                lot.GetPart<PhysicsPart>().InInventory, state);
            if (paid > 0)
            {
                var id = lot.ID;
                var at = Meet(traveler);
                Assert.That(RoadReadout.Inspect(player, traveler, at), Does.Contain($"bought a cinderhook axe head in Cinderhold for {price}"));
                Reload();
                errand = Caller(TradeFounding.SpikeRoad);
                Assert.AreEqual(1, errand.Bought);
                Assert.AreEqual(1, errand.Returned);
                Assert.AreEqual(price, errand.LastPrice);
                Assert.True(errand.ParentEntity.GetPart<InventoryPart>().Objects.Any(i => i.ID == id));
                Assert.IsNull(errand.ParentEntity.GetPart<JourneyPart>());

                // The smith's spare is gone. The player can still get a
                // different head through Cinderhold's ordinary oil interaction.
                using var liquids = new ShippedLiquidScope();
                var tray = errand.Host.SpatialZone.GetReadOnlyEntities()
                    .Single(e => e.BlueprintName == CinderholdOilRecovery.Blueprint);
                var second = tray.GetPart<ContainerPart>().Contents.Single();
                Assert.AreEqual(errand.Goods, second.BlueprintName);
                Assert.AreNotEqual(id, second.ID);
                Meet(tray);
                var reach = InventorySystem.GetActions(player, tray).Single(a => ContainedLiquidSourcePart.IsRecovery(a.Command));
                Assert.True(InventorySystem.PerformAction(player, tray, reach.Command, player.SpatialZone));
                Assert.AreSame(player, second.GetPart<PhysicsPart>().InInventory);
                Assert.That(player.GetEffect<LiquidCoveredEffect>()?.LiquidId, Is.EqualTo("oil"));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnAnActualWalkOnlyAHurtGuestTakesTheOfferedMeal(bool injury)
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            var origin = player.SpatialZone;
            var visitor = Caller(TradeFounding.FirstRoad);
            var guest = visitor.ParentEntity;
            var hp = guest.GetStat("Hitpoints");
            Assert.AreEqual(hp.Value, hp.Max);
            clock.AdvanceClock(Departure(guest) + 1);
            var walk = guest.GetPart<JourneyPart>();
            Assert.NotNull(walk);
            var box = RoadBox(walk, walk.RequiredVisits.Single());
            var food = scope.Factory.CreateEntity("DriedMeat");
            Assert.True(player.GetPart<InventoryPart>().AddObject(food));
            Assert.True(InventorySystem.PutInContainer(player, box, food));
            RoadsideTests.Post(player, box, "Meal", 1);
            LeaveVisitor(origin);
            // Deliberate injury in this fixture only. The game never wounds
            // someone to provide a customer or chooses a box for the traveler.
            if (injury) hp.BaseValue -= 5;
            int before = hp.Value, purse = TradeSystem.GetDrams(player), cash = TradeSystem.GetDrams(guest);
            string key = box.ID;
            Reload();
            visitor = Caller(TradeFounding.FirstRoad);
            guest = visitor.ParentEntity;
            clock.AdvanceClock(23500 - clock.TickCount);
            box = map.CachedZones.Values.SelectMany(z => z.GetReadOnlyEntities()).Single(e => e.ID == key);
            int cost = injury ? 1 : 0;
            Assert.AreEqual(1, visitor.Returned, DescribeVisit(guest));
            Assert.AreEqual(1, visitor.Bought);
            Assert.AreEqual(injury, guest.GetStatValue("Hitpoints") > before);
            Assert.AreEqual(cost, guest.GetPart<RoadsideVisitorPart>().Purchases);
            Assert.AreEqual(cash - cost - visitor.Spent, TradeSystem.GetDrams(guest));
            Assert.AreEqual(purse + cost, TradeSystem.GetDrams(player));
            Assert.AreEqual(!injury, box.HasPart<RoadsideOfferPart>());
            Assert.AreEqual(!injury, box.GetPart<ContainerPart>().Contents.Any(i => i.BlueprintName == "DriedMeat"));
            if (injury) Assert.That(box.GetProperty("RoadsideReceipt"), Does.Contain("Dessa").And.Contain("meal").And.Contain("1 dram"));
            else Assert.IsNull(box.GetProperty("RoadsideReceipt"));
        }

        [Test]
        public void MeetAndTradeWithThePackPorterOnTheRoad()
        {
            Open(64, false, 50, true, renewable: true, visitors: true);
            var visitor = Caller(TradeFounding.RationRoad);
            var actor = visitor.ParentEntity;
            TradeSystem.SetDrams(player, 100);
            for (int i = 0; i < 60 && actor.SpatialZone.ZoneID == visitor.Home; i++)
                clock.AdvanceClock(50);
            Assert.AreNotEqual(visitor.Home, actor.SpatialZone.ZoneID);
            Assert.AreNotEqual(visitor.Destination, actor.SpatialZone.ZoneID);
            var trip = actor.GetPart<JourneyPart>();
            int step = trip.Cursor;
            var away = player.SpatialZone;
            var at = Meet(actor);
            try
            {
                ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                    "Resources/Content/Conversations/Shopkeepers.json")));
                Assert.That(RoadReadout.Inspect(player, actor, at), Does.Contain("Sill").And.Contain("Tally"));
                at.IsVisible = false;
                Assert.IsNull(RoadReadout.Inspect(player, actor, at));
                at.IsVisible = true;
                Assert.True(ConversationManager.StartConversation(actor, player));
                Assert.That(ConversationManager.CurrentText, Does.Contain("Sill"));
                Assert.True(ConversationManager.VisibleChoices.Any(c => c.Text == "[Let's trade.]"));
                ConversationManager.EndConversation();
                var torch = actor.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "Torch");
                int balance = TradeSystem.GetDrams(player) + TradeSystem.GetDrams(actor);
                Assert.True(TradeSystem.BuyFromTrader(player, actor, torch, out var why), why);
                Assert.AreEqual(player, torch.GetPart<PhysicsPart>().InInventory);
                Assert.AreEqual(balance, TradeSystem.GetDrams(player) + TradeSystem.GetDrams(actor));
                Assert.AreEqual(step, trip.Cursor);
            }
            finally
            {
                ConversationManager.EndConversation();
                ConversationLoader.Reset();
            }
            LeaveVisitor(away);
            clock.AdvanceClock(5000);
            Assert.AreEqual(1, visitor.Returned, DescribeVisit(actor));
            Assert.False(actor.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == "Torch"));
        }
    }
}
