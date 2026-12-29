        internal const string AimPanels = "AimPanels";

        // A short-lived list of physical pieces, beginning with the one chosen
        // in the pack. A new arrival never joins a running placement.
        internal sealed class PanelRun
        {
            readonly List<(Entity piece, string id, int serial)> pieces = new();
            readonly Entity actor;
            readonly Zone zone;
            readonly Cell origin;
            readonly string key;
            int next;
            internal int Left => pieces.Count - next;
            internal Entity Piece => Left > 0 ? pieces[next].piece : null;
            internal PanelRun(Entity actor, Entity selected)
            {
                this.actor = actor;
                zone = actor?.SpatialZone;
                origin = zone?.GetEntityCell(actor);
                if (origin == null || (key = InventoryItemGroups.PackedPanelKey(actor, selected)) == null) return;
                void Pin(Entity e) => pieces.Add((e, e.ID, e.GetPart<PackableFixturePart>().PlacementSerial));
                Pin(selected);
                foreach (var e in actor.GetPart<InventoryPart>().Objects)
                    if (e != selected && e?.BlueprintName == selected.BlueprintName
                        && InventoryItemGroups.PackedPanelKey(actor, e) == key) Pin(e);
            }

            internal bool Current(Entity player, Zone area)
            {
                if (Left == 0 || actor != player || zone != area || zone.GetEntityCell(actor) != origin
                    || !WorldResourceActions.ActorCurrent(actor, zone)
                    || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return false;
                var (piece, id, serial) = pieces[next];
                return piece.ID == id && piece.GetPart<PackableFixturePart>()?.PlacementSerial == serial
                    && InventoryItemGroups.PackedPanelKey(actor, piece) == key;
            }

            internal string Quote(Cell cell, out string reason)
            {
                reason = "Choose a visible square beside you.";
                if (cell == null || cell.ParentZone != zone || !RouteWorkMenu.Visible(cell) || cell == origin
                    || Math.Abs(cell.X - origin.X) > 1 || Math.Abs(cell.Y - origin.Y) > 1 || !Current(actor, zone)) return null;
                var def = PackableFixtureRegistry.Get(Piece.GetPart<PackableFixturePart>().Kind);
                var result = PlacementCheck.Evaluate(WorldLocationContext.For(zone), zone, cell.X, cell.Y, def.Spec, Piece, requireVisibleIntake: true);
                if (!result.Ok) { reason = Reason(result.First, def); return null; }
                reason = null;
                return SetDownCommand(zone, origin, cell.X, cell.Y, Piece);
            }

            internal bool Advance(Cell target)
            {
                if (Piece == null || zone.GetEntityCell(Piece) != target || !IsPlayerHeld(Piece)
                    || Piece.GetPart<PackableFixturePart>().PlacementSerial != unchecked(pieces[next].serial + 1)) return false;
                next++;
                return Current(actor, zone);
            }
        }

