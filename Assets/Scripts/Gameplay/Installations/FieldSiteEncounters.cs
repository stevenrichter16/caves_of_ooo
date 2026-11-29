using System;
using System.Linq;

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

    /// <summary>One local disturbance and a short-range response from a native mire resident.</summary>
    internal static class MireFieldSites
    {
        private const string SourceHabitat = "MireSourceHabitat", DrawTick = "MireDrawTick";
        private const string ResidentOrigin = "MireResidentOrigin";
        private const string Roster = "MireHabitatRoster:", Residents = "MireResident:";
        private const string Spent = "MireResidentSpent:", Claims = "MireHabitatClaim:";

        private static Entity World => TurnManager.World is Entity owner && owner.HasTag("WorldEntity") ? owner : null;

        internal static void MarkNativeSource(Zone zone, Entity source)
        {
            if (source?.BlueprintName == "MirePool" && zone.GetEntityCell(source) is Cell cell)
                source.Properties[SourceHabitat] = OriginAt(zone, cell.X, cell.Y);
        }

        internal static void RecordResident(Zone zone, Entity actor, int x, int y)
        {
            if (actor?.BlueprintName == "MawToad") actor.Properties[ResidentOrigin] = OriginAt(zone, x, y);
        }

        internal static void SealRoster(Zone zone)
        {
            if (!zone.GeneratedMireHabitat || World is not Entity world) return;
            string key = Roster + zone.ZoneID;
            if (world.Properties.ContainsKey(key)) return;
            foreach (var actor in zone.GetReadOnlyEntitiesWithPart<BrainPart>())
            {
                if (actor.BlueprintName != "MawToad" || zone.GetEntityCell(actor) is not Cell cell) continue;
                string origin = OriginAt(zone, cell.X, cell.Y);
                if (actor.GetProperty(ResidentOrigin) == origin) world.Properties[Residents + origin] = actor.ID;
            }
            world.Properties[key] = "sealed";
        }

        private static string OriginAt(Zone zone, int x, int y) => $"{zone.ZoneID}/{x}/{y}";

        private static bool NativeSource(Entity source, Zone zone) => source != null
            && zone?.GetEntityCell(source) is Cell cell && source.GetProperty(SourceHabitat) == OriginAt(zone, cell.X, cell.Y)
            && PlacementCheck.IsPumpIntakeSource(zone, cell, source);

        internal static Entity FindSource(Entity intake, Zone zone)
        {
            var bank = zone?.GetEntityCell(intake);
            if (PlacementCheck.Hazard(zone, bank, intake)) return null;
            var owner = PlacementCheck.FindPumpIntakeSource(zone, bank);
            return NativeSource(owner, zone) ? owner : null;
        }

        internal static bool BoundSource(FieldSitePart site, Zone zone)
        {
            if (!NativeSource(site.MireSource, zone)) return false;
            var bank = zone.GetEntityCell(site.ParentEntity);
            var bed = zone.GetEntityCell(site.MireSource);
            return !PlacementCheck.Hazard(zone, bank, site.ParentEntity)
                && Math.Abs(bank.X - bed.X) + Math.Abs(bank.Y - bed.Y) == 1;
        }

        internal static void RecordDraw(Entity source, Zone zone)
        {
            if (TurnManager.Active == null || !NativeSource(source, zone)) return;
            int now = WorldClock.CurrentTick;
            int last = source.GetIntProperty(DrawTick, -1);
            if (!Within(now, last, WorldClock.BandLengthTicks)) source.IntProperties[DrawTick] = now;
        }

        private static bool Within(int now, int then, int ticks) => then >= 0 && now >= then && (long)now - then < ticks;

        internal static int ActiveDraw(Entity source) => source != null
            && Within(WorldClock.CurrentTick, source.GetIntProperty(DrawTick, -1), WorldClock.BandLengthTicks)
            ? source.GetIntProperty(DrawTick, -1) : -1;

        private static string CurrentResident(Entity actor, Zone zone)
        {
            if (!FieldSiteAttackerPart.ScheduledIdle(actor, zone, "MawToad")
                || actor.GetPart<BrainPart>() is not { Staying: true, HasStartingCell: true } brain) return null;
            var cell = zone.GetEntityCell(actor);
            if (cell.X != brain.StartingCellX || cell.Y != brain.StartingCellY || PlacementCheck.Hazard(zone, cell))
                return null;
            string origin = OriginAt(zone, cell.X, cell.Y);
            return actor.GetProperty(ResidentOrigin) == origin && World?.GetProperty(Residents + origin) == actor.ID
                ? origin : null;
        }

        internal static bool TryIdle(Entity actor, Zone zone)
        {
            if (actor?.BlueprintName != "MawToad") return false;
            if (actor.GetPart<FieldSiteAttackerPart>() is { } prior) return prior.TryIdle(zone);
            string origin = CurrentResident(actor, zone);
            if (origin == null || World is not Entity world || world.GetIntProperty(Spent + origin) != 0) return false;
            int now = WorldClock.CurrentTick;
            string claim = Claims + zone.ZoneID;
            int lastClaim = world.GetIntProperty(claim, -1);
            if (lastClaim >= 0 && (now < lastClaim || Within(now, lastClaim, WorldClock.DayLengthTicks))) return false;

            FieldSitePart selected = null;
            int draw = -1;
            foreach (var target in zone.GetReadOnlyEntitiesWithPart<FieldSitePart>())
            {
                var site = target.GetPart<FieldSitePart>();
                if (site.MireSource == null || site.Attempted || site.Attacker != null || !string.IsNullOrEmpty(site.AttackerID)
                    || !CanContact(actor, site, zone)) continue;
                int candidateDraw = ActiveDraw(site.MireSource);
                if (candidateDraw < 0 || selected != null
                    && StringComparer.Ordinal.Compare(target.ID, selected.ParentEntity.ID) >= 0) continue;
                selected = site;
                draw = candidateDraw;
            }
            if (selected == null) return false;

            var brace = selected.ParentEntity;
            actor.AddPart(new FieldSiteAttackerPart { Site = brace, Natural = true, MireDrawTick = draw });
            selected.AttackerID = actor.ID;
            selected.Attacker = actor;
            world.IntProperties[claim] = now;
            world.IntProperties[Spent + origin] = 1;
            if (zone.GetEntityCell(actor)?.IsVisible == true && zone.GetEntityCell(brace)?.IsVisible == true)
                MessageLog.Add("A maw-toad turns toward the braced intake.");
            return true;
        }

        internal static bool Available(FieldSiteAttackerPart incident, FieldSitePart site, Zone zone)
        {
            var actor = incident.ParentEntity;
            return CurrentResident(actor, zone) != null && ActiveDraw(site.MireSource) >= 0
                && ActiveDraw(site.MireSource) == incident.MireDrawTick && CanContact(actor, site, zone);
        }

        private static bool CanContact(Entity actor, FieldSitePart site, Zone zone)
        {
            var brace = site.ParentEntity;
            return SpatialQuery.Distance(zone, actor, brace) == DestructionSystem.StrikeReach
                && FieldSiteAttackerPart.HasContactSight(actor, brace, zone)
                && Bite(actor) != null
                && site.Current(zone) && FieldSiteAssignments.HasFittedFrame(site, zone)
                && site.SiteOwner?.HasTag("Player") == true && !CombatSystem.IsDeathHandled(site.SiteOwner)
                && FactionManager.IsHostile(actor, site.SiteOwner);
        }

        internal static MeleeWeaponPart Bite(Entity actor) => actor.GetPart<Body>()?.GetParts()
            .Where(part => part.Type == "Hand" && part.FirstSlotForDefaultBehavior
                && part._Equipped == null && part.DefaultBehaviorBlueprint == "DefaultBite"
                && part._DefaultBehavior?.HasTag("Natural") == true)
            .Select(part => part._DefaultBehavior.GetPart<MeleeWeaponPart>()).FirstOrDefault(weapon => weapon != null);
    }
}
