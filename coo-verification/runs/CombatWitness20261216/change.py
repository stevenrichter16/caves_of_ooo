from pathlib import Path
import sys
tc,cc,xc,ui=map(Path,sys.argv[1:])
def sub(t,a,b):
 assert t.count(a)==1,a
 return t.replace(a,b)
t=tc.read_text()
p=t.index('    /// <summary>')
t=t[:p]+'''    // Preview the same change to BaseValue that a dose or a shared meal
    // actually makes. Penalties can leave HP missing even at the base cap.
    internal static class HealthRestoration
    {
        internal static int Apply(Stat hp, int amount)
        {
            if (amount <= 0) return 0;
            int before = hp.Value;
            hp.BaseValue = (int)Math.Min(hp.Max, (long)hp.BaseValue + amount);
            return hp.Value - before;
        }

        internal static bool TryRange(Stat hp, string roll, out int low, out int high)
        {
            low = high = 0;
            if (hp == null || string.IsNullOrEmpty(roll)
                || !DiceRoller.TryGetHealingRange(roll, out int min, out int max)) return false;
            low = Apply(new Stat(hp), min);
            high = Apply(new Stat(hp), max);
            return true;
        }
    }

'''+t[p:]
a=t.index('            if (IsPreparedFood || string.IsNullOrEmpty(Healing)')
b=t.index('            string amount =',a)
t=t[:a]+'''            if (IsPreparedFood || actor?.GetStat("Hitpoints") is not Stat hp
                || !HealthRestoration.TryRange(hp, Healing, out int min, out int max)) return null;

'''+t[b:]
a=t.index('        static int RestoreHealth(')
b=t.index('        private void ApplyHealing(',a)
t=t[:a]+t[b:]
t=sub(t,'int actual = RestoreHealth(hp, healed);','int actual = HealthRestoration.Apply(hp, healed);')
tc.write_text(t)
t=cc.read_text()
p=t.index('    /// <summary>Paid, adjacent care')
t=t[:p]+'''    // The person receiving care determines the amount. A future cache
    // serving has no recipient yet and keeps the uncapped serving range.
    internal static class FirstAidPreview
    {
        internal static string Gain(Entity patient, string roll)
        {
            if (!HealthRestoration.TryRange(patient.GetStat("Hitpoints"), roll, out int low, out int high)
                || high <= 0) return null;
            return low == high ? $"heal {high} HP now" : $"heal {low} to {high} HP now";
        }

        internal static string Hint(Entity patient, TonicPart dose, string other = null)
        {
            var cure = dose?.ParentEntity?.GetPart<CureTonicPart>();
            string hint = "1 turn.";
            if (!string.IsNullOrEmpty(other)) hint += " " + other;
            if (cure?.UseHint != null)
                hint += " " + (cure.CureEffect == nameof(BurningEffect)
                    ? "Extinguishes burning and cools the patient." : cure.UseHint);
            if (dose is { Drink: true, IsPreparedFood: false })
                hint += " You keep the empty flask.";
            if (!string.IsNullOrEmpty(dose?.Healing) && patient.GetEffect<BleedingEffect>() != null
                && cure?.CureEffect != nameof(BleedingEffect) && cure?.CureEffect != "All")
                hint += " Won't stop bleeding.";
            return hint;
        }
    }

'''+t[p:]
t=sub(t,'''                actions.AddAction(payload.Meal ? "ShareMeal" : "TreatCompanion",
                    DescribeAction(target, payload), command, ''','''                var choice = DescribeAction(item, target, payload);
                actions.AddActionWithHint(payload.Meal ? "ShareMeal" : "TreatCompanion",
                    choice.Display, command, choice.Hint, ''')
t=sub(t,'''            return item.GetDisplayName() + "\\n\\n" + DescribeAction(target, payload)
''','''            var choice = DescribeAction(item, target, payload);
            return item.GetDisplayName() + "\\n\\n" + choice.Display + "\\n" + choice.Hint
''')
a=t.index('        static string DescribeAction(')
b=t.index('        static Payload HealingMeal(',a)
t=t[:a]+'''        static (string Display, string Hint) DescribeAction(Entity item, Entity target, Payload payload)
        {
            var gain = FirstAidPreview.Gain(target, payload.Healing);
            string detail = payload.Kind switch
            {
                "Food" => payload.Description + ".",
                "FieldMeal" => "Stops one bleed.",
                _ => null
            };
            // Meal and dressing actions must ignore any unrelated tonic on the same item.
            var dose = payload.Kind == "Tonic" ? item.GetPart<TonicPart>() : null;
            var hint = FirstAidPreview.Hint(target, dose, detail);
            if (payload.Meal && payload.Kind != "FieldMeal" && target.GetEffect<BleedingEffect>() != null)
                hint += " Won't stop bleeding.";
            string result = gain ?? (payload.Kind == "FieldMeal" ? "stop one bleed" : payload.Description);
            string verb = payload.Meal ? "share with " : "treat ";
            return ($"{verb}{target.GetDisplayName()} (1 item, {result})", hint);
        }

'''+t[b:]
t=sub(t,'''                var hp = target.GetStat("Hitpoints"); int before = hp.Value;
                TrackMutation(target, null, tx, () => hp.BaseValue = (int)Math.Min((long)hp.Max,
                    (long)hp.BaseValue + Math.Max(0, DiceRoller.Roll(payload.Healing, new Random()))));
                healed = hp.Value - before; benefited |= healed > 0;
''','''                var hp = target.GetStat("Hitpoints");
                TrackMutation(target, null, tx, () =>
                    healed = HealthRestoration.Apply(hp, DiceRoller.Roll(payload.Healing, new Random())));
                benefited |= healed > 0;
''')
cc.write_text(t)
t=xc.read_text()
t=sub(t,'''                Offer(a, "treat with " + InventoryPart.GetUnitDisplayName(item) + " (1)", SecondExplorationActions.Choice(Treat, item));''','''            {
                string command = SecondExplorationActions.Choice(Treat, item);
                bool dressing = item.BlueprintName == "SoddenFieldDressing";
                var dose = dressing ? null : item.GetPart<TonicPart>();
                string display = "treat with " + InventoryPart.GetUnitDisplayName(item) + " (1)";
                string gain = FirstAidPreview.Gain(ParentEntity, dose?.Healing);
                if (gain != null) display += " - " + gain;
                string hint = FirstAidPreview.Hint(ParentEntity, dose,
                    dressing ? "Treats ordinary poison and bleeding." : null);
                a?.AddActionWithHint(command, display, command, hint, priority: 24);
            }''')
t=sub(t,'        const string Treat = "TreatPatient";','''        const string Treat = "TreatPatient";
        public static bool IsTreatment(string command) => command?.StartsWith(Treat + "|", StringComparison.Ordinal) == true;''')
xc.write_text(t)
t=ui.read_text()
t=sub(t,'''                || fresh.Command == TakeOneWorldCommand)''','''                || fresh.Command == TakeOneWorldCommand || CivilianAidPart.IsTreatment(fresh.Command)
                || CompanionCareActions.IsCommand(fresh.Command))''')
ui.write_text(t)
