using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    // Times in presentation seconds. Each withdrawal is also the windup for
    // the following thrust. A shortened Flurry gets its own return to guard.
    internal readonly struct MeleeBeat
    {
        internal readonly int Index;
        internal const float FlankTime = .496f;
        internal readonly MeleeAbility Ability;
        internal bool Shank => Ability == MeleeAbility.Shank;
        internal readonly bool Last, Hit, Blocked, Flank, Rider, EffectOnly, Self;
        internal bool Connects => Hit || Blocked || Rider || EffectOnly || Ability == MeleeAbility.Slam;
        internal bool Thrust => Ability is MeleeAbility.Shank or MeleeAbility.Flurry or MeleeAbility.Backstab or MeleeAbility.Lunge;
        internal readonly float Start, Drive, Contact, Stop, Pull, Clear, End;
        internal readonly float Progress;
        internal bool Heavy => Ability != MeleeAbility.Flurry || Index == 2;
        internal float Duration => End - Start;
        internal float Fraction(float time) => (time - Start) / Duration;
        internal float At(float from, float to) => Mathf.SmoothStep(0, 1,
            Mathf.InverseLerp(Fraction(from), Fraction(to), Progress));

        // Leave the same hilt exposed at full insertion, including when the
        // diagonal needs extra blade to read against the sleeve.
        internal static float WeaponLength(ToolFieldGuide.MeleeWeaponVisual weapon, Vector2 direction, bool north)
        {
            if (weapon.IsSpear) return weapon.Length + (north ? 2.75f : -1);
            float across = Mathf.Abs(direction.x);
            return weapon.Length + Mathf.Max(weapon.KnifeExtension(direction), across > .25f && across < .9f ? 2 : 0);
        }

        internal static bool AimsHigh(MeleeAbility ability, Vector2 direction)
            => ability == MeleeAbility.Conk ||
                direction.y < -.45f && ability is not (MeleeAbility.Flurry or MeleeAbility.Shank);

        // Absolute seconds. Keep impact, body and feedback on a single clock.
        private static (float drive, float hit, float stop, float pull, float clear, float end)
            Times(MeleeAbility ability, int index = 0) => ability switch
        {
            MeleeAbility.Shank          => (.190f, .275f, .393f, .540f, .646f, .840f),
            MeleeAbility.Backstab       => (.236f, .326f, .411f, .607f, .715f, .947f),
            MeleeAbility.Lunge          => (.188f, .312f, .413f, .542f, .649f, .882f),
            MeleeAbility.Flurry when index == 0 => (.075f, .142f, .169f, .197f, .245f, .418f),
            MeleeAbility.Flurry when index == 1 => (.290f, .359f, .387f, .416f, .464f, .636f),
            MeleeAbility.Flurry         => (.540f, .620f, .690f, .766f, .834f, .984f),
            MeleeAbility.Disengage      => (.117f, .209f, .304f, .400f, .503f, .704f),
            MeleeAbility.EnGarde         => (.183f, .304f, .359f, .669f, .790f, .955f),
            MeleeAbility.FollowThrough  => (.223f, .344f, .401f, .477f, .610f, .932f),
            MeleeAbility.Berserk        => (.264f, .403f, .468f, .734f, .879f, 1.076f),
            MeleeAbility.HookAndDrag    => (.203f, .317f, .395f, .513f, .717f, 1.017f),
            MeleeAbility.RendArmor      => (.307f, .424f, .485f, .598f, .752f, 1.025f),
            MeleeAbility.Whirlwind      => (.196f, .247f, .462f, .717f, .833f, 1.057f),
            MeleeAbility.Conk           => (.174f, .261f, .319f, .351f, .495f, .757f),
            MeleeAbility.Disarm         => (.187f, .284f, .327f, .369f, .550f, .915f),
            MeleeAbility.ChargingStrike => (.263f, .389f, .462f, .528f, .685f, .937f),
            MeleeAbility.Slam           => (.232f, .362f, .412f, .529f, .737f, 1.108f),
            MeleeAbility.GroundPound    => (.322f, .470f, .549f, .719f, .914f, 1.196f),
            _ => throw new System.ArgumentOutOfRangeException(nameof(ability))
        };

        internal static float ImpactTime(MeleeAbility ability, int index) => Times(ability, index).hit;
        internal static float Length(MeleeAbility ability, int count) => Times(ability, count - 1).end;

        // Slam has a separate arrival for the thrown body and its obstacle.
        // A blocked push still has the initial compression before the stop.
        internal static float LandingTime(MeleeSequence action, MeleeSequence.Knockback push)
        {
            if (action.Ability == MeleeAbility.GroundPound)
                return ImpactTime(action.Ability, 0) + .201f;
            int cells = push.Secondary ? action.Pushes[0].Distance : push.Distance;
            return Times(action.Ability).stop + .029f + cells * .086f;
        }

        // Clockwise through N, NE, E ... NW. The combat loop's target order
        // can differ, so the angle to each actual contact decides its cue.
        internal const float SpinStart = .196f, SpinPeriod = .592f;
        internal static float SweepTime(Cell center, Cell cell)
        {
            float angle = Mathf.Atan2(center.Y - cell.Y, cell.X - center.X) * Mathf.Rad2Deg;
            return SpinStart + Mathf.Repeat(112.5f - angle, 360) * (SpinPeriod / 360);
        }

        internal MeleeBeat(MeleeSequence attack, float elapsed)
        {
            Ability = attack.Ability;
            Flank = Ability == MeleeAbility.Backstab && attack.FlankStrikeId != null;
            Rider = attack.Rider;
            Self = attack.Self;
            EffectOnly = attack.EffectOnly;
            Index = attack.Count >= 3 && elapsed >= .496f ? 2 :
                attack.Count >= 2 && elapsed >= .278f ? 1 : 0;
            Last = Index + 1 >= attack.Count;
            var result = attack.RequiresRoll ? attack[Index] : default;
            Hit = result.ActualDamage > 0;
            Blocked = result.Outcome == MeleeStrikeOutcome.FullParry || result.Outcome == MeleeStrikeOutcome.ArmorStopped;
            Start = Index == 0 ? 0 : Index == 1 ? .278f : .496f;
            (Drive, Contact, Stop, Pull, Clear, End) = Times(Ability, Index);
            if (!Last) End = Index == 0 ? .278f : .496f;
            Progress = Mathf.InverseLerp(Start, End, elapsed);
        }
    }

    internal readonly partial struct MeleeImpact
    {
        internal MeleeImpact(MeleeBeat beat, Vector2 direction, bool north, ThrustMaterial material,
            int stain, ToolFieldGuide.MeleeWeaponVisual weapon, LimbRegion loss, CriticalTake critical = default)
        {
            this = default;
            Critical = critical;
            Active = beat.Hit || beat.Rider || beat.EffectOnly || loss != 0;
            North = north;
            HeadStrike = MeleeBeat.AimsHigh(beat.Ability, direction);
            Spear = weapon.IsSpear;
            Material = beat.Blocked ? ThrustMaterial.Metal : material;
            Stain = stain;
            Direction = direction;
            Elapsed = Progress = beat.Progress;
            Contact = beat.Fraction(beat.Contact);
            Stop = beat.Fraction(beat.Stop);
            Pull = beat.Fraction(beat.Pull);
            Push = Mathf.Lerp(Stop, Pull, .48f);
            Clear = beat.Fraction(beat.Clear);
            Guard = Mathf.Lerp(Clear, 1, .68f);
            Loss = loss;
            if (!Active) return;

            // One hard check, then let the ribs settle. The longer Shank drives
            // up under the guard and twists before the player pulls free.
            float seat = beat.At(beat.Contact, beat.Stop);
            float turn = beat.At(beat.Stop, beat.Pull);
            float draw = beat.At(beat.Pull, beat.Clear);
            float settle = beat.At(beat.Clear, beat.End);
            float give = material == ThrustMaterial.Metal ? .22f : material == ThrustMaterial.Bone ? .55f : 1;
            float bite = material == ThrustMaterial.Flesh ? 1 : material == ThrustMaterial.Metal ? 0 : .32f;
            if (!beat.Thrust)
            {
                bool hook = beat.Ability == MeleeAbility.HookAndDrag;
                bool chop = beat.Ability == MeleeAbility.RendArmor;
                bool conk = beat.Ability == MeleeAbility.Conk;
                bool disarm = beat.Ability == MeleeAbility.Disarm;
                Sword = beat.Ability == MeleeAbility.FollowThrough;
                float press = give * seat * (1 - beat.At(beat.Pull, beat.End - .075f));
                float rebound = draw * (1 - settle);
                Compression = press;
                Recoil = rebound;
                Tug = hook && beat.Rider ? rebound * 3.65f : 0;
                Depth = beat.Hit ? bite * (Sword ? 3.5f : hook ? 1.55f : 0) * seat * (1 - draw) : 0;
                float power = Sword ? 2.2f : hook ? .85f : chop ? 1.5f : conk ? .35f : disarm ? 1 : 3.5f;
                float dip = conk ? -3.25f : chop ? -1.7f : disarm ? 1.15f : hook ? -1 : .6f;
                Shift = direction * (power * press - Tug) + Vector2.up * (dip * press - .4f * Tug);
                SwordShoulders = direction * (1.35f * press);
                Flash = !beat.Hit || Progress < Contact ? 0 : .8f * (1 - seat);
                return;
            }
            float length = weapon.IsSpear ? 4 : MeleeBeat.WeaponLength(weapon, direction, north) - 2.25f;
            // The long blade carries the defender away from the point. The
            // overhand knife pins the shoulder, then turns on flank damage.
            if (beat.Ability is MeleeAbility.Backstab or MeleeAbility.Lunge)
            {
                bool lunge = beat.Ability == MeleeAbility.Lunge;
                float twist = beat.Flank ? beat.At(MeleeBeat.FlankTime, beat.Pull - .04f) : 0;
                float sink = lunge ? Mathf.Min(5.5f, weapon.Length * .41f) : length;
                Depth = sink * bite * (beat.Flank ? .77f * seat + .23f * twist : seat) * (1 - draw);
                Compression = give * seat * (1 - .65f * draw) * (1 - settle);
                Recoil = give * draw * (1 - settle);
                Tug = bite * (turn * .38f + twist) * (1 - draw);
                Shift = direction * ((lunge ? 2.75f : .95f) * Compression - Tug + .55f * Recoil)
                    + Vector2.down * ((lunge ? .4f : 1.35f) * Compression + .85f * Tug - .42f * Recoil);
                Flash = Progress < Contact ? 0 : .83f * (1 - beat.At(beat.Contact, beat.Stop + .007f));
                if (beat.Flank && Progress >= beat.Fraction(MeleeBeat.FlankTime))
                    Flash = .58f * (1 - twist);
                return;
            }
            Depth = length * bite * (beat.Heavy ? .85f * seat + .15f * turn : .6f * seat) * (1 - draw);
            Compression = give * (beat.Heavy ? 1 : .62f) * seat * (1 - .45f * draw) * (1 - settle);
            Tug = bite * (beat.Shank ? .95f : .4f) * turn * (1 - draw);
            Recoil = give * draw * (1 - settle);
            float lift = beat.Shank ? 1.8f * turn * (1 - draw) : beat.Index == 1 ? -.9f : .35f;
            Shift = direction * (1.65f * Compression - .62f * Tug + .84f * Recoil)
                + Vector2.up * (lift * Compression - .76f * Recoil);
            Flash = Progress < Contact ? 0 : .72f * (1 - beat.At(beat.Contact, beat.Stop + .025f));
        }
    }
}
