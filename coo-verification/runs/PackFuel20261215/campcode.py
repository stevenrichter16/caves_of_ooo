from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Installations/HeldFixtureActions.cs')
s=p.read_text()
s=s.replace('        const string SetDownPrefix', '''        const string NoTraySite = "no-tray-site";
        const string SetDownPrefix''',1)
s=s.replace('                case PlacementCheck.Ground:', '''                case NoTraySite: return "No open spot near a source. Move closer to a vent or use Set down to place a tray by hand.";
                case PlacementCheck.Ground:''',1)
s=s.replace('            int legal = 0; string firstReason = null;', '''            int legal = 0, campSpots = 0; string firstReason = null;
            bool tray = part.Kind == CampKinds.Tray;
            bool fullView = true;''',1)
s=s.replace('''                var result = batch.Evaluate(x, y, def.Spec, kit, requireVisibleIntake: true);''','''                if (!RouteWorkMenu.Visible(zone.GetCell(x, y))) fullView = false;
                var result = batch.Evaluate(x, y, def.Spec, kit, requireVisibleIntake: true);''',1)
s=s.replace('''                actions.AddAction("SetDownFixture", "set down " + d.label + Hint(part.Kind, zone, x, y),''','''                string hint;
                if (tray)
                {
                    // A hidden source must not change the label, count or availability.
                    if (!CanSurveyTraySite(zone, x, y)) { fullView = false; hint = ""; }
                    else if (ProofingSources.Find(zone, zone.GetCell(x, y), out var element) != null)
                    { campSpots++; hint = " (catches " + element.Label + ")"; }
                    else hint = " (nothing to catch here)";
                }
                else { campSpots++; hint = Hint(part.Kind, zone, x, y); }
                actions.AddAction("SetDownFixture", "set down " + d.label + hint,''',1)
i=s.index('            int kits = CarriedKits(actor).Count;')
j=s.index('        /// <summary>Where the kit',i)
s=s[:i]+'''            var kits = CarriedKits(actor);
            if (kits.Count < 2) return;

            // These are possible sites now, not a guarantee about later kits once the first is down.
            bool sameKind = kits.All(k => k.GetPart<PackableFixturePart>().Kind == part.Kind);
            string label = "make camp here (" + kits.Count + " kits)";
            InventoryAction camp;
            if (sameKind && fullView && tray && campSpots == 0)
                camp = actions.AddDisabled("MakeCamp", label, NoTraySite, Reason(NoTraySite), '\\0', 18);
            else
            {
                string guide = sameKind && fullView
                    ? N(campSpots) + (campSpots == 1 ? " spot" : " spots") + (tray ? " near a source." : " nearby.")
                    : "Set up the kits that fit." + (kits.Any(k => k.GetPart<PackableFixturePart>().Kind == CampKinds.Tray) ? " Trays need a nearby source." : "");
                camp = actions.AddActionWithHint("MakeCamp", label, MakeCampPrefix + Uri.EscapeDataString(zone.ZoneID ?? "") + "|" + N(origin.X) + "|" + N(origin.Y) + "|" + kit.ID,
                    guide + " Spare kits stay packed. One turn.", '\\0', 18, false, ActionTime.OneAction);
            }
            camp.AtCell(origin.X, origin.Y).Shared = true;
        }

        static bool CanSurveyTraySite(Zone zone, int x, int y)
        {
            int reach = ProofingSources.Reach;
            for (int sy = y - reach; sy <= y + reach; sy++)
                for (int sx = x - reach; sx <= x + reach; sx++)
                    if (!RouteWorkMenu.Visible(zone.GetCell(sx, sy))) return false;
            return true;
        }

'''+s[j:]
a=s.index('            // A tray\'s cell says')
b=s.index('            if (kind != CampKinds.Still',a)
s=s[:a]+s[b:]
s=s.replace('int placed = 0; var names = new List<string>(); string firstRefusal = null;', '''int placed = 0; var packed = new List<string>(); string firstRefusal = null;''')
s=s.replace('int bx = int.MinValue, by = int.MinValue; bool preferred = false;', '''int bx = int.MinValue, by = int.MinValue; bool preferred = false;
                string limit = null;
                bool missingSource = false;''',1)
s=s.replace('''                    if (!verdict.Ok) { firstRefusal ??= verdict.Reasons.FirstOrDefault(); continue; }''','''                    if (!verdict.Ok)
                    {
                        firstRefusal ??= verdict.First;
                        if (verdict.Reasons.Contains(PlacementCheck.CapZone)) limit = PlacementCheck.CapZone;
                        else if (verdict.Reasons.Contains(PlacementCheck.CapWorld)) limit = PlacementCheck.CapWorld;
                        continue;
                    }''',1)
s=s.replace('''if (part.Kind == CampKinds.Tray && ProofingSources.Find(zone, zone.GetCell(x, y), out _) == null) continue;''','''if (part.Kind == CampKinds.Tray && ProofingSources.Find(zone, zone.GetCell(x, y), out _) == null)
                    { missingSource = true; continue; }''',1)
s=s.replace('''                if (bx == int.MinValue) continue;   // no legal cell for this kit: it stays in the pack''','''                if (bx == int.MinValue)
                {
                    if (missingSource) firstRefusal = NoTraySite;
                    string why = limit != null ? Reason(limit)
                        : missingSource ? "No open spot near a source."
                        : def.GroundClass == PlacementCheck.ShoreGround || def.GroundClass == PlacementCheck.IntakeGround
                            ? Reason(PlacementCheck.ClassSpecific, def) : "Try more open ground.";
                    packed.Add(kit.GetDisplayName() + " could not be set down. " + why);
                    continue;
                }''',1)
s=s.replace('placed++; names.Add(kit.GetDisplayName());','placed++;',1)
i=s.index('            int total = placed, carried = kits.Count;')
j=s.index('            return true;',i)
s=s[:i]+'''            tx.AfterCommit(() =>
            {
                MessageLog.Add("You make camp.");
                foreach (var group in packed.GroupBy(line => line))
                    MessageLog.Add("Still packed: " + (group.Count() > 1 ? N(group.Count()) + " × " : "") + group.Key);
            });
'''+s[j:]
p.write_text(s)
p=Path('Assets/Tests/EditMode/Gameplay/World/SettlingTrayTests.cs')
s=p.read_text().replace('            Source("FrostVent"); var kit = Carry("CampSettlingTray"); var rows = SetDownRows(kit);','''            for (int x = AX - 3; x <= AX + 3; x++)
                for (int y = AY - 3; y <= AY + 3; y++)
                    wild.GetCell(x, y).IsVisible = wild.GetCell(x, y).Explored = true;
            Source("FrostVent"); var kit = Carry("CampSettlingTray"); var rows = SetDownRows(kit);''')
p.write_text(s)
