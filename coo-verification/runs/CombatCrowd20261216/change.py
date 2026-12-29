from pathlib import Path
d=Path(__file__).parent
a,b,c,_=map(Path,(d/'owned').read_text().splitlines())
def change(p,pairs):
 s=p.read_text()
 for old,new in pairs:
  assert s.count(old)==1,(p,old)
  s=s.replace(old,new)
 p.write_text(s)
change(a,[
('            if (!view.HiddenTarget && !view.HiddenSource)','''            bool sameName = false;
            if (!view.HiddenTarget && !view.HiddenSource)'''),
('''                    if (!other.HiddenTarget)
                        obstacle = other.Target == view.Target ? "another " + other.Target : other.Target;''','''                    if (!other.HiddenTarget && !other.HiddenSource)
                    {
                        // Both can lie along the same bearing. Remember their roles
                        // here, before a reaction moves or removes either creature.
                        sameName = string.Equals(target.GetDisplayName(), collisionOwner.GetDisplayName(),
                            System.StringComparison.OrdinalIgnoreCase);
                        obstacle = sameName ? "another " + other.Target : other.Target;
                    }'''),
('actor, collisionOwner, ctx.Zone, "collision");','''actor, collisionOwner, ctx.Zone, "collision",
                    sameName ? "in the way" : null);'''),
('ctx.Rng, impact: "impact");','''ctx.Rng, impact: "impact",
                        impactRole: sameName ? "slammed" : null);''')])
change(b,[('ForSkill(Entity attacker, Entity target, Zone zone, string kind)','ForSkill(Entity attacker, Entity target, Zone zone, string kind, string role = null)'),
('''                return new DamageLossText(view.Target, view.HiddenSource ? null : kind);''','''                // A witnessed role can distinguish a pair without guessing a
                // location. Recheck visibility separately for each loss.
                if (view.HiddenSource) return new DamageLossText(view.Target, null);
                string subject = role == null ? view.Target : $"{target.GetDisplayName()} ({role})";
                return new DamageLossText(subject, kind);''')])
change(c,[('string impact = null)','string impact = null, string impactRole = null)'),('ForSkill(attacker, target, zone, impact);','ForSkill(attacker, target, zone, impact, impactRole);')])
