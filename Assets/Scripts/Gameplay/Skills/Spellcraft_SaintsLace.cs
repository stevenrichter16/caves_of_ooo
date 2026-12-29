using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    public sealed class Spellcraft_SaintsLace : SpellSkillPart
    {
        public const string Command = "CommandSaintsLace";
        public override string Name => nameof(Spellcraft_SaintsLace);

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor) => new ActivatedAbilitySpec
        {
            DisplayName = "Saint's Lace",
            Command = Spellcraft_SaintsLace.Command,
            Class = "Spellcraft",
            TargetingMode = AbilityTargetingMode.SelfCentered,
            Range = 0,
            Cooldown = 24
        };

        protected override bool ResolveSpell(SkillEventContext ctx)
        {
            if (ctx?.Attacker == null || ctx.Zone == null) return false;
            var caster = ctx.Attacker;
            var here = ctx.Zone.GetEntityCell(caster);
            if (here == null || ctx.SourceCell != null && ctx.SourceCell != here ||
                caster.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(caster) ||
                caster.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true)
            {
                EmitSkillRejectedDiag(ctx, "invalid_caster");
                return false;
            }

            // A cooldown reset must not let the caster replace a torn ward.
            if (caster.HasEffect<SaintsLaceEffect>())
            {
                EmitSkillRejectedDiag(ctx, "already_warded");
                if (caster.HasTag("Player")) MessageLog.Add("Saint's Lace is still growing on you.");
                return false;
            }

            // ApplyEffect records the caster and its cell once in the spell sequence.
            if (!caster.ApplyEffect(new SaintsLaceEffect(), caster, ctx.Zone))
            {
                EmitSkillRejectedDiag(ctx, "ward_refused");
                return false;
            }
            if (caster.HasTag("Player"))
                MessageLog.Add("Four fronds of Saint's Lace unfurl around you. Each can absorb up to 4 damage.");
            return true;
        }
    }
}
