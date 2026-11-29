using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Player assignment of one placed response to one camp box.</summary>
    internal static class FieldSiteAssignments
    {
        internal const string GuardBlueprint = "CampGuard";
        private const string Assign = "AssignFieldGuard|", Release = "ReleaseFieldGuard|";

        internal static bool IsCommand(string command) => command != null
            && (command.StartsWith(Assign, StringComparison.Ordinal) || command.StartsWith(Release, StringComparison.Ordinal));

        internal static void AddActions(Entity actor, Entity box, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !CanUse(actor, box, zone)) return;
            var site = box.GetPart<FieldSitePart>();
            if (!CanBind(site, actor))
            {
                if (PlayerAssignment(site) is { } assigned && site.SiteOwner == actor)
                    actions.AddActionWithHint("ReleaseFieldGuard", "release camp guard frame", Quote(Release, actor, box, assigned.ParentEntity, zone),
                        "Remove the assignment. The frame stays in place.", '\0', 3, time: ActionTime.OneAction);
                return;
            }

            var center = zone.GetEntityCell(box);
            foreach (var item in zone.GetReadOnlyEntitiesWithPart<FieldSiteDefensePart>())
            {
                var response = item.GetPart<FieldSiteDefensePart>();
                if (response?.Site != null || !Candidate(response, box, zone)) continue;
                var at = zone.GetEntityCell(item);
                string bearing = Direction(at.X - center.X, "west", "east") +
                    (at.X != center.X && at.Y != center.Y ? ", " : "") + Direction(at.Y - center.Y, "north", "south");
                actions.AddActionWithHint("AssignFieldGuard", "assign camp guard frame · " + bearing, Quote(Assign, actor, box, item, zone),
                    "Assign this frame and preview the possible ground approaches. One action.", '\0', 3, time: ActionTime.OneAction);
            }
        }

        internal static bool TryAct(Entity actor, Entity box, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || !CanUse(actor, box, zone)) return false;
            var site = box.GetPart<FieldSitePart>();
            if (command.StartsWith(Release, StringComparison.Ordinal))
            {
                if (PlayerAssignment(site) is not { } assigned || site.SiteOwner != actor
                    || command != Quote(Release, actor, box, assigned.ParentEntity, zone)
                    || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(box, actor, command)
                    || !TryDetach(box, actor, command, tx)) return false;
                var released = assigned.ParentEntity;
                tx.BeforeCommit(() => CanUse(actor, box, zone) && assigned.ParentEntity == released
                    && assigned.Site == null && site.Defense == null
                    && command == Quote(Release, actor, box, released, zone));
                tx.AfterCommit(() => MessageLog.Add("You release the camp guard frame from this box."));
                return true;
            }

            if (!CanBind(site, actor)) return false;
            string[] parts = command.Split('|');
            if (parts.Length != 10) return false;
            var guard = WorldResourceActions.ExactGround(zone, parts[4]);
            var response = guard?.GetPart<FieldSiteDefensePart>();
            if (response?.Site != null || !Candidate(response, box, zone) || command != Quote(Assign, actor, box, guard, zone)
                || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(box, actor, command) || !tx.TryClaim(guard, actor, command)) return false;

            var anchor = zone.GetEntityCell(box).Objects.Find(item => item.HasTag("Terrain"));
            if (anchor == null || anchor.SpatialZone != zone || zone.GetEntityCell(anchor) != zone.GetEntityCell(box)) return false;
            var binding = site ?? new FieldSitePart { SiteOwner = actor };
            var priorAnchor = binding.GroundAnchor;
            string priorInstallation = binding.InstallationID;
            int priorTick = binding.SetTick;
            int previousSerial = response.AssignmentSerial;
            int assignmentSerial = unchecked(previousSerial + 1);
            tx.Do(null, () =>
            {
                if (response.Site == box) response.Site = null;
                if (response.AssignmentSerial == assignmentSerial) response.AssignmentSerial = previousSerial;
                if (box.GetPart<FieldSitePart>() != binding) return;
                if (site == null) box.RemovePart(binding);
                else
                {
                    binding.Defense = null;
                    binding.GroundAnchor = priorAnchor;
                    binding.InstallationID = priorInstallation;
                    binding.SetTick = priorTick;
                }
            });
            binding.GroundAnchor = anchor;
            binding.Defense = guard;
            binding.InstallationID = box.GetPart<InstallationMarkerPart>().InstallationId;
            binding.SetTick = box.GetPart<PackableFixturePart>().SetTick;
            if (site == null) box.AddPart(binding);
            response.Site = box;
            response.AssignmentSerial = assignmentSerial;
            tx.BeforeCommit(() => binding.Current(zone) && CanUse(actor, box, zone)
                && PlayerAssignment(binding) == response && Candidate(response, box, zone)
                && response.AssignmentSerial == assignmentSerial && command == Quote(Assign, actor, box, guard, zone, previousSerial));
            tx.AfterCommit(() => MessageLog.Add("You assign the camp guard frame. Examine the box to see its coverage."));
            return true;
        }

        // Used by release, the fixture transaction, and terminal destruction.
        // Only player-authored pairs participate; older encounter fixtures retain their own rules.
        internal static bool TryDetach(Entity fixture, Entity actor = null, string command = null, InventoryTransaction tx = null)
        {
            if (fixture == null) return true;
            var site = fixture.GetPart<FieldSitePart>() ?? fixture.GetPart<FieldSiteDefensePart>()?.Site?.GetPart<FieldSitePart>();
            var response = PlayerAssignment(site);
            if (response == null || fixture != site.ParentEntity && fixture != response.ParentEntity) return true;
            var box = site.ParentEntity;
            var guard = response.ParentEntity;
            if (tx != null && (!tx.TryClaim(box, actor, command) || !tx.TryClaim(guard, actor, command))) return false;

            var zone = box.SpatialZone;
            var boxCell = zone?.GetEntityCell(box);
            var guardCell = zone?.GetEntityCell(guard);
            string boxPlacement = Placement(box), guardPlacement = Placement(guard);
            var attacker = site.Attacker;
            var encounter = attacker?.GetPart<FieldSiteAttackerPart>();
            bool exactEncounter = encounter != null && encounter.Site == box && site.AttackerID == attacker.ID;
            tx?.Do(null, () =>
            {
                var current = box.GetPart<FieldSitePart>();
                if (!FieldSitePart.StandingBox(box, zone) || !response.Standing(zone)
                    || zone.GetEntityCell(box) != boxCell || zone.GetEntityCell(guard) != guardCell
                    || site.GroundAnchor?.SpatialZone != zone || zone.GetEntityCell(site.GroundAnchor) != boxCell
                    || Placement(box) != boxPlacement || Placement(guard) != guardPlacement
                    || current != null && current != site || response.Site != null) return;
                site.Defense = guard;
                if (current == null) box.AddPart(site);
                response.Site = box;
                if (exactEncounter && encounter.Site == null && attacker.GetPart<FieldSiteAttackerPart>() == encounter
                    && WorldResourceActions.ActorCurrent(attacker, zone) && !site.Attempted && site.Attacker == null)
                {
                    encounter.Site = box;
                    site.Attacker = attacker;
                }
            });
            response.Site = null;
            site.Defense = null;
            if (exactEncounter) encounter.Stop();
            site.Attacker = null;
            // Preserve history when the physical box is reinstalled or given a different frame.
            if (!site.Attempted && string.IsNullOrEmpty(site.AttackerID)) box.RemovePart(site);
            return true;
        }

        private static bool CanBind(FieldSitePart site, Entity actor) => site == null
            || site.SiteOwner == actor && site.Defense == null && site.Attacker == null;

        internal static FieldSiteDefensePart PlayerAssignment(FieldSitePart site)
            => site?.Defense?.GetPart<FieldSiteDefensePart>() is { Authored: true } response
                && site.ParentEntity != null && response.ParentEntity == site.Defense && response.Site == site.ParentEntity ? response : null;

        internal static bool HasFittedFrame(FieldSitePart site, Zone zone)
            => FittedFrame(PlayerAssignment(site), site.ParentEntity, zone);

        private static bool CanUse(Entity actor, Entity box, Zone zone) => actor?.HasTag("Player") == true
            && !string.IsNullOrEmpty(actor.ID)
            && WorldResourceActions.Nearby(actor, box, zone) && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && FieldSitePart.StandingBox(box, zone) && zone.GetEntityCell(box).IsVisible;

        private static bool Candidate(FieldSiteDefensePart response, Entity box, Zone zone)
            => FittedFrame(response, box, zone) && response.Ready(zone) && zone.GetEntityCell(response.ParentEntity).IsVisible;

        private static bool FittedFrame(FieldSiteDefensePart response, Entity box, Zone zone)
            => response is { Authored: true, Strength: FieldSiteCoverage.RequiredStrength, ParentEntity: not null }
                && response.ParentEntity.BlueprintName == GuardBlueprint
                && response.ParentEntity.GetPart<PackableFixturePart>() is { Kind: CampKinds.Guard, SetTick: >= 0 }
                && response.Standing(zone)
                && SpatialQuery.Distance(zone, box, response.ParentEntity) is >= 1 and <= 2;

        private static string Quote(string prefix, Entity actor, Entity box, Entity guard, Zone zone, int? assignmentSerial = null)
            => $"{prefix}{Uri.EscapeDataString(zone.ZoneID ?? "")}|{PreparationActions.Escaped(actor)}|{PreparationActions.Escaped(box)}|{PreparationActions.Escaped(guard)}|"
                + $"{Position(zone.GetEntityCell(actor))}|{Position(zone.GetEntityCell(box))}|{Position(zone.GetEntityCell(guard))}|"
                + $"{Placement(box)}|{Placement(guard)},{assignmentSerial ?? guard.GetPart<FieldSiteDefensePart>()?.AssignmentSerial}";

        private static string Placement(Entity fixture)
        {
            var kit = fixture.GetPart<PackableFixturePart>();
            return kit == null ? "-" : $"{kit.SetTick},{kit.PlacementSerial},{Uri.EscapeDataString(fixture.GetPart<InstallationMarkerPart>()?.InstallationId ?? "")}";
        }

        private static string Position(Cell cell) => cell == null ? "-" : $"{cell.X},{cell.Y}";
        private static string Direction(int delta, string negative, string positive)
            => delta == 0 ? "" : $"{Math.Abs(delta)} {(delta < 0 ? negative : positive)}";
    }
}
