from pathlib import Path
import sys
p=Path(sys.argv[1]);root=Path(__file__).parent
s=p.read_text()
a=s.index('            foreach (var e in list)',s.index('public static string Status('))
b=s.index('        /// <summary>',a)
s=s[:a]+'''            foreach (var e in list)
                if (Detail(e, showEmpty: false) is string detail) parts.Add(detail);
            return parts.Count == 0 ? "" : " As you left it: " + string.Join(", ", parts) + ".";
        }

        static string Detail(Entity e, bool showEmpty)
        {
            string kind = e.GetPart<PackableFixturePart>()?.Kind;
            if (kind == CampKinds.Hearth && e.GetPart<FuelPart>() is FuelPart fuel && e.GetPart<ThermalPart>() is ThermalPart heat)
            {
                bool lit = heat.Temperature >= CookingService.MinimumFiniteCookingTemperature && fuel.FuelMass > 0;
                int amount = (int)Math.Floor(fuel.FuelMass);
                if (lit) return "hearth lit, " + amount + " fuel";
                if (amount > 0) return "hearth cold, " + amount + " fuel";
            }
            // Project the existing catch without collecting it or advancing an unloaded zone.
            else if (kind is CampKinds.FishTrap or CampKinds.WovenFishTrap && e.GetPart<FishTrapPart>() is FishTrapPart trap)
            {
                int fish = trap.HeldNow(e.SpatialZone, WorldClock.CurrentTick);
                if (fish > 0) return "fish trap holds " + fish + " by now";
            }
            else if (kind == CampKinds.Tray && e.GetPart<SettlingTrayPart>() is SettlingTrayPart tray)
            {
                int caught = tray.HeldNow(e.SpatialZone, WorldClock.CurrentTick);
                if (caught > 0) return "settling tray holds " + caught + " by now";
            }
            else if (kind is CampKinds.Box or CampKinds.Chest && e.GetPart<ContainerPart>() is ContainerPart box)
            {
                long things = 0;
                foreach (var item in box.Contents) things += item.GetPart<StackerPart>()?.StackCount ?? 1;
                string vessel = kind == CampKinds.Chest ? "chest" : "box";
                if (things > 0) return vessel + " holds " + things;
                if (showEmpty) return "empty " + vessel;
            }
            return null;
        }

'''+s[b:]
a=s.index('            var unnamed =',s.index('public static string ArrivalNote('))
b=s.index('        /// <summary>Called once',a)
s=s[:a]+(root/'sites.cs').read_text()+s[b:]
a=s.index('            var byZone =',s.index('public static List<string> MapNotes('))
b=s.index('            if (byZone.Count',a)
s=s[:a]+'''            var byZone = new Dictionary<string, (int dx, int dy, int z, List<HeldPlace> sites)>(StringComparer.Ordinal);
            foreach (var place in Enumerate(manager))
            {
                var (x, y, z) = WorldMap.FromZoneID(place.ZoneId);
                if (x < 0 || y < 0 || z < 0) continue;
                if (!byZone.TryGetValue(place.ZoneId, out var entry))
                    byZone[place.ZoneId] = entry = (x - fromX, y - fromY, z, new List<HeldPlace>());
                entry.sites.Add(place);
            }
'''+s[b:]
a=s.index('                var entry = byZone[order[i]];')
b=s.index('            }\n            int rest',a)
s=s[:a]+'''                var entry = byZone[order[i]];
                var report = Report(entry.sites);
                lines.Add("You keep " + report.things + ": " + Offset(entry.dx, entry.dy) + (entry.z != 0 ? ", below ground." : ".")
                    + report.status + Hunted(order[i]));
'''+s[b:]
p.write_text(s)
