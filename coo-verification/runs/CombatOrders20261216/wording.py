from pathlib import Path
import sys
cc,xc,te,tm=map(Path,sys.argv[1:])
def rep(t,a,b):
 assert t.count(a)==1,a
 return t.replace(a,b)
t=te.read_text();te.write_text(rep(t,'private static bool ReadBottle(TonicPart tonic, out string name)','internal static bool ReadBottle(TonicPart tonic, out string name)'))
t=cc.read_text()
t=rep(t,'        internal static string Hint(Entity patient, TonicPart dose, string other = null)','''        internal const string NoContainer = "This dose can't return its container. Choose another remedy.";

        internal static bool TryHint(Entity patient, TonicPart dose, string other, out string hint)''')
t=rep(t,'            string hint = "1 turn.";','            hint = "1 turn.";')
t=rep(t,'''            if (dose is { Drink: true, IsPreparedFood: false })
                hint += " You keep the empty flask.";''','''            if (dose is { Drink: true, IsPreparedFood: false })
            {
                if (!TonicExamineService.ReadBottle(dose, out string name) || name == null)
                {
                    hint = NoContainer;
                    return false;
                }
                hint += $" You keep the empty {name}.";
            }''')
t=rep(t,'            return hint;','            return true;')
t=rep(t,'''                var choice = DescribeAction(item, target, payload);
                actions.AddActionWithHint(payload.Meal ? "ShareMeal" : "TreatCompanion",
                    choice.Display, command, choice.Hint, ''','''                var choice = DescribeAction(item, target, payload);
                string name = payload.Meal ? "ShareMeal" : "TreatCompanion";
                if (!choice.Available)
                {
                    actions.AddDisabled(name, choice.Display, "care-container", choice.Hint, priority: 18)
                        .AtVisibleEntity(zone, target);
                    continue;
                }
                actions.AddActionWithHint(name, choice.Display, command, choice.Hint, ''')
t=rep(t,'''            var choice = DescribeAction(item, target, payload);
            return item.GetDisplayName()''','''            var choice = DescribeAction(item, target, payload);
            if (!choice.Available) return null;
            return item.GetDisplayName()''')
t=rep(t,'static (string Display, string Hint) DescribeAction','static (string Display, string Hint, bool Available) DescribeAction')
t=rep(t,'''            var hint = FirstAidPreview.Hint(target, dose, detail);''','''            string verb = payload.Meal ? "share with " : "treat ";
            string action = verb + target.GetDisplayName();
            if (!FirstAidPreview.TryHint(target, dose, detail, out string hint))
                return (action, hint, false);''')
t=rep(t,'''            string verb = payload.Meal ? "share with " : "treat ";
            return ($"{verb}{target.GetDisplayName()} (1 item, {result})", hint);''','''            return ($"{action} (1 item, {result})", hint, true);''')
cc.write_text(t)
t=xc.read_text()
t=rep(t,'''                string gain = FirstAidPreview.Gain(ParentEntity, dose?.Healing);
                if (gain != null) display += " - " + gain;
                string hint = FirstAidPreview.Hint(ParentEntity, dose,
                    dressing ? "Treats ordinary poison and bleeding." : null);''','''                string other = dressing ? "Treats ordinary poison and bleeding." : null;
                if (!FirstAidPreview.TryHint(ParentEntity, dose, other, out string hint))
                {
                    a?.AddDisabled(command, display, "care-container", hint, priority: 24);
                    continue;
                }
                string gain = FirstAidPreview.Gain(ParentEntity, dose?.Healing);
                if (gain != null) display += " - " + gain;''')
xc.write_text(t)
t=tm.read_text()
t=rep(t,'''            var menu = Actions(tonic).Where(CareAction).ToArray();
            Assert.That(menu.All(c => !c.Hint.Contains("You keep") && !c.Display.Contains("HP now")), Is.True);''','''            var refusal = Actions(tonic).Single(c => c.DisabledCode == "care-container");
            Assert.That(refusal.Display, Does.Not.Contain("HP now"));
            Assert.That(refusal.DisabledReason, Does.Contain("another remedy"));
            Assert.Null(CompanionCareActions.DescribeSelection(Actor, tonic, Zone, command));''')
tm.write_text(t)
