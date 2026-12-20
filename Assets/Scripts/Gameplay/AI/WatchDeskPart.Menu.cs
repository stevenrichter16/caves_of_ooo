using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class WatchDeskPart : IInventoryActionReceiptOwner, IDescribeQuickWorldState, IMenuStatus
    {
        const string Command = "RoadWatch|";
        static string Drams(int amount) => amount == 1 ? "1 dram" : $"{amount} drams";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;

        bool Local(Entity viewer, Zone zone) => zone != null && ParentEntity?.GetPart<WatchDeskPart>() == this
            && Board != null && Schedule != null && Area != null
            && RouteWorkMenu.ActorReady(viewer, zone) && WorldResourceActions.Nearby(viewer, ParentEntity, zone)
            && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, zone.GetEntityCell(ParentEntity));

        public string DescribeState(DescribeContext context)
        {
            var zone = context.Zone;
            var observer = context.Viewer;
            if (!Local(observer, zone)) return null;
            int now = WorldClock.CurrentTick;
            var current = Board.Scheduled(now);
            if (current != null)
            {
                string notice = $"{Area.SiteID} is booked through tick {current.EffectiveEnd}.";
                if (current.CheckedInAt >= 0 && current.Serving && current.Funding?.Worker is { } worker
                    && WorldResourceActions.DisclosedGroundOccupant(worker, zone, zone.GetEntityCell(worker))
                    && GuardCoverageRules.Serving(worker.GetPart<GuardDutyPart>(), zone))
                    notice += " You can see the warden on duty.";
                return notice;
            }
            if (Lead < 0 || (long)now + Lead > int.MaxValue || !Schedule.TryOpeningAtOrAfter(now + Lead, out var next))
                return "No further watch hours are posted.";
            string state = Board.Scheduled(next.Start) == null ? "Vacant" : "Booked";
            return $"{state} watch at {Area.SiteID}, ticks {next.Start} to {next.End}. One guard, up to {Drams(Wage)}.";
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            string status = DescribeState(context);
            if (status == null) return;
            lines.Add(status);
            var viewer = context.Viewer;
            var receipt = Board.LastReceipt(viewer)?.Funding;
            if (receipt?.Closed != true) return;
            var source = receipt.Source ?? receipt.Pool?.FindSource(viewer);
            if (source == null) return;
            string pending = source.RefundDue ? "owed to you" : "returned";
            lines.Add($"Your last watch cost {Drams(source.Cost)}. {Drams(source.Amount - source.Cost)} {pending}.");
        }

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<WatchDeskPart>() == this
            && command?.StartsWith(Command, StringComparison.Ordinal) == true;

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

        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Zone zone)
        {
            if (!Local(actor, zone)) yield break;
            var board = ParentEntity;
            var origin = zone.GetEntityCell(actor);
            var cell = zone.GetEntityCell(board);
            bool Here() => ParentEntity == board && Local(actor, zone)
                && zone.GetEntityCell(actor) == origin && zone.GetEntityCell(board) == cell;
            foreach (var part in actor.Parts)
                if (part is WatchRenewalPart renewal && renewal.Desk == board && renewal.Active)
                {
                    var grant = renewal.Grant;
                    yield return new RouteWorkMenu.Entry
                    {
                        Actor = actor, Zone = zone, Cell = cell, Key = Command + "Stop|" + renewal.GrantID,
                        Label = "Stop renewing the road watch",
                        Hint = $"Cancel future offers under the {grant.Limit}-dram cap. Booked shifts remain in force.",
                        Before = () => Here() && renewal.Grant == grant && renewal.Active,
                        Apply = tx => renewal.Stop(actor, tx),
                        After = () => Here() && grant.Revoked,
                        Publish = () => MessageLog.Add("You stop renewing the road watch.")
                    };
                    yield break;
                }

            foreach (bool join in new[] { false, true })
            foreach (bool recurring in new[] { false, true })
            {
                var terms = Propose(actor, join, recurring);
                if (terms == null) continue;
                string schedule = recurring ? $"daily for {terms.Count} shifts" : "once";
                string offer = join ? "Join the watch fund" : "Hire a road warden";
                string frequency = recurring ? $" Daily offers end at {terms.End}. Total cap {Drams(terms.Limit)}." : "";
                yield return new RouteWorkMenu.Entry
                {
                    Actor = actor, Zone = zone, Cell = cell, Key = Command + terms.ID + "|" + join + "|" + recurring,
                    Label = $"{offer} {schedule} ({Drams(terms.Share)} now)",
                    Hint = $"One guard at {terms.Area.SiteID} from tick {terms.Window.Start} to {terms.Window.End}. "
                        + $"Allow {terms.Lead} ticks for travel. Pay up to {Drams(terms.Wage)} for time on watch. "
                        + $"Your share is {terms.Share} per shift.{frequency}",
                    Before = () => Here() && terms.SameTerms() && Board.Find(terms.ID) == null
                        && (terms.Partner == null || terms.Partner.Current) && WorkEscrowPart.Spendable(actor) >= terms.Share,
                    Apply = tx => Sign(terms, actor, tx),
                    After = () => Here() && terms.SameTerms() && Board.Find(terms.ID)?.Funding?.Worker == terms.Worker,
                    Publish = () => MessageLog.Add($"You commit {Drams(terms.Share)} to the watch at {terms.Area.SiteID}.")
                };
            }
        }
    }
}
