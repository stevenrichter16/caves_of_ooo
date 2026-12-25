using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        Entity Post => service.Home.SpatialZone.GetReadOnlyEntitiesWithPart<WatchReliefPart>().Single();

        void ToPost()
        {
            var sign = Post;
            var at = sign.SpatialZone.GetEntityCell(sign);
            if (player.SpatialZone != sign.SpatialZone)
                Assert.True(player.SpatialZone.TryTransferEntityTo(player, sign.SpatialZone, at.X, at.Y));
            map.SetActiveZone(sign.SpatialZone);
            SettlementRuntime.ActiveZone = sign.SpatialZone;
            at.IsVisible = at.Explored = true;
        }

        string ReliefAction() => InventorySystem.GetActions(player, Post)
            .SingleOrDefault(a => a.Command.StartsWith("ShiftRelief|"))?.Command;

        bool Relief(string command) => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(Post, command),
            player, Post.SpatialZone).Success;

        string HouseAction(string verb) => InventorySystem.GetActions(player, Post)
            .SingleOrDefault(a => a.Command.StartsWith("Guardhouse|" + verb + "|"))?.Command;

        Entity HouseSite()
        {
            OpenRelief();
            var zone = Post.SpatialZone;
            var area = service.Home.GetPart<GuardContractPart>().Area;
            var post = zone.GetEntityCell(Post);
            var relief = area.Relief(zone);
            relief.IsVisible = relief.Explored = true;
            var exit = area.Exit(zone);
            var corner = zone.GetCell(relief.X + exit.X - post.X, relief.Y + exit.Y - post.Y);
            var roads = world.GetPart<EstablishedRoadPart>().Published.SelectMany(r => r.Outward.Concat(r.Home)).ToList();
            bool Space(Cell cell) => cell != null && cell != post && cell != relief && cell != exit && cell != corner
                && !roads.Contains(new TravelPoint(zone.ZoneID, cell.X, cell.Y)) && LocalPorterPart.ClearStep(player, zone, cell);
            foreach (var step in TradePosts.Stances(Post))
            {
                var place = zone.GetCell(step.X, step.Y);
                if (!Space(place) || !zone.MoveEntity(player, step.X, step.Y)) continue;
                foreach (var next in TradePosts.Stances(player))
                {
                    var tile = zone.GetCell(next.X, next.Y);
                    if (Space(tile)) return RoadsideTests.Fixture(map, zone, player, "CampBox", next.X, next.Y);
                }
            }
            Assert.Fail("No space by the watch post");
            return null;
        }

        (Entity box, Cell bank, InventoryAction offer) FindWatchBoxSite()
        {
            var zone = Post.SpatialZone;
            var post = zone.GetEntityCell(Post);
            var box = map.Factory.CreateEntity("CampBox");
            Assert.True(player.GetPart<InventoryPart>().AddObject(box));
            Assert.IsNull(HouseAction("open"));
            foreach (var c in zone.Cells)
                if (Math.Abs(c.X - post.X) <= 3 && Math.Abs(c.Y - post.Y) <= 3)
                    c.IsVisible = c.Explored = true;

            var misses = new System.Collections.Generic.List<string>();
            foreach (var stance in TradePosts.Stances(Post).Select(p => zone.GetCell(p.X, p.Y)).Prepend(post))
            {
                if (stance != post && (stance.BlocksMovement(player) || stance.Objects.Any(e => e.HasTag("Creature")))) continue;
                if (zone.GetEntityCell(player) != stance) Assert.True(zone.MoveEntity(player, stance.X, stance.Y));
                var choices = InventorySystem.GetActions(player, box).Where(a => a.Name == "SetDownFixture").ToArray();
                Assert.IsNotEmpty(choices);
                foreach (var action in choices)
                {
                    if (action.IsDisabled) continue;
                    var site = action.TargetCells.Single();
                    return (box, zone.GetCell(site.x, site.y), action);
                }
                misses.Add($"({stance.X},{stance.Y}) {choices[0].DisabledCode}");
            }
            Assert.Fail($"No installation at the road watch post ({post.X},{post.Y}) from {string.Join(", ", misses)}");
            return default;
        }

        [Test]
        public void WatchBoxFromThePackCanOpenThePromisedGuardhouseAndFundARealShift()
        {
            OpenRelief();
            var zone = Post.SpatialZone;
            var site = Post.GetPart<GuardhousePart>();
            var worker = service.Home.GetPart<WatchDeskPart>().Worker;
            var grant = WorkGrantPart.Find(service.Home, site.GrantID);
            var (box, bank, offer) = FindWatchBoxSite();
            Assert.AreEqual(ActionTime.OneAction, offer.Time);
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(box, offer.Command), player, zone).Success);
            Assert.AreSame(bank, zone.GetEntityCell(box));
            Assert.True(HeldFixtureActions.IsPlayerHeld(box));
            Assert.True(box.GetPart<PhysicsPart>().Solid);
            Assert.False(box.GetPart<PhysicsPart>().Takeable);
            Assert.False(player.GetPart<InventoryPart>().Objects.Contains(box));
            Assert.IsNull(HouseAction("bid"));
            string request = HouseAction("open");
            Assert.NotNull(request);
            Assert.True(Relief(request));
            Assert.AreSame(box, site.Site);
            Assert.True(site.Licensed(player, zone));
            Assert.AreEqual(0, grant.Used);
            var bid = HouseAction("bid");
            Assert.NotNull(bid);
            Assert.True(Relief(bid));
            Assert.False(Relief(bid));
            Assert.True(WorkerCalendarPart.Booked(worker));
            Assert.AreEqual(2, grant.Used);
            var away = map.CachedZones["Overworld.10.10.1"];
            Assert.True(zone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away); SettlementRuntime.ActiveZone = away;
            Reload();
            Assert.AreEqual(box.ID, Post.GetPart<GuardhousePart>().Site.ID);
            clock.AdvanceClock(2 * WorldClock.DayLengthTicks);
            var shift = service.Home.GetPart<GuardContractPart>().Find(site.LastHire);
            Assert.AreEqual(worker.ID, shift.WorkerID);
            Assert.AreEqual(2, shift.Funding.Earned);
            Assert.True(shift.Journey.Returned);
        }
        sealed class WatchInstallationChange : Part
        {
            public string Event;
            public Action Change;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == Event) Change();
                return true;
            }
        }

        [TestCase("occupied")]
        [TestCase("revoked")]
        [TestCase("lost sight")]
        [TestCase("post hidden")]
        [TestCase("post closed before installation")]
        [TestCase("post closed at commit")]
        public void WatchBoxRechecksThePermitAndTheGround(string change)
        {
            OpenRelief();
            var zone = Post.SpatialZone;
            var (box, bank, offer) = FindWatchBoxSite();
            var site = Post.GetPart<GuardhousePart>();
            switch (change)
            {
                case "occupied":
                    Assert.True(zone.AddEntity(map.Factory.CreateEntity("SandstoneWall"), bank.X, bank.Y));
                    break;
                case "revoked": site.Enabled = false; break;
                case "lost sight": bank.IsVisible = false; break;
                case "post hidden": Post.GetPart<RenderPart>().Visible = false; break;
                case "post closed before installation":
                    box.AddPart(new WatchInstallationChange { Event = InstallEvents.BeforeInstall, Change = () => site.Enabled = false });
                    break;
                case "post closed at commit":
                    player.AddPart(new WatchInstallationChange { Event = "AfterInventoryAction", Change = () => site.Enabled = false });
                    break;
            }
            Assert.False(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(box, offer.Command), player, zone).Success);
            if (change.StartsWith("post closed")) Assert.False(site.Enabled);
            Assert.AreEqual(1, player.GetPart<InventoryPart>().Objects.Count(o => o == box));
            Assert.IsNull(zone.GetEntityCell(box));
            Assert.AreEqual(0, box.GetPart<PackableFixturePart>().PlacementSerial);
            Assert.False(HeldFixtureActions.IsPlayerHeld(box));
            Assert.IsNull(HouseAction("open"));
        }

        [Test]
        public void WatchBoxLeavesTheRoadWithdrawalAndSurroundingTownAlone()
        {
            OpenRelief();
            var zone = Post.SpatialZone;
            var (box, bank, offer) = FindWatchBoxSite();
            var post = zone.GetEntityCell(Post);
            var area = service.Home.GetPart<WatchDeskPart>().Area;
            var relief = area.Relief(zone);
            var exit = area.Exit(zone);
            var corner = zone.GetCell(relief.X + exit.X - post.X, relief.Y + exit.Y - post.Y);
            var route = world.GetPart<EstablishedRoadPart>().Published.SelectMany(r => r.Outward.Concat(r.Home))
                .First(p => p.ZoneID == zone.ZoneID && Math.Abs(p.X - post.X) + Math.Abs(p.Y - post.Y) == 1);
            Assert.True(GuardhousePart.PermitsBox(bank, box));
            StringAssert.Contains("site that permits boxes", HeldFixtureActions.Reason(PlacementCheck.PoiZone,
                PackableFixtureRegistry.Get(CampKinds.Box)));
            Assert.False(GuardhousePart.PermitsBox(bank, map.Factory.CreateEntity("BaseChest")));
            foreach (var keep in new[] { post, relief, exit, corner, zone.GetCell(route.X, route.Y), zone.GetCell(post.X + 3, post.Y) })
            {
                Assert.True(RouteWorkMenu.Visible(keep));
                Assert.False(GuardhousePart.PermitsBox(keep, box));
            }

            bool Use(string command) => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(box, command), player, zone).Success;
            Assert.True(Use(offer.Command));
            string open = HouseAction("open");
            Assert.NotNull(open);
            Assert.False(HeldFixtureActions.CanMoveTo(player, box, zone, exit.X, exit.Y, out _));
            Assert.False(Use(HeldFixtureActions.MoveCommand(zone, box, exit.X, exit.Y)));
            Assert.AreSame(bank, zone.GetEntityCell(box));
            Assert.True(Use(InventorySystem.GetActions(player, box).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.False(Relief(open));
            Assert.IsNull(HouseAction("open"));
            Assert.True(player.GetPart<InventoryPart>().Objects.Contains(box));
        }

        [Test]
        public void WatchBoxMayMoveWithinTheSiteButCannotBeJoinedByASecondBox()
        {
            Open(67);
            Assert.True(TradeFounding.StartWatch(map, clock, world));
            clock.AdvanceClock(3200);
            ToPost();
            var zone = Post.SpatialZone;
            var (box, bank, offer) = FindWatchBoxSite();
            var alternative = zone.Cells.Cast<Cell>().First(c => c != bank && GuardhousePart.PermitsBox(c, box)
                && PlacementCheck.Evaluate(map, zone, c.X, c.Y, PackableFixtureRegistry.Get(CampKinds.Box).Spec, box).Ok);
            bool Use(string command) => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(box, command), player, zone).Success;
            Assert.True(Use(offer.Command));
            Assert.False(GuardhousePart.PermitsBox(alternative, map.Factory.CreateEntity("CampBox")));
            Assert.True(GuardhousePart.PermitsBox(alternative, box));
            Assert.True(HeldFixtureActions.CanMoveTo(player, box, zone, alternative.X, alternative.Y, out var reason), reason);
            Assert.True(Use(HeldFixtureActions.MoveCommand(zone, box, alternative.X, alternative.Y)));
            Assert.AreSame(alternative, zone.GetEntityCell(box));
            Assert.AreEqual(2, box.GetPart<PackableFixturePart>().PlacementSerial);
        }

        [Test]
        public void WatchBoxOperatorMustClearThePostToOfferTheGuardAPath()
        {
            // Isolate the worker's route from the placement test above.
            OpenRelief();
            var zone = Post.SpatialZone;
            var relief = service.Home.GetPart<WatchDeskPart>().Area.Relief(zone);
            relief.IsVisible = relief.Explored = true;
            var side = TradePosts.Stances(Post).Select(p => zone.GetCell(p.X, p.Y))
                .Where(c => !c.BlocksMovement(player) && !c.Objects.Any(e => e.HasTag("Creature"))).ToList();
            foreach (var c in side) c.IsVisible = c.Explored = true;
            var kit = map.Factory.CreateEntity("CampBox");
            var boxCell = side.First(c => GuardhousePart.PermitsBox(c, kit));
            RoadsideTests.Fixture(map, zone, player, "CampBox", boxCell.X, boxCell.Y);
            relief.IsVisible = false;
            Assert.IsNull(HouseAction("open"));
            relief.IsVisible = true;
            var row = InventorySystem.GetActions(player, Post).Single(a => a.Command.StartsWith("Guardhouse|open|"));
            StringAssert.Contains("post clear", row.Hint);
            Assert.True(Relief(row.Command));
            Assert.True(Post.GetPart<GuardhousePart>().Licensed(player, zone));
            Assert.IsNull(HouseAction("bid"));
            var adjacent = side.First(c => c != boxCell && Math.Abs(c.X - boxCell.X) <= 1 && Math.Abs(c.Y - boxCell.Y) <= 1);
            Assert.True(zone.MoveEntity(player, adjacent.X, adjacent.Y));
            var bid = HouseAction("bid");
            Assert.NotNull(bid);
            Assert.True(Relief(bid));
        }

        [Test]
        public void WardensFoundingCannotReassignAnotherDesksAuthority()
        {
            Open(64);
            var zone = service.Home.SpatialZone;
            var worker = scope.Factory.CreateEntity("GleanersPorter");
            var brain = worker.GetPart<BrainPart>();
            brain.CurrentZone = zone;
            brain.ClearGoals();
            brain.Passive = false;
            worker.AddPart(new GuardDutyPart());
            var agency = new WatchAgencyPart { Desk = service.Away, Until = 2 * WorldClock.DayLengthTicks };
            worker.AddPart(agency);
            var traffic = world.GetPart<EstablishedRoadPart>().Published.SelectMany(r => r.Outward.Concat(r.Home)).ToList();
            var free = (from y in Enumerable.Range(2, Zone.Height - 4)
                        from x in Enumerable.Range(2, Zone.Width - 4)
                        let at = zone.GetCell(x, y)
                        where !traffic.Contains(new TravelPoint(zone.ZoneID, x, y)) && LocalPorterPart.ClearStep(worker, zone, at)
                        select at).First();
            Assert.True(zone.AddEntity(worker, free.X, free.Y));
            Assert.True(GuardCoverageRules.Fit(worker, zone));
            Assert.True(TradeFounding.StartWatch(map, clock, world));
            Assert.AreSame(worker, service.Home.GetPart<WatchDeskPart>().Worker);
            Assert.AreSame(service.Away, agency.Desk);
            Assert.False(Post.HasPart<GuardhousePart>());
            Assert.IsNull(WorkGrantPart.Find(service.Home, "Sill.guardhouse"));
        }

        [TestCase("close")]
        [TestCase("gone")]
        [TestCase("withdrawn")]
        [TestCase("expired")]
        public void WardensGuardhouseRequiresRealAuthorityAndKeepsSignedWorkAfterClosure(string mode)
        {
            var box = HouseSite();
            var site = Post.GetPart<GuardhousePart>();
            var worker = service.Home.GetPart<WatchDeskPart>().Worker;
            var grant = WorkGrantPart.Find(service.Home, site.GrantID);
            var agency = worker.GetPart<WatchAgencyPart>();
            Assert.IsNull(HouseAction("bid"));
            var register = HouseAction("open");
            Assert.NotNull(register);
            agency.Withdrawn = true;
            Assert.False(Relief(register));
            agency.Withdrawn = false;
            Assert.True(Relief(HouseAction("open")));
            Assert.True(site.Licensed(player, player.SpatialZone));
            var bid = HouseAction("bid");
            Assert.NotNull(bid);
            if (mode == "withdrawn" || mode == "expired")
            {
                if (mode == "withdrawn") agency.Withdrawn = true;
                else agency.Until = clock.TickCount;
                Assert.False(Relief(bid));
                Assert.AreEqual(0, grant.Used);
                Assert.False(WorkerCalendarPart.Booked(worker));
                Assert.IsNull(HouseAction("bid"));
            }
            else
            {
                Assert.True(Relief(bid));
                Assert.False(Relief(bid));
                Assert.True(WorkerCalendarPart.Booked(worker));
                Assert.AreEqual(2, grant.Used);
                if (mode == "gone") Assert.True(box.SpatialZone.RemoveEntity(box));
                else Assert.True(Relief(HouseAction("close")));
                Assert.False(site.Licensed(player, player.SpatialZone));
            }
            var away = map.CachedZones["Overworld.10.10.1"];
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away); SettlementRuntime.ActiveZone = away;
            Reload();
            clock.AdvanceClock(2 * WorldClock.DayLengthTicks);
            Assert.AreEqual(2, world.GetPart<WatchCommissionPart>().Bookings);
            if (mode == "close" || mode == "gone")
            {
                var shift = service.Home.GetPart<GuardContractPart>().Find(site.LastHire);
                Assert.AreEqual(worker.ID, shift.WorkerID);
                Assert.AreEqual(2, shift.Funding.Earned);
                Assert.True(shift.Journey.Returned);
            }
        }

        void OpenRelief()
        {
            Open(64);
            Assert.True(TradeFounding.StartWatch(map, clock, world));
            clock.AdvanceClock(3200);
            ToPost();
            var notice = Post.GetPart<WatchReliefPart>();
            Assert.True(notice.AtPost(player));
            Assert.True(notice.Available(player, new ShiftWindow(clock.TickCount, clock.TickCount + notice.Duration)));
        }

        [TestCase("wait")]
        [TestCase("sleep")]
        [TestCase("paid")]
        [TestCase("refused")]
        [TestCase("travel")]
        public void WardensReliefStaysInPlayerControlAcrossContinue(string action)
        {
            OpenRelief();
            TradeSystem.SetDrams(player, 6);
            string first = ReliefAction();
            Assert.NotNull(first);
            Assert.True(Relief(first));
            Assert.False(Relief(first));
            var entry = player.GetPart<PlayerWatchPart>();
            string id = entry.Assignment;
            Assert.True(entry.Alert);
            Assert.True(WorkerCalendarPart.Booked(player));
            Assert.False(player.HasPart<JourneyPart>());
            Assert.False(player.HasPart<GuardDutyPart>());
            Assert.False(world.GetPart<JourneySchedulePart>().Workers.Contains(player));
            int start = clock.TickCount;
            clock.EndTurn(player, player.SpatialZone);
            Assert.AreSame(player, clock.ProcessUntilPlayerTurn());
            Assert.Greater(clock.TickCount, start);
            clock.AdvanceClock(start + 40 - clock.TickCount);
            if (action == "sleep") Assert.True(RestSystem.TryRest(player, player.SpatialZone, "bed", out var why), why);
            if (action == "refused" || action == "paid")
            {
                var tx = new InventoryTransaction();
                Assert.True(RestSystem.TryRestWithTransaction(player, player.SpatialZone, "room", out string refusal, tx), refusal);
                tx.DeferCurrencyDebit(player, action == "refused" ? 7 : 1);
                if (action == "refused")
                {
                    Assert.Throws<InvalidOperationException>(() => tx.Commit());
                    tx.Rollback();
                    Assert.AreEqual(start + 40, clock.TickCount);
                }
                else tx.Commit();
            }
            if (action == "travel")
            {
                var away = new Zone(WorldMap.WorldMapZoneID);
                Assert.True(player.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
                map.SetActiveZone(away); SettlementRuntime.ActiveZone = away;
                if (!player.HasPart<WorldMapTravelCostPart>()) player.AddPart(new WorldMapTravelCostPart());
                Assert.True(MovementSystem.TryMoveChecked(player, away, 1, 0, () => true));
                Assert.AreEqual(start + 50, clock.TickCount);
            }
            bool continuous = action == "wait" || action == "refused";
            Assert.AreEqual(continuous, entry.Alert);
            clock.AdvanceClock(start + 120 - clock.TickCount);
            Reload();
            ToPost();
            Assert.AreEqual(continuous, player.GetPart<PlayerWatchPart>().Alert);
            var board = service.Home.GetPart<GuardContractPart>();
            var shift = board.Find(id);
            Assert.AreEqual(continuous ? 120 : 40, shift.ServiceTicks);
            if (!continuous)
            {
                var rejoin = ReliefAction();
                Assert.NotNull(rejoin);
                Assert.True(Relief(rejoin));
            }
            Assert.True(player.GetPart<PlayerWatchPart>().Alert);
            clock.AdvanceClock(start + 300 - clock.TickCount);
            Assert.AreEqual(continuous ? 300 : 220, shift.ServiceTicks);
            Assert.AreEqual(continuous ? 2 : 1, shift.Funding.Earned);
            Assert.AreEqual(6 + shift.Funding.Earned - (action == "paid" ? 1 : 0), TradeSystem.GetDrams(player));
            Assert.False(WorkerCalendarPart.Booked(player));
            Assert.False(player.HasPart<PlayerWatchPart>());
            Assert.False(BusinessAction.Try(t => board.TrySettle(id, t)));
        }

        [Test] public void WardensReliefCannotUseARevokedGrantAndLosingTheSignDoesNotCancelAnNpcsNextShift()
        {
            OpenRelief();
            var notice = Post.GetPart<WatchReliefPart>();
            var grant = WorkGrantPart.Find(service.Home, notice.GrantID);
            string stale = ReliefAction();
            grant.Revoked = true;
            Assert.False(Relief(stale));
            Assert.IsNull(ReliefAction());
            Assert.AreEqual(0, grant.Used);
            grant.Revoked = false;
            Assert.True(Relief(ReliefAction()));
            clock.AdvanceClock(60);
            Post.RemovePart(notice);
            clock.AdvanceClock(240);
            Assert.False(WorkerCalendarPart.Booked(player));
            Assert.AreEqual(0, grant.Used);
            var away = map.CachedZones["Overworld.10.10.1"];
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away); SettlementRuntime.ActiveZone = away;
            clock.AdvanceClock(2 * WorldClock.DayLengthTicks);
            Assert.AreEqual(2, world.GetPart<WatchCommissionPart>().Bookings);
        }
    }
}
