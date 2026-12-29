from pathlib import Path
f=Path('Assets/Scripts/Gameplay/Look/CellStatusReadout.cs')
s=f.read_text()
a=s.index('        private static string EstimateFlameTurns(');b=s.index('        private static string FormatFlameTurns(',a)
method=s[a:b]
method=method.replace('            // Destructive combustion','''            var estimate = PredictFlame(owner, fire, fuel, heat, fuel.FuelMass);
            return estimate.turns.HasValue ? FormatFlameTurns(estimate.turns.Value) : estimate.fallback;
        }

        // Compare feeding with leaving the same burning fire alone. Both choices
        // advance the same clock. A capped or unknown horizon is not a count.
        internal static int? ExtraFlameTurns(CampfirePart fire, FuelPart fuel, float filled)
        {
            var owner = fire.ParentEntity;
            var heat = owner.GetPart<ThermalPart>();
            if (heat == null || !CampfireWorkActions.Hot(fire)
                || !WorldResourceActions.Finite(filled) || filled <= fuel.FuelMass || filled > fuel.MaxFuel)
                return null;
            int? now = PredictFlame(owner, fire, fuel, heat, fuel.FuelMass).turns;
            return now.HasValue ? PredictFlame(owner, fire, fuel, heat, filled).turns - now : null;
        }

        private static (int? turns, string fallback) PredictFlame(Entity owner, CampfirePart fire, FuelPart fuel, ThermalPart heat, float amount)
        {
            // Destructive combustion''')
i=method.index('            // Destructive combustion')
import re
tail=method[i:].replace('fuel.FuelMass','amount').replace('return "unavailable";','return (null, "unavailable");').replace('return "0 turns";','return (0, null);').replace('return "indefinite";','return (null, "indefinite");')
tail=re.sub(r'return FormatFlameTurns\((.+?)\);',r'return (\1, null);',tail)
tail=tail.replace('return "at least " + predictionLimit.ToString(CultureInfo.InvariantCulture) + " turns";','return (null, "at least " + predictionLimit.ToString(CultureInfo.InvariantCulture) + " turns");')
f.write_text(s[:a]+method[:i]+tail+s[b:])
