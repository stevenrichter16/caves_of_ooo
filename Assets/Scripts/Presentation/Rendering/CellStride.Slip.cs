using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal partial struct CellStride
    {
        // The actor is already at End. Sample the actual route against the
        // presentation clock, with one catch at the end of the entire skid.
        private SlipTrail slip;
        private Vector2 pitch;
        private float approach;
        private const float Glide = .118f;
        private const float Stumble = .094f;

        private Vector3 At(int i)
        {
            var cell = slip.Cells[i];
            return new Vector3((cell.X - slip.End.X) * pitch.x,
                (slip.End.Y - cell.Y) * pitch.y, 0);
        }

        internal void StartSlip(SlipTrail path, bool small, Vector2 tileSize, Vector3 displayedOffset)
        {
            this = default;
            slip = path;
            pitch = tileSize;
            Bounds = small;
            from = displayedOffset;
            from.z = 0;
            approach = (from - At(0)).sqrMagnitude > .001f ? .095f : 0;
            landing = approach + path.Steps * Glide
                + (path.BlockedX != 0 || path.BlockedY != 0 ? Stumble : 0) + .079f;
        }

        private static float Balance(Vector3 heading) =>
            heading.x != 0 ? Mathf.Sign(heading.x) : .54f * Mathf.Sign(heading.y);

        private Vector3 Slide(float age)
        {
            if (age >= Duration) { this = default; return Vector3.zero; }
            for (int k = 0; k <= slip.Steps; ++k)
                if (!slip.Cells[k].IsVisible || !slip.Cells[k].Explored)
                { this = default; return Vector3.zero; }

            float t = age - approach;
            if (t < 0)
            {
                float u = Smooth(age / approach);
                Pose = u > .2f && u < .73f ? 1 : 0;
                Lift = (Bounds ? 2.6f : .5f) * 4 * u * (1 - u);
                return Vector3.Lerp(from, At(0), u);
            }

            // Feet shoot ahead while the head falls back. A blocked attempt
            // stays over its own footprint, even when it ends a long skid.
            Lift = 0;
            float travel = slip.Steps * Glide;
            int i = Mathf.Min(Mathf.FloorToInt(t / Glide), slip.Steps - 1);
            bool blocked = slip.BlockedX != 0 || slip.BlockedY != 0;
            Vector3 offset, heading;
            if (blocked && t >= travel)
            {
                i = slip.Steps;
                heading = new Vector3(slip.BlockedX, -slip.BlockedY).normalized;
                float u = Smooth((t - travel) / Stumble);
                offset = heading * (2.5f / 16f * 4 * u * (1 - u));
            }
            else
            {
                heading = At(i + 1) - At(i);
                float u = Mathf.Clamp01(t / Glide - i);
                // Maintain speed across the intermediate cells. Ease only
                // into the initial launch and out of the final slide.
                if (i == 0) u *= 1 - .72f * (1 - u) * (1 - u);
                if (i == slip.Steps - 1 && !blocked) u += .88f * u * u * (1 - u);
                offset = At(i) + heading * u;
            }
            // The feet change direction at the corner. The shoulders carry
            // through it before the actor throws their weight the other way.
            float side = Balance(heading);
            if (i > 0)
                side = Mathf.Lerp(Balance(At(i) - At(i-1)), side, Smooth((t - i*Glide) / .071f));
            float after = t - travel - (blocked ? Stumble : 0);
            float skid = Smooth(t / .052f) * (1 - Smooth((after + .035f) / .08f));
            float brace = Smooth((after + .022f) / .065f) * (1 - Smooth((after - .043f) / .108f));
            lean = side * (Bounds ? 10 : 18) * (skid - .43f * brace);
            press = (Bounds ? .17f : .095f) * skid + .15f * brace;
            Pose = after > -.012f && after < .083f ? 1 : 0;
            return offset;
        }
    }
}
