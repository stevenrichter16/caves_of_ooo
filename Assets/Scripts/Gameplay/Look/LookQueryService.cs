using System.Collections.Generic;
using System.Text;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Read-only inspect queries for world cursor / look mode.
    /// Converts simulation state into lightweight presentation DTOs.
    /// </summary>
    public static class LookQueryService
    {
        public static LookSnapshot BuildSnapshot(Entity player, Zone zone, int x, int y)
            => BuildSnapshot(player, zone, x, y, includeFishActivity: true);

        internal static LookSnapshot BuildSnapshot(Entity player, Zone zone, int x, int y, bool includeFishActivity)
        {
            string address = WorldMap.CellCoordinateLabel(zone?.ZoneID, x, y);
            if (address == null)
                return new LookSnapshot(x, y, "Outside the world map", "There is nothing there.",
                    System.Array.Empty<string>(), null, null);

            if (zone == null || !zone.InBounds(x, y))
            {
                return new LookSnapshot(
                    x,
                    y,
                    address + " out of bounds",
                    "There is nothing there.",
                    new List<string>(),
                    null,
                    null);
            }

            Cell cell = zone.GetCell(x, y);
            Entity primary = cell?.GetTopVisibleObject();

            if (cell == null)
            {
                return new LookSnapshot(
                    x,
                    y,
                    address + " empty ground",
                    "There is nothing there.",
                    new List<string>(),
                    null,
                    null);
            }

            List<Entity> visibleObjects = GetVisibleObjects(cell);
            Entity river = SpreadWaterReadout.RiverWater(zone, cell);
            string header = primary != null
                ? address + " " + (primary == river ? SpreadWaterReadout.RiverName : primary.GetDisplayName())
                : address + " empty ground";

            string summary = river != null && primary == river
                ? SpreadWaterReadout.ChannelDescription
                : BuildSummary(primary, visibleObjects);
            List<string> details = new List<string>();

            SpreadMapReadout.Append(player, zone, cell, details);

            // A pending strike must survive the small FOCUS line budget. These
            // readouts independently verify current physical ownership and fog.
            string intent = CombatIntentReadout.ActorLine(primary, zone);
            if (!string.IsNullOrEmpty(intent)) details.Add(intent);
            string threat = CombatIntentReadout.ThreatLine(zone, cell);
            if (!string.IsNullOrEmpty(threat)) details.Add(threat);

            string footprint = MorrowfastSceneRuntime.VisibleFootprintBlockage(zone, cell);
            if (footprint != null) details.Add(footprint);
            if (zone.ZoneID == MorrowfastSceneRuntime.ZoneID)
            {
                var fixture = footprint == null ? primary : MorrowfastSceneRuntime.DisclosedFootprintOwner(zone, cell);
                if (fixture?.GetPart<MorrowfastPropPart>()?.CanReadCustomerSign(zone, cell) == true)
                    details.Add("A customer sign gives directions to the Long Loop counter.");
            }

            // Detail order = value order, because the sidebar FOCUS panel
            // truncates on a line budget (live finding, 2026-07-19: the
            // Afflicted block was built but the Contents line ate the
            // budget first): vitals, then afflictions, then cell contents,
            // then flags.
            if (primary?.BlueprintName != "RoadStone" && SpreadRegionalGeography.ObservedFordStone(cell) != null)
                details.Add("Underfoot: stone ford.");

            string subjectDetail = BuildPrimaryDetail(player, primary);
            if (!string.IsNullOrEmpty(subjectDetail))
                details.Add(subjectDetail);

            var focusAnchor = primary == null ? null : zone.GetEntityCell(primary);
            bool currentVisibleTarget = cell.Explored && cell.IsVisible && cell.ParentZone == zone
                && zone.GetCell(cell.X, cell.Y) == cell && primary?.SpatialZone == zone
                && focusAnchor?.ParentZone == zone && zone.GetCell(focusAnchor.X, focusAnchor.Y) == focusAnchor
                && focusAnchor.Objects.Contains(primary)
                && cell.Occupants.Contains(primary) && primary.GetPart<RenderPart>()?.ParentEntity == primary
                && primary.GetPart<RenderPart>().Visible && primary.GetPart<PhysicsPart>()?.ParentEntity == primary
                && primary.GetPart<PhysicsPart>().InInventory == null && primary.GetPart<PhysicsPart>().Equipped == null;
            var peace = currentVisibleTarget ? primary.GetPart<BrainPart>()?.FindGoal<NoFightGoal>() : null;
            if (peace is { BreakOnDamage: true, Duration: > 0 } && player?.HasTag("Player") == true
                && WorldResourceActions.Ground(player, zone) && !CombatSystem.IsDeathHandled(player)
                && !CombatSystem.IsDeathHandled(primary) && primary.GetStatValue("Hitpoints") > 0)
            {
                // AI age advances on the creature's actions, independently of the caster's cooldown.
                int remaining = peace.Duration - peace.Age;
                details.Add(remaining > 1 ? $"Calm: up to {remaining} of its turns left." : "Calm is wearing off.");
            }

            // Live afflictions on the hovered target — from CellStatusReadout,
            // the single source of status text for every surface (the 'c'
            // menu reads the same readout, so a frozen viper can no longer
            // show its status in one surface and not the other).
            CellStatusReadout.AppendAfflictionLines(primary, details);
            string travel = CompanionOrders.TravelReadout(player, primary, zone, cell);
            if (travel != null) details.Add(travel);
            if (WorldMap.IsWorldMapZoneID(zone.ZoneID)
                && WorldResourceActions.DisclosedGroundOccupant(player, zone, cell)
                && player.GetPart<WorldMapPart>()?.RoadCompanions is { Length: > 0 } companions)
            {
                var names = new List<string>();
                foreach (var companion in companions)
                    if (companion != null) names.Add(companion.GetDisplayName());
                if (names.Count > 0) details.Add("Traveling with " + string.Join(", ", names) + ".");
            }
            if (currentVisibleTarget && primary.GetPart<HarvestablePart>()?.NaturalTimberPreview() is string timber)
                details.Add(timber);
            bool compactFire = CellStatusReadout.TryFireLines(primary, out var fireFuel, out var fireTurns)
                || CellStatusReadout.TryTorchLines(primary, out fireFuel, out fireTurns, out _);
            if (compactFire)
            {
                if (currentVisibleTarget) { details.Add(fireFuel); details.Add(fireTurns); }
            }
            else
            {
                string fuelDetail = CellStatusReadout.FuelLine(primary);
                if (fuelDetail != null) details.Add(fuelDetail);
            }

            string contents = BuildContentsLine(visibleObjects, river);
            if (!string.IsNullOrEmpty(contents))
                details.Add(contents);

            string flags = BuildFlagsLine(cell);
            if (!string.IsNullOrEmpty(flags))
                details.Add(flags);

            string ground = CellStatusReadout.GroundLine(zone, cell, includeFishActivity);
            if (!string.IsNullOrEmpty(ground))
                details.Add(ground);

            // Phase 10 — AI goal-stack + last-thought inspector fields. Populated
            // only when the debug toggle is on AND the primary is a Creature with
            // a BrainPart. All three gates must pass or both fields stay null.
            // LookOverlayRenderer / SidebarRenderer treat null as "don't render".
            BuildBrainInspection(primary, out var goalLines, out var lastThought);

            return new LookSnapshot(x, y, header, summary, details, primary, cell,
                goalStackLines: goalLines,
                lastThought: lastThought);
        }

        /// <summary>
        /// Phase 10 — populate goal-stack + last-thought fields for the primary
        /// entity when the inspector toggle is on. Emits goals TOP-DOWN (topmost
        /// / currently-executing first) and collapses consecutive-duplicate
        /// descriptions with <c>xN</c>, matching Qud's <c>GetDebugInternalsEvent</c>
        /// renderer's format.
        ///
        /// Both outs are null when:
        /// - <see cref="AIDebug.AIInspectorEnabled"/> is false, OR
        /// - primary is null / not Creature-tagged, OR
        /// - primary has no <see cref="BrainPart"/>.
        /// </summary>
        private static void BuildBrainInspection(
            Entity primary,
            out List<string> goalLines,
            out string lastThought)
        {
            goalLines = null;
            lastThought = null;

            if (!AIDebug.AIInspectorEnabled) return;
            if (primary == null) return;
            if (!primary.HasTag("Creature")) return;

            var brain = primary.GetPart<BrainPart>();
            if (brain == null) return;

            // LastThought is set even when the goal stack is empty (Brain.Think
            // can be called outside any goal). Use "none" placeholder when null
            // so the sidebar always renders a "Thought:" line instead of
            // silently omitting it when the creature just hasn't thought yet.
            lastThought = string.IsNullOrEmpty(brain.LastThought) ? "none" : brain.LastThought;

            int count = brain.GoalCount;
            if (count == 0) return;

            goalLines = new List<string>(count);
            // Iterate top-down so the first rendered line is what the NPC is
            // currently doing. Indices in BrainPart._goals are bottom-up (0 =
            // oldest), so we start at count-1 and walk down.
            int i = count - 1;
            while (i >= 0)
            {
                var goal = brain.PeekGoalAt(i);
                if (goal == null) { i--; continue; }

                string desc = goal.GetDescription();
                int run = 1;
                while (i - run >= 0)
                {
                    var next = brain.PeekGoalAt(i - run);
                    if (next == null || next.GetDescription() != desc) break;
                    run++;
                }
                goalLines.Add(run > 1 ? desc + " x" + run : desc);
                i -= run;
            }
        }

        private static List<Entity> GetVisibleObjects(Cell cell)
        {
            List<Entity> visible = new List<Entity>();
            if (cell == null)
                return visible;

            for (int i = 0; i < cell.Objects.Count; i++)
            {
                Entity entity = cell.Objects[i];
                RenderPart render = entity?.GetPart<RenderPart>();
                if (render != null && render.Visible)
                    visible.Add(entity);
            }

            return visible;
        }

        private static string BuildSummary(Entity primary, List<Entity> visibleObjects)
        {
            if (primary != null)
            {
                if (visibleObjects.Count <= 1)
                    return "You see " + primary.GetDisplayName() + ".";

                return "You see " + primary.GetDisplayName() + " with " + (visibleObjects.Count - 1) + " other visible object(s).";
            }

            return visibleObjects.Count > 0
                ? "You notice lingering traces here."
                : "You see empty ground.";
        }

        private static string BuildContentsLine(List<Entity> visibleObjects, Entity river)
        {
            if (visibleObjects == null || visibleObjects.Count == 0)
                return string.Empty;

            StringBuilder sb = new StringBuilder();
            sb.Append("Contents: ");
            for (int i = 0; i < visibleObjects.Count; i++)
            {
                if (i > 0)
                    sb.Append(", ");

                sb.Append(visibleObjects[i] == river ? SpreadWaterReadout.RiverName : visibleObjects[i].GetDisplayName());
            }

            return sb.ToString();
        }

        private static string BuildPrimaryDetail(Entity player, Entity primary)
        {
            if (primary == null)
                return string.Empty;

            List<string> parts = new List<string>();

            // Shared with the interact menu. Covers structural HP too, so
            // the player can see how much a barrel has left before it
            // breaks — this used to be gated on the Creature tag, which
            // meant objects reported nothing at all.
            string health = HealthReadout.Describe(primary);
            if (health.Length > 0)
                parts.Add(health);

            if (primary.HasTag("Creature") && player != null && primary != player)
                parts.Add(GetRelationLabel(player, primary));

            return parts.Count > 0 ? string.Join(" | ", parts) : string.Empty;
        }

        private static string BuildFlagsLine(Cell cell)
        {
            if (cell == null)
                return string.Empty;

            bool solid = false;
            bool container = false;
            bool stairs = false;
            bool takeable = false;
            for (int i = 0; i < cell.Objects.Count; i++)
            {
                Entity entity = cell.Objects[i];
                if (entity == null)
                    continue;

                if (entity.HasTag("Solid"))
                    solid = true;
                if (entity.GetPart<ContainerPart>() != null)
                    container = true;
                if (entity.GetPart<StairsDownPart>() != null || entity.GetPart<StairsUpPart>() != null)
                    stairs = true;

                PhysicsPart physics = entity.GetPart<PhysicsPart>();
                if (physics != null && physics.Takeable)
                    takeable = true;
            }

            List<string> flags = new List<string>();
            if (solid) flags.Add("solid");
            if (container) flags.Add("container");
            if (stairs) flags.Add("stairs");
            if (takeable) flags.Add("takeable");

            if (flags.Count == 0)
                return string.Empty;

            return "Flags: " + string.Join(", ", flags);
        }

        private static string GetRelationLabel(Entity player, Entity target)
        {
            if (player == null || target == null)
                return "neutral";

            // NoFightGoal (from M2.2 CalmMutation, M2.1 dialogue action, or any
            // future pacification source) takes precedence over the underlying
            // faction stance: the target is behaviorally non-hostile for the
            // goal's duration. Showing "hostile" on a pacified MarlbackScrabbler was the
            // reported bug — the player just cast Calm on it and can visually
            // confirm it's no longer pursuing, yet the readout claimed hostile.
            var brain = target.GetPart<BrainPart>();
            if (brain != null && brain.HasGoal<NoFightGoal>())
                return "pacified";

            if (FactionManager.IsHostile(player, target))
                return "hostile";
            if (FactionManager.IsAllied(player, target) || player == target)
                return "friendly";
            return "neutral";
        }
    }
}
