            // Only suggest a next attempt. Neither a lift nor an open door proves a detour.
            string RefitHint(Cell target)
            {
                Entity At(int x, int y)
                {
                    var cell = zone.GetCell(origin.X + x, origin.Y + y);
                    if (!RouteWorkMenu.Visible(cell)) return null;
                    foreach (var e in cell.Occupants)
                        if (PackableFixturePart.IsStructure(e) && WorldResourceActions.DisclosedGroundOccupant(e, zone, cell))
                            return e;
                    return null;
                }
                bool Panel(Entity e) => e != null && !PackableFixturePart.IsDoorway(e);
                bool Removable(Entity e) => IsPlayerHeld(e) && CanLift(actor, e);
                int dx = target.X - origin.X, dy = target.Y - origin.Y;
                if (dx != 0 && dy != 0)
                {
                    var vertical = At(0, dy);
                    var horizontal = At(dx, 0);
                    if (!Panel(vertical) || !Panel(horizontal)) return null;
                    string side = Removable(vertical) ? SoundingRodPart.Bearing(0, dy)
                        : Removable(horizontal) ? SoundingRodPart.Bearing(dx, 0) : null;
                    return side == null ? null : $"Try taking up the {side} panel. Fit the corner first.";
                }

                // A straight gap flanked by a panel and a closed door within reach.
                var a = At(dx - dy, dy + dx);
                var b = At(dx + dy, dy - dx);
                var door = Panel(a) ? b : Panel(b) ? a : null;
                if (!PackableFixturePart.IsDoorway(door) || !IsPlayerHeld(door)
                    || door.GetPart<DoorPart>()?.IsClosed != true || ObstructedDoor(door, zone, zone.GetEntityCell(door))) return null;
                var at = zone.GetEntityCell(door);
                string bearing = SoundingRodPart.Bearing(at.X - origin.X, at.Y - origin.Y);
                return $"Try opening the {bearing} door to see a way around.";
            }

