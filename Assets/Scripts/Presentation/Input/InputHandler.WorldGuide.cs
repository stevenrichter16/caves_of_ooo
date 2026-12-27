using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    // Null keeps the corresponding hotbar label. Empty suppresses a command
    // that belongs to a different screen. No gameplay snapshot is modified.
    internal readonly struct WorldGuide
    {
        public readonly string Summary;
        public readonly string Keys;
        public readonly string GridSummary;
        public WorldGuide(string summary, string keys, string gridSummary = null)
        {
            Summary = summary;
            Keys = keys;
            GridSummary = gridSummary ?? summary;
        }
        internal static WorldGuide Hidden => new WorldGuide("", "");
    }

    public partial class InputHandler
    {
        private WorldAffordance? _interactionSuggestion;
        private (GuidedLesson Lesson, LessonStep Step, Cell Origin, int Direction)? _lessonSuggestion;

        // Choose once on C. Input dispatch never consults the suggestion.
        private void CaptureInteractionSuggestion()
        {
            _lessonSuggestion = null;
            _interactionSuggestion = null;
            var lesson = GuidedLesson.Tracked(PlayerEntity);
            var here = CurrentZone.GetEntityCell(PlayerEntity);
            if (lesson != null && here != null)
            {
                var step = lesson.Next(PlayerEntity);
                if (step.InteractWith != null && LessonStep.Disclosed(here, step.Target))
                {
                    int dx = step.Target.X - here.X, dy = step.Target.Y - here.Y;
                    if (System.Math.Abs(dx) <= 1 && System.Math.Abs(dy) <= 1 && step.InteractionCurrent?.Invoke() == true)
                    {
                        _lessonSuggestion = (lesson, step, here, WorldAffordanceQuery.DirectionIndex(dx, dy));
                        return;
                    }
                }
            }
            _interactionSuggestion = QueryWorldAffordance(CurrentZone, PlayerEntity);
        }

        private const string DirectionChoices = "Any direction  ·  Period here  ·  Esc cancel";
        private static readonly string[] DirectionHints = BuildDirectionHints();
        private static string[] BuildDirectionHints()
        {
            string[] bearings = { "northwest", "north", "northeast", "west", "underfoot", "east", "southwest", "south", "southeast" };
            for (int i = 0; i < bearings.Length; i++)
                bearings[i] = WorldAffordanceQuery.DirectionKeys[i] + " " + bearings[i]
                    + (i == 4 ? "  ·  Any direction  ·  Esc cancel" : "   ·   " + DirectionChoices);
            return bearings;
        }

        private bool CanGuideWorldInput(Zone zone, Entity actor)
            => isActiveAndEnabled && actor != null && actor == PlayerEntity && zone != null && zone == CurrentZone
                && TurnManager != null && TurnManager.WaitingForInput && TurnManager.CurrentActor == actor
                && !_bootMenuController.IsActive && !_buildMenuController.IsOpen && !_deathScreenController.IsActive
                && _pauseMenuUI?.IsOpen != true && !SpellFxSettingsPanel.IsOpen && ZoneRenderer?.Paused != true;

        internal bool CanShowLessonGuide(Zone zone, Entity actor, out WorldCursorState look)
        {
            look = null;
            if (!CanGuideWorldInput(zone, actor)) return false;
            if (_inputState == InputState.Normal) return true;
            if (_inputState != InputState.LookMode || !_worldCursorState.Active || _worldCursorState.Zone != zone)
                return false;
            look = _worldCursorState;
            return true;
        }

        internal WorldGuide QueryWorldGuide(Zone zone, Entity actor)
        {
            if (!CanGuideWorldInput(zone, actor) || WorldActionMenuUI == null) return WorldGuide.Hidden;
            bool pad = NativeGamepadInput.ShowHints;
            switch (_inputState)
            {
                case InputState.Normal:
                    if (_controllerTravel != ControllerTravelMode.None || _stairPath != null)
                        return new WorldGuide(null, "Travelling or waiting  ·  Any input stops");
                    if (WorldMap.IsWorldMapZoneID(zone.ZoneID))
                        return pad
                            ? new WorldGuide("World map  ·  ! Town", "LS + RT Travel  ·  RS Look  ·  D-pad down Visit here")
                            : new WorldGuide("World map  ·  ! Town", "Arrows Travel  ·  L Look  ·  Shift+. Visit here");
                    var here = zone.GetEntityCell(actor);
                    if (here is { IsVisible: true, Explored: true })
                        foreach (var item in here.Objects)
                            if (RegionalCargoPart.VisibleJob(actor, item, zone, here))
                                return new WorldGuide(null, pad
                                    ? "Sealed parcel   ·   LT + A  Nearby   ·   Underfoot"
                                    : "Sealed parcel underfoot   ·   G  Pick up");
                    return new WorldGuide(null, pad
                        ? "LT + Menu  Controls   ·   A  Use   ·   Right stick  Look"
                        : "F1 Controls · C then direction · L Look then arrows then Enter");
                case InputState.AwaitingTalkDirection:
                    if (_lessonSuggestion is { } tracked && GuidedLesson.Tracked(actor) == tracked.Lesson
                        && zone.GetEntityCell(actor) == tracked.Origin && LessonStep.Disclosed(tracked.Origin, tracked.Step.Target)
                        && tracked.Step.InteractionCurrent())
                        return new WorldGuide(tracked.Step.InteractWith, DirectionHints[tracked.Direction]);
                    if (_interactionSuggestion is WorldAffordance cue && WorldAffordanceQuery.Current(actor, zone, cue))
                        return new WorldGuide(cue.Target.GetDisplayName(false), DirectionHints[cue.Direction]);
                    return new WorldGuide("Interact  ·  Esc then L for Look", DirectionChoices);
                case InputState.LookMode:
                    return LookGuide(zone, actor, pad);
                case InputState.WorldActionMenuOpen:
                    if (!WorldActionMenuUI.IsOpen) return WorldGuide.Hidden;
                    bool toLook = _worldActionMenuReturnState == InputState.LookMode;
                    string back = _worldMenuParents.Count > 0 ? (pad ? "B  Back to previous menu" : "Esc  Back to previous menu")
                        : toLook ? (pad ? "B  Return to Look" : "Esc  Return to Look")
                        : (pad ? "B  Return to play" : "Esc  Return to play");
                    return new WorldGuide(pad ? "D-pad  Choose   ·   A  Select"
                            : "Up / Down  Choose   ·   Enter or listed key  Select",
                        back);
                case InputState.AwaitingDirection:
                    if (IsVaultTargeting)
                        return VaultGuide(pad);
                    if (IsLobTargeting)
                        return new WorldGuide("Drench Lob  ·  Gold impact  ·  Cyan spray", pad
                            ? "Aim · A Cast · Y Quick · B Cancel"
                            : "Arrows Aim · Enter Cast · Tab Quick · Esc Cancel",
                            "Gold impact · Cyan spray");
                    if (_pendingAbility?.Command == "CommandDrenchLob")
                        return new WorldGuide("Drench Lob  ·  First body or up to 6 cells", pad
                            ? "Aim + A Cast · Y Pick landing · B Cancel"
                            : "Direction Cast · Tab Pick landing · Esc Cancel",
                            "Drench Lob · Up to 6");
                    if (IsMoveTargeting || IsPanelTargeting || IsPourTargeting || IsHoeTargeting)
                        return new WorldGuide(null, pad ? "Sticks  Aim   ·   A / RT  Confirm   ·   B  Stop"
                            : "Arrows  Aim   ·   Enter  Confirm   ·   Esc  Stop");
                    return default; // Other abilities already have dedicated labels.
                case InputState.AwaitingRitePreviewDirection:
                    return new WorldGuide("Preview", pad ? "LS  Aim   ·   A / RT  Preview   ·   B  Cancel"
                        : "Choose a direction to preview   ·   Esc  Cancel");
                default:
                    return WorldGuide.Hidden;
            }
        }

        private WorldGuide LookGuide(Zone zone, Entity actor, bool pad)
        {
            if (!_worldCursorState.Active || _worldCursorState.Zone != zone) return WorldGuide.Hidden;
            string move = pad ? "Look  ·  Sticks / D-pad move  ·  X recenter  ·  B exit"
                : "Look  ·  Arrows move cursor  ·  Period recenter  ·  Esc exit";
            // The legacy 80-column strip shares one row with the reach notice.
            WorldGuide Look(string keys) => new WorldGuide(move, keys,
                pad ? "Look  Sticks  X recenter  B exit" : "Look  Arrows  . recenter  Esc exit");
            if (WorldMap.IsWorldMapZoneID(zone.ZoneID))
                return pad ? new WorldGuide("Looking only  ·  B Exit", "Travel onto ! then D-pad down to enter")
                    : new WorldGuide("Looking only  ·  Esc Exit", "Travel onto ! then Shift+. to enter");
            var cell = _worldCursorState.FocusCell(actor);
            if (cell == null || !cell.IsVisible || !cell.Explored)
                return Look("Out of sight");
            bool surfaces = LookQueryService.TwoVisibleSurfaces(zone, cell.X, cell.Y);
            if (cell.Level != zone.LevelOf(actor))
                return Look(surfaces ? (pad ? "Other level  ·  Y switch surface" : "Other level  ·  Tab switch surface")
                    : "Use steps to reach this level");

            var target = WorldInteractionSystem.ResolveTarget(cell, actor);
            if (target == null || target.SpatialZone != zone || target.GetPart<RenderPart>()?.Visible != true)
                return Look(surfaces ? (pad ? "Y switch surface" : "Tab switch surface") : "");
            if (!DestructionSystem.IsWithinStrikeReach(actor, target, zone))
                return Look(target.HasPart<ExaminablePart>()
                    ? (pad ? "A / RT then Examine  ·  Move closer to act" : "Enter then Examine  ·  Move closer to act")
                    : "Move closer to act");
            if (surfaces)
                return Look(pad ? "A / RT  Actions   ·   Y  Switch surface" : "Enter  Actions   ·   Tab  Switch surface");
            return Look(pad ? "A / RT for actions" : "Enter for actions");
        }
    }
}
