        HeldFixtureActions.PanelRun _panels;
        bool _panelNeedsRelease;
        bool IsPanelTargeting => _panels != null && _worldCursorState.Active
            && _worldCursorState.Mode == WorldCursorMode.PlaceTarget;

        void BeginPanelTargeting(HeldFixtureActions.PanelRun panels)
        {
            if (!panels.Current(PlayerEntity, CurrentZone))
            {
                MessageLog.Add("Choose a whole wall panel from your pack.");
                return;
            }
            _panels = panels;
            _panelNeedsRelease = ThrowConfirmHeld();
            var here = CurrentZone.GetEntityCell(PlayerEntity);
            _worldCursorState.Activate(WorldCursorMode.PlaceTarget, CurrentZone, here.X, here.Y, here.X, here.Y, 1, true);
            _lastLookMousePosition = Input.mousePosition;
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
                _panels.Left + " in pack · 1 turn per panel",
                reason ?? "Place one panel here.",
                NativeGamepadInput.IsConnected ? "A to place · B to finish" : "Enter to place · Esc to finish"
            };
            var focus = new LookSnapshot(cursor.X, cursor.Y, "Build wall", _panels.Name, lines, null,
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
            if (_panelNeedsRelease && !ThrowConfirmHeld()) _panelNeedsRelease = false;
            if (GetAdjacentDirection(out int dx, out int dy))
            {
                MoveThrowCursor(dx, dy);
                _lastLookMousePosition = Input.mousePosition;
                RefreshPanelPreview();
                return;
            }
            if (!_panelNeedsRelease && (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter)
                || Input.GetMouseButtonDown(0) && TryUpdateThrowCursorFromMouse(false)))
            {
                ConfirmPanelTarget();
                return;
            }
            if (TryUpdateThrowCursorFromMouse(true)) RefreshPanelPreview();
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
                && panels.Advance(target) && panels.Current(PlayerEntity, CurrentZone)
                && !StairTravel.ShouldInterrupt(CurrentZone, PlayerEntity))
                RefreshPanelPreview();
            else
                ExitPanelTargeting();
        }

