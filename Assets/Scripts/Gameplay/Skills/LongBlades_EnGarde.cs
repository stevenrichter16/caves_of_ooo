using CavesOfOoo.Core;
namespace CavesOfOoo.Skills
{
    public sealed class LongBlades_EnGarde : BaseSkillPart
    {
        public override string Name=>nameof(LongBlades_EnGarde);
        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)=>new ActivatedAbilitySpec
        {DisplayName="En Garde",Command="CommandEnGarde",Class="Skills",TargetingMode=AbilityTargetingMode.SelfCentered,Cooldown=12};
        public override bool OnCommand(SkillEventContext ctx)
        {
            var actor=ctx?.Attacker;
            if (actor == null || ctx.Zone?.GetEntityCell(actor) is not Cell cell || actor.HasEffect<EnGardeEffect>()
                || BladeDefense.FindLongBlade(actor) is not MeleeWeaponPart weapon) return false;
            if (!actor.ApplyEffect(new EnGardeEffect(), actor, ctx.Zone)) return false;
            EntityVisualHooks.BeginMeleeSequence(actor, actor, weapon.ParentEntity, cell, MeleeAbility.EnGarde);
            return true;
        }
    }
}
