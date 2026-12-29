import sys
from pathlib import Path
p,t,v=map(Path,sys.argv[1:])
s=p.read_text().replace('            if(ctx.TargetCell!=null)return CursorVault(ctx);','''            // A full lock can arrive while a confirmation is open. An adjacent
            // target skips BeforeMove, so check before we can spend the skill.
            if (actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true)
            {
                EmitSkillRejectedDiag(ctx, "action_blocked");
                if (actor.HasTag("Player")) MessageLog.Add("You cannot Vault while unable to act.");
                return false;
            }
            if (ctx.TargetCell != null) return CursorVault(ctx);''')
a=s.index('            if (actor.SpatialZone == ctx.Zone');b=s.index('            actor.ApplyEffect(new VaultPoiseEffect(),actor,zone);',a)
s=s[:a]+'''            if (CanFollowThrough(actor, ctx.Zone, ctx.Zone.GetCell(landX, landY), false))
            {
                actor.ApplyEffect(new VaultPoiseEffect(), actor, ctx.Zone);
                MessageLog.Add(actor.GetDisplayName() + " vaults forward and finds an attacking opening!");
            }
            return true;
        }

        // The move is already paid. Entry events can send the actor elsewhere or
        // stop all actions. A movement-only hold still allows an adjacent strike.
        static bool CanFollowThrough(Entity actor, Zone zone, Cell landing, bool strike)
        {
            if (!SkillCombatHelpers.IsPlacedSkillOwner(actor, zone)) return false;
            bool displaced = zone.GetEntityCell(actor) != landing;
            if (!displaced && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true) return true;
            if (actor.HasTag("Player"))
                MessageLog.Add(displaced ? "You lose your footing and miss the landing."
                    : strike ? "You land but cannot strike." : "You land but cannot steady yourself.");
            return false;
        }

        private bool CursorVault(SkillEventContext ctx)
        {
            var actor = ctx.Attacker;
            var zone = ctx.Zone;
            var selected = ctx.TargetCell;
            if (!ReferenceEquals(zone.GetCell(selected.X, selected.Y), selected)
                || !VaultTargeting.TryPlan(actor, zone, selected.X, selected.Y, out var landing, out var target, out _)
                || (target != null && actor.HasTag("Player") && !WorldResourceActions.DisclosedGroundOccupant(target, zone, selected)))
            {
                EmitSkillRejectedDiag(ctx, "invalid_cursor_landing");
                MessageLog.Add("Vault has no clear landing within two cells.");
                return false;
            }
            var source = zone.GetEntityCell(actor);
            if (landing != source && !MovementSystem.TryMoveTo(actor, zone, landing.X, landing.Y)) return false;
            if (!CanFollowThrough(actor, zone, landing, target != null)) return true;
'''+s[b:]
s=s.replace('''            actor.ApplyEffect(new VaultPoiseEffect(),actor,zone);
            if(target!=null&&target.SpatialZone==zone&&target.GetStatValue("Hitpoints")>0&&!CombatSystem.IsDeathHandled(target)
                &&selected.Occupants.Contains(target)&&(!actor.HasTag("Player")||selected.ShowsOccupant(target))
                &&SpatialQuery.Distance(zone,actor,target)==1)''','''            actor.ApplyEffect(new VaultPoiseEffect(), actor, zone);
            if (SkillCombatHelpers.IsPlacedSkillOwner(target, zone) && selected.Occupants.Contains(target)
                && (!actor.HasTag("Player") || WorldResourceActions.DisclosedGroundOccupant(target, zone, selected))
                && SpatialQuery.Distance(zone, actor, target) == 1)''')
s=s.replace('MessageLog.Add(actor.GetDisplayName() + "\'s vault is blocked by " + landingCreature.GetDisplayName() + ".");','''MessageLog.Add(actor.HasTag("Player") ? "There is no clear landing there."
                    : actor.GetDisplayName() + "'s vault is blocked by " + landingCreature.GetDisplayName() + ".");''')
p.write_text(s)
s=t.read_text().replace('if (selected == null || !selected.IsVisible || !selected.Explored','if (selected == null || !selected.IsVisible || !selected.Explored || !SkillCombatHelpers.IsPlacedSkillOwner(actor, zone)').replace('target != null && !selected.ShowsOccupant(target)','target != null && !WorldResourceActions.DisclosedGroundOccupant(target, zone, selected)').replace('|| !Selection.IsVisible || !Selection.Explored)', '|| !Selection.IsVisible || !Selection.Explored || !SkillCombatHelpers.IsPlacedSkillOwner(actor, zone))').replace('selection.ShowsOccupant(Target) && hostile == FactionManager.IsHostile(actor, Target)','WorldResourceActions.DisclosedGroundOccupant(Target, zone, selection)\n                    && hostile == FactionManager.IsHostile(actor, Target)')
t.write_text(s)
s=v.read_text().replace('            zone.GetCell(12,10).Explored=zone.GetCell(12,10).IsVisible=true;\n','')
v.write_text(s)
