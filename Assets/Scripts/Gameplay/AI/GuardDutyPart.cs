using System.IO;

namespace CavesOfOoo.Core
{
    /// <summary>Worker-owned progress. A post or a field path can be accepted
    /// without a shipment, merchant or route. A goal can be rebuilt at any turn.</summary>
    public sealed class GuardDutyPart : Part, IPorterDuty, ISaveSerializable
    {
        public override string Name => "GuardDuty";
        public string Assignment { get; private set; }
        public PatrolArea Area { get; private set; }
        public int Visit { get; private set; }
        public bool Inbound { get; private set; }
        public bool Pause { get; private set; }
        public int Until { get; private set; }
        public bool HasActiveDuty => Area != null;

        internal static bool Ready(Entity worker, Zone zone, out BrainPart brain)
        {
            return SpreadActorContext.Actor(worker, zone, out brain) && brain.CurrentZone == zone
                && !worker.HasTag("Player") && !CombatSystem.IsDeathHandled(worker)
                && !worker.HasPart<AIGuardPart>() && !worker.HasPart<WorksiteGuardPart>()
                && !brain.InConversation && brain.PartyLeader == null
                && !worker.HasEffect<SittingEffect>() && !worker.HasEffect<RootedEffect>()
                && !worker.HasEffect<AsleepByGasEffect>() && !worker.HasEffect<ParalyzedEffect>()
                && worker.GetEffect<GrappledEffect>() is not { Broken: false }
                && worker.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && !TradeSystem.TraderUnableToTrade(worker, out _);
        }

        public bool TryAssign(string assignment, PatrolArea area, string siteID, int revision, Zone zone, int until = int.MaxValue)
            => TryAssign(assignment, area, siteID, revision, zone, until, null);

        internal bool TryAssign(string assignment, PatrolArea area, string siteID, int revision, Zone zone, int until, string owner)
        {
            if (until <= WorldClock.CurrentTick || string.IsNullOrWhiteSpace(assignment) || area == null || !area.Matches(siteID, revision)
                || !Ready(ParentEntity, zone, out var brain) || ParentEntity.GetPart<GuardDutyPart>() != this
                || brain.Target != null || (brain.PeekGoal() is { } current && current.IsBusy()
                    && !(current is PatrolGoal && current.Finished()))
                || WorkerCalendarPart.OtherWork(ParentEntity)
                || (owner == null ? ParentEntity.GetPart<WorkerCalendarPart>()?.Occupied == true
                    : !WorkerCalendarPart.CanStart(ParentEntity, assignment, owner)
                        || ParentEntity.GetPart<JourneyPart>() is not { Enrolled: true, PendingVisit: >= 0 } trip
                        || trip.WorkID != assignment || trip.OwnerID != owner)) return false;

            var at = zone.GetEntityCell(ParentEntity);
            if (at != area.Visit(zone, 0) || !PatrolArea.Clear(ParentEntity, zone, at)) return false;
            Assignment = assignment;
            Until = until;
            Area = area;
            Visit = 0;
            Inbound = Pause = false;
            return true;
        }

        public bool Release(string assignment)
        {
            if (!HasActiveDuty || Assignment != assignment) return false;
            Assignment = null;
            Until = 0;
            Area = null;
            Visit = 0;
            Inbound = Pause = false;
            return true;
        }

        internal void EndAtCommit(string assignment, Inventory.InventoryTransaction tx)
        {
            if (!HasActiveDuty || Assignment != assignment) return;
            int visit = Visit, until = Until;
            bool inbound = Inbound, pause = Pause;
            var area = Area;
            tx.BeforeCommit(() => Assignment == assignment && Area == area && Until == until
                && Visit == visit && Inbound == inbound && Pause == pause);
            tx.ApplyAtCommit(() => Release(assignment), () =>
            {
                Assignment = assignment;
                Area = area;
                Until = until;
                Visit = visit;
                Inbound = inbound;
                Pause = pause;
            });
        }

        internal bool CanAct(string assignment, BrainPart brain, Zone zone) => HasActiveDuty
            && WorldClock.CurrentTick < Until && Assignment == assignment && zone?.ZoneID == Area.ZoneID
            && Ready(ParentEntity, zone, out var current) && current == brain
            && ParentEntity.GetPart<GuardDutyPart>() == this
            && zone.GetEntityCell(ParentEntity).Level == WalkLevel.Ground;

        internal bool TakeIdleAction(BrainPart brain, Zone zone)
        {
            if (!CanAct(Assignment, brain, zone) || brain.HasGoal<PatrolGoal>()) return false;
            brain.PushGoal(new PatrolGoal { Assignment = Assignment });
            return true;
        }

        internal bool Step(PatrolGoal goal, Cell from, Cell to, System.Func<bool> stillChosen = null)
        {
            var zone = from.ParentZone;
            bool Current() => CanAct(goal.Assignment, goal.ParentBrain, zone)
                && goal.ParentBrain.PeekGoal() == goal && zone.GetEntityCell(ParentEntity) == from
                && PatrolArea.Linked(zone, from, to) && PatrolArea.Clear(ParentEntity, zone, to)
                && (stillChosen == null || stillChosen());
            return Current() && MovementSystem.TryMoveChecked(ParentEntity, zone, to.X - from.X, to.Y - from.Y, Current)
                && CanAct(goal.Assignment, goal.ParentBrain, zone) && zone.GetEntityCell(ParentEntity) == to;
        }

        internal void Advance(int visit)
        {
            Visit = visit;
            if (Visit != 0 && Visit != Area.Count - 1) return;
            Pause = true;
            Inbound = Visit != 0;
        }

        internal void Observe() => Pause = false;

        public void Save(SaveWriter writer)
        {
            writer.Write(2);
            writer.Write(HasActiveDuty);
            if (!HasActiveDuty) return;
            writer.WriteString(Assignment);
            Area.Save(writer);
            writer.Write(Visit);
            writer.Write(Inbound);
            writer.Write(Pause);
            writer.Write(Until);
        }

        public void Load(SaveReader reader)
        {
            int version = reader.ReadInt();
            if (version != 1 && version != 2) throw new InvalidDataException("Unknown guard duty format.");
            if (!reader.ReadBool()) { Release(Assignment); return; }
            string assignment = reader.ReadString();
            var area = PatrolArea.Load(reader);
            int visit = reader.ReadInt();
            bool inbound = reader.ReadBool(), pause = reader.ReadBool();
            int until = version == 1 ? int.MaxValue : reader.ReadInt();
            if (until < 1 || string.IsNullOrWhiteSpace(assignment) || visit < 0 || visit >= area.Count
                || (visit == 0 && inbound) || (visit > 0 && visit == area.Count - 1 && !inbound)
                || (pause && visit > 0 && visit != area.Count - 1))
                throw new InvalidDataException("Invalid guard patrol progress.");
            Assignment = assignment;
            Until = until;
            Area = area;
            Visit = visit;
            Inbound = inbound;
            Pause = pause;
        }
    }
}
