using System;

namespace CavesOfOoo.Core
{
    /// <summary>The first local encounter uses the existing Stump clutch, once per snake and box.</summary>
    internal static class FieldSiteEncounters
    {
        internal const int ApproachActions = 6;
        private const string StumpBasin = "Overworld.2.5.0";

        internal static bool TryIdle(Entity actor, Zone zone)
        {
            if (actor?.BlueprintName != "SariSnake") return false;
            // Existing parts also record that the actor has already been admitted.
            if (actor.GetPart<FieldSiteAttackerPart>() is { } prior) return prior.TryIdle(zone);
            if (!MatchesRoster(actor, zone) || !FieldSiteAttackerPart.ScheduledIdle(actor, zone)) return false;

            FieldSitePart selected = null;
            int fewestSteps = ApproachActions + 1;
            int sight = actor.GetPart<BrainPart>().SightRadius;
            foreach (var box in zone.GetReadOnlyEntitiesWithPart<FieldSitePart>())
            {
                var site = box.GetPart<FieldSitePart>();
                if (site.Attempted || site.Attacker != null || !string.IsNullOrEmpty(site.AttackerID)
                    || !site.Current(zone) || SpatialQuery.Distance(zone, actor, box) > sight
                    || !FieldSiteAssignments.HasFittedFrame(site, zone)
                    || !FieldSiteAttackerPart.HasContactSight(actor, box, zone) || !site.HasStock()
                    || site.SiteOwner?.HasTag("Player") != true || CombatSystem.IsDeathHandled(site.SiteOwner)
                    || !FactionManager.IsHostile(actor, site.SiteOwner)) continue;

                var path = ContactPath(zone, actor, box);
                if (!path.Usable || path.Steps.Count > ApproachActions || path.Steps.Count > fewestSteps
                    || path.Steps.Count == fewestSteps && StringComparer.Ordinal.Compare(box.ID, selected?.ParentEntity?.ID) >= 0)
                    continue;
                selected = site;
                fewestSteps = path.Steps.Count;
            }

            if (selected == null) return false;
            var target = selected.ParentEntity;
            actor.AddPart(new FieldSiteAttackerPart { Site = target, Natural = true, RemainingApproachActions = ApproachActions });
            selected.AttackerID = actor.ID;
            selected.Attacker = actor;
            if (zone.GetEntityCell(actor)?.IsVisible == true && zone.GetEntityCell(target)?.IsVisible == true)
                MessageLog.Add("A sari-snake turns toward the stocked camp box.");
            return true;
        }

        internal static FindPath ContactPath(Zone zone, Entity actor, Entity target)
            => FindPath.ToContact(zone, actor, target, maxNodes: 128, avoidHazards: true,
                canContact: cell => !PlacementCheck.Hazard(zone, cell));

        internal static bool MatchesRoster(Entity actor, Zone zone) => zone?.ZoneID == StumpBasin
            && actor.ID is "urqu:-1:s0" or "urqu:-1:s1" or "urqu:-1:s2";
    }
}
