using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Extension part for tonic items that cure status effects.
    /// Sits alongside TonicPart on the same entity and handles the
    /// ApplyTonic event to remove effects by class name.
    /// CureEffect = "PoisonedEffect", "BurningEffect", or "All".
    /// </summary>
    public class CureTonicPart : Part
    {
        public override string Name => "CureTonic";

        public string CureEffect = "";

        internal bool HasDefinedTarget
        {
            get
            {
                if (CureEffect == "All") return true;
                if (string.IsNullOrWhiteSpace(CureEffect)) return false;
                var type = typeof(Effect).Assembly.GetType(typeof(Effect).Namespace + "." + CureEffect);
                return type is { IsAbstract: false } && type.IsSubclassOf(typeof(Effect));
            }
        }

        // Describe what the dose does without exposing any hidden condition on its target.
        internal string UseHint => CureEffect switch
        {
            nameof(BleedingEffect) => "Stops bleeding.",
            nameof(PoisonedEffect) => "Clears ordinary poison and lingering gas poisoning.",
            nameof(BurningEffect) => "Extinguishes burning and cools you down.",
            nameof(ConfusedEffect) => "Clears confusion.",
            nameof(FungalInfectionEffect) => "Treats fungal infection.",
            "All" => "Clears ailments and leaves beneficial effects in place.",
            _ => null
        };

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != "ApplyTonic") return true;
            var actor = e.GetParameter<Entity>("Actor");
            var effects = actor?.GetPart<StatusEffectsPart>();
            if (effects == null) return true;

            // Snapshot the original instances. A listener can cause a fresh
            // exposure during removal. Announce each real change before that
            // listener runs, without a blanket all-clear after it returns.
            bool found = false;
            foreach (var effect in new List<Effect>(effects.GetAllEffects()))
            {
                bool matches = CureEffect == "All"
                    ? effect.IsOfType(Effect.TYPE_NEGATIVE) // Leave oaths and boons intact.
                    : effect.ClassName == CureEffect
                        || CureEffect == nameof(PoisonedEffect) && effect is PoisonedByGasEffect;
                if (!matches) continue;
                found = true;
                effect.RemoveWithReport(effects, Recovery(actor, effect));
            }

            if (!found && CureEffect == "All" && actor.HasTag("Player")
                && ParentEntity?.BlueprintName == "Panacea" && e.GetIntParameter("ThrownSplash") != 0)
                MessageLog.AddObserved(actor, "You have no ailment to clear.");

            if (CureEffect == nameof(BurningEffect) && actor.GetPart<ThermalPart>() is ThermalPart thermal)
                thermal.Temperature = System.Math.Min(thermal.Temperature, thermal.AmbientTemperature);
            return true;
        }

        private static string Recovery(Entity actor, Effect effect)
        {
            string name = actor.HasTag("Player") ? "You" : actor.GetDisplayName();
            return effect switch
            {
                BleedingEffect => $"{name} stops bleeding.",
                PoisonedByGasEffect => $"{name} recovers from gas poisoning.",
                FungalInfectionEffect => $"{name} recovers from the fungal infection.",
                PoisonedEffect or BurningEffect or ConfusedEffect or CharredEffect => $"{name} is no longer {effect.DisplayName}.",
                // Panacea can clear conditions with no normal exit message.
                _ => actor.HasTag("Player") ? $"Cleared {effect.DisplayName}."
                    : $"{name} recovers ({effect.DisplayName})."
            };
        }
    }
}
