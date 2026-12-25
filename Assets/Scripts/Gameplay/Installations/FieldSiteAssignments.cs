using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Player assignment of one placed response to one installed target.</summary>
    internal static class FieldSiteAssignments
    {
        internal const string GuardBlueprint = "CampGuard";
        internal const int MaximumFrameOffset = 2;
        private const string Assign = "AssignFieldGuard|", Release = "ReleaseFieldGuard|", Swap = "SwapFieldGuard|";

        internal static bool IsCommand(string command) => command != null
            && (command.StartsWith(Assign, StringComparison.Ordinal) || command.StartsWith(Release, StringComparison.Ordinal)
                || command.StartsWith(Swap, StringComparison.Ordinal));

        internal static void AddActions(Entity actor, Entity target, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !CanUse(actor, target, zone)) return;
            var site = target.GetPart<FieldSitePart>();
            FieldSiteDefensePart previous = null;
            if (!CanBind(site, actor))
            {
                previous = PlayerAssignment(site);
                if (previous == null || site.SiteOwner != actor) return;
                var coverage = FieldSiteCoverage.Survey(site, zone);
                string hint = "Remove the assignment. The frame stays in place.";
                if (coverage?.CoveredCount > 0)
                    hint = coverage.Mire
                        ? $"Releasing this frame removes its response at {coverage.CoveredCount} observed contacts. The frame stays in place."
                        : $"Stop guarding {coverage.CoveredCount} nearby {(coverage.CoveredCount == 1 ? "square" : "squares")}. The frame stays in place.";
                if (FieldPickupPlanPart.GuardReleaseHint(actor, target, zone) is string pickup) hint = pickup + " " + hint;
                var release = actions.AddActionWithHint("ReleaseFieldGuard", "release camp guard frame", Quote(Release, actor, target, previous.ParentEntity, zone),
                    hint, '\0', 3, time: ActionTime.OneAction);
                if (coverage is { Mire: false, FrameOutOfSight: false }) release.BoxGuardReach = coverage;
                if (!site.Current(zone) || !FittedFrame(previous, target, zone)) return;
            }

            bool intake = FieldSiteCoverage.IsMire(target);
            var source = intake ? MireFieldSites.FindSource(target, zone) : null;
            if (intake && source == null) return;

            var center = zone.GetEntityCell(target);
            foreach (var item in zone.GetReadOnlyEntitiesWithPart<FieldSiteDefensePart>())
            {
                var response = item.GetPart<FieldSiteDefensePart>();
                if (response?.Site != null || !Candidate(response, target, zone)) continue;
                var at = zone.GetEntityCell(item);
                string bearing = Direction(at.X - center.X, "west", "east") +
                    (at.X != center.X && at.Y != center.Y ? ", " : "") + Direction(at.Y - center.Y, "north", "south");
                if (previous != null && FieldPickupPlanPart.GuardSwapBlocker(actor, target, zone, response, observed: true) is string blocker)
                {
                    actions.AddDisabled("SwapFieldGuard", "switch guard frame · " + bearing, "loading-guard-needed", blocker, priority: 3);
                    continue;
                }
                string hint = AssignmentHint(target, zone, response, out var reach);
                if (FieldPickupPlanPart.GuardChoiceHint(actor, target, zone, response) is string pickup) hint = pickup + " " + hint;
                var row = previous == null
                    ? actions.AddActionWithHint("AssignFieldGuard", "assign camp guard frame · " + bearing,
                        Quote(Assign, actor, target, item, zone, source: source), hint, '\0', 3, time: ActionTime.OneAction)
                    : actions.AddActionWithHint("SwapFieldGuard", "switch guard frame · " + bearing,
                        SwapQuote(actor, site, previous, response, zone), hint + " Both frames stay in place.", '\0', 3, time: ActionTime.OneAction);
                row.BoxGuardReach = reach;
            }
        }

        private static string AssignmentHint(Entity target, Zone zone, FieldSiteDefensePart response,
            out FieldSiteCoverage.Report boxReach)
        {
            boxReach = null;
            if (FieldSiteCoverage.IsMire(target) && !PlacementCheck.CanSeeIntakeBank(zone, zone.GetEntityCell(target)))
                return "Some ground is out of sight. Assign this frame. One action.";
            var coverage = FieldSiteCoverage.PreviewAssignment(target, zone, response);
            if (coverage == null) return "Assign this frame. One action.";
            if (!coverage.Mire)
            {
                boxReach = coverage;
                string limit = response.Extended && SpatialQuery.Distance(zone, target, response.ParentEntity) == 1
                    ? " The spar can't strike its own square or swing through the box." : "";
                return coverage.BoxReachText() + limit + " One action.";
            }
            string hint = coverage.Contacts.Count == 0 ? "The survey found no observable contact."
                : $"Would cover {coverage.CoveredCount}/{coverage.Contacts.Count} observed contacts.";
            if (coverage.CoveredCount > 0)
                hint += " Covers " + string.Join(", ", coverage.Contacts.Where(lane => lane.Strength >= FieldSiteCoverage.RequiredStrength)
                    .Select(lane => lane.Direction)) + ".";
            if (coverage.GroundOutOfSight) hint += " Some ground is out of sight.";
            return hint + " One action.";
        }

        internal static bool TryAct(Entity actor, Entity target, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || !IsCommand(command) || !CanUse(actor, target, zone)) return false;
            var site = target.GetPart<FieldSitePart>();
            bool intake = FieldSiteCoverage.IsMire(target);
            if (command.StartsWith(Release, StringComparison.Ordinal))
            {
                if (PlayerAssignment(site) is not { } assigned || site.SiteOwner != actor
                    || command != Quote(Release, actor, target, assigned.ParentEntity, zone)
                    || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(target, actor, command)
                    || !TryDetach(target, actor, command, tx)) return false;
                var released = assigned.ParentEntity;
                tx.BeforeCommit(() => CanUse(actor, target, zone) && assigned.ParentEntity == released
                    && assigned.Site == null && site.Defense == null
                    && command == Quote(Release, actor, target, released, zone));
                tx.AfterCommit(() => MessageLog.Add(intake ? "You release the camp guard frame from this intake."
                    : "You release the camp guard frame from this box."));
                return true;
            }

            if (command.StartsWith(Swap, StringComparison.Ordinal)) return TrySwap(actor, site, zone, command, tx);
            if (!CanBind(site, actor)) return false;
            var source = intake ? MireFieldSites.FindSource(target, zone) : null;
            if (intake && source == null) return false;
            string[] parts = command.Split('|');
            if (parts.Length != 10) return false;
            var guard = WorldResourceActions.ExactGround(zone, parts[4]);
            var response = guard?.GetPart<FieldSiteDefensePart>();
            if (response?.Site != null || !Candidate(response, target, zone)
                || command != Quote(Assign, actor, target, guard, zone, source: source)
                || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(target, actor, command) || !tx.TryClaim(guard, actor, command)
                || source != null && !tx.TryClaim(source, actor, command)) return false;

            var center = zone.GetEntityCell(target);
            var anchor = center.Objects.Find(item => item.HasTag("Terrain"));
            if (anchor == null || anchor.SpatialZone != zone || zone.GetEntityCell(anchor) != center) return false;
            var binding = site ?? new FieldSitePart { SiteOwner = actor };
            var priorAnchor = binding.GroundAnchor;
            var priorSource = binding.MireSource;
            string priorInstallation = binding.InstallationID;
            int priorTick = binding.SetTick, priorPlacementSerial = binding.PlacementSerial;
            int previousSerial = response.AssignmentSerial;
            int assignmentSerial = unchecked(previousSerial + 1);
            tx.Do(null, () =>
            {
                if (response.Site == target) response.Site = null;
                if (response.AssignmentSerial == assignmentSerial) response.AssignmentSerial = previousSerial;
                if (target.GetPart<FieldSitePart>() != binding) return;
                if (site == null) target.RemovePart(binding);
                else
                {
                    binding.Defense = null;
                    binding.GroundAnchor = priorAnchor;
                    binding.MireSource = priorSource;
                    binding.InstallationID = priorInstallation;
                    binding.SetTick = priorTick;
                    binding.PlacementSerial = priorPlacementSerial;
                }
            });
            var kit = target.GetPart<PackableFixturePart>();
            binding.GroundAnchor = anchor;
            binding.MireSource = source;
            binding.Defense = guard;
            binding.InstallationID = target.GetPart<InstallationMarkerPart>().InstallationId;
            binding.SetTick = kit.SetTick;
            binding.PlacementSerial = kit.PlacementSerial;
            if (site == null) target.AddPart(binding);
            response.Site = target;
            response.AssignmentSerial = assignmentSerial;
            tx.BeforeCommit(() => binding.Current(zone) && CanUse(actor, target, zone)
                && (!intake || MireFieldSites.FindSource(target, zone) == source)
                && PlayerAssignment(binding) == response && Candidate(response, target, zone)
                && response.AssignmentSerial == assignmentSerial && command == Quote(Assign, actor, target, guard, zone, previousSerial, source));
            tx.AfterCommit(() => EntityVisualHooks.EmitTool(actor,zone,zone.GetEntityCell(target),ToolGesture.AssignGuard,guard.ID));
            tx.AfterCommit(() => MessageLog.Add(intake ? "You assign the camp guard frame. Examine the intake to see when the frame can respond."
                : "You assign the camp guard frame. Examine the box to see its coverage."));
            return true;
        }

        private static bool TrySwap(Entity actor, FieldSitePart site, Zone zone, string command, InventoryTransaction tx)
        {
            if (site?.SiteOwner != actor || !site.Current(zone) || PlayerAssignment(site) is not { } prior) return false;
            var target = site.ParentEntity;
            string[] fields = command.Split('|');
            if (fields.Length < 5) return false;
            var frame = WorldResourceActions.ExactGround(zone, fields[4]);
            var next = frame?.GetPart<FieldSiteDefensePart>();
            var oldFrame = prior.ParentEntity;
            bool Ready() => CanUse(actor, target, zone) && site.Current(zone) && site.SiteOwner == actor
                && FittedFrame(prior, target, zone) && Candidate(next, target, zone)
                && WorldResourceActions.ExactGround(zone, PreparationActions.Escaped(oldFrame)) == oldFrame
                && WorldResourceActions.ExactGround(zone, fields[4]) == frame
                && FieldPickupPlanPart.GuardSwapBlocker(actor, target, zone, next, observed: true) == null
                && FieldPickupPlanPart.GuardSwapBlocker(actor, target, zone, next, observed: false) == null;
            if (next == null || next.Site != null || !Ready() || command != SwapQuote(actor, site, prior, next, zone)
                || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(target, actor, command)
                || !tx.TryClaim(oldFrame, actor, command) || !tx.TryClaim(frame, actor, command)) return false;

            int serial = next.AssignmentSerial;
            int updated = unchecked(serial + 1);
            tx.Do(() =>
            {
                prior.Site = null;
                site.Defense = frame;
                next.Site = target;
                next.AssignmentSerial = updated;
            }, () =>
            {
                if (next.Site == target && next.AssignmentSerial == updated)
                {
                    next.Site = null;
                    next.AssignmentSerial = serial;
                }
                if (target.GetPart<FieldSitePart>() != site || site.Defense != frame) return;
                site.Defense = null;
                if (prior.Site != null || !FittedFrame(prior, target, zone) || !site.Current(zone)) return;
                site.Defense = oldFrame;
                prior.Site = target;
            });
            tx.BeforeCommit(() => Ready() && PlayerAssignment(site) == next && prior.Site == null
                && next.AssignmentSerial == updated && command == SwapQuote(actor, site, prior, next, zone, serial));
            tx.AfterCommit(() => MessageLog.Add("You switch the guard frame. Both frames stay in place."));
            return true;
        }

        private static string SwapQuote(Entity actor, FieldSitePart site, FieldSiteDefensePart prior, FieldSiteDefensePart next, Zone zone,
            int? serial = null)
        {
            var old = prior.ParentEntity;
            return Quote(Swap, actor, site.ParentEntity, next.ParentEntity, zone, serial, site.MireSource)
                + $"|{PreparationActions.Escaped(old)}|{Position(zone.GetEntityCell(old))}|{Placement(old)},{prior.AssignmentSerial}";
        }

        // Used by release, the fixture transaction, and terminal destruction.
        // Only player-authored pairs participate; older encounter fixtures retain their own rules.
        internal static bool HasAssignmentToDetach(Entity fixture) => AssignmentSite(fixture, out _) != null;

        private static FieldSitePart AssignmentSite(Entity fixture, out FieldSiteDefensePart response)
        {
            var site = fixture?.GetPart<FieldSitePart>() ?? fixture?.GetPart<FieldSiteDefensePart>()?.Site?.GetPart<FieldSitePart>();
            response = PlayerAssignment(site);
            return response != null && (fixture == site.ParentEntity || fixture == response.ParentEntity) ? site : null;
        }

        internal static bool TryDetach(Entity fixture, Entity actor = null, string command = null, InventoryTransaction tx = null)
        {
            var site = AssignmentSite(fixture, out var response);
            if (site == null) return true;
            var target = site.ParentEntity;
            var guard = response.ParentEntity;
            if (tx != null && (!tx.TryClaim(target, actor, command) || !tx.TryClaim(guard, actor, command))) return false;

            var zone = target.SpatialZone;
            var targetCell = zone?.GetEntityCell(target);
            var guardCell = zone?.GetEntityCell(guard);
            string targetPlacement = Placement(target), guardPlacement = Placement(guard);
            var attacker = site.Attacker;
            var encounter = attacker?.GetPart<FieldSiteAttackerPart>();
            bool exactEncounter = encounter != null && encounter.Site == target && site.AttackerID == attacker.ID;
            tx?.Do(null, () =>
            {
                var current = target.GetPart<FieldSitePart>();
                if (!FieldSitePart.StandingTarget(target, zone) || !response.Standing(zone)
                    || zone.GetEntityCell(target) != targetCell || zone.GetEntityCell(guard) != guardCell
                    || site.GroundAnchor?.SpatialZone != zone || zone.GetEntityCell(site.GroundAnchor) != targetCell
                    || Placement(target) != targetPlacement || Placement(guard) != guardPlacement
                    || current != null && current != site || response.Site != null) return;
                site.Defense = guard;
                if (current == null) target.AddPart(site);
                response.Site = target;
                if (exactEncounter && encounter.Site == null && attacker.GetPart<FieldSiteAttackerPart>() == encounter
                    && WorldResourceActions.ActorCurrent(attacker, zone) && !site.Attempted && site.Attacker == null)
                {
                    encounter.Site = target;
                    site.Attacker = attacker;
                }
            });
            response.Site = null;
            site.Defense = null;
            if (exactEncounter) encounter.Stop();
            site.Attacker = null;
            // Preserve history when the physical target is reinstalled or given a different frame.
            if (!site.Attempted && string.IsNullOrEmpty(site.AttackerID)) target.RemovePart(site);
            return true;
        }

        private static bool CanBind(FieldSitePart site, Entity actor) => site == null
            || site.SiteOwner == actor && site.Defense == null && site.Attacker == null;

        internal static FieldSiteDefensePart PlayerAssignment(FieldSitePart site)
            => site?.Defense?.GetPart<FieldSiteDefensePart>() is { Authored: true } response
                && site.ParentEntity != null && response.ParentEntity == site.Defense && response.Site == site.ParentEntity ? response : null;

        internal static bool HasFittedFrame(FieldSitePart site, Zone zone)
            => FittedFrame(PlayerAssignment(site), site.ParentEntity, zone);

        private static bool CanUse(Entity actor, Entity target, Zone zone) => actor?.HasTag("Player") == true
            && !string.IsNullOrEmpty(actor.ID)
            && WorldResourceActions.Nearby(actor, target, zone) && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && FieldSitePart.StandingTarget(target, zone) && zone.GetEntityCell(target).IsVisible;

        private static bool Candidate(FieldSiteDefensePart response, Entity target, Zone zone)
            => FittedFrame(response, target, zone) && zone.GetEntityCell(response.ParentEntity).IsVisible
                && response.ParentEntity.GetPart<RenderPart>()?.Visible == true && response.Ready(zone);

        private static bool FittedFrame(FieldSiteDefensePart response, Entity target, Zone zone)
            => response is { Authored: true, Strength: FieldSiteCoverage.RequiredStrength, ParentEntity: not null }
                && response.ParentEntity.BlueprintName == GuardBlueprint
                && response.ParentEntity.GetPart<PackableFixturePart>() is { Kind: CampKinds.Guard, SetTick: >= 0 }
                && response.Standing(zone)
                && SpatialQuery.Distance(zone, target, response.ParentEntity) is >= 1 and <= MaximumFrameOffset;

        private static string Quote(string prefix, Entity actor, Entity target, Entity guard, Zone zone,
            int? assignmentSerial = null, Entity source = null)
        {
            string sourceQuote = source == null ? "" : $",{PreparationActions.Escaped(source)},{Position(zone.GetEntityCell(source))}";
            return $"{prefix}{Uri.EscapeDataString(zone.ZoneID ?? "")}|{PreparationActions.Escaped(actor)}|{PreparationActions.Escaped(target)}|{PreparationActions.Escaped(guard)}|"
                + $"{Position(zone.GetEntityCell(actor))}|{Position(zone.GetEntityCell(target))}|{Position(zone.GetEntityCell(guard))}|"
                + $"{Placement(target)}{sourceQuote}|{Placement(guard)},{assignmentSerial ?? guard.GetPart<FieldSiteDefensePart>()?.AssignmentSerial},"
                + $"{guard.GetPart<FieldSiteDefensePart>()?.Reach}";
        }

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
