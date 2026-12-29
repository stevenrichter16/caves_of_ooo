from pathlib import Path
import sys
d,ml,cs,bl,th,body=map(Path,sys.argv[1:])
def edit(file, *changes):
 s=file.read_text()
 for old,new in changes:
  assert s.count(old)==1, (file,old,s.count(old))
  s=s.replace(old,new)
 file.write_text(s)
where='        // Give a direction only when the traveler could confuse two nearby creatures.'
edit(ml,(where,(d/'view.cs').read_text()+where))
s=cs.read_text()
s=s.replace('string attackerName = MessageLog.CombatName(attacker, defender, zone, out bool hiddenSource);','var view = new MessageLog.CombatView(attacker, defender, zone);\n            string attackerName = view.Source;')
s=s.replace('string defenderName = MessageLog.CombatName(defender, attacker, zone, out bool hiddenTarget);','string defenderName = view.Target;')
s=s.replace('!hiddenSource && attackSourceDesc != null ? $" {attackSourceDesc}" : "";','''!view.HiddenSource && attackSourceDesc != null ? $" {attackSourceDesc}" : "";
            if (view.WithholdResult && !view.HiddenSource)
                MessageLog.Add($"{attackerName}{srcTag} attacks something.");''')
assert s.count('                MessageLog.Add($"{attackerName}{srcTag}')==4
s=s.replace('                MessageLog.Add($"{attackerName}{srcTag} {','                if (!view.WithholdResult) MessageLog.Add($"{attackerName}{srcTag} {')
s=s.replace('BladeDefense.TryParry(defender,attacker,zone,rng,out bool guarded);','BladeDefense.TryParry(defender,attacker,zone,rng,out bool guarded,view);')
s=s.replace('hiddenTarget','view.HiddenTarget')
s=s.replace('var hitText = new DirectHitText($"{attackerName}', 'var hitText = new DirectHitText(view.WithholdResult ? null : $"{attackerName}')
s=s.replace('                string health = _showHealth','                if (_contact == null) return;\n                string health = _showHealth')
s=s.replace('            if (announce)\n            {\n                // A delayed hit','            var deathView = new MessageLog.CombatView(killer, target, zone);\n            if (announce && !deathView.WithholdResult)\n            {\n                // A delayed hit')
s=s.replace('nameSource ? MessageLog.CombatName(killer, target, zone) : periodicCause;', 'nameSource ? deathView.Source : periodicCause;')
s=s.replace('{MessageLog.CombatName(target, killer, zone)} is killed by','{deathView.Target} is killed by')
assert 'deathView =' in s
cs.write_text(s)
signature='        public static bool TryParry(Entity defender,Entity attacker,Zone zone,Random rng,out bool guarded)'
edit(bl,(signature,signature+'''
            => TryParry(defender,attacker,zone,rng,out guarded,new MessageLog.CombatView(attacker,defender,zone));

        internal static bool TryParry(Entity defender,Entity attacker,Zone zone,Random rng,out bool guarded,
            MessageLog.CombatView view)'''),('            if(parried || guarded)\n','            if((parried || guarded) && !view.WithholdResult)\n'),('string defenderName=MessageLog.CombatName(defender,attacker,zone);','string defenderName=view.Target;'),('string attackerName=MessageLog.CombatName(attacker,defender,zone);','string attackerName=view.Source;'))
edit(body,('if (dropped) MessageLog.Add($"{actor.GetDisplayName()}\'s {item.GetDisplayName()} falls to the ground!");','if (dropped && !MessageLog.HiddenFromTraveler(actor, zone))\n                    MessageLog.Add($"{actor.GetDisplayName()}\'s {item.GetDisplayName()} falls to the ground!");'))
edit(th,('''            { MessageLog.Add($"{actor.GetDisplayName()} throws {unit.GetDisplayName()}."); return; }
            string throwerName = MessageLog.CombatName(actor, target, zone);
            string targetName = MessageLog.CombatName(target, actor, zone);''','''            {
                if (!MessageLog.HiddenFromTraveler(actor, zone))
                    MessageLog.Add($"{actor.GetDisplayName()} throws {unit.GetDisplayName()}.");
                return;
            }
            var view = new MessageLog.CombatView(actor, target, zone);
            string projectile = view.HiddenSource ? "an object" : unit.GetDisplayName();
            if (view.WithholdResult && !view.HiddenSource)
                MessageLog.Add($"{view.Source} throws {projectile} at something.");'''),
('''            { MessageLog.Add($"{throwerName} throws {unit.GetDisplayName()} at {targetName}, but misses!"); return; }''','''            {
                if (!view.WithholdResult) MessageLog.Add($"{view.Source} throws {projectile} at {view.Target}, but misses!");
                return;
            }'''),
('''            { MessageLog.Add($"{throwerName}'s thrown {unit.GetDisplayName()} fails to penetrate {targetName}'s armor."); return; }''','''            {
                if (!view.WithholdResult)
                    MessageLog.Add(view.HiddenSource ? $"A thrown object fails to penetrate {view.Target}'s armor."
                        : $"{view.Source}'s thrown {projectile} fails to penetrate {view.Target}'s armor.");
                return;
            }'''),
('''                $"{throwerName} throws {unit.GetDisplayName()} at {targetName}");''','''                view.WithholdResult ? null : $"{view.Source} throws {projectile} at {view.Target}");'''))
