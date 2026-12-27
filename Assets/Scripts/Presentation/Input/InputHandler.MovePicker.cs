using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using UnityEngine;
namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// The cell picker behind a set-down kit's single "move" row. The cursor starts on the kit and moves with the arrow keys (or the mouse) within <see cref="HeldFixtureActions.MoveReach"/>
    /// of the player; its border is green where the kit fits and red where it does not, decided by the same <see cref="HeldFixtureActions.CanMoveTo"/> the move itself runs, so the colour is
    /// never a promise the move breaks. Enter on a green cell moves it as one action; Enter on a red one says why and keeps the picker open; Escape leaves it. It reuses the cursor, range
    /// and mouse handling of the throw and vault cursors and the same awaiting-direction state, so the hotbar, controller and renderer plumbing is shared.
    /// </summary>
    public partial class InputHandler
    {
        Entity _moveFixture, _moveActor; Zone _moveZone;
        bool IsMoveTargeting => _moveFixture != null && _worldCursorState.Active && _worldCursorState.Mode == WorldCursorMode.PlaceTarget;
        Entity _hoe, _hoeActor;
        Zone _hoeZone;
        Cell _hoeOrigin;
        bool IsHoeTargeting => _hoe != null && _worldCursorState.Active && _worldCursorState.Mode == WorldCursorMode.PlaceTarget;

        InventoryUI.PendingPourRequest _pour;
        bool _pourAll, _pourNeedsRelease;
        bool IsPourTargeting => _pour != null && _worldCursorState.Active && _worldCursorState.Mode == WorldCursorMode.PlaceTarget;

        void BeginPourTargeting(InventoryUI.PendingPourRequest request)
        {
            if (!request.Current(PlayerEntity, CurrentZone))
            {
                MessageLog.Add("The vessel changed. Choose it again.");
                return;
            }
            _pour = request;
            _pourAll = false;
            _pourNeedsRelease = ThrowConfirmHeld();
            var here = request.Origin;
            _worldCursorState.Activate(WorldCursorMode.PlaceTarget, CurrentZone, here.X, here.Y, here.X, here.Y, 1, true);
            _lastLookMousePosition = Input.mousePosition;
            _inputState = InputState.AwaitingDirection;
            RefreshPourPreview();
            SyncHotbarState();
        }

        bool PourIsCurrent() => IsPourTargeting && _worldCursorState.Zone == CurrentZone
            && _pour.Current(PlayerEntity, CurrentZone);

        InventoryAction RefreshPourPreview()
        {
            var cursor = _worldCursorState;
            var cell = CurrentZone.GetCell(cursor.X, cursor.Y);
            bool seen = cell != null && cell.IsVisible && cell.Explored;
            var quote = seen ? _pour.QuoteAt(cursor.X, cursor.Y, _pourAll) : null;
            bool valid = quote != null && !quote.IsDisabled;
            var origin = _pour.Origin;
            string where = cell == origin ? "underfoot" : SoundingRodPart.Bearing(cursor.X - origin.X, cursor.Y - origin.Y);
            string name = LiquidRegistry.Get(_pour.Liquid)?.DisplayName ?? _pour.Liquid;
            string amount = _pourAll ? "All " + _pour.Volume : "1 of " + _pour.Volume;
            string label = name + " - " + (_pour.Volume == 1 ? "1 measure" : amount + " measures");
            var lines = new System.Collections.Generic.List<string> { label };
            if (!valid) lines.Add(!seen ? "Choose a visible tile." : quote?.DisabledReason ?? "Cannot pour here. Try another tile.");
            else if (!string.IsNullOrEmpty(quote.Hint)) lines.Add(quote.Hint);
            bool pad = NativeGamepadInput.ShowHints;
            if (_pour.Volume > 1)
                lines.Add((pad ? "Y" : "Tab / right click") + (_pourAll ? ": use one" : ": use all"));
            lines.Add(pad ? "A / RT: pour | B: cancel" : "Enter: pour | Esc: cancel");
            var focus = new LookSnapshot(cursor.X, cursor.Y, "Pour on ground - " + where, label, lines, null, seen ? cell : null);
            cursor.SetPlaceValid(valid, focus);
            ZoneRenderer?.SetWorldCursorState(cursor, PlayerEntity);
            ZoneRenderer?.SetLookSnapshot(focus);
            return valid ? quote : null;
        }

        void TogglePourAmount()
        {
            if (!PourIsCurrent() || _pour.Volume <= 1) return;
            _pourAll = !_pourAll;
            RefreshPourPreview();
        }

        void ExitPourTargeting()
        {
            _pour = null;
            _worldCursorState.Deactivate();
            ZoneRenderer?.ClearWorldCursor();
            ZoneRenderer?.ClearLookSnapshot();
            if (_inputState == InputState.AwaitingDirection) _inputState = InputState.Normal;
            SyncHotbarState();
        }

        void CancelPourTargeting()
        {
            var item = _pour.Item;
            ExitPourTargeting();
            OpenInventory();
            InventoryUI?.ReopenItemActionPopupFor(item);
        }

        void HandlePourTargeting()
        {
            if (!PourIsCurrent()) { ExitPourTargeting(); MessageLog.Add("Pour cancelled. Choose the vessel again."); return; }
            if (InputHelper.GetKeyDown(KeyCode.Escape)) { CancelPourTargeting(); return; }
            if (_pourNeedsRelease && !ThrowConfirmHeld()) _pourNeedsRelease = false;
            if (InputHelper.GetKeyDown(KeyCode.Tab) || Input.GetMouseButtonDown(1)) { TogglePourAmount(); return; }
            if (GetAdjacentDirection(out int dx, out int dy))
            {
                MoveThrowCursor(dx, dy);
                RefreshPourPreview();
                return;
            }
            if (!_pourNeedsRelease && (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter)))
            { ConfirmPourTarget(); return; }
            if (!_pourNeedsRelease && Input.GetMouseButtonDown(0))
            {
                if (TryUpdateThrowCursorFromMouse(false)) ConfirmPourTarget();
                return;
            }
            var cell = CurrentZone.GetCell(_worldCursorState.X, _worldCursorState.Y);
            if (TryUpdateThrowCursorFromMouse(true)
                || (cell != null && cell.IsVisible && cell.Explored) != (_worldCursorState.PlaceFocus?.Cell != null))
                RefreshPourPreview();
        }

        void ConfirmPourTarget()
        {
            if (_pour == null) return;
            if (!PourIsCurrent()) { ExitPourTargeting(); MessageLog.Add("Pour cancelled. Choose the vessel again."); return; }
            var quote = RefreshPourPreview();
            if (quote == null) return;
            var item = _pour.Item;
            ExitPourTargeting();
            var result = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(item, quote.Command), PlayerEntity, CurrentZone);
            if (result.Success) { EndTurnAndProcess(); RequestZoneRedraw("Inventory.Pour"); }
            else MessageLog.Add("The pour didn't go through. Check the vessel and the ground.");
        }

        HeldFixtureActions.PanelRun _panels;
        bool _panelNeedsRelease;
        bool IsPanelTargeting => _panels != null && _worldCursorState.Active
            && _worldCursorState.Mode == WorldCursorMode.PlaceTarget;

        // Match the pack menu. A mouse owned by the Input System can
        // move without updating Unity's legacy pointer or button state.
        static UnityEngine.InputSystem.Mouse PanelMouse =>
            UnityEngine.InputSystem.Mouse.current is { enabled: true } mouse ? mouse : null;
        static Vector3 PanelPointer => PanelMouse is { } mouse ? (Vector3)mouse.position.ReadValue() : Input.mousePosition;
        bool PanelConfirmHeld() => InputHelper.GetKey(KeyCode.Return) || InputHelper.GetKey(KeyCode.KeypadEnter)
            || (PanelMouse is { } mouse ? mouse.leftButton.isPressed : Input.GetMouseButton(0));

        void BeginPanelTargeting(HeldFixtureActions.PanelRun panels)
        {
            if (!panels.Current(PlayerEntity, CurrentZone))
            {
                MessageLog.Add("Choose a whole wall panel from your pack.");
                return;
            }
            _panels = panels;
            _panelNeedsRelease = PanelConfirmHeld();
            var here = CurrentZone.GetEntityCell(PlayerEntity);
            _worldCursorState.Activate(WorldCursorMode.PlaceTarget, CurrentZone, here.X, here.Y, here.X, here.Y, 1, true);
            _lastLookMousePosition = PanelPointer;
            _inputState = InputState.AwaitingDirection;
            RefreshPanelPreview();
            SyncHotbarState();
        }

        string RefreshPanelPreview()
        {
            var cursor = _worldCursorState;
            var cell = CurrentZone.GetCell(cursor.X, cursor.Y);
            string command = _panels.Quote(cell, out string reason);
            var lines = new System.Collections.Generic.List<string>
            {
                _panels.Left + " in pack | 1 turn each",
                reason ?? "Place one panel here.",
                NativeGamepadInput.ShowHints
                    ? (command == null ? "B to finish" : "A to place | B to finish")
                    : (command == null ? "Esc to finish" : "Enter to place | Esc to finish")
            };
            var focus = new LookSnapshot(cursor.X, cursor.Y, _panels.Name, "Build wall", lines, null,
                cell is { IsVisible: true, Explored: true } ? cell : null);
            cursor.SetPlaceValid(command != null, focus);
            ZoneRenderer?.SetWorldCursorState(cursor, PlayerEntity);
            ZoneRenderer?.SetLookSnapshot(focus);
            return command;
        }

        void ExitPanelTargeting()
        {
            _panels = null;
            _worldCursorState.Deactivate();
            ZoneRenderer?.ClearWorldCursor();
            ZoneRenderer?.ClearLookSnapshot();
            if (_inputState == InputState.AwaitingDirection) _inputState = InputState.Normal;
            SyncHotbarState();
        }

        void HandlePanelTargeting()
        {
            if (!IsPanelTargeting || !_panels.AtOrigin(PlayerEntity, CurrentZone) || InputHelper.GetKeyDown(KeyCode.Escape))
            {
                ExitPanelTargeting();
                return;
            }
            if (_panelNeedsRelease && !PanelConfirmHeld()) _panelNeedsRelease = false;
            if (GetAdjacentDirection(out int dx, out int dy))
            {
                MoveThrowCursor(dx, dy);
                _lastLookMousePosition = PanelPointer;
                RefreshPanelPreview();
                return;
            }
            bool click = PanelMouse is { } mouse ? mouse.leftButton.wasPressedThisFrame : Input.GetMouseButtonDown(0);
            if (!_panelNeedsRelease && (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter)
                || click && TryUpdateTargetFromPointer(false, PanelPointer)))
            {
                ConfirmPanelTarget();
                return;
            }
            if (TryUpdateTargetFromPointer(true, PanelPointer)) RefreshPanelPreview();
        }

        void ConfirmPanelTarget()
        {
            var panels = _panels;
            if (!panels.Current(PlayerEntity, CurrentZone))
            {
                ExitPanelTargeting();
                MessageLog.Add("Your panels changed. Choose one again.");
                return;
            }
            var command = RefreshPanelPreview();
            if (command == null) return;
            var target = CurrentZone.GetCell(_worldCursorState.X, _worldCursorState.Y);
            var result = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(panels.Piece, command), PlayerEntity, CurrentZone);
            if (!result.Success) { ExitPanelTargeting(); return; }
            _panelNeedsRelease = true;
            bool ready = EndTurnAndProcessChecked();
            RequestZoneRedraw("Inventory.BuildWall");
            if (ready && IsPanelTargeting && _inputState == InputState.AwaitingDirection
                && TurnManager.WaitingForInput && TurnManager.CurrentActor == PlayerEntity
                && _panels == panels && panels.AtOrigin(PlayerEntity, CurrentZone) && panels.Advance(target))
                RefreshPanelPreview();
            else
                ExitPanelTargeting();
        }

        void BeginHoeTargeting(Entity hoe)
        {
            if (!FieldworkActions.CanUseHoe(PlayerEntity, hoe, CurrentZone))
            {
                MessageLog.Add("You need a sound hoe in your pack.");
                return;
            }

            _hoe = hoe;
            _hoeActor = PlayerEntity;
            _hoeZone = CurrentZone;
            _hoeOrigin = _hoeZone.GetEntityCell(_hoeActor);
            _worldCursorState.Activate(WorldCursorMode.PlaceTarget, _hoeZone, _hoeOrigin.X, _hoeOrigin.Y,
                _hoeOrigin.X, _hoeOrigin.Y, FieldworkActions.TillReach, true);
            _lastLookMousePosition = Input.mousePosition;
            _inputState = InputState.AwaitingDirection;
            RefreshHoeValidity();
            SyncHotbarState();
            MessageLog.Add("Aim at nearby soil with the mouse or direction keys. Enter tills one tile. Escape finishes.");
        }

        bool HoeContextCurrent() => IsHoeTargeting && PlayerEntity == _hoeActor && CurrentZone == _hoeZone
            && _hoeZone.GetEntityCell(_hoeActor) == _hoeOrigin && FieldworkActions.CanUseHoe(_hoeActor, _hoe, _hoeZone);

        void RefreshHoeValidity()
        {
            var cell = _hoeZone.GetCell(_worldCursorState.X, _worldCursorState.Y);
            _worldCursorState.SetPlaceValid(FieldworkActions.TillableSoil(_hoeActor, _hoeZone, cell) != null);
            ZoneRenderer?.SetWorldCursorState(_worldCursorState, PlayerEntity);
        }

        void ExitHoeTargeting()
        {
            _hoe = _hoeActor = null;
            _hoeZone = null;
            _hoeOrigin = null;
            _worldCursorState.Deactivate();
            ZoneRenderer?.ClearWorldCursor();
            if (_inputState == InputState.AwaitingDirection) _inputState = InputState.Normal;
            SyncHotbarState();
        }

        void HandleHoeTargeting()
        {
            if (!HoeContextCurrent() || InputHelper.GetKeyDown(KeyCode.Escape))
            {
                ExitHoeTargeting();
                return;
            }
            if (GetAdjacentDirection(out int dx, out int dy))
            {
                MoveThrowCursor(dx, dy);
                RefreshHoeValidity();
                _lastLookMousePosition = Input.mousePosition;
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter))
            {
                ConfirmHoeTarget();
                return;
            }
            if (Input.GetMouseButtonDown(0))
            {
                if (TryUpdateThrowCursorFromMouse(false)) ConfirmHoeTarget();
                return;
            }
            if (TryUpdateThrowCursorFromMouse(true)) RefreshHoeValidity();
        }

        bool GetAdjacentDirection(out int dx, out int dy)
        {
            // A newly pressed arrow can combine with an arrow already held on the other axis.
            dx = (InputHelper.GetKeyboardKey(KeyCode.RightArrow) ? 1 : 0) - (InputHelper.GetKeyboardKey(KeyCode.LeftArrow) ? 1 : 0);
            dy = (InputHelper.GetKeyboardKey(KeyCode.DownArrow) ? 1 : 0) - (InputHelper.GetKeyboardKey(KeyCode.UpArrow) ? 1 : 0);
            if (dx != 0 && dy != 0 && (InputHelper.GetKeyboardKeyDown(KeyCode.LeftArrow)
                || InputHelper.GetKeyboardKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyboardKeyDown(KeyCode.UpArrow)
                || InputHelper.GetKeyboardKeyDown(KeyCode.DownArrow)))
                return true;
            return GetDirectionKeyDown(out dx, out dy);
        }

        void ConfirmHoeTarget()
        {
            if (!HoeContextCurrent()) { ExitHoeTargeting(); return; }
            var cell = _hoeZone.GetCell(_worldCursorState.X, _worldCursorState.Y);
            if (!FieldworkActions.Till(_hoeActor, _hoe, _hoeZone, cell))
            {
                MessageLog.Add(CultivatedSoilPart.IsCultivated(_hoeZone, cell)
                    ? "This soil is already tilled." : "Choose clear, untilled soil beside you.");
                RefreshHoeValidity();
                return;
            }

            if (EndTurnAndProcessChecked() && _inputState == InputState.AwaitingDirection
                && HoeContextCurrent() && TurnManager.WaitingForInput && TurnManager.CurrentActor == _hoeActor)
                RefreshHoeValidity();
            else
                ExitHoeTargeting();
        }

        /// <summary>Starts the picker on the kit. False (with a message) when the kit cannot be moved from here, so the caller can fall back to where it was.</summary>
        bool BeginMoveTargeting(Entity fixture)
        {
            var zone = CurrentZone; var origin = zone == null || PlayerEntity == null ? null : zone.GetEntityCell(PlayerEntity); var cell = zone?.GetEntityCell(fixture);
            if (fixture == null || origin == null || cell == null || !HeldFixtureActions.IsPlayerHeld(fixture) || fixture.GetPart<PackableFixturePart>() == null)
            { MessageLog.Add("That is no longer something you can move."); return false; }
            _moveFixture = fixture; _moveActor = PlayerEntity; _moveZone = zone;
            _worldCursorState.Activate(WorldCursorMode.PlaceTarget, zone, cell.X, cell.Y, origin.X, origin.Y, HeldFixtureActions.MoveReach, true);
            RefreshMoveValidity();
            _lastLookMousePosition = Input.mousePosition; _inputState = InputState.AwaitingDirection;
            SyncHotbarState();
            MessageLog.Add("Move " + fixture.GetDisplayName() + ": pick a cell within " + HeldFixtureActions.MoveReach + " of you with the arrow keys. Green = it fits, red = it does not. Enter moves it, Escape cancels.");
            return true;
        }

        void ExitMoveTargeting()
        {
            _worldCursorState.Deactivate(); ZoneRenderer?.ClearWorldCursor();
            _moveFixture = null; _moveActor = null; _moveZone = null;
            _inputState = InputState.Normal; SyncHotbarState();
        }

        /// <summary>Recolours the border for the cell under the cursor.</summary>
        void RefreshMoveValidity()
        {
            if (_moveFixture == null) return;
            _worldCursorState.SetPlaceValid(HeldFixtureActions.CanMoveTo(_moveActor, _moveFixture, _moveZone, _worldCursorState.X, _worldCursorState.Y, out _));
            ZoneRenderer?.SetWorldCursorState(_worldCursorState, PlayerEntity);
        }

        void HandleMoveTargeting()
        {
            if (PlayerEntity != _moveActor || CurrentZone != _moveZone || !IsMoveTargeting) { ExitMoveTargeting(); return; }
            if (InputHelper.GetKeyDown(KeyCode.Escape)) { MessageLog.Add("You leave it where it is."); ExitMoveTargeting(); return; }
            if (GetDirectionKeyDown(out int dx, out int dy)) { MoveThrowCursor(dx, dy); RefreshMoveValidity(); _lastLookMousePosition = Input.mousePosition; return; }
            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter)) { ConfirmMoveTarget(); return; }
            if (Input.GetMouseButtonDown(0)) { if (TryUpdateThrowCursorFromMouse(false)) { RefreshMoveValidity(); ConfirmMoveTarget(); } return; }
            if (TryUpdateThrowCursorFromMouse(true)) RefreshMoveValidity();
        }

        void ConfirmMoveTarget()
        {
            int x = _worldCursorState.X, y = _worldCursorState.Y;
            if (!HeldFixtureActions.CanMoveTo(_moveActor, _moveFixture, _moveZone, x, y, out string code))
            {
                // Red: say why, and stay so another cell can be chosen.
                MessageLog.Add(HeldFixtureActions.Reason(code, PackableFixtureRegistry.Get(_moveFixture?.GetPart<PackableFixturePart>()?.Kind)));
                return;
            }
            var fixture = _moveFixture; var zone = _moveZone; var command = HeldFixtureActions.MoveCommand(zone, fixture, x, y);
            ExitMoveTargeting();
            var result = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(fixture, command), PlayerEntity, zone);
            if (result.Success) { EndTurnAndProcess(); RequestZoneRedraw("World.MoveFixture"); }
        }
    }
}
