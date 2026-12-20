using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>The player's manual check-in. The worker calendar excludes
    /// simultaneous jobs but never takes control of player movement.</summary>
    public sealed class PlayerWatchPart : Part
    {
        public Entity Ledger, Post;
        public string Assignment;
        public bool Alert;

        internal bool OnDuty(GuardContractPart board, GuardContractPart.Appointment shift)
        {
            if (!Alert) return false;
            if (board.ParentEntity == Ledger && Assignment == shift.ID && shift.Funding.Worker == ParentEntity
                && Post?.GetPart<WatchReliefPart>() is { } notice && notice.Desk == Ledger
                && notice.AtPost(ParentEntity) && WorkerCalendarPart.MayWork(ParentEntity, Assignment, Ledger.ID, true))
                return true;
            Alert = false;
            return false;
        }

        internal static void Suspend(Entity actor)
        {
            if (actor?.GetPart<PlayerWatchPart>() is not { Alert: true } duty) return;
            duty.Alert = false;
            duty.Ledger?.GetPart<GuardContractPart>()?.ObserveLocal(duty.Ledger.SpatialZone);
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (Alert && (e.ID == "AfterMove" || e.ID == "EndTurn" || e.ID == "EffectApplied")
                && Post?.GetPart<WatchReliefPart>()?.AtPost(ParentEntity) != true) Suspend(ParentEntity);
            return true;
        }
    }

    public sealed partial class GuardContractPart
    {
        internal bool TryRelief(WatchReliefPart post, Entity player, ShiftWindow hours, string id,
            WorkBid bid, InventoryTransaction tx)
        {
            var owner = ParentEntity;
            var desk = owner?.GetPart<WatchDeskPart>();
            if (post?.Desk != owner || desk == null || bid == null || tx == null || !post.Available(player, hours)
                || !WorkerCalendarPart.TryReserve(player, id, owner.ID, hours.Start, hours.End, tx)
                || !tx.TryClaim(owner, player, "CheckIn")) return false;
            var prior = Area;
            string slot = SlotID;
            if (!TryClaimSlot(id, desk.Slot, desk.Area, player, hours, hours.Start)) return false;
            var shift = Find(id);
            shift.Proposed = true;
            tx.Do(null, () => { appointments.Remove(shift); Area = prior; SlotID = slot; });
            var role = new PlayerWatchPart { Assignment = id, Ledger = owner, Post = post.ParentEntity, Alert = true };
            tx.Do(() => player.AddPart(role), () => player.RemovePart(role));
            shift.Funding = bid.TryReserve(owner, WatchQuote.Key(owner.ID, id), player, tx);
            if (shift.Funding == null || owner.GetPart<WatchDispatchPart>()?.Schedule(shift, tx) != true) return false;
            var ask = GameEvent.New("BeforeWatchHire");
            ask.SetParameter("Worker", (object)player);
            ask.SetParameter("Commissioner", (object)owner);
            ask.SetParameter("Opening", (object)owner);
            ask.SetParameter("Wage", bid.Wage);
            ask.SetParameter("Contribution", bid.Wage);
            ask.SetParameter("Assignment", id);
            if (!owner.FireEventAndRelease(ask)) return false;
            tx.BeforeCommit(() => Find(id) == shift && role == player.GetPart<PlayerWatchPart>() && role.Alert
                && post.AtPost(player) && post.Desk == owner && player.ID == shift.WorkerID
                && desk.Area.SameWalk(Area) && post.Enabled && post.Duration == hours.End - hours.Start
                && hours.Start == WorldClock.CurrentTick && bid.Wage == post.Wage);
            tx.ApplyAtCommit(() => { shift.Proposed = false; shift.Serving = true; shift.CheckedInAt = hours.Start; },
                () => { shift.Proposed = true; shift.Serving = false; shift.CheckedInAt = -1; });
            return true;
        }
    }

    /// <summary>A physical check-in sign. Its offer has a separate spending cap
    /// and cannot displace an accepted appointment or the next public review.</summary>
    public sealed class WatchReliefPart : Part, IInventoryActionReceiptOwner
    {
        const string Prefix = "ShiftRelief|";
        public Entity Desk;
        public string GrantID;
        public int Duration, Wage;
        public bool Enabled;

        internal bool AtPost(Entity actor)
        {
            var zone = ParentEntity?.SpatialZone;
            return zone != null && actor?.HasTag("Player") == true && zone == Desk?.SpatialZone
                && ParentEntity.GetPart<WatchReliefPart>() == this
                && Desk.GetPart<WatchDeskPart>()?.Area is { } area && area.Contains(zone.GetEntityCell(ParentEntity))
                && zone.GetEntityCell(actor) == zone.GetEntityCell(ParentEntity)
                && RouteWorkMenu.ActorReady(actor, zone) && actor.GetStatValue("Hitpoints") > 0
                && PatrolArea.Clear(actor, zone, zone.GetEntityCell(actor));
        }

        internal bool Available(Entity player, ShiftWindow hours)
        {
            if (!Enabled || !AtPost(player) || player.HasPart<PlayerWatchPart>() || player.HasPart<JourneyPart>()
                || WorkerCalendarPart.Booked(player) || WorkerCalendarPart.OtherWork(player)
                || Desk.GetPart<GuardContractPart>()?.Free(hours) != true || !CommercialExchange.CanMeet(player, Desk)
                || hours.Start != WorldClock.CurrentTick || hours.End - hours.Start != Duration || Wage <= 0
                || Desk.GetPart<WatchDispatchPart>()?.Calendar != TurnManager.World
                || TurnManager.World?.GetPart<JourneySchedulePart>()?.StopNewDepartures != false) return false;
            var roster = Desk.GetPart<ShiftSchedulePart>();
            return roster == null || !roster.TryOpeningAtOrAfter(hours.Start, out var next)
                || (long)hours.End + Desk.GetPart<WatchDeskPart>().Lead <= next.Start;
        }

        IEnumerable<RouteWorkMenu.Entry> Choices(Entity player, Zone zone)
        {
            if (!AtPost(player) || zone != ParentEntity.SpatialZone) yield break;
            var board = Desk.GetPart<GuardContractPart>();
            var cell = zone.GetEntityCell(ParentEntity);
            bool Here() => AtPost(player) && board == Desk.GetPart<GuardContractPart>()
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell);
            if (!Here() || board == null) yield break;
            if (player.GetPart<PlayerWatchPart>() is { } existing)
            {
                var a = board.Find(existing.Assignment);
                bool Resume() => Here() && player.GetPart<PlayerWatchPart>() == existing && !existing.Alert
                    && existing.Post == ParentEntity && existing.Ledger == Desk && a != null && !a.Closed
                    && a.Funding?.Worker == player && a.Window.Includes(WorldClock.CurrentTick)
                    && WorkerCalendarPart.MayWork(player, existing.Assignment, Desk.ID, true);
                if (Resume())
                    yield return new RouteWorkMenu.Entry {
                        Actor = player, Zone = zone, Cell = cell, Key = Prefix + "resume|" + existing.Assignment,
                        Label = "Check back in for relief", Hint = $"Resume paid time through tick {a.EffectiveEnd}.",
                        Before = Resume, After = Resume, Apply = tx => {
                            tx.AfterCommit(() => { existing.Alert = true; board.ObserveLocal(zone); });
                            return true;
                        }
                    };
                yield break;
            }
            int now = WorldClock.CurrentTick;
            if (Duration < 1 || now > int.MaxValue - Duration) yield break;
            var hours = new ShiftWindow(now, now + Duration);
            if (!Available(player, hours)) yield break;
            var pledge = WorkGrantPart.Find(Desk, GrantID)?.Offer(Desk, GuardContractPart.Purpose, hours, Wage);
            var bid = WorkBid.Propose(player, GuardContractPart.Purpose, hours, Wage, pledge);
            if (bid == null) yield break;
            string id = "relief|" + Desk.ID + "|" + now;
            yield return new RouteWorkMenu.Entry {
                Actor = player, Zone = zone, Cell = cell, Key = Prefix + id,
                Label = $"Take relief for {Duration} ticks (up to {Wage} drams)",
                Hint = "Stay alert here. Pay follows time served, rounded down. Check in again after resting or leaving.",
                Before = () => Here() && Available(player, hours) && bid.Current() && pledge.GrantID == GrantID,
                Apply = tx => board.TryRelief(this, player, hours, id, bid, tx),
                After = () => Here() && player.GetPart<PlayerWatchPart>()?.Assignment == id
            };
        }

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true
            && ParentEntity?.GetPart<WatchReliefPart>() == this;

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
