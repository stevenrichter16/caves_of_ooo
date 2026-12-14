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
            if (e.ID == "ApplyTonic")
            {
                var actor = e.GetParameter<Entity>("Actor");
                if (actor == null) return true;

                var effects = actor.GetPart<StatusEffectsPart>();
                if (effects == null) return true;

                if (CureEffect == "All")
                {
                    // W2 close-out: "all AILMENTS", literally. A blanket
                    // RemoveAllEffects also stripped covenants like
                    // UnderTheClothEffect (and printed its calm expiry
                    // line mid-oath). A cure removes what is WRONG with
                    // you — the TYPE_NEGATIVE effects (WSP6.16 backfill)
                    // — and leaves oaths and boons alone.
                    bool any = false;
                    foreach (var effect in new List<Effect>(effects.GetAllEffects()))
                        if ((effect.GetEffectType() & Effect.TYPE_NEGATIVE) != 0)
                            any |= effects.RemoveEffect(effect);
                    if (any)
                        MessageLog.Add($"{actor.GetDisplayName()} is cured of all ailments!");
                }
                else
                {
                    bool removed = false;
                    foreach (var effect in new List<Effect>(effects.GetAllEffects()))
                        if (effect.ClassName == CureEffect
                            || CureEffect == nameof(PoisonedEffect) && effect is PoisonedByGasEffect)
                            removed |= effects.RemoveEffect(effect);
                    if (CureEffect == nameof(BurningEffect) && actor.GetPart<ThermalPart>() is ThermalPart thermal)
                        thermal.Temperature = System.Math.Min(thermal.Temperature, thermal.AmbientTemperature);
                    if (removed)
                    {
                        string name = CureEffect.Replace("Effect", "").ToLower();
                        MessageLog.Add($"{actor.GetDisplayName()} is no longer {name}!");
                    }
                }
            }
            return true;
        }
    }
}
