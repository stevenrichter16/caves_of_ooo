using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Axe-class active ability: a deliberate cleave that doesn't deal
    /// damage but applies <see cref="REND_STACKS"/> stacks of
    /// <see cref="ShatterArmorEffect"/> directly to an adjacent target.
    /// Cudgel_ShatteringBlows is the passive variant (chance on hit);
    /// RendArmor has no hit roll. Distinct from
    /// Disarm (equipment-slot mutation) — Rend is AV-stat reduction.
    ///
    /// <para><b>Mechanic:</b> requires an Axe-class weapon equipped.
    /// Uses the chosen adjacent creature (or legacy first-adjacent fallback), then
    /// constructs a ShatterArmorEffect with
    /// <see cref="ShatterArmorEffect.StackCount"/> = REND_STACKS and
    /// applies it. Each hit location loses up to
    /// <see cref="ShatterArmorEffect.AV_REDUCTION"/> × REND_STACKS for
    /// the effect's duration.</para>
    ///
    /// <para>Per the WSP8.2 brainstorm
    /// (<c>Docs/SKILL-ACTIVES-BRAINSTORM.md §Axe_RendArmor</c>): "the
    /// only ability that DIRECTLY applies armor-reduction stacks."</para>
    ///
    /// <para>Classification: <b>CoO-original Extension</b> per CLAUDE.md
    /// §4.2 — composes the existing ShatterArmorEffect's stacking model.</para>
    /// </summary>
    public class Axe_RendArmor : AdjacentWeaponSkill
    {
        protected override string WeaponAttribute => "Axe";
        public override string Name => nameof(Axe_RendArmor);

        public const int COOLDOWN = 30;
        public const int REND_STACKS = 3;
        public const int REND_DURATION = 6;

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = "Rend Armor",
                Command = "CommandRendArmor",
                Class = "Skills",
                TargetingMode = AbilityTargetingMode.AdjacentCell,
                Range = 1,
                Cooldown = COOLDOWN,
            };
        }

        public override bool OnCommand(SkillEventContext ctx)
        {
            if (ctx == null || ctx.Attacker == null || ctx.Rng == null) return false;
            var actor = ctx.Attacker;

            var weapon = EquippedWeapon(actor);
            if (weapon == null)
            {
                MessageLog.Add(actor.GetDisplayName() + " needs an axe equipped to rend armor.");
                EmitSkillRejectedDiag(ctx, "no_weapon");
                return false;
            }

            if (ctx.Zone == null)
            {
                EmitSkillRejectedDiag(ctx, "no_zone");
                return false;
            }
            var actorPos = ctx.Zone.GetEntityPosition(actor);
            if (actorPos.x < 0)
            {
                EmitSkillRejectedDiag(ctx, "actor_not_in_zone");
                return false;
            }

            var target = SkillCombatHelpers.FindAdjacentSkillTarget(actor, ctx.Zone, ctx.TargetCell, out _);

            if (target == null)
            {
                MessageLog.Add(actor.GetDisplayName() + " has nothing to rend.");
                EmitSkillRejectedDiag(ctx, "no_target");
                return false;
            }

            // Apply REND_STACKS as a single effect with StackCount set
            // (rather than calling ApplyEffect REND_STACKS times — the
            // OnStack pattern would extend duration too, which we don't
            // want). The effect's GetAV consumer reads StackCount × 2
            // for the AV reduction.
            var effect = new ShatterArmorEffect(REND_DURATION) { StackCount = REND_STACKS };
            // There is no separate hit or movement to pay for. An accepted
            // duration increase still counts, including at the protection floor.
            if (target.ApplyEffect(effect, actor, ctx.Zone))
            {
                UnderTheClothEffect.Break(actor, target);
                CombatHistory.MeleeContact(actor, target, result: "Armor targeted");
                return true;
            }
            EmitSkillRejectedDiag(ctx, "effect_refused");
            if (actor.HasTag("Player"))
                MessageLog.Add("Rend Armor did not take effect. You can still act.");
            return false;
        }
    }
}
