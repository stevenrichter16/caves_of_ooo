using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // A Naming has a gold thread even when its bearer has no blood.
        const int KnotGold = 0xd99558, KnotLight = 0xffefd0;
        int KnotCord => blood != 0 ? blood : 0x956040;
        int KnotShade => blood != 0 ? 0x351721 : 0x34263b;

        private void LastKnot(float t)
        {
            switch (Variant)
            {
                case 1: DrawnApart(t); break;
                case 2: WindingKnot(t); break;
                default: Unknot(t); break;
            }
        }

        // The feet hold. The ribs narrow to a trunk while the arms of
        // the knot reach up. The strand at the crown lets go last.
        void Unknot(float t)
        {
            float scale = Mathf.Clamp((height + radius * 2) / 38, .5f, 1.4f);
            float snag = Ease(0, .23f, t);
            float tension = snag * (1 - Ease(.55f, .91f, t));
            float slack = Ease(.66f, 1.14f, t);
            float cx = side * (2 * tension + 1) * scale;
            float cy = Mathf.Lerp(height * (body.Shoulder - .06f + .12f * tension), 2, slack);
            float length = Mathf.Min(44, height * .87f);
            float spread = Mathf.Min(.58f, 10 / radius);
            for (int y = 0; y < height; ++y)
            {
                float u = y / (float)height;
                float pinch = Mathf.Sin(Mathf.PI * u) * tension;
                for (int x = -R(radius) - 1; x <= R(radius) + 1; ++x)
                {
                    var c = Skin(x, y);
                    if (c.a < 64) continue;
                    float strand = Noise((x + 25) * 15);
                    float lift = Mathf.InverseLerp(.27f + .34f * strand, .84f + .23f * strand, t);
                    float pull = Bell(.14f, .75f, t - .27f * strand);
                    float px = x * (1 - .85f * pinch) + side * u * (pull - slack) * 5 * scale;
                    float py = y + (u * 4 * tension + pull * 2) * scale;
                    float rest = 2 + spread * x + Mathf.Sin(u * 6) * 1.4f;
                    px = Mathf.Lerp(px, -side * (u - .5f) * length, lift * lift);
                    py = Mathf.Lerp(py, Mathf.Max(0, rest), lift * lift);
                    Put(R(px), R(py), Tone(c, KnotShade, lift * .38f));
                }
            }
            if (t < .055f) return;
            for (int i = 0; i < 5; i++)
            {
                float u = Ease(.07f + .05f * i, .32f + .05f * i, t);
                float release = Ease(.56f + .085f * i, 1.1f + .085f * i, t);
                int dir = (i % 2 == 0 ? 1 : -1) * side;
                float end = dir * scale * Mathf.Lerp(7 + i * 1.6f, 3 + i, release);
                float up = Mathf.Lerp(height * (.56f + .18f * i), 1 + i % 2, release);
                int last = release > .9f && i > 1 ? 6 : R(30 * u);
                for (int j = 0; j <= last; j++)
                {
                    float a = j / 30f;
                    float bend = Mathf.Sin(a * 6.28f + i + t * 4) * a * (1 - release);
                    float xx = Mathf.Lerp(cx, end, a) + side * 3 * scale * bend;
                    float yy = Mathf.Lerp(cy, up, a) - 4 * a * (1 - a) * Mathf.Lerp(3, 1, tension);
                    Dot(xx, yy, j < 4 || i == 0 ? KnotCord : j % 5 == 1 ? KnotLight : KnotGold);
                }
            }
            float turn = t * 9 * (1 - Ease(.38f, 1.23f, t));
            for (int j = 0; j < 26; j++)
            {
                float a = turn + j * .25f;
                Dot(cx + Mathf.Cos(a) * (2 + slack), cy + Mathf.Sin(2 * a) * (1 + snag),
                    j < 13 ? KnotShade : j % 6 == 2 ? KnotLight : KnotCord);
            }
        }

        // The head and feet wrench in opposite directions. The strands
        // part one by one. A final loose thread connects the two halves.
        void DrawnApart(float t)
        {
            int seam = Mathf.Clamp(R((hip + shoulder) * .5f), 1, height - 1);
            float pull = Ease(.08f, .46f, t);
            float angle = (pull + .07f * Bell(.43f, .68f, t)) * Mathf.PI * .5f;
            float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
            float gap = Mathf.Clamp(.29f * height, 3, 7) * pull - 2 * Ease(.85f, 1.28f, t);
            float half = Mathf.Max(seam, height - seam);
            float length = Mathf.Lerp(1, Mathf.Min(.82f, 14 / half), pull);
            float width = Mathf.Lerp(1, Mathf.Min(.5f, 5 / radius), pull);
            float hang = Mathf.Lerp(seam, height * .63f, pull);
            float rest = Mathf.Clamp(radius * .35f, 1, 4);
            float strain = Bell(.19f, .89f, t);
            float feet = Mathf.Lerp(hang - 3 * strain, rest, Ease(.67f, .99f, t)) + Bell(.99f, 1.16f, t);
            float head = Mathf.Lerp(hang + 2 * strain, rest, Ease(.84f, 1.2f, t)) + 2 * Bell(1.2f, 1.38f, t);
            float center = 2 * side * pull;
            for (int y = 0; y < height; ++y)
            {
                int dir = y < seam ? -1 : 1;
                float along = (y - seam) * length;
                float px = center + side * (dir * gap + along * sin);
                float py = (dir < 0 ? feet : head) + along * cos;
                for (int x = -R(radius) - 1; x <= R(radius) + 1; ++x)
                {
                    var c = Skin(x, y);
                    if (c.a < 64) continue;
                    float cross = x * width;
                    float v = Mathf.Max(0, py - side * cross * sin);
                    Put(R(px + cross * cos), R(v), Tone(c, KnotShade, .36f * pull));
                }
            }
            if (pull < .12f) return;
            for (int i = 0; i < 5; ++i)
            {
                float age = t - .56f - .09f * i;
                float snap = i == 4 ? 0 : Ease(0, .18f, age);
                float slack = i == 4 ? Ease(.74f, 1.26f, t) : 0;
                float offset = (2 - i) * Mathf.Min(1.8f, radius * .24f);
                // The cords twist through each other. The lowest loops dip
                // under their own weight before the broken ends whip back.
                float sag = strain * (i % 2 == 0 ? 2 + .68f * i : -.85f);
                float flick = (i % 2 == 0 ? 5 : -4) * snap;
                for (int j = -20; j <= 20; ++j)
                {
                    float u = j * .05f;
                    if (Mathf.Abs(u) < snap) continue;
                    float x = center + side * gap * u;
                    float y = Mathf.Lerp(feet, head, .5f + u * .5f) + offset * pull;
                    float twist = strain * Mathf.Sin(4 * u + i * 2 + t * 11);
                    y += (1 - u * u) * (flick + twist - sag - 2 * (1 - pull) - 3 * slack);
                    Dot(x, Mathf.Max(0, y), i % 2 == 1 ? KnotCord : (j + i) % 7 == 0 ? KnotLight : KnotGold);
                }
                if (blood == 0 || i == 4 || age <= 0 || age > .47f) continue;
                float drop = hang + offset + 8 * age - 116 * age * age;
                if (drop > 0) Dot(center + (i % 2 == 0 ? -1 : 1) * 11 * age, drop, blood);
            }
        }

        // The feet wind in first. The crown trails around the outside of
        // the coil, which falls edge-on, rebounds and flattens on the floor.
        void WindingKnot(float t)
        {
            float spin = Ease(.22f, 1.31f, t) + .05f * Bell(1.31f, 1.5f, t);
            float drop = Ease(.89f, 1.24f, t);
            float bounce = Bell(1.24f, 1.48f, t);
            float size = Mathf.Clamp(.4f * height + .34f * radius, 5, 14);
            float span = size * (1 - .22f * drop + .1f * bounce);
            float squash = 1 - .5f * drop + .24f * bounce;
            float cx = side * (2 + 2 * Bell(.22f, 1.24f, t));
            float cy = Mathf.Lerp(.58f * height + 5, size * .28f, drop) + 3 * bounce;
            // Sample along the arc at pixel intervals so the outside of
            // a wide turn stays connected even on a very short sprite.
            int steps = Mathf.Max(height, R(size * 12));
            for (int j = 0; j <= steps; j++)
            {
                float u = j / (float)steps;
                int y = R(u * (height - 1));
                float curl = Ease(.06f + .34f * u, .48f + .33f * u, t);
                float a = 10.6f * u + 6.28f * spin - 1.57f;
                float dx = side * Mathf.Cos(a), dy = squash * Mathf.Sin(a);
                float ring = span * (.09f + .82f * u);
                float width = Mathf.Min(.3f, size * .16f / radius);
                for (int x = -R(radius) - 1; x <= R(radius) + 1; ++x)
                {
                    var c = Skin(x, y);
                    if (c.a < 64) continue;
                    float r = ring + x * side * width;
                    float px = Mathf.Lerp(x, cx + dx * r, curl);
                    float py = Mathf.Lerp(y, cy + dy * r, curl);
                    Put(R(px), R(Mathf.Max(0, py)), Tone(c, KnotShade, curl * .33f));
                }
                if (curl < .85f) continue;
                float rim = ring + width * radius;
                Dot(cx + dx * rim, Mathf.Max(0, cy + dy * rim),
                    j % 11 == 0 ? KnotLight : j % 11 < 7 ? KnotGold : KnotCord);
            }
        }
    }
}
