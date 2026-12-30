using System.Collections.Generic;

namespace CavesOfOoo.Diagnostics
{
    // Named payloads let the Mono player prepare JSON contracts before the
    // first hit. Keep the existing field names, order and value types. Only
    // the real combat sites publish records or read the actors and rolls.
    internal static class MeleeTrace
    {
        internal sealed class StrikeStarted
        {
            public string ActionId, RootStrikeId, ParentStrikeId, StrikeId, origin;
            public int Depth, CounterDepth;
            public bool SuppressFollowups;
        }

        internal sealed class HitRoll
        {
            public string weapon;
            public int hitRoll, agilityMod, weaponHitBonus, skillHitBonus, totalHit, dv;
            public bool naturalTwenty, landed;
        }

        internal sealed class Penetration
        {
            public string weapon;
            public int av, weaponPenBonus, strMod, skillPenBonus, momentumPenBonus, critPenBonus,
                totalBonus, maxBonus;
            public bool naturalTwenty;
            public int penetrations;
            public bool autoPenForced;
        }

        internal sealed class DamageRoll
        {
            public string weapon, damageDice;
            public int penetrationsRolled, baseDamageTotal;
            public bool naturalTwenty;
            public string attributes;
        }

        internal sealed class DamageDealt
        {
            public int amount, ActualDamage, hpAfter;
            public bool lethal;
            public List<string> attributes;
        }

        internal sealed class WeaponEffectRolled
        {
            public string effectName;
            public int roll, chancePercent;
            public bool fired;
        }

        internal sealed class ClassEffectRolled
        {
            public string effect;
            public int roll, chancePercent;
            public bool fired;
        }

        internal sealed class Dismemberment
        {
            public string bodyPart, outcome;
            public float damageRatio, threshold;
            public int chance, roll;
            public bool fired;
        }
    }
}
