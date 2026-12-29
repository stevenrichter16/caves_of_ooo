using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // The fracture boundaries belong to the painted body. The two faces
        // of each crack fly apart as pieces, including the creature's colors.
        int Facet(int x, int y)
        {
            int row = Mathf.FloorToInt((y + Mathf.Abs(x) * .40f + (x & 1) * .55f) * 3.2f / height);
            int edge = R(Mathf.Sin(y * .63f + row) * 1.3f);
            return 3 * row + (x < edge - radius * .36f ? 0 : x > edge + radius * .34f ? 2 : 1);
        }

        void Freeze(float t)
        {
            if (Variant == 1) SplitIce(t);
            else if (Variant == 2) CrushIce(t);
            else BurstIce(t);
            for (int j = 1; j <= (Variant == 0 ? 21 : 12); j++)
            {
                float u = (t - (Variant == 1 ? .43f : .302f)) / (.38f + Noise(j) * .28f);
                if (u < 0 || u >= 1) continue;
                float x = (j % 2 == 0 ? -1 : 1) * (1 + 17 * u * Noise(j * 3));
                float y = (height * Noise(j) + 33 * u) * (1 - u);
                Dot(x, y, 0xe8fff5);
                if (j % 3 == 0) Dot(x, y - 1, 0x70bbe0);
            }
        }

        void BurstIce(float t)
        {
            float chill = Ease(0, .16f, t);
            for (int y = 0; y < height; y++)
            for (int x = -R(radius) - 1; x <= R(radius) + 1; x++)
            {
                var skin = Skin(x, y);
                if (skin.a < 64) continue;
                int shard = Facet(x, y);
                bool crack = Facet(x - 1, y) != shard || Facet(x, y + 1) != shard;
                bool rim = Skin(x, y + 1).a < 64 || Skin(x - 1, y).a < 64;
                int ice = rim ? 0xd6ffef : (x * 3 + y * 2 + 100) % 9 < 3 ? 0x85dce1 : 0x4e92bd;
                var c = Tone(skin, ice, chill * (rim ? .96f : .67f));
                if (crack && t > .13f + .12f * y / height)
                    c = Ink(t < .32f ? 0xf1ffff : 0x397392);
                float v = Noise(shard + 3);
                float u = Mathf.InverseLerp(.315f + .043f * v, .78f + .15f * v, t);
                int dir = shard % 3 - 1;
                float away = dir * (4 + v * 3) + 2 * (Noise(shard * 5) - .5f);
                float drop = u * u;
                float px = x * (1 - drop * .28f) + away * (2 - u) * u;
                float py = Mathf.Lerp(y, (y % 5) * .69f + v, drop) +
                    (4 + 7 * v) * u * (1 - u) + Bell(.77f + .15f * v, .94f + .15f * v, t) * 1.7f;
                Put(R(px), R(py), c);
            }
        }

        // Two mirror slabs hinge apart. Strands stretch between the cracked
        // edges and recoil separately before the ice strikes the ground.
        void SplitIce(float t)
        {
            float open = Ease(.23f, .64f, t);
            float angle = 1.48f * open - Bell(.64f, .79f, t) * .18f;
            float tilt = Mathf.Sin(angle), rise = Mathf.Cos(angle);
            float gap = Ease(.19f, .38f, t) * 2 + Ease(.52f, .83f, t);
            float reach = Mathf.Min(1, 18f / height);
            for (int y = 0; y < height; y++)
            {
                int seam = R(Mathf.Sin(y * .88f) + .4f * Mathf.Cos(y * 2.3f));
                float along = y * Mathf.Lerp(1, reach, open);
                float outer = gap + tilt * along;
                bool join = Skin(seam, y).a >= 64 && Skin(seam - 1, y).a >= 64;
                for (int x = -R(radius) - 1; x <= R(radius) + 1; x++)
                {
                    var c = Skin(x, y);
                    if (c.a < 64) continue;
                    int dir = x < seam ? -1 : 1;
                    float cold = Ease(.001f, .16f + .07f * y / height, t);
                    bool edge = join && (x == seam || x == seam - 1);
                    int ice = edge || Skin(x, y + 1).a < 64 ? 0xe2ffff :
                        (y + x * 3 + 96) % 12 < 4 ? 0x3f6e9b : 0x7bd6df;
                    c = Tone(c, ice, cold * (edge ? 1 : .78f));
                    if (blood != 0 && edge && (y % 4) < 2)
                        c = Tone(c, blood, .91f * Ease(.29f, .43f, t));
                    int px = R(outer * dir + rise * x);
                    int py = R(rise * along + tilt * Mathf.Abs(x) * .74f);
                    Put(px, py, c);
                    if (edge && open > .11f) Put(px, py + 1, Ink(0xacfff8));
                }
                if (blood == 0 || !join || y % 3 != 1 || y < hip * .5f || t < .26f) continue;
                float snap = Ease(.39f, .52f, t - Noise(y) * .14f);
                if (snap >= 1) continue;
                for (int i = -R(outer); i <= R(outer); i++)
                {
                    float slack = 1 - Mathf.Abs(i / outer);
                    if (slack > 1 - snap) continue;
                    Dot(i, rise * along - slack * (1 + open * 3), i % 5 == 0 ? 0xfa8870 : blood);
                }
            }
        }

        // The ankles fail first. Each frozen layer drives another broken
        // shelf down through the previous one and ejects thin ice spines.
        void CrushIce(float t)
        {
            for (int y = 0; y < height; y++)
            for (int x = -R(radius) - 1; x <= R(radius) + 1; x++)
            {
                var c = Skin(x, y);
                if (c.a < 64) continue;
                int band = (y * 5 + Mathf.Abs(x)) / height;
                float split = .125f + band * .073f;
                float hit = Ease(split, split + .23f, t);
                float fracture = Ease(.02f, .105f, t);
                bool edge = (y * 5 + Mathf.Abs(x)) % height < 5;
                int hue = edge ? 0xe3fff9 : x % 4 == 0 ? 0x96e9ed : 0x326aa1;
                c = Tone(c, hue, fracture * (edge ? .94f : .65f));
                float shove = Mathf.Sign(x) * (2 + 5 * Noise(band * 7));
                float floor = y * Mathf.Min(.21f, 5f / height) + Noise(x) * 1.6f;
                int py = R(Mathf.Lerp(y, floor, hit * hit));
                int px = R(x + shove * hit);
                Put(px, py, c);
                if (x % 3 == 0 && hit > 0 && Skin(x, y + 1).a < 64)
                    Dot(px, py + 1, 0xd3ffff);
            }
            for (int i = -6; i <= 6; ++i)
            {
                float progress = Ease(.36f, .72f, t - .17f * Noise(i + 11));
                float length = (4 + Noise(i * 7 + 2) * Mathf.Min(9, height * .42f)) * progress;
                for (int j = 1; j <= R(length); j++)
                {
                    float x = i * 1.14f + j * i * .095f;
                    if (j < length - 1) Dot(x + 1, j, 0x366190);
                    Dot(x, j, j < length - 2 ? 0x71bdd5 : 0xeaffef);
                }
            }
        }

        void Burn(float t)
        {
            charred = Ease(.04f, .43f, t) * .72f;
            float collapse = Mathf.InverseLerp(.17f, .65f, t);
            int tick = (int)(t * 14);
            float flame = (1 - Ease(.45f, .97f, t)) * Ease(0, .105f, t);
            float extent = Mathf.Lerp(radius, height * .39f, Ease(.35f, .65f, t));
            if (Variant == 1)
            {
                BurnInside(t);
                extent = radius * .72f;
                flame *= .64f * Ease(.12f, .44f, t);
                collapse = Ease(.51f, .87f, t);
            }
            else if (Variant == 2)
            {
                AshWind(t);
                extent *= .74f;
                flame *= .65f * (1 - Ease(.2f, .56f, t));
            }
            else Fall(collapse, 23 * side * Bell(.02f, .42f, t), 0, .17f * Bell(.19f, .52f, t), 0, -side);
            // Flame fronts climb the outline before falling in with the torso.
            for (int i = 0; i < 11 && flame > 0; ++i)
            {
                float x = (i - 5) * extent / 5;
                int root = R(Mathf.Lerp((i % 3) * height * .25f, 2, collapse));
                int len = R((5 + height * (.16f + Noise(11 * i + tick) * .49f)) * flame);
                for (int y = 0; y < len; y++)
                {
                    float u = y / (float)len;
                    float at = x + u * 2 * Mathf.Sin(tick * .91f + i * .84f + y * .41f) - 2 * u;
                    if (u < .63f) Dot(at + 1, root + y, 0xb93e24);
                    Dot(at, root + y, u > .7f ? 0xe95920 : u > .25f ? 0xff9b22 : 0xffdc57);
                    if (u < .28f && i % 2 == 1) Dot(at - 1, root + y, 0xfff6aa);
                }
            }
            for (int i = 1; i <= 22; ++i)
            {
                float a = t - .06f - Noise(i * 7) * .85f;
                if (a < 0 || a > .71f) continue;
                bool smoke = i % 3 != 0;
                float x = (Noise(i) * 2 - 1) * extent + 2 * Mathf.Sin(a * 9 + i) - a * 6;
                float y = 3 + (smoke ? 22 : 36) * a + flame * 9;
                if (!smoke) { Dot(x, y, a < .34f ? 0xffcb51 : 0xee652f); continue; }
                var soot = Ink(i % 2 == 0 ? 0x322936 : 0x968781);
                var haze = Ink(0xc9bca7);
                soot.a = haze.a = (byte)(210 * (1 - a / .71f));
                int w = 1 + R(3 * a);
                for (int j = -w; j <= w; ++j)
                {
                    int top = R(y) + (Mathf.Abs(j) == w ? 0 : 1);
                    Put(R(x) + j, top, haze);
                    Put(R(x) + j, top - 1, soot);
                    if (w > 1) Put(R(x) + j, top - 2, soot);
                }
            }
            for (int i = -7; i <= 7; i += 3)
                if (t > .6f && t < .85f + Noise(i) * .65f) Dot(i, 2 + i % 2, 0xdf5d24);
        }

        // Heat opens seams in the actual sprite. The body slowly kneels,
        // then the head drops face-first against the blackened ribs.
        void BurnInside(float t)
        {
            float kneel = Ease(.17f, .49f, t), buckle = Ease(.51f, .79f, t);
            float legs = 1 - kneel * .65f;
            float ribs = 1 - buckle * .54f;
            float arch = Bell(.08f, .54f, t);
            var hipAt = new Vector2(0, hip * legs);
            float tilt = -side * (arch * 22 - buckle * 22);
            var neckAt = hipAt + new Vector2(Mathf.Sin(tilt * Mathf.Deg2Rad),
                Mathf.Cos(tilt * Mathf.Deg2Rad)) * ((shoulder - hip) * ribs);
            Segment(0, (int)hip + 1, Vector2.zero, 0, legs, 1, kneel * .38f);
            Segment((int)hip, (int)shoulder + 1, hipAt, tilt, ribs, 1, .12f * buckle);
            Segment((int)shoulder, height, neckAt, side * (113 * buckle - 36 * arch),
                1 - buckle * .23f, 1 - buckle * .27f, .15f * buckle);
            float glow = Ease(.04f, .23f, t) * (1 - Ease(.58f, 1.29f, t));
            for (int i = 0; i < pixels.Length; ++i)
            {
                if (pixels[i].a < 64) continue;
                int x = i % Side - Side / 2, y = i / Side - Base;
                float bands = Mathf.Abs(Mathf.Sin((y + Mathf.Abs(x) * .48f) * 1.22f));
                if (bands < .37f || Mathf.Abs(x) < 1)
                    pixels[i] = Tone(pixels[i], bands < .19f ? 0xffdc79 : 0xf04c20, glow);
                else if (t > .16f && Noise(i) < .11f)
                    pixels[i] = Tone(pixels[i], 0x8f351e, Ease(.16f, .38f, t));
            }
        }

        // A hot gust strips the upper skin off in curls. Heavy flakes keep
        // the source colours until they fall into the downwind cinder bank.
        void AshWind(float t)
        {
            float bow = Bell(.03f, .59f, t);
            float spread = Mathf.Min(1, 22f / (radius + 13));
            for (int y = 0; y < height; y++)
            for (int x = -R(radius) - 1; x <= R(radius) + 1; x++)
            {
                var c = Skin(x, y);
                if (c.a < 64) continue;
                float roll = Noise((x + 30) / 2 + (y / 3) * 17);
                float delay = .06f + .41f * (1 - y / (float)height) + .22f * roll;
                float age = t - delay;
                float lift = Mathf.InverseLerp(0, .42f, age);
                float sway = bow * y / 3;
                if (roll > .54f && y > hip)
                {
                    if (lift >= 1) continue;
                    float drift = 12 * lift + 2 * Mathf.Sin(roll * 12 + lift * 7) * lift;
                    int px = R(x + side * (sway + drift));
                    int py = R(y + lift * (10 + roll * 6));
                    c = Tone(c, 0xff8627, Ease(-.15f, .03f, age));
                    c = Tone(c, 0x41333a, Ease(.05f, .21f, age));
                    c.a = (byte)(255 * (1 - lift));
                    Put(px, py, c);
                    continue;
                }
                int dx = R((x + side * (sway + lift * (3 + 10 * roll))) * Mathf.Lerp(1, spread, lift));
                int dy = R(Mathf.Lerp(y, Noise(x * 3 + y) * 4, lift * lift));
                c = Tone(c, 0xf76819, Ease(-.29f, 0, age));
                c = Tone(c, Noise(x + y) < .22f ? 0x665455 : 0x261a21, Ease(.01f, .35f, age));
                Put(dx, dy, c);
            }
        }

        void Shock(float t)
        {
            float stop = Variant == 0 ? .45f : Variant == 1 ? .34f : .57f;
            float land = Variant == 0 ? .73f : Variant == 1 ? .62f : .84f;
            float lockUp = Ease(0, .085f, t) * (1 - Ease(stop - .055f, stop + .08f, t));
            float phase = Mathf.InverseLerp(stop, land, t);
            if (Variant == 2) GroundStrike(t, phase, lockUp);
            else if (Variant == 1)
            {
                float recoil = Bell(.055f, .50f, t);
                float twist = Bell(.71f, .88f, t);
                Fall(phase - .15f * twist, side * 35 * recoil, 5 * recoil, -.08f * lockUp,
                    -side * 3 * recoil, -side);
            }
            else Fall(phase, -side * 7 * lockUp, lockUp * 2, -.1f * lockUp,
                lockUp * Mathf.Sin(t * 38), side);

            // A single travelling glow. Only the thin arcs split and change
            // shape, never alternate full-body flashes.
            float front = Ease(0, stop, t);
            float peak = Bell(.015f, stop, t);
            int tick = (int)(t * 12);
            for (int y = -2; y < Mathf.Min(height + 9, Side - Base); ++y)
            {
                int start = Side / 2, end = -Side / 2;
                float level = (float)y / height;
                float pulse = Mathf.Clamp01(1 - 4 * Mathf.Abs(level - front)) * lockUp;
                for (int x = -Side / 2; x < Side / 2; ++x)
                {
                    int index = (Base + y) * Side + Side / 2 + x;
                    var c = pixels[index];
                    if (c.a < 64) continue;
                    start = Mathf.Min(start, x);
                    end = Mathf.Max(end, x);
                    c = Tone(c, 0x352739, phase * (Variant == 1 ? .48f : .21f));
                    c = Tone(c, 0x404b9d, lockUp * .6f);
                    pixels[index] = Tone(c, 0xeaffdb, pulse * .78f);
                }
                if (end <= start || t >= stop) continue;
                int spine = (start + end) / 2;
                if (Variant == 1 && y > 0 && y < height + 3 && peak > .23f)
                {
                    // Pale vertebrae visible through the arched silhouette.
                    int breadth = y % 3 == 1 && y < shoulder + 5 ? (end - start) / 3 : 0;
                    for (int i = -breadth; i <= breadth; ++i)
                    {
                        int j = (Base + y) * Side + Side / 2 + spine + i;
                        if (pixels[j].a >= 64)
                            pixels[j] = Tone(pixels[j], i == 0 ? 0xfffcca : 0x6beaff, peak);
                    }
                }
                if (Variant == 2 || peak <= .08f) continue;
                foreach (int k in ArcSides)
                {
                    int seed = tick * 7 + (y / 3) * 31 + k;
                    int x = (k < 0 ? start : end) + k * (1 + R(Noise(seed) * 3));
                    Dot(x, y, y % 4 == 2 ? 0xfbffd9 : 0x94ecff);
                    Dot(x + k, y, 0x5183d9);
                    if (y % 3 == 0) Dot(x - k, y, 0xbdfeff);
                }
            }
            if (Variant == 2) GroundArcs(t);
            Dust(t - land, Variant == 1 ? -side : side);
            float twitch = Bell(land + .025f, land + .17f, t);
            if (twitch > 0)
                for (int i = -5; i <= 6; i++) Dot(i, 3 + (i * i % 3) * twitch, 0xbafaef);
        }

        static readonly int[] ArcSides = { -1, 1 };

        // The feet lock to the ground. The spine draws taut until the two
        // joints fold in opposite directions under the creature's own weight.
        void GroundStrike(float t, float phase, float lockUp)
        {
            float knees = Ease(.47f, .71f, t);
            float head = Ease(.05f, 1, phase);
            float legLength = 1 + lockUp * .12f - knees * .64f;
            var hipAt = new Vector2(0, hip * legLength);
            float torso = -side * 71 * head;
            float angle = torso * Mathf.Deg2Rad;
            float length = 1 - .21f * head;
            var neckAt = hipAt + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * ((shoulder - hip) * length);
            Segment(0, (int)hip + 1, Vector2.zero, 0, legLength, 1, .36f * knees);
            Segment((int)hip, (int)shoulder + 1, hipAt, torso, length, 1, .23f * knees);
            Segment((int)shoulder, height, neckAt, -side * (112 * head - 13 * lockUp),
                length, 1 - .31f * head, .15f * knees);
        }

        void GroundArcs(float t)
        {
            float surge = Ease(.07f, .36f, t);
            foreach (int dir in ArcSides)
            {
                for (int i = 0; i < R(17 * surge); i++)
                {
                    int x = i * dir;
                    int y = R(2 * Noise(i / 2 + 8 * dir)) - 1;
                    if (t > .64f && i % 4 == 0) continue;
                    int color = t < .58f ? (i % 3 == 0 ? 0xadfeff : 0x439ed8) : 0x302334;
                    Dot(x, y, color);
                    if (i % 5 == 2) Dot(x + dir, y + 1, color);
                }
            }
            if (t < .04f || t > .54f) return;
            float reach = Ease(.04f, .13f, t) * (1 - Ease(.41f, .54f, t));
            for (int i = 0; i < R(reach * height * 1.4f); ++i)
            {
                int x = R((Noise(i / 3 * 7 + (int)(t * 11)) - .5f) * 5);
                Dot(x + 1, i, 0x4a6bbb);
                Dot(x, i, 0xd9fff6);
                if (i % 3 == 0) Dot(x - 1, i, 0xabf8ff);
            }
        }
    }
}
