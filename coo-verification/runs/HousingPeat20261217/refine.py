from pathlib import Path
import sys
p,u=map(Path,sys.argv[1:])
s=p.read_text()
def change(a,b):
 global s
 assert s.count(a)==1,a
 s=s.replace(a,b)
change('internal bool Reader, Rock;', 'internal bool Reader, Rock, InPlace, ThinShade, WallAtDoor, Threshold;')
change('internal bool Restricted;', 'internal bool Restricted, ThinShade, WallAtDoor;')
change('|| item.HasEffect<BrokenEffect>()','|| (mark != \'A\' && item.HasEffect<BrokenEffect>())')
change("fitting.Kind == CampKinds.Awning && item.GetPart<ShadePart>()?.IntactCanopy() == true","fitting.Kind == CampKinds.Awning && item.HasPart<ShadePart>()")
change('bool path = mark == \'o\', match = false, obstruction', 'bool path = mark == \'o\', obstruction')
change('if (!path && Fits(item, mark)) { match = true; continue; }','''if (!path && Fits(item, mark))
                {
                    tile.InPlace = true;
                    if (mark == 'A') tile.ThinShade = !item.GetPart<ShadePart>().IntactCanopy();
                    continue;
                }
                if (mark == 'D' && Fits(item, '#')) tile.WallAtDoor = true;
                if (path && item.HasPart<DoorPart>()) tile.Threshold = true;''')
change('|| item.GetPart<DoorPart>()?.IsClosed == true || item.HasTag("Creature");','''|| item.GetPart<DoorPart>()?.IsClosed == true || item.HasTag("Creature")
                    || item.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true;''')
change('obstruction |= blocks || reserved || !item.HasTag("Terrain");','''obstruction |= blocks || reserved || !item.HasTag("Terrain")
                    || (mark == 'D' && !DoorPart.IsBareGround(item));''')
change('else if (match) tile.State', 'else if (tile.InPlace) tile.State')
change('            for (int y = 0; y < Size; y++)\n            for (int x = 0; x < Size; x++)\n            {\n                var mark','''            int landingX = 0, landingY = 0;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var mark''')
change("                view.Approach = Read(left + x + dx, top + y + dy, 'o').State;\n            }",'''                var step = Read(left + x + dx, top + y + dy, 'o');
                view.Approach = step.Threshold ? State.Blocked : step.State;
                landingX = x - dx;
                landingY = y - dy;
            }
            // A landing must remain usable if the neighbouring door closes.
            var inside = view.Tiles[landingX, landingY];
            if (inside.Threshold) inside.State = State.Blocked;''')
change('if (!Rock(x,y)) continue;', 'if (view.Restricted || !Rock(x,y)) continue;')
change('if (tile.State == State.Here) view.Here++;','''if (tile.InPlace) view.Here++;
                view.ThinShade |= tile.ThinShade;
                view.WallAtDoor |= tile.WallAtDoor;''')
change('tile => tile.State is State.Here or State.Stone','tile => tile.InPlace || tile.State == State.Stone')
change('                int missing = Math.Max', '''                if (here == 0 && part.Mark == 'A' && part.Note == "shade only") view.ThinShade = true;
                int missing = Math.Max''')
p.write_text(s)
s=u.read_text()
change('            string name = _site.Size == 4 ? "Trail hut" : "Workroom";','''            bool pad = NativeGamepadInput.IsConnected;
            string name = _itemActionPopup.Item.GetDisplayName();''')
change('state == SiteState.Here ? "Built" : state == SiteState.Move ? "Step off" : state.ToString();','''state switch
                {
                    SiteState.Here => tile.ThinShade ? "Torn" : "Built",
                    SiteState.Hazard when tile.InPlace => "Hazard",
                    SiteState.Move => "Step off",
                    SiteState.Blocked when tile.WallAtDoor => "Wall",
                    _ => state.ToString()
                };''')
change('                    SiteState.Hazard when tile.InPlace => "Hazard",\n','')
change('string stock = unknown ? "Check unseen squares before buying." : extra == 0 ? "No extra parts needed"\n                : $"Bring {extra} more " + (extra == 1 ? "part" : "parts") + " for this layout.";','''string stock = view.Restricted ? "You can’t build in this area."
                : unknown ? "Check unseen squares before buying." : extra == 0 ? "No extra parts needed"
                : $"Short by {extra} " + (extra == 1 ? "part" : "parts") + " for this layout.";''')
change('stock, extra == 0 ? LGreen : LGold','stock, view.Restricted ? LRed : extra == 0 ? LGreen : LGold')
change('string check = view.Restricted ? "You can’t build in this area."','''string check = view.Restricted ? "Try a clearing outside town."
                : view.WallAtDoor ? "Try moving the wall at the doorway."''')
change('check, view.Restricted ? LRed : LInk','check, LInk')
change('            LLabel(new Rect(left, 546, 476, 30), "Use C beside each site to check placement.", LMuted, 18);','''            if (view.ThinShade) LLabel(new Rect(left, 542, 476, 26), "Torn awning gives shade only.", LGold, 18);
            string hint = view.Restricted ? "Read the plan to price the parts."
                : pad ? "Interact beside each site to check placement." : "Use C beside each site to check placement.";
            LLabel(new Rect(left, 575, 476, 26), hint, LMuted, 18);''')
change('"Read the plan to price the parts."','"Read the plan for the full packing list."')
change('"Move with arrows", LMuted','pad ? "Move with D-pad" : "Move with arrows", LMuted')
change('"Rotate  [Enter]", 0','pad ? "A   Rotate" : "Rotate  [Enter]", 0')
change('"Back  [Esc]", 5','pad ? "B   Back" : "Back  [Esc]", 5')
u.write_text(s)
