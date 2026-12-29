from pathlib import Path
from sys import argv
d=Path(__file__).parent
skill,tests,natural,body,copy=[Path(l) for l in (d/'owned').read_text().splitlines()]
def replace(f,a,b):
 s=f.read_text();assert s.count(a)==1,(f,a);f.write_text(s.replace(a,b))
replace(natural,'DisplayName = name,','DisplayName = NaturalName(name),')
replace(natural,'        private static Entity CreateWeapon(','''        // Retain the original natural entity IDs. A marlback's rake is its claw,
        // not a tool another actor could disarm or pick up.
        private static string NaturalName(string name) => name switch
        {
            "digging rake" => "digging claw",
            "hooked digging rake" => "hooked digging claw",
            _ => name
        };

        internal static void RestoreClawName(BodyPart part)
        {
            string oldName = part.DefaultBehaviorBlueprint switch
            {
                "MarlbackRake" => "digging rake",
                "MarlbackGuardRake" => "hooked digging rake",
                _ => null
            };
            var attack = part._DefaultBehavior;
            if (oldName == null || attack == null || !attack.HasTag("Natural")
                || attack.BlueprintName != "NaturalWeapon_" + oldName) return;
            var render = attack.GetPart<RenderPart>();
            if (render?.DisplayName == oldName) render.DisplayName = NaturalName(oldName);
        }

        private static Entity CreateWeapon(''')
replace(body,'                if (part.DefaultBehaviorBlueprint == "ViperBite"','                NaturalWeaponFactory.RestoreClawName(part);\n                if (part.DefaultBehaviorBlueprint == "ViperBite"')
replace(skill,'// Find the target\'s first equipped melee weapon (preferring\n            // primary-hand). The Body.ForeachEquippedObject walk picks\n            // up every equipped item; we filter by MeleeWeaponPart.','// One held melee item in body order. Innate attacks stay attached.')
replace(skill,' + " has no weapon to disarm."',' + " has no weapon to disarm. Natural attacks cannot be disarmed."')
replace(skill,'            MessageLog.Add(actor.GetDisplayName() + " disarms " + target.GetDisplayName()\n                + "! The " + weaponEntity.GetDisplayName() + " clatters to the ground.");','''            string subject = actor.HasTag("Player") ? "You knock" : actor.GetDisplayName() + " knocks";
            string article = target.HasTag("Player") ? "your" : "the";
            MessageLog.Add($"{subject} {article} {weaponEntity.GetDisplayName()} to the ground.");''')
replace(copy,"Active ability: smack an adjacent target's equipped weapon out of their hand. The weapon drops on their cell. 50-turn cooldown. Requires a Cudgel weapon equipped.","Knock one held melee weapon onto the target's tile. They can still use other weapons and natural attacks. Requires a cudgel-class weapon.")
