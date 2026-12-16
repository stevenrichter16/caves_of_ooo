using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Acrobatics active ability: remove ONE active negative status
    /// effect from self. Priority order favors action-blocking effects:
    /// Stunned > Frozen > Paralyzed > Bleeding > others. Long cooldown
    /// keeps it tactical (one cleanse per fight, not on-demand
    /// healing). Distinct from every other ability — EvasiveRoll is
    /// the only SELF-CLEANSE.
    ///
    /// <para><b>Mechanic:</b> SelfCentered, no targeting. Iterates
    /// the actor's <see cref="StatusEffectsPart"/> effects, picks the
    /// highest-priority negative effect, removes it. If no negative
    /// effects: free refusal.</para>
    ///
    /// <para>Per the WSP8.2 brainstorm
    /// (<c>Docs/SKILL-ACTIVES-BRAINSTORM.md §Acrobatics_EvasiveRoll</c>):
    /// "the only self-cleanse / status-removal active."</para>
    /// </summary>
    public class Acrobatics_EvasiveRoll : BaseSkillPart
    {
        public override string Name => nameof(Acrobatics_EvasiveRoll);

        public const int COOLDOWN = 60;

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = "Evasive Roll",
                Command = "CommandEvasiveRoll",
                Class = "Skills",
                TargetingMode = AbilityTargetingMode.SelfCentered,
                Range = 0,
                Cooldown = COOLDOWN,
            };
        }

        private static readonly System.Type[] Priority =
        {
            typeof(StunnedEffect), typeof(FrozenEffect), typeof(ParalyzedEffect),
            typeof(BleedingEffect), typeof(PoisonedEffect), typeof(BurningEffect),
            typeof(ConfusedEffect), typeof(HobbledEffect), typeof(RootedEffect),
        };

        // Keep the original exact-type priority, then the first other negative
        // effect in application order. A preview never reserves an effect.
        private static Effect NextEffect(StatusEffectsPart statuses)
        {
            var effects = statuses?.GetAllEffects();
            if (effects == null) return null;
            Effect best = null;
            int rank = Priority.Length + 1;
            for (int i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];
                int index = System.Array.IndexOf(Priority, effect.GetType());
                if (index < 0)
                {
                    if (!effect.IsOfType(Effect.TYPE_NEGATIVE)) continue;
                    index = Priority.Length;
                }
                if (index >= rank) continue;
                best = effect;
                rank = index;
                if (rank == 0) break;
            }
            return best;
        }

        // These names complete both "Would clear ..." and "Evasive Roll cleared ...".
        private static string Condition(Effect effect)
        {
            switch (effect)
            {
                case null: return "";
                case StunnedEffect _: return "the stun";
                case FrozenEffect _: return "freezing";
                case ParalyzedEffect _: return "paralysis";
                case PoisonedEffect _: return "poison";
                case PoisonedByGasEffect _: return "gas poisoning";
                case ConfusedEffect _: return "confusion";
                case HobbledEffect _: return "hobbling";
                case RootedEffect _: return "roots";
                case AcidicEffect _: return "corrosion";
                case AsleepByGasEffect _: return "gas-induced sleep";
                case BrokenEffect _: return "the broken condition";
                case CharredEffect _: return "charring";
                case CoatedInPlasmaEffect _: return "the plasma coating";
                case ElectrifiedEffect _: return "the electrical charge";
                case HookedEffect _: return "the hook";
                case ParchedEffect _: return "thirst";
                case WitnessedEffect _: return "the shaken condition";
                default: return effect.DisplayName;
            }
        }

        public static string ConditionToClear(Entity actor) =>
            Condition(NextEffect(actor?.GetPart<StatusEffectsPart>()));

        public override bool OnCommand(SkillEventContext ctx)
        {
            if (ctx?.Attacker == null) return false;
            var actor = ctx.Attacker;
            var statuses = actor.GetPart<StatusEffectsPart>();
            var effect = NextEffect(statuses);
            string condition = Condition(effect);
            if (effect != null && effect.RemoveWithReport(statuses, actor.HasTag("Player")
                ? "Evasive Roll cleared " + condition + "."
                : actor.GetDisplayName() + " rolls free of " + condition + ".")) return true;

            MessageLog.AddObserved(actor, actor.HasTag("Player")
                ? "You have nothing to roll free of."
                : actor.GetDisplayName() + " has nothing to roll free of.");
            EmitSkillRejectedDiag(ctx, statuses == null ? "no_status_part" : "no_negative_effect");
            return false;
        }
    }
}
