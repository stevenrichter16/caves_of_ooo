using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // The wrist seams pull taut together. The feet leave the ground for
        // a beat before the arch parts and the host slams down face first.
        private void WardenSecond(float t)
        {
            float flinch = Bell(0, .27f, t);
            float hang = Ease(.21f, .55f, t) * (1 - Ease(.79f, 1.06f, t));
            float swing = Bell(.38f, .80f, t);
            float drop = Ease(.76f, 1.08f, t);
            float bounce = Bell(1.08f, 1.23f, t);
            float scale = Mathf.Clamp(height / 16f, .65f, 1.32f);
            var feet = new Vector2(side * scale * (7 * drop - 2 * swing),
                scale * (5 * hang + 1.5f * bounce) + drop * Mathf.Min(3, radius * .4f));
            float legs = side * (16 * swing - 90 * drop + 15 * bounce);
            float back = side * (20 * flinch - 15 * swing - 90 * drop);
            float chin = side * (38 * flinch - 50 * hang - 93 * drop + 19 * bounce);
            float length = 1 - .12f * drop;
            float width = 1 - .34f * drop;
            var belt = feet + Axis(legs) * (hip * length);
            var neck = belt + Axis(back) * ((shoulder - hip) * length);
            Segment(0, (int)hip + 1, feet, legs, length, width, .36f * drop);
            Segment((int)hip, (int)shoulder + 1, belt, back, length, width, .25f * drop);
            Segment((int)shoulder, height, neck, chin, length, width, .18f * drop);
            Dust(t - 1.08f, -side);

            // One wrist breaks through slightly later. The detached halves
            // of the arch curl outwards and settle on opposite sides.
            for (int dir = -1; dir <= 1; dir += 2)
            {
                float age = t - (dir == side ? .10f : .18f);
                float reach = Ease(0, .38f, age);
                if (reach == 0) continue;
                float meet = Ease(.29f, .48f, age);
                float split = Ease(.69f, .98f, age);
                float settle = Ease(.97f, 1.29f, age);
                var wrist = Vector2.Lerp(belt, neck, .27f) + Axis(back + 90) * (radius * .79f * width * dir);
                float span = Mathf.Min(13, radius + 4 * scale);
                var end = new Vector2(dir * Mathf.Lerp(span, 2, meet) + neck.x,
                    neck.y + scale * (4 + 6 * meet));
                end = Vector2.Lerp(end, new Vector2(dir * (span + 2), 8 * scale), split);
                end.y = Mathf.Lerp(end.y, 2, settle);
                var elbow = new Vector2(dir * (span + 4 * meet) + neck.x * .5f,
                    Mathf.Lerp(end.y + scale * 4, 5, settle));
                WardenCord(wrist, elbow, end, reach, age);
                BloomBurst(dir * 2, shoulder + scale * 15, age - .55f, dir + 6);
            }
        }

        private void WardenCord(Vector2 root, Vector2 bend, Vector2 tip, float reach, float age)
        {
            var p = root;
            int count = R(48 * reach);
            for (int i = 0; i <= count; i++)
            {
                float u = i / 48f;
                p = Vector2.Lerp(Vector2.Lerp(root, bend, u), Vector2.Lerp(bend, tip, u), u);
                Dot(p.x, p.y - 1, 0x54213b);
                Dot(p.x - 1, p.y, 0x753244);
                Dot(p.x, p.y, u < .22f && blood != 0 ? blood : u < .42f ? 0xdf737a : 0xffdaa4);
                if (i == 21 || i == 33) Cap(p.x, p.y + 1, .35f, 0);
            }
            Cap(p.x, p.y, reach, Bell(.48f, .71f, age));
        }

        // The legs crumple, then the head tips out of the way of a single
        // fruiting body. The weight of the opened cap bends the stalk over.
        private void WardenThird(float t)
        {
            float kneel = Ease(.03f, .32f, t);
            float bow = Ease(.09f, .43f, t);
            float breakThrough = Ease(.43f, .57f, t);
            float surge = Bell(.44f, .71f, t);
            float open = Ease(.60f, .83f, t);
            float wilt = Ease(.96f, 1.47f, t);
            float scale = Mathf.Clamp(height / 16f, .65f, 1.28f);
            float shin = 1 - .65f * kneel;
            float trunk = 1 - .4f * bow + .27f * surge - .17f * wilt;
            float lean = side * (18 * bow - 42 * breakThrough - 38 * wilt);
            var belt = Vector2.up * (hip * shin);
            var neck = belt + Axis(lean) * ((shoulder - hip) * trunk);
            Segment(0, (int)hip + 1, Vector2.zero, 0, shin, 1, .28f * kneel);
            Segment((int)hip, (int)shoulder + 1, belt, lean, trunk, 1, .35f * wilt);
            Segment((int)shoulder, height, neck, side * (57 * bow - 151 * breakThrough),
                1 - .21f * wilt, 1 - .34f * wilt, .32f * wilt);
            Dust(t - .32f, side);
            if (t <= .30f) return;

            float bud = Ease(.30f, .48f, t);
            float rise = Ease(.42f, .68f, t);
            float length = scale * (2 * bud + rise * (11 - 9 * wilt) + 3 * surge);
            float bend = side * scale * (2 * rise + 4 * wilt);
            for (int y = 0; y <= R(length); ++y)
            {
                float u = y / Mathf.Max(1, length);
                float x = neck.x + u * u * bend;
                Dot(x - 1, neck.y + y, 0x612538);
                Dot(x + 1, neck.y + y, 0xcc6970);
                Dot(x, neck.y + y, u < .2f && blood != 0 ? blood : 0xffcd9e);
            }
            if (blood != 0) Spray(new Vector2(0, hip * .35f + (shoulder - hip) * .60f), t - .5f, true, true);
            WardenParasol(neck.x + bend, neck.y + length, scale, bud, open, wilt);
            for (int i = -1; i <= 1; ++i)
                BloomBurst(scale * (2 * side + i * 6), scale * 18, t - .73f - .04f * i, i + 4);
        }

        private void WardenParasol(float x, float y, float scale, float bud, float open, float wilt)
        {
            int width = R(scale * (2 * bud + open * (8 - 4 * wilt)));
            for (int i = -width; i <= width; ++i)
            {
                float u = i / (float)Mathf.Max(1, width);
                float dome = 1 - u * u;
                int rim = R(y + dome * open - side * u * 2 * wilt);
                int high = rim + R(scale * dome * (bud + 2 * open) * (1 - .48f * wilt));
                // Scalloped gills under a cream cap with a maroon cut edge.
                Dot(x + i, rim - 1, 0x54213b);
                Dot(x + i, rim, Mathf.Abs(i) % 3 == 1 ? 0xffbe87 : 0xa14b58);
                for (int j = rim + 1; j <= high; ++j)
                    Dot(x + i, j, j == high ? 0xffefbe : i % 4 == 0 ? 0xf7bb97 : 0xe68987);
                Dot(x + i, high + 1, 0x4a253e);
            }
        }
    }
}
