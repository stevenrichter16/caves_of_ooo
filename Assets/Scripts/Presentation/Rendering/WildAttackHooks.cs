using System;

namespace CavesOfOoo.Core
{
    internal enum WildAttack { Dive, Miss, PullUp, Seize, Haul, Drown, Squeeze, Strain }

    // Reports resolved actions only. The renderer never advances a countdown,
    // repeats a contest or substitutes a predicted landing for the real mark.
    internal static class WildAttackHooks
    {
        internal static event Action<Entity, Cell, WildAttack, Entity> Played;

        internal static void Emit(Entity actor, Cell at, WildAttack kind, Entity victim = null)
        {
            if (actor == null || at == null || Played == null) return;
            try { Played.Invoke(actor, at, kind, victim); }
            catch (Exception error) { UnityEngine.Debug.LogException(error); }
        }
    }
}
