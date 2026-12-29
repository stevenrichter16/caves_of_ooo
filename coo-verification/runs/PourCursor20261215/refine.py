from pathlib import Path
ui,inp,picker,pad,cursor,renderer,vessel,service,*tests=[Path(x) for x in (Path(__file__).parent/'owned').read_text().splitlines()]
def sub(p,a,b):
 s=p.read_text();assert s.count(a)==1,(p,a);p.write_text(s.replace(a,b))
sub(picker,'new LookSnapshot(cursor.X, cursor.Y, "Pour on ground", where, lines, null, cell)', 'new LookSnapshot(cursor.X, cursor.Y, "Pour on ground - " + where, amount + " " + name, lines, null, seen ? cell : null)')
sub(picker,'            if (TryUpdateThrowCursorFromMouse(true)) RefreshPourPreview();','''            var cell = CurrentZone.GetCell(_worldCursorState.X, _worldCursorState.Y);
            if (TryUpdateThrowCursorFromMouse(true)
                || (cell != null && cell.IsVisible && cell.Explored) != (_worldCursorState.PlaceFocus?.Cell != null))
                RefreshPourPreview();''')
sub(renderer,'''                    if (place != null && cell != null && ReferenceEquals(place.Cell, cell)
                        && place.X == x && place.Y == y && cell.IsVisible && cell.Explored)''','''                    // A blind picker can show controls without a cell or target.
                    // Drop a previously visible quote immediately on sight loss.
                    if (place != null && cell != null && place.X == x && place.Y == y
                        && (cell.IsVisible && cell.Explored ? ReferenceEquals(place.Cell, cell)
                            : place.Cell == null && place.PrimaryEntity == null))''')
sub(tests[0], '                if (cursor.Active) Call(input, "CancelPourTargeting");','''                if (condition == "unseen")
                {
                    Assert.IsNull(cursor.PlaceFocus.Cell);
                    Assert.IsNull(cursor.PlaceFocus.PrimaryEntity);
                    StringAssert.Contains("Choose a visible tile.", string.Join(" ", cursor.PlaceFocus.DetailLines));
                }
                if (cursor.Active) Call(input, "CancelPourTargeting");''')
