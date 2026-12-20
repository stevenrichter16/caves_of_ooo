using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Optional local restrictions can be on a traveler or a
    /// physical gate. They can deny a step, never declare a blocked step safe.</summary>
    internal interface ITravelPassage
    {
        bool Allows(Entity traveler, TravelPoint from, TravelPoint to, Zone destination);
    }

    internal static class TravelPassage
    {
        internal static bool Individual(Entity actor, TravelPoint from, TravelPoint to, Zone destination)
        {
            if (actor == null || destination?.ZoneID != to.ZoneID
                || destination.GetCell(to.X, to.Y, to.Level) is not { } cell) return false;
            foreach (var part in actor.Parts)
                if (part is ITravelPassage restriction && !restriction.Allows(actor, from, to, destination)) return false;
            foreach (var owner in cell.Objects)
                if (owner != actor && !owner.HasTag("Creature"))
                    foreach (var part in owner.Parts)
                        if (part is ITravelPassage gate && !gate.Allows(actor, from, to, destination)) return false;
            return true;
        }

        internal static bool Regroup(Entity actor, TravelPoint from, TravelPoint to, OverworldZoneManager map)
            => actor.GetPart<TravelMemberPart>()?.MayProceed(from, to, map) != false;
    }

    /// <summary>A shared destination and a decision to wait at a seam.
    /// Jobs, cargo, movement, oaths and grants belong to the individuals.
    /// The coordinator cannot order another person to move or pay.</summary>
    public sealed class TravelPartyPart : Part
    {
        public Entity Leader;
        public string PartyID, Destination;
        public int WaitUntil;
        public List<Entity> Members = new List<Entity>();
        bool closing;

        internal static bool TryForm(Entity issuer, string partyID, Entity leader, string destination,
            int waitUntil, IReadOnlyList<Entity> members, InventoryTransaction tx)
        {
            if (issuer == null || issuer.HasPart<TravelPartyPart>() || string.IsNullOrWhiteSpace(partyID)
                || !TravelGround.ValidZone(destination) || leader?.SpatialZone == null || tx == null
                || members == null || members.Count < 2 || members.Count > 16 || waitUntil < 0) return false;
            var plan = new TravelPartyPart { PartyID = partyID, Leader = leader, Destination = destination, WaitUntil = waitUntil };
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var actor in members)
            {
                if (actor?.SpatialZone != leader.SpatialZone || actor.HasTag("Player") || CombatSystem.IsDeathHandled(actor)
                    || !ids.Add(actor.ID) || actor.HasPart<TravelMemberPart>()
                    || actor.GetPart<JourneyPart>() is not { Enrolled: true } trip
                    || !Reaches(trip, destination)) return false;
                plan.Members.Add(actor);
            }
            if (!plan.Members.Contains(leader)) return false;
            var zone = leader.SpatialZone;
            tx.Do(() => issuer.AddPart(plan), () => issuer.RemovePart(plan));
            foreach (var actor in plan.Members)
            {
                if (!tx.TryClaim(actor, leader, "TravelTogether")) return false;
                var trip = actor.GetPart<JourneyPart>();
                var link = new TravelMemberPart { Agreement = issuer, PartyID = partyID,
                    WorkID = trip.WorkID, OwnerID = trip.OwnerID };
                tx.Do(() => actor.AddPart(link), () => actor.RemovePart(link));
                tx.BeforeCommit(() => actor.GetPart<TravelMemberPart>() == link && actor.SpatialZone == zone
                    && !CombatSystem.IsDeathHandled(actor) && actor.GetPart<JourneyPart>() == trip && link.Party == plan);
            }
            foreach (var actor in plan.Members)
            {
                var consent = GameEvent.New("BeforeTravelTogether");
                consent.SetParameter("Leader", (object)leader);
                consent.SetParameter("Party", partyID);
                if (!actor.FireEventAndRelease(consent)) return false;
            }
            tx.BeforeCommit(() => issuer.GetPart<TravelPartyPart>() == plan && plan.Leader == leader
                && plan.WaitUntil == waitUntil && plan.Members.Count == ids.Count && plan.Destination == destination);
            return true;
        }

        static bool Reaches(JourneyPart trip, string destination)
        {
            var steps = trip.Steps;
            for (int i = trip.Cursor; i < steps.Count; i++) if (steps[i].ZoneID == destination) return true;
            return false;
        }

        internal bool Disband(InventoryTransaction tx)
        {
            var owner = ParentEntity;
            if (tx == null || closing || owner?.GetPart<TravelPartyPart>() != this || !tx.TryClaim(owner, owner, "Disband")) return false;
            tx.Do(() => closing = true, () => closing = false);
            foreach (var actor in Members)
            {
                if (actor?.GetPart<TravelMemberPart>() is not { } link || link.Agreement != owner || link.PartyID != PartyID)
                    continue;
                tx.ApplyAtCommit(() => actor.RemovePart(link), () => actor.AddPart(link));
            }
            tx.ApplyAtCommit(() => owner.RemovePart(this), () => owner.AddPart(this));
            return true;
        }
    }

    public sealed class TravelMemberPart : Part
    {
        public Entity Agreement;
        public string PartyID, WorkID, OwnerID;
        internal TravelPartyPart Party => Agreement?.GetPart<TravelPartyPart>() is { } plan && plan.PartyID == PartyID
            && plan.Members.Contains(ParentEntity) && ParentEntity.GetPart<JourneyPart>() is { } trip
            && trip.WorkID == WorkID && trip.OwnerID == OwnerID ? plan : null;

        internal void Release(InventoryTransaction tx)
        {
            var actor = ParentEntity;
            tx.ApplyAtCommit(() => actor.RemovePart(this), () => actor.AddPart(this));
        }

        // Compare permissions at each member's own next crossing only.
        // No remote position is published and the query never moves anyone.
        internal bool MayProceed(TravelPoint from, TravelPoint to, OverworldZoneManager map)
        {
            if (from.ZoneID == to.ZoneID || Party is not { } plan || WorldClock.CurrentTick >= plan.WaitUntil) return true;
            if (plan.Leader == null || !plan.Members.Contains(plan.Leader) || !map.CachedZones.TryGetValue(to.ZoneID, out var zone))
                return false;
            foreach (var other in plan.Members)
            {
                if (other == ParentEntity) continue;
                if (other?.SpatialZone == zone) continue;
                if (other?.SpatialZone != ParentEntity.SpatialZone || other.GetPart<TravelMemberPart>()?.Party != plan
                    || CombatSystem.IsDeathHandled(other) || other.GetPart<JourneyPart>() is not { Enrolled: true } trip)
                    return false;
                bool shared = false;
                var steps = trip.Steps;
                for (int i = trip.Cursor + 1; i < steps.Count; i++)
                    if (steps[i].ZoneID != from.ZoneID)
                    {
                        shared = steps[i].ZoneID == to.ZoneID
                            && TravelPassage.Individual(other, steps[i - 1], steps[i], zone);
                        break;
                    }
                if (!shared) return false;
            }
            return true;
        }
    }
}
