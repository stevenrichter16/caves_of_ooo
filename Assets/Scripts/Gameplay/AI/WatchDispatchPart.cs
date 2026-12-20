using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Opt in a commissioning desk to the existing world calendar.
    /// Admission commits the first review date with the opening and wage.</summary>
    public sealed class WatchDispatchPart : Part
    {
        public Entity Calendar;

        internal bool Schedule(GuardContractPart.Appointment opening, InventoryTransaction tx)
        {
            var world = Calendar;
            var ledger = ParentEntity;
            var travel = world?.GetPart<JourneySchedulePart>();
            if (world == null || world != TurnManager.World || travel == null || travel.StopNewDepartures
                || ledger?.GetPart<WatchDispatchPart>() != this || opening?.Funding == null) return false;
            string key = opening.Funding.Key;
            if (world.Parts.Exists(p => p is IWorldAppointment review && review.AppointmentID == key)) return false;
            var appointment = new WatchAppointmentPart { Ledger = ledger, Assignment = opening.ID, Key = key,
                Next = opening.Journey?.Departure ?? opening.Window.Start };
            tx.Do(() => world.AddPart(appointment), () => world.RemovePart(appointment));
            tx.BeforeCommit(() => Calendar == world && TurnManager.World == world && ledger.GetPart<WatchDispatchPart>() == this
                && world.GetPart<JourneySchedulePart>() == travel && !travel.StopNewDepartures
                && appointment.ParentEntity == world && appointment.Ledger == ledger && appointment.Key == key);
            return true;
        }
    }

    /// <summary>Review only. The ordinary journey schedule owns every move.
    /// No extra action, income or elapsed time is granted by a review.</summary>
    public sealed class WatchAppointmentPart : Part, IWorldAppointment
    {
        public Entity Ledger;
        public string Key, Assignment;
        public int Next = -1;
        string IWorldAppointment.AppointmentID => Key;
        int IWorldAppointment.Due => Next;

        void IWorldAppointment.Review(int tick)
        {
            Next = -1;
            var board = Ledger?.GetPart<GuardContractPart>();
            var opening = board?.Find(Assignment);
            var schedule = ParentEntity?.GetPart<JourneySchedulePart>();
            if (opening?.Funding == null || opening.Funding.Key != Key || opening.Proposed || schedule == null
                || ParentEntity != TurnManager.World) return;
            var worker = opening.Funding.Worker;
            if (opening.Journey == null && worker?.HasTag("Player") != true) return;
            if (opening.Journey?.Departed == false && !opening.Closed && tick <= opening.CheckInBy
                && !schedule.StopNewDepartures && !CombatSystem.IsDeathHandled(worker))
            {
                var tx = new InventoryTransaction();
                try
                {
                    if (board.TryDepart(Assignment, worker, tx) && schedule.TryEnroll(worker, tx)) tx.Commit();
                }
                finally { if (!tx.IsCommitted) tx.Rollback(); }
            }
            var world = WorldLocationContext.For(Ledger.SpatialZone);
            if (opening.Journey == null)
                board.ObserveLocal(Ledger.SpatialZone);
            else if (world != null && world.CachedZones.TryGetValue(board.Area.ZoneID, out var post))
                board.ObserveLocal(post);
            if (opening.Closed && !opening.Funding.Closed)
            {
                var tx = new InventoryTransaction();
                try { if (board.TrySettle(Assignment, tx)) tx.Commit(); }
                finally { if (!tx.IsCommitted) tx.Rollback(); }
            }
            if (!opening.Funding.Closed && tick < int.MaxValue)
                Next = tick < opening.Window.Start && opening.Journey?.Departed == true ? opening.Window.Start : tick + 1;
        }
    }

    /// <summary>One authorized review before the next departure. It cannot
    /// spend a missed day, widen the agreed terms or substitute a signer.</summary>
    public sealed class WatchRenewalReviewPart : Part, IWorldAppointment
    {
        public Entity Sponsor, Desk;
        public string GrantID;
        public int Next = -1;
        string IWorldAppointment.AppointmentID => "renew|" + GrantID;
        int IWorldAppointment.Due => Next;

        internal static bool Schedule(WatchDispatchPart dispatcher, WatchRenewalPart standing, InventoryTransaction tx)
        {
            var world = dispatcher.Calendar;
            if (world == null || world != TurnManager.World || !standing.Active || standing.Next <= standing.Lead) return false;
            var review = new WatchRenewalReviewPart { Desk = standing.Desk, Sponsor = standing.ParentEntity,
                GrantID = standing.GrantID, Next = standing.Next - standing.Lead - 1 };
            tx.Do(() => world.AddPart(review), () => world.RemovePart(review));
            tx.BeforeCommit(() => review.ParentEntity == world && review.Sponsor == standing.ParentEntity
                && review.Desk == standing.Desk && standing.Active && dispatcher.Calendar == world);
            return true;
        }

        void IWorldAppointment.Review(int tick)
        {
            Next = -1;
            if (ParentEntity != TurnManager.World || Desk?.GetPart<WatchDeskPart>() is not { } desk
                || Desk.GetPart<WatchDispatchPart>()?.Calendar != ParentEntity || Sponsor == null) return;
            WatchRenewalPart order = null;
            foreach (var part in Sponsor.Parts)
                if (part is WatchRenewalPart candidate && candidate.GrantID == GrantID && candidate.Desk == Desk)
                {
                    if (order != null) return;
                    order = candidate;
                }
            if (order?.Active != true || tick > order.Next - order.Lead) return;
            var terms = desk.Propose(Sponsor, order.Partner != null, false, order);
            if (terms == null) return;
            var tx = new InventoryTransaction();
            try
            {
                if (!desk.Sign(terms, Sponsor, tx)) return;
                tx.Commit();
                if (order.Active && order.Next - order.Lead - 1 > tick) Next = order.Next - order.Lead - 1;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }

    public sealed partial class WatchVisitPart : IJourneyCompletion, IJourneyReaction
    {
        public string ObservedThreat, ObservedBeneficiary;
        public int ObservedAt = -1, ObservedX, ObservedY, Attempts;
        public bool Unresolved;
        public string AttackerID, ReportID;
        public int AttackedAt = -1;
        public string Aiding;
        public int LastResponse = -1;

        internal bool DirectAggression(GuardDutyPart duty, Entity threat)
            => duty != null && duty.Assignment == Assignment && threat != null && threat.ID == AttackerID
                && AttackedAt >= 0 && WorldClock.CurrentTick < duty.Until
                && FactionManager.IsHostile(threat, ParentEntity) && !UnderTheClothEffect.Stands(ParentEntity, threat);

        // Remember a personally witnessed attack attempt, including a blocked
        // blow. Do not change anyone's faction, personal enemies or orders.
        void WitnessAttack(Entity attacker)
        {
            var worker = ParentEntity;
            var zone = worker?.SpatialZone;
            if (attacker?.SpatialZone != zone || zone == null || string.IsNullOrWhiteSpace(attacker.ID)
                || worker.GetPart<GuardDutyPart>() is not { } duty || worker.GetPart<BrainPart>() is not { } brain
                || !duty.CanAct(Assignment, brain, zone) || !FactionManager.IsHostile(attacker, worker)
                || !GuardResponsePolicy.Visible(worker, attacker, zone, brain.SightRadius, out _)) return;
            AttackerID = attacker.ID;
            AttackedAt = WorldClock.CurrentTick;
        }

        // Bounded contact only. No report, remembered target or ally's
        // accusation authorizes the next strike. An unsupported encounter
        // costs a coverage interval and cannot silently remove a threat.
        internal bool Observe(GuardDutyPart duty, Zone zone, out Entity threat)
        {
            threat = null;
            if (Ledger?.GetPart<WatchDispatchPart>() == null) return true;
            var worker = duty.ParentEntity;
            if (worker != ParentEntity || duty.Assignment != Assignment || !JourneyEnvironment.Supports(worker))
            {
                Unresolved = true;
                return false;
            }
            threat = GuardResponsePolicy.Nearest(duty, zone, out var at);
            if (threat != null)
            {
                ObservedThreat = threat.ID;
                ObservedAt = WorldClock.CurrentTick;
                ObservedX = at.X;
                ObservedY = at.Y;
                ObservedBeneficiary = GuardResponsePolicy.AtRisk(duty, threat, zone);
            }
            var target = worker.GetPart<BrainPart>()?.Target;
            Unresolved = threat != null && !TravelerEncounter.AdjacentThreat(worker, threat)
                || target != null && target != threat && !CombatSystem.IsDeathHandled(target);
            return !Unresolved;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "TakeDamage" && e.GetParameter<Entity>("Target") == ParentEntity
                && e.GetParameter<Damage>("Damage") is { Amount: > 0 })
                WitnessAttack(e.GetParameter<Entity>("Source"));
            if ((e.ID == "EndTurn" || e.ID == "Died") && Ledger?.GetPart<WatchDispatchPart>()?.Calendar == TurnManager.World
                && TurnManager.World != null && Ledger.GetPart<GuardContractPart>() is { } board)
                board.ObserveLocal(ParentEntity?.SpatialZone);
            return true;
        }

        bool IJourneyReaction.TryReact(Entity worker, OverworldZoneManager map, TurnManager turns)
        {
            if (worker != ParentEntity || Ledger?.GetPart<WatchDispatchPart>()?.Calendar != TurnManager.World
                || TurnManager.World == null || Ledger.GetPart<GuardContractPart>()?.Find(Assignment) is not { Closed: false } a
                || a.Funding?.Worker != worker || worker.GetPart<JourneyPart>() is not { } trip
                || trip.PendingVisit != a.Journey.Checkpoint || trip.WorkID != Assignment || trip.OwnerID != Ledger.ID
                || worker.GetPart<GuardDutyPart>() is not { } duty || duty.Assignment != Assignment) return false;
            var zone = worker.SpatialZone;
            var brain = worker.GetPart<BrainPart>();
            Aiding = null;
            if (!GuardCoverageRules.Serving(duty, zone) || !turns.OwnsJourneyAction(map, worker, zone))
                return true;
            bool authorized = Observe(duty, zone, out var threat);
            if (threat != null && worker.HasPart<WayReportsPart>() && WayReportsPart.TryObserve(worker,
                new TravelPoint(zone.ZoneID, ObservedX, ObservedY), WayFinding.Seen, threat, out var fact)) ReportID = fact.ID;
            if (!authorized) return true;
            if (threat != null)
            {
                if (GuardResponsePolicy.CanIntervene(duty, threat, zone, out _)
                    && TravelerEncounter.TryStrike(worker, threat, map, turns))
                {
                    Attempts++;
                    LastResponse = turns.TickCount;
                }
                return true;
            }
            if (TryAnswerCall(duty, zone)) return true;
            var patrol = new PatrolGoal { Assignment = Assignment };
            brain.PushGoal(patrol);
            try { patrol.TakeAction(); }
            finally { brain.RemoveGoal(patrol); }
            return true;
        }

        bool TryAnswerCall(GuardDutyPart duty, Zone zone)
        {
            var guard = duty.ParentEntity;
            var brain = guard.GetPart<BrainPart>();
            Entity selected = null;
            foreach (var person in zone.GetReadOnlyEntitiesWithPart<WatchAidRequestPart>())
            {
                if (person.GetPart<WatchAidRequestPart>() is not { Requested: true, Answered: false }
                    || !GuardResponsePolicy.Visible(guard, person, zone, brain.SightRadius, out var location)
                    || FactionManager.IsHostile(guard, person) || FactionManager.IsHostile(person, guard)
                    || person.GetStat("Hitpoints") is not { } hp || hp.Value <= 0 || hp.Value >= hp.Max
                    || SpatialQuery.Distance(zone, person, guard) != 1 || !duty.Area.Contains(location)
                    || selected != null && string.CompareOrdinal(person.ID, selected.ID) >= 0) continue;
                selected = person;
            }
            if (selected == null) return false;
            var cell = zone.GetEntityCell(selected);
            if (!WayReportsPart.TryObserve(guard, new TravelPoint(zone.ZoneID, cell.X, cell.Y), WayFinding.Seen,
                selected, out var report)) return false;
            var call = selected.GetPart<WatchAidRequestPart>();
            call.Answered = true;
            call.ReportID = report.ID;
            call.WitnessID = guard.ID;
            Aiding = selected.ID;
            LastResponse = WorldClock.CurrentTick;
            guard.GetPart<TravelMemoryPart>()?.Remember(TravelAct.AnsweredCall, report.ID, selected.ID, report.At);
            return true;
        }

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule)
        {
            var worker = ParentEntity;
            var board = Ledger?.GetPart<GuardContractPart>();
            if (schedule == null || !schedule.Workers.Contains(worker) || board == null) return false;
            var tx = new InventoryTransaction();
            try
            {
                if (!board.TryReleaseReturned(Assignment, worker, tx)) return false;
                schedule.Withdraw(worker, tx);
                tx.Commit();
                return true;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }

    /// <summary>Explicit request for a local witness to stop and record a
    /// casualty. Does not spend medicine or authorize treatment.</summary>
    public sealed class WatchAidRequestPart : Part
    {
        public bool Requested, Answered;
        public string ReportID, WitnessID;
    }
}
