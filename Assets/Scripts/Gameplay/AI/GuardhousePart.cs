using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>The worker's limited permission to offer their time through
    /// an operator. Neither a general guard role nor mere proximity grants it.</summary>
    public sealed class WatchAgencyPart : Part
    {
        public Entity Desk;
        public int Until;
        public bool Withdrawn;
    }

    /// <summary>Optional operator at a post. A signed agency needs a real,
    /// installed business site and an available worker. Each staffing bid
    /// remains subject to the standard consent, wage and calendar checks.</summary>
    public sealed class GuardhousePart : Part, IInventoryActionReceiptOwner
    {
        const string Prefix = "Guardhouse|";
        const string ClearPost = " Leave the post clear for the guard.";
        public Entity Desk, Operator, Site, Worker;
        public string GrantID, LastHire;
        public bool Enabled;
        public int X, Y, Revision, Placement, Until;

        // One working box can share the post's reach without taking a square
        // from the guard's shift, withdrawal route or a recorded road.
        internal static bool PermitsBox(Cell cell, Entity fixture)
        {
            if (cell?.ParentZone is not { ZoneID: TradeFounding.Sill } zone || cell.IsInterior
                || zone.GetCell(cell.X, cell.Y) != cell || !RouteWorkMenu.Visible(cell)
                || fixture?.BlueprintName != "CampBox" || fixture.GetPart<PackableFixturePart>()?.Kind != CampKinds.Box
                || !fixture.HasPart<ContainerPart>()) return false;

            foreach (var sign in zone.GetReadOnlyEntitiesWithPart<GuardhousePart>())
            {
                var post = zone.GetEntityCell(sign);
                if (!WorldResourceActions.DisclosedGroundOccupant(sign, zone, post)
                    || sign.GetPart<GuardhousePart>() is not { Enabled: true, Desk: { } desk }
                    || desk.SpatialZone != zone || sign.GetPart<WatchReliefPart>()?.Desk != desk
                    || desk.GetPart<WatchDeskPart>()?.Area is not { } area || area.Visit(zone, 0) != post
                    || desk.GetPart<WatchDispatchPart>()?.Calendar is not { } world || world != TurnManager.World
                    || world.GetPart<EstablishedRoadPart>() is not { } roads) continue;
                bool Near(Cell c) => c != null && Math.Abs(c.X - post.X) <= 2 && Math.Abs(c.Y - post.Y) <= 2;
                var relief = area.Relief(zone);
                var exit = area.Exit(zone);
                if (!Near(cell) || area.Contains(cell) || relief == null || exit == null || cell == relief || cell == exit
                    || cell == zone.GetCell(relief.X + exit.X - post.X, relief.Y + exit.Y - post.Y)) continue;
                var point = new TravelPoint(zone.ZoneID, cell.X, cell.Y, cell.Level);
                if (roads.Published.Any(road => road.Outward.Contains(point) || road.Home.Contains(point))) continue;
                if (!zone.GetReadOnlyEntitiesWithPart<PackableFixturePart>().Any(other => other != fixture
                    && Near(zone.GetEntityCell(other)) && FieldSitePart.PlacedBox(other, zone))) return true;
            }
            return false;
        }

        bool Beside(Entity player, Zone zone) => zone != null && player?.HasTag("Player") == true
            && ParentEntity?.GetPart<GuardhousePart>() == this && zone == Desk?.SpatialZone
            && RouteWorkMenu.ActorReady(player, zone) && WorldResourceActions.Nearby(player, ParentEntity, zone)
            && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, zone.GetEntityCell(ParentEntity));

        bool Facility(Entity player, Entity box, Zone zone) => Beside(player, zone)
            && FieldSitePart.StandingBox(box, zone) && WorldResourceActions.Nearby(player, box, zone)
            && WorldResourceActions.DisclosedGroundOccupant(box, zone, zone.GetEntityCell(box))
            && box.GetPart<InstallationMarkerPart>()?.InstallationId == "player:" + box.ID;

        bool Consents(Entity worker, Entity player, Zone zone, int until)
        {
            if (!Enabled || until <= WorldClock.CurrentTick || worker?.SpatialZone != zone
                || worker.GetPart<WatchAgencyPart>() is not { Withdrawn: false } mandate || mandate.Desk != Desk
                || mandate.Until < until || worker.HasTag("Player") || !worker.HasPart<GuardDutyPart>()
                || worker.GetPart<BrainPart>()?.Target != null || !GuardCoverageRules.Fit(worker, zone)
                || !CommercialExchange.CanMeet(worker, player) || !CommercialExchange.CanMeet(player, Desk)
                || Desk.GetPart<WatchDeskPart>()?.Area?.Relief(zone) != zone.GetEntityCell(worker)) return false;
            return WorldResourceActions.DisclosedGroundOccupant(worker, zone, zone.GetEntityCell(worker));
        }

        internal bool Licensed(Entity player, Zone zone) => Operator == player && Site != null && Worker != null
            && Facility(player, Site, zone) && zone.GetEntityCell(Site) == zone.GetCell(X, Y)
            && Site.GetPart<PackableFixturePart>()?.PlacementSerial == Placement
            && Site.GetPart<InstallationMarkerPart>()?.Revision == Revision
            && Consents(Worker, player, zone, Until);

        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Zone zone)
        {
            if (!Beside(actor, zone)) yield break;
            var sign = ParentEntity;
            var at = zone.GetEntityCell(sign);
            var origin = zone.GetEntityCell(actor);
            var desk = Desk.GetPart<WatchDeskPart>();
            var board = Desk.GetPart<GuardContractPart>();
            bool Here() => Beside(actor, zone) && ParentEntity == sign && zone.GetEntityCell(sign) == at
                && zone.GetEntityCell(actor) == origin && desk == Desk.GetPart<WatchDeskPart>()
                && board == Desk.GetPart<GuardContractPart>();
            if (Operator != null)
            {
                if (Operator != actor) yield break;
                var worker = Worker;
                var box = Site;
                int until = Until;
                bool Same() => Here() && Worker == worker && Operator == actor && Site == box && Until == until;
                yield return new RouteWorkMenu.Entry {
                    Actor = actor, Zone = zone, Cell = at, Key = Prefix + "close",
                    Label = "Close your guardhouse",
                    Hint = "Signed shifts, wages and safe returns remain in force." + (origin == at ? ClearPost : ""),
                    Before = Same, After = Same,
                    Apply = tx =>
                    {
                        tx.ApplyAtCommit(() => { Worker = Site = Operator = null; Until = 0; },
                            () => { Worker = worker; Site = box; Operator = actor; Until = until; });
                        return true;
                    }
                };

                int tick = WorldClock.CurrentTick;
                var roster = Desk.GetPart<ShiftSchedulePart>();
                if (desk == null || board == null || !Licensed(actor, zone) || WorkerCalendarPart.Booked(worker)
                    || desk.Lead < 0 || (long)tick + desk.Lead > int.MaxValue || roster == null
                    || !roster.TryOpeningAtOrAfter(tick + desk.Lead, out var window) || window.End > until
                    || !board.Free(window)) yield break;
                string id = WatchDeskPart.OpeningID(desk, window.Start);
                var pledge = WorkGrantPart.Find(Desk, GrantID)?.Offer(Desk, GuardContractPart.Purpose, window, desk.Wage);
                var quote = board.Quote(id, desk.Slot, worker, desk.Area, window, window.Start - desk.Lead,
                    window.Start + desk.Grace, desk.Rest, pledge);
                if (quote == null) yield break;
                bool Current() => Same() && Licensed(actor, zone) && tick == WorldClock.CurrentTick
                    && GrantID == pledge.GrantID && quote.Area.SameWalk(desk.Area) && desk.Wage == pledge.Amount
                    && desk.Lead == window.Start - quote.Route.Departure && desk.Rest == quote.Route.Rest
                    && desk.Grace == quote.CheckInBy - window.Start && desk.Slot == quote.Slot
                    && Desk.GetPart<ShiftSchedulePart>() == roster && roster.TryOpeningAtOrAfter(tick + desk.Lead, out var next)
                    && window.Start == next.Start && window.End == next.End;
                yield return new RouteWorkMenu.Entry {
                    Actor = actor, Zone = zone, Cell = at, Key = Prefix + "bid|" + id,
                    Claims = new[] { box, worker, Desk },
                    Label = $"Staff a guardhouse shift with {worker.GetDisplayName()}",
                    Hint = $"Ticks {window.Start} to {window.End}. The counter pays the guard up to {desk.Wage} drams. No operator fee.",
                    Before = () => Current() && pledge.Current && board.Free(window),
                    After = () => Current() && board.Find(id)?.Funding?.Worker == worker,
                    Apply = tx =>
                    {
                        if (!board.TryHire(quote, tx)) return false;
                        string prior = LastHire;
                        tx.ApplyAtCommit(() => LastHire = id, () => LastHire = prior);
                        return true;
                    }
                };
                yield break;
            }

            if (!Enabled || desk?.Worker is not { } hire || hire.GetPart<WatchAgencyPart>() is not { } permit
                || !Consents(hire, actor, zone, permit.Until)) yield break;
            foreach (var box in zone.GetReadOnlyEntitiesWithPart<PackableFixturePart>().Where(b => Facility(actor, b, zone)))
            {
                int expires = permit.Until;
                var cell = zone.GetEntityCell(box);
                int revision = box.GetPart<InstallationMarkerPart>().Revision;
                int serial = box.GetPart<PackableFixturePart>().PlacementSerial;
                bool MaySign() => Operator == null && Here() && desk.Worker == hire && !WorkerCalendarPart.Booked(hire)
                    && Facility(actor, box, zone) && zone.GetEntityCell(box) == cell
                    && box.GetPart<PackableFixturePart>()?.PlacementSerial == serial
                    && box.GetPart<InstallationMarkerPart>()?.Revision == revision
                    && hire.GetPart<WatchAgencyPart>() == permit && Consents(hire, actor, zone, expires);
                yield return new RouteWorkMenu.Entry {
                    Actor = actor, Zone = zone, Cell = at, Key = Prefix + "open|" + box.ID, Claims = new[] { hire, box },
                    Label = $"Open a guardhouse with {hire.GetDisplayName()}",
                    Hint = $"Use your camp box at ({cell.X}, {cell.Y}) to offer this guard's free shifts until tick {expires}. Each bid needs approval."
                        + (origin == at ? ClearPost : ""),
                    Before = MaySign, After = MaySign,
                    Apply = tx =>
                    {
                        var ask = GameEvent.New("BeforeGuardhouseAgency");
                        ask.SetParameter("Operator", (object)actor);
                        ask.SetParameter("Post", (object)sign);
                        ask.SetParameter("Site", (object)box);
                        if (!hire.FireEventAndRelease(ask)) return false;
                        var old = (X, Y, Placement, Revision);
                        tx.ApplyAtCommit(() =>
                        {
                            Operator = actor; Site = box; Worker = hire; Until = expires;
                            X = cell.X; Y = cell.Y; Revision = revision; Placement = serial;
                        }, () => { Operator = Site = Worker = null; Until = 0; (X, Y, Placement, Revision) = old; });
                        return true;
                    }
                };
            }
        }

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true
            && ParentEntity?.GetPart<GuardhousePart>() == this;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    Choices(actor, zone), true, producer: this);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(ParentEntity, e, producer: this))
            {
                e.Handled = true;
                return false;
            }
            return true;
        }
    }
}
