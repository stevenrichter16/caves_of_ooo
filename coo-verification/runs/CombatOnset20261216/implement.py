import sys,pathlib
p,e,acid,bleed,poison,fire,t=map(pathlib.Path,pathlib.Path(sys.argv[1]).read_text().splitlines())
s=p.read_text()
a=s.index('            if (owner == null) return;',s.index('public static void AddObserved'))
b=s.index('\n        }',a)
s=s[:a]+'''            if (CanObserve(owner)) Add(message);
        }

        // A lethal effect may remove its subject from the zone before it can be reported.
        internal static bool CanObserve(Entity owner)
        {
            if (owner == null) return false;
            if (owner.HasTag("Player")) return true;
            var zone = owner.SpatialZone;
            var cell = zone?.GetEntityCell(owner);
            return cell?.ParentZone == zone && cell?.IsVisible == true && cell.Objects.Contains(owner)
                && owner.GetPart<RenderPart>()?.Visible != false;'''+s[b:]
p.write_text(s)
s=e.read_text();a=s.index('        /// <summary>\n        /// Called at the start of the entity')
s=s[:a]+'''        /// <summary>
        /// Report just this tick. A roll can be reduced or vetoed, and comparing
        /// HP around the whole call would include healing or damage from reactions.
        /// </summary>
        protected static void ApplyPeriodicDamage(Entity target, Damage damage, Entity source,
            Zone zone, string kind, bool damagesStructures = false)
        {
            var structure = damagesStructures && !target.HasTag("Creature")
                ? target.GetPart<DestructiblePart>() : null;
            int health = structure?.HP ?? target.GetStat("Hitpoints")?.BaseValue ?? 0;
            string subject = health > 0 && MessageLog.CanObserve(target) ? target.GetDisplayName() : null;

            // Scenery still uses hardness, destruction and spill rules. Its
            // structural HP can go negative, so cap only the displayed loss.
            int lost = structure == null
                ? CombatSystem.ApplyDamageAndGetAmount(target, damage, source, zone)
                : System.Math.Min(health, DestructionSystem.RouteDamage(target, damage, source, zone, narrateStrike: false));

            if (subject != null)
                MessageLog.Add(subject + " takes " + lost + " " + kind + " damage.");
        }

'''+s[a:];e.write_text(s)
for p,kind in [(bleed,'bleed'),(poison,'poison')]:
 s=p.read_text()
 a=s.index('                CombatSystem.ApplyDamage(target, damage, DamageSource, zone);')
 b=s.index('\n            }',a)
 s=s[:a]+f'''                ApplyPeriodicDamage(target, new Damage(damage), DamageSource, zone, "{kind}");'''+s[b:];p.write_text(s)
s=acid.read_text()
a=s.index('            // Flat damage scaled')
b=s.index('            int rolledAmount',a)
s=s[:a]+'''            // Retain the acid attribute so resistance applies to this hit.
'''+s[b:]
a=s.index('                CombatSystem.ApplyDamage(')
b=s.index('\n            }',a)
s=s[:a]+'''                ApplyPeriodicDamage(target, acidDmg, null, zone, "acid");'''+s[b:]
acid.write_text(s)
s=fire.read_text()
a=s.index('            // 2. Deal damage based')
b=s.index('            int rolledAmount',a)
s=s[:a]+'''            // 2. Fire damages both living targets and combustible scenery.
'''+s[b:]
a=s.index('                // RouteDamage rather')
b=s.index('\n            }',a)
s=s[:a]+'''                ApplyPeriodicDamage(target, fireDmg, IgnitionSource, zone, "fire", damagesStructures: true);'''+s[b:];fire.write_text(s)
