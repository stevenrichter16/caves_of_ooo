using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    // Shared by sprite bodies and live foreground tiles. The pose acts on the
    // artwork around its pivot. The cell, movement interpolation and shadow stay put.
    internal readonly struct AfflictionPose
    {
        private const int StepsPerCycle = 16;
        public const int StepsPerSecond = 12;
        public static readonly AfflictionPose Rest = new AfflictionPose(0f, 0f, 0f, 1f, 1f);

        public readonly Vector3 Offset;
        public readonly Quaternion Rotation;
        public readonly Vector3 Scale;

        private AfflictionPose(float x, float y, float angle, float width, float height)
        {
            Offset = new Vector3(x / 16f, y / 16f);
            Rotation = Quaternion.Euler(0f, 0f, angle);
            Scale = new Vector3(width, height, 1f);
        }

        public Matrix4x4 Matrix => Matrix4x4.TRS(Offset, Rotation, Scale);

        // Repeated poses hold their silhouette. Burning recoils twice,
        // poison buckles and heaves, and shock snaps through stiff spasms.
        private static readonly AfflictionPose Recoil = new(1f, -0.5f, -13f, 1.12f, .78f);
        private static readonly AfflictionPose Flinch = new(-1.5f, 1.5f, 15f, .87f, 1.09f);
        private static readonly AfflictionPose Cringe = new(.5f, -.75f, -7f, 1.06f, .83f);
        private static readonly AfflictionPose Hunch = new(.5f, -1f, -7f, 1.10f, .78f);
        private static readonly AfflictionPose Heave = new(1.25f, -1.5f, -17f, 1.16f, .58f);
        private static readonly AfflictionPose Recover = new(.5f, -.75f, -4f, 1.04f, .91f);
        private static readonly AfflictionPose JerkLeft = new(-1.75f, .75f, 15f, .81f, 1.15f);
        private static readonly AfflictionPose JerkRight = new(1.75f, .75f, -14f, .81f, 1.15f);
        private static readonly AfflictionPose LockUp = new(0f, 1f, 0f, .82f, 1.20f);

        private static readonly AfflictionPose[] Burning =
        {
            Rest, Recoil, Flinch, Cringe, Cringe, Recoil, Flinch, Cringe,
            Rest, Rest, Rest, Recoil, Cringe, Rest, Rest, Rest,
        };
        private static readonly AfflictionPose[] Poison =
        {
            Rest, Rest, Rest, Recover, Hunch, Hunch, Heave, Hunch,
            Heave, Hunch, Heave, Recover, Recover, Rest, Rest, Rest,
        };
        private static readonly AfflictionPose[] Shock =
        {
            Rest, JerkLeft, JerkRight, LockUp, JerkLeft, LockUp, Rest, Rest,
            Rest, JerkRight, JerkLeft, JerkRight, LockUp, Rest, Rest, Rest,
        };

        public static int ClockStep => (int)(Time.unscaledTimeAsDouble * StepsPerSecond);

        public static BodyAffliction ForLivingActor(Entity entity)
        {
            if (entity == null || CombatSystem.IsDeathHandled(entity)
                || entity.GetStatValue("Hitpoints") <= 0) return BodyAffliction.None;
            return entity.GetPart<StatusEffectsPart>()?.GetBodyAfflictions() ?? BodyAffliction.None;
        }

        public static AfflictionPose Sample(BodyAffliction active, int step)
        {
            if (active == BodyAffliction.None) return Rest;
            step = Mathf.Max(0, step);
            int frame = step % StepsPerCycle;
            bool burning = (active & BodyAffliction.Burning) != 0;
            bool poison = (active & BodyAffliction.Poison) != 0;
            bool shock = (active & BodyAffliction.Shock) != 0;
            int count = (burning ? 1 : 0) + (poison ? 1 : 0) + (shock ? 1 : 0);
            if (count == 0) return Rest;

            // Play a full cycle per effect so overlapping statuses remain readable.
            int cycle = (step / StepsPerCycle) % count;
            if (burning && cycle == 0) return Burning[frame];
            if (poison && cycle == (burning ? 1 : 0)) return Poison[frame];
            return Shock[frame];
        }
    }
}
