using System;
using System.Collections.Generic;
using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    // The Choir teaches a living binding. It never spends marks or book ink.
    public sealed class Spellcraft_SharedWound : SpellSkillPart
    {
        public const string Command = "CommandSharedWound";
        public const int Range = 6;
        public override string Name => nameof(Spellcraft_SharedWound);

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor) => new ActivatedAbilitySpec
        {
            DisplayName = "The Shared Wound",
            Command = Spellcraft_SharedWound.Command,
            Class = "Spellcraft",
            TargetingMode = AbilityTargetingMode.CursorCell,
            Range = Spellcraft_SharedWound.Range,
            Cooldown = 30
        };

        // Use exactly the same selection for the cursor and the resolved spell.
        internal static bool Preview(Entity caster, Zone zone, Cell cell, List<Entity> members)
        {
            members.Clear();
            if (caster == null || cell == null || zone == null || cell.ParentZone != zone ||
                !cell.IsVisible || !cell.Explored || caster.GetStatValue("Hitpoints") <= 0 ||
                CombatSystem.IsDeathHandled(caster)) return false;
            var here = zone.GetEntityCell(caster);
            if (here == null || here.Level != cell.Level ||
                Math.Max(Math.Abs(cell.X-here.X),Math.Abs(cell.Y-here.Y)) > Range) return false;
            foreach (var target in cell.Occupants)
            {
                if (!AbilityTargeting.IsCreatureTarget(target,caster) || !cell.ShowsOccupant(target)) continue;
                SharedWoundEffect.Preview(caster,target,zone,members);
                return members.Count >= 2;
            }
            return false;
        }

        protected override bool ResolveSpell(SkillEventContext ctx)
        {
            if (ctx?.Attacker == null || ctx.Zone == null) return false;
            var caster = ctx.Attacker;
            var zone = ctx.Zone;
            var network = new List<Entity>(5);
            if (caster.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true ||
                ctx.SourceCell != null && ctx.SourceCell != zone.GetEntityCell(caster) ||
                !Preview(caster,zone,ctx.TargetCell,network) ||
                !SharedWoundEffect.TryLink(caster,network[0],zone))
            {
                EmitSkillRejectedDiag(ctx,"no_link");
                if (caster.HasTag("Player")) MessageLog.Add("Choose a visible creature within 6 cells with another nearby to share the wound.");
                return false;
            }

            int linked = 0;
            foreach (var member in network)
            {
                if (member.GetEffect<SharedWoundEffect>()?.Primary != network[0] ||
                    !SharedWoundEffect.VisibleActor(member,zone)) continue;
                linked++;
                var at = zone.GetEntityCell(member);
                SpellFxCapture.AffectCell(zone,at.X,at.Y);
                SpellFxCapture.RecordEffect(zone,member,"Shared Wound",true);
            }
            if (caster.HasTag("Player"))
                MessageLog.Add("Pale threads join " + linked + " creatures. For 4 turns, what hurts one hurts all.");
            return true;
        }
    }
}
