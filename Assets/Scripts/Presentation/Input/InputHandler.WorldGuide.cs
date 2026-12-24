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
                    return new WorldGuide(null, pad
                        ? "LT + Menu  Controls   ·   A  Use   ·   Right stick  Look"
                        : "F1 Controls · C then direction · L Look then arrows then Enter");
                case InputState.AwaitingTalkDirection:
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
                    if (IsMoveTargeting || IsPanelTargeting || IsPourTargeting || IsHoeTargeting)
                        return new WorldGuide(null, pad ? "Sticks  Aim   ·   A / RT  Confirm   ·   B  Stop"
                            : "Arrows  Aim   ·   Enter  Confirm   ·   Esc  Stop");
                    return default; // Ability and vault aiming already have dedicated labels.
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
