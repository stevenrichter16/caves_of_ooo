using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>Every active magic execution path, including direct scenario calls, captures one resolved sequence.</summary>
    public abstract class SpellSkillPart : BaseSkillPart
    {
        // These casts resolve a ground-only footprint. A walkway can have an
        // unrelated person at the very same coordinates on the floor below.
        // Same-level contact rays, weapon spells and self rites remain usable.
        internal bool RequiresGroundLevel =>
            (this is ConsumingRiteSkillBase rite && rite.Shape != ConsumingRiteSkillBase.RiteShape.Self)
            || this is Cryomancy_RimeNova or Cryomancy_ColdSnap or Cryomancy_ChillDraft or Galvanism_Thunderclap
                or Galvanism_Overload or Pyromancy_Conflagration or Pyromancy_Pyroclasm
                or Pyromancy_FlameJet or Pyromancy_Backdraft or Pyromancy_EmberVein
                or Hydromancy_DrenchLob or Hydromancy_JetBlast or Hydromancy_ConjureRain;
        internal const string GroundRequired = "Cast this spell at ground level.";

        public sealed override bool OnCommand(SkillEventContext ctx)
        {
            if (ctx?.Attacker != null && ctx.Zone?.LevelOf(ctx.Attacker) == WalkLevel.Upper && RequiresGroundLevel)
            {
                ctx.BlocksTurnAdvance = false;
                if (ctx.Attacker.HasTag("Player")) MessageLog.Add(GroundRequired);
                return false;
            }
            using var action = CombatHistory.Skill(ctx?.Attacker, this);
            using (var damageCast = SpellDamageHelpers.BeginCast(ctx?.Attacker))
            using (var capture = new SpellFxCapture(GetType().Name, ctx?.Zone, ctx?.Attacker))
            {
                bool cast = ResolveSpell(ctx);
                if (cast)
                {
                    damageCast.Commit();
                    capture.Commit();
                    CombatHistory.SpellCommitted(ctx?.Attacker, this);
                    if (ctx != null) ctx.BlocksTurnAdvance = true;
                }
                else if (ctx != null) ctx.BlocksTurnAdvance = false;
                return cast;
            }
        }
        protected abstract bool ResolveSpell(SkillEventContext ctx);
    }
}
