from pathlib import Path
r=Path('Assets/Scripts/Gameplay')
p=Path('Assets/Resources/Content/Data/Skills/Axe.json')
s=p.read_text()
i=s.index('Active ability: a deliberate cleave')
s=s[:i]+'Reduces an adjacent target’s armor by up to 6 AV for 6 turns. Deals no damage. Requires an equipped axe. Cooldown 30 turns.'+s[s.index('",',i):]
p.write_text(s)
p=r/'Skills/Axe_RendArmor.cs'
s=p.read_text().replace('RendArmor is the guaranteed-on-cast active. Distinct from','RendArmor has no hit roll. Distinct from')
s=s.replace("applies it. The defender's effective AV drops by","applies it. Each hit location loses up to")
i=s.index('            target.ApplyEffect(effect, actor, ctx.Zone);')
s=s[:i]+'''            // There is no separate hit or movement to pay for. An accepted
            // duration increase still counts, including at the protection floor.
            if (target.ApplyEffect(effect, actor, ctx.Zone)) return true;
            EmitSkillRejectedDiag(ctx, "effect_refused");
            if (actor.HasTag("Player"))
                MessageLog.Add("Rend Armor did not take effect. You can still act.");
            return false;
'''+s[s.index('        }',i):]
p.write_text(s)
p=r/'Inventory/InventoryScreenData.cs'
s=p.read_text()
i=s.index('        // The sidebar reads this')
j=s.index('            return low == high',i)
a=s[i:j].replace('public static string ArmorValueText(Entity actor)', 'internal static (int low, int high) HitArmorRange(Entity actor)').replace('if (body == null) return CombatSystem.GetAV(actor).ToString();','if (body == null)\n            {\n                int av = GetAV(actor);\n                return (av, av);\n            }').replace('CombatSystem.IsHitLocation','IsHitLocation').replace('CombatSystem.GetPartAV','GetPartAV').replace('if (low > high) return CombatSystem.GetAV(actor).ToString();','if (low > high) low = high = GetAV(actor);\n            return (low, high);\n        }\n\n')
s=s[:i]+'''        public static string ArmorValueText(Entity actor)
        {
            var (low, high) = CombatSystem.HitArmorRange(actor);
'''+s[j:]
p.write_text(s)
p=r/'Combat/CombatSystem.cs'
s=p.read_text()
i=s.index('        private static readonly List<BodyPart> _getAVEquippedScratch')
s=s[:i]+a+s[i:]
p.write_text(s)
p=r/'Effects/Concrete/ShatterArmorEffect.cs'
s=p.read_text()
i=s.index('        public override void OnApply')
j=s.index('        public override string GetRender',i)
s=s[:i]+'''        // OnApply runs before insertion and OnStack before changing the
        // existing penalty. Both can report the actual loss at hit locations.
        private static void ReportChange(Entity target, int stacks, int turns, bool extending)
        {
            if (!MessageLog.CanObserve(target)) return;
            var (low, high) = CombatSystem.HitArmorRange(target);
            int loss = System.Math.Min(high, AV_REDUCTION * stacks);
            var cell = target.SpatialZone?.GetEntityCell(target);
            string who = MessageLog.LandingName(target, cell) ?? target.GetDisplayName();
            string time = turns == 1 ? "1 turn" : turns + " turns";
            string change = loss == 0
                ? " is already at 0 AV. Armor penalty lasts " + time + "."
                : " loses " + (low < loss ? "up to " : "") + loss
                    + (extending ? " more AV" : " AV") + " for " + time + ".";
            ReportObservedOnset(target, who + change);
        }

        public override void OnApply(Entity target) => ReportChange(target, StackCount, Duration, false);

        public override void OnRemove(Entity target)
        {
            ReportObservedRemoval(target, target.GetDisplayName() + "'s armor penalty ends.");
        }

        public override bool OnStack(Effect incoming)
        {
            if (incoming is not ShatterArmorEffect shatter) return false;
            ReportChange(Owner, shatter.StackCount, Duration + shatter.Duration, true);
            Duration += shatter.Duration;
            StackCount += shatter.StackCount;
            return true;
        }

'''+s[j:]
p.write_text(s)
p=r/'Effects/EffectDescriber.cs'
s=p.read_text().replace('return "Armor shattered x" + sa.StackCount + " - protection reduced.";','''return "Shattered armor x" + sa.StackCount + " - lose up to "
                        + ShatterArmorEffect.AV_REDUCTION * sa.StackCount + " AV" + ForTurns(sa.Duration) + ".";''')
p.write_text(s)
