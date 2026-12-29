using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Cudgel-class active ability: targeted strike on an adjacent
    /// creature that applies Stunned in addition to the swing's
    /// damage. Per Qud's <c>Cudgel_Conk</c> mechanic — Qud's version
    /// requires the defender to have a "Head" body part for the conk
    /// to land. CoO simplifies: any adjacent Creature is a valid target.
    ///
    /// <para><b>Mechanic (CoO):</b> requires a Cudgel-attribute weapon
    /// equipped. Targets the chosen adjacent creature; callers without
    /// a chosen cell retain deterministic first-adjacent selection. If
    /// found, performs a melee attack via
    /// <see cref="CombatSystem.PerformSingleAttack"/> AND applies
    /// <see cref="StunnedEffect"/> for <see cref="STUN_DURATION"/>
    /// turns even on a natural miss, but never through a full parry (the conk is the targeted-
    /// strike effect). Cooldown <see cref="COOLDOWN"/> turns.</para>
    /// </summary>
    public class Cudgel_Conk : AdjacentWeaponSkill
    {
        protected override string WeaponAttribute => "Cudgel";
        public override string Name => nameof(Cudgel_Conk);

        public const int COOLDOWN = 10;
        public const int STUN_DURATION = 4;

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = "Conk",
                Command = "CommandConk",
                Class = "Skills",
                TargetingMode = AbilityTargetingMode.AdjacentCell,
                Range = 1,
                Cooldown = COOLDOWN,
            };
        }

        public override bool OnCommand(SkillEventContext ctx)
        {
            using var actionScope=MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.ActiveAbility);
            // Determinism: bail on null Rng instead of falling back to a
            // wall-clock-seeded one — matches the early-out pattern of
            // every other skill (Bludgeon/Hammer/ShatteringBlows/etc.).
            // Cold-eye finding 🟡 #2: the previous `?? new System.Random()`
            // injected nondeterminism asymmetric to siblings.
            if (ctx == null || ctx.Attacker == null || ctx.Rng == null) return false;
            var actor = ctx.Attacker;

            // Require a Cudgel-class weapon equipped.
            var weapon = EquippedWeapon(actor);
            if (weapon == null)
            {
                MessageLog.Add(actor.GetDisplayName() + " needs a cudgel-class weapon to conk.");
                EmitSkillRejectedDiag(ctx, "no_weapon");
                return false;
            }

            // Conk needs Zone for the adjacency lookup. (Berserk's
            // self-buff path doesn't need Zone — that asymmetry is by
            // design, cold-eye 🔵 #7.)
            if (ctx.Zone == null)
            {
                EmitSkillRejectedDiag(ctx, "no_zone");
                return false;
            }
            var target = SkillCombatHelpers.FindAdjacentSkillTarget(actor, ctx.Zone, ctx.TargetCell, out var contact);
            if (target == null)
            {
                MessageLog.Add(actor.GetDisplayName() + " swings at nothing.");
                EmitSkillRejectedDiag(ctx, "no_target");
                return false;
            }

            // The targeted rider survives natural misses, but a full parry stops contact.
            var animation = EntityVisualHooks.BeginMeleeSequence(actor, target, weapon.ParentEntity, contact, MeleeAbility.Conk);
            var result = CombatSystem.PerformSingleAttack(
                attacker: actor, defender: target,
                weapon: weapon, isPrimary: true,
                zone: ctx.Zone, rng: ctx.Rng,
                attackSourceDesc: "(Conk)");
            animation?.Record(result);
            if (result.AllowsContactRider && target.GetStatValue("Hitpoints") > 0 && actor.GetStatValue("Hitpoints") > 0)
            {
                bool applied = target.ApplyEffect(new StunnedEffect(STUN_DURATION), actor, ctx.Zone);
                if (animation != null) animation.Rider = applied;
            }
        
            return true;
        }
    }
}
