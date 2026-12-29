using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Blueprint defaults also cover creatures in older saves. A Props
        // entry can assign any repertoire to a new species or individual.
        // A non-matching explicit value (e.g. "Default") opts out.
        static DeathStyle CreatureStyle(CavesOfOoo.Core.Entity victim)
            => victim.GetProperty("DeathAnimation", victim.BlueprintName) switch
            {
                "MarlbackScrabbler" or nameof(DeathStyle.Shale) => DeathStyle.Shale,
                "PrickleBrowGecko" or nameof(DeathStyle.Spines) => DeathStyle.Spines,
                "SimaSteward" or nameof(DeathStyle.SeedFlight) => DeathStyle.SeedFlight,
                "GroveLanternMoth" or nameof(DeathStyle.LanternDust) => DeathStyle.LanternDust,
                "GlasspaneFrog" or nameof(DeathStyle.GlassHeart) => DeathStyle.GlassHeart,
                "MawToad" or nameof(DeathStyle.GreatMaw) => DeathStyle.GreatMaw,
                "CanopyStrangler" or nameof(DeathStyle.Constrict) => DeathStyle.Constrict,
                "StoneGolem" or nameof(DeathStyle.Masonry) => DeathStyle.Masonry,
                "DuneLurker" or nameof(DeathStyle.Burrow) => DeathStyle.Burrow,
                "VaultSentinel" or nameof(DeathStyle.WardIron) => DeathStyle.WardIron,
                _ => DeathStyle.None
            };

        static bool IsCreatureStyle(DeathStyle value) => value is >= DeathStyle.Shale and <= DeathStyle.WardIron;

        // Local coordinates run from -1 to 1 across the painted width,
        // and from 0 to 1 up from the feet. All poses use the live sample.
        readonly struct Stance
        {
            public readonly Vector2 Center, Right, Up;
            public readonly float Width, Length;
            public Stance(Vector2 center, float angle, float width, float length)
            {
                Center = center;
                Up = Axis(angle);
                Right = new Vector2(Up.y, -Up.x);
                Width = width;
                Length = length;
            }

            public Vector2 At(float x, float y) => Center + Right * (x * Width) + Up * ((y - .5f) * Length);
        }

        float Size => Mathf.Clamp((height + 2 * radius) / 30f, .66f, 1.35f);
        static float Arch(float u) => 4 * u * (1 - u);
        static float Phase(float start, float end, float t) => Mathf.InverseLerp(start, end, t);

        Stance Ground(float x, float lift, float angle, float width = 1, float length = 1)
        {
            var axis = Axis(angle);
            float w = radius * width, h = height * length;
            float cy = Mathf.Abs(axis.x) * (w - .5f) + Mathf.Abs(axis.y) * (h - 1) * .5f;
            return new Stance(new Vector2(x, Mathf.Max(0, cy) + lift), angle, w, h);
        }

        // Inverse sample the moving slice, including through flips, folds
        // and narrow silhouettes. Bounds are fractions, never atlas offsets.
        void BodyPixels(Stance pose, float shade = 0, float left = -1, float right = 1,
            float bottom = 0, float top = 1, float opacity = 1,
            AcidCut cut = AcidCut.None, float depth = 0)
        {
            float w = Mathf.Max(.5f, pose.Width), h = Mathf.Max(1, pose.Length);
            int dx = Mathf.CeilToInt(Mathf.Abs(pose.Right.x) * w + Mathf.Abs(pose.Up.x) * h * .5f);
            int dy = Mathf.CeilToInt(Mathf.Abs(pose.Right.y) * w + Mathf.Abs(pose.Up.y) * h * .5f);
            int cx = R(pose.Center.x), cy = R(pose.Center.y);
            // Skin flips around a pixel boundary. On an odd width its
            // middle pixel lies on the opposite side of that boundary.
            int mirrorOffset = flip && (body.Right - body.Left) % 2 == 0 ? 1 : 0;
            int low = Mathf.Max(0, cy - dy), high = Mathf.Min(Side - Base - 1, cy + dy);
            int begin = Mathf.Max(-Side / 2, cx - dx), end = Mathf.Min(Side / 2 - 1, cx + dx);
            for (int y = low; y <= high; ++y)
            for (int x = begin; x <= end; ++x)
            {
                var d = new Vector2(x, y) - pose.Center;
                float u = Vector2.Dot(d, pose.Right) / w;
                float v = Vector2.Dot(d, pose.Up) / h + .5f;
                if (u < left || u >= right || v < bottom || v >= top) continue;
                var c = Skin(Mathf.FloorToInt(u * radius + .5f) - mirrorOffset,
                    Mathf.FloorToInt(v * height));
                if (c.a < 64) continue;
                if (shade > 0) c = Tone(c, 0x24131d, shade);
                if (cut != AcidCut.None && !Corrode(ref c, u, v, cut, depth)) continue;
                if (scorch > 0) c = Scorched(c, scorch);
                c.a = (byte)(c.a * opacity);
                Put(x, y, c);
            }
        }

        void Mark(Vector2 p, int ink) => Dot(p.x, p.y, ink);

        void Stroke(Vector2 a, Vector2 b, int ink)
        {
            var d = b - a;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y))));
            for (int i = 0; i <= steps; ++i) Mark(a + d * (i / (float)steps), ink);
        }

        static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, float u)
            => Vector2.Lerp(Vector2.Lerp(a, b, u), Vector2.Lerp(b, c, u), u);

        void Oval(Vector2 p, float w, float h, int edge, int fill, int light)
        {
            int a = R(w), b = R(h);
            for (int y = -b; y <= b; ++y)
            {
                float v = y / (b + .25f);
                int span = R(a * Mathf.Sqrt(1 - v * v));
                for (int x = -span; x <= span; ++x)
                    Dot(p.x + x, p.y + y, Mathf.Abs(x) == span || y == -b ? edge :
                        y == b || x == 1 - span && y > 0 ? light : fill);
            }
        }
    }
}
