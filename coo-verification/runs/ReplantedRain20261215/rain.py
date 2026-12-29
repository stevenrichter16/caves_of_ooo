from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Farming/CropRain.cs')
s=p.read_text();i=s.index('        internal static string Examine');j=s.index('        internal static bool Retain',i)
p.write_text(s[:i]+'''        internal static string Examine(CropPart crop, Zone zone, Cell cell, int moisture)
        {
            int tick = WorldClock.CurrentTick;
            var weather = RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion);
            if (!weather.Valid || !weather.Raining || CultivatedSoilPart.ExactBed(zone, cell) is not { } bed) return "";
            if (cell.IsInterior) return " The roof keeps rain off this bed.";

            // A bed can spend its rain on an earlier crop. A crop's receipt
            // from an earlier shower says nothing about the current one.
            if (bed.LastNaturalRainWindow == weather.Window)
            {
                int received = crop.LastNaturalRainWorldTick;
                if (moisture > 0 && received >= 0 && received <= tick
                    && received / RegionalWeather.WindowTicks == weather.Window)
                    return " Rain reached this crop.";
                return " This shower won't water this bed again.";
            }
            if (bed.LastNaturalRainWindow < -1 || bed.LastNaturalRainWindow > weather.Window) return "";
            return " This bed is open to the shower.";
        }

'''+s[j:])
p=Path('Assets/Scripts/Gameplay/Farming/CropPart.cs')
s=p.read_text()
s=s.replace('''                + " Conjure Rain nearby to water this crop, or use a carried vessel of clean water on a prepared bed. "
                + (HarvestAtMaturity ? "At maturity, harvest onto the ground or directly into your pack."
                    : "At maturity, produce falls here to pick up.")
                + CropRain.Examine(this, zone, cell);''','''                + CropRain.Examine(this, zone, cell, moisture)
                + (moisture >= remaining ? "" : " Conjure Rain nearby, or use a vessel of clean water on a prepared bed.")
                + (HarvestAtMaturity ? " At maturity, harvest onto the ground or directly into your pack."
                    : " At maturity, produce falls here to pick up.");''')
assert 'cell, moisture)' in s
p.write_text(s)
