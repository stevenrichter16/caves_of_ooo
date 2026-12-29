from pathlib import Path
root=Path('Assets/Scripts/Gameplay')
p=root/'Items/EnhancementTagBonusBase.cs'
s=p.read_text()
a=s.index('            bool showBonus =')
b=s.index('            var text =',a)
p.write_text(s[:a]+'''            bool showBonus = attacker?.HasTag("Player") == true && defender.HasTag("Creature")
                && zone?.GetEntityCell(attacker) != null && zone.GetEntityCell(defender) != null
                && !new MessageLog.CombatView(attacker, defender, zone).HiddenTarget;
'''+s[b:])
p=root/'World/DestructionSystem.cs'
s=p.read_text().replace('internal static int RouteDamage(Entity target, Damage damage, Entity source, Zone zone, bool narrateStrike)','internal static int RouteDamage(Entity target, Damage damage, Entity source, Zone zone, bool narrateStrike,\n            CombatSystem.DamageLossText lossText = default)')
s=s.replace('''            int hpBefore = target.GetStatValue("Hitpoints", 0);
            CombatSystem.ApplyDamage(target, damage, source, zone);''','''            int hpBefore = target.GetStatValue("Hitpoints", 0);
            CombatSystem.ApplyDamageAndGetAmount(target, damage, source, zone, lossText: lossText);''')
assert s.count('lossText: lossText') == 1
p.write_text(s)
p=root/'Skills/Cudgel_Slam.cs'
s=p.read_text().replace('''                string result = wallHits > 0 ? " into an obstacle"''','''                string obstacle = "an obstacle";
                if (collisionOwner != null && collisionOwner.HasTag("Creature"))
                {
                    var other = new MessageLog.CombatView(actor, collisionOwner, ctx.Zone);
                    if (!other.HiddenTarget)
                        obstacle = other.Target == view.Target ? "another " + other.Target : other.Target;
                }
                string result = wallHits > 0 ? " into " + obstacle''')
s=s.replace('''                DestructionSystem.RouteDamage(collisionOwner, impact, actor, ctx.Zone);''','''                var loss = CombatSystem.DamageLossText.ForSkill(actor, collisionOwner, ctx.Zone, "collision");
                DestructionSystem.RouteDamage(collisionOwner, impact, actor, ctx.Zone, narrateStrike: true, lossText: loss);''')
p.write_text(s)
