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
            var lines = new System.Collections.Generic.List<string> { amount + " " + name };
            if (!valid) lines.Add(!seen ? "Choose a visible tile." : quote?.DisabledReason ?? "Cannot pour here. Try another tile.");
            else if (!string.IsNullOrEmpty(quote.Hint)) lines.Add(quote.Hint);
            bool pad = NativeGamepadInput.IsConnected;
            if (_pour.Volume > 1)
                lines.Add((pad ? "Y" : "Tab / right click") + (_pourAll ? ": use one" : ": use all"));
            lines.Add(pad ? "A / RT: pour | B: cancel" : "Enter: pour | Esc: cancel");
            var focus = new LookSnapshot(cursor.X, cursor.Y, "Pour on ground", where, lines, null, cell);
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
            if (TryUpdateThrowCursorFromMouse(true)) RefreshPourPreview();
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

