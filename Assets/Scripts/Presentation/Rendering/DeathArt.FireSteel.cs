using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Pin any two sections of the sampled body to the same wound.
        static Stance BurnPivot(Vector2 at, float joint, float angle, float breadth, float length)
            => new(at + Axis(angle) * ((.5f - joint) * length), angle, breadth, length);

        // The blade leaves a white line. For a beat the legs keep standing.
        // The last two strands part separately as the shoulders slide away.
        void BrandSplit(float t)
        {
            const float cut = .48f;
            float check = Bell(0, .16f, t);
            float fly = Phase(.14f, .47f, t);
            float jump = Arch(fly), skip = Bell(.47f, .57f, t);
            float fold = Ease(.35f, .57f, t);
            float legTilt = -side * (6 * check + 88 * fold);
            float legWidth = Lerp(radius, Min(6, radius * .65f), fold);
            float legLength = Lerp(height, Min(31, height * .84f), fold);
            var heel = new Vector2(side * fold, (legWidth - .5f) * Abs(Axis(legTilt).x) - .5f * (1 - fold));
            var legs = BurnPivot(heel, 0, legTilt, legWidth, legLength);
            float topple = Ease(.15f, .47f, t);
            float turn = side * (13 * check + 90 * topple - 17 * skip);
            float w = Lerp(radius, Min(6, radius * .64f), topple);
            float h = Lerp(height, Min(29, height * .9f), topple);
            var split = new Vector2(side * (2 * Ease(0, .09f, t) + 3 * fly + Ease(.47f, .61f, t)),
                Lerp(height * cut - .5f, w - .5f, fly) + Size * (8 * jump + 2 * skip));
            var top = BurnPivot(split, cut, turn, w, h);
            scorch = .81f * Ease(.07f, .61f, t);
            BodyPixels(legs, top: cut);
            BodyPixels(top, bottom: cut);
            if (t < .435f && t > .13f)
            {
                for (int i = 0; i < 2; ++i)
                {
                    float a = side * (i == 0 ? -.35f : .42f);
                    var start = legs.At(a, cut);
                    var finish = top.At(a, cut);
                    float snap = Ease(.29f + .08f * i, .355f + .08f * i, t);
                    var bow = (start + finish) * .5f + Vector2.down * (6 + i * 2 - 4 * jump);
                    for (int j = 0; j <= 30; ++j)
                    {
                        float u = j / 30f;
                        if (Abs(u - .5f) < .5f * snap) continue;
                        var p = Curve(start, bow, finish, u);
                        Mark(p + Vector2.down, Coal);
                        Mark(p, i == 0 || blood == 0 ? GoldHeat : blood);
                    }
                }
            }
            BrandEdge(legs, cut, 1, t);
            if (t > .13f) BrandEdge(top, cut, -1, t);
            if (blood != 0) Spray(new Vector2(side, height * cut), (t - .29f) * 2.1f, true, true);
            Cinders(new Vector2(side * 8, 3), (t - .47f) * 2.4f, 14);
            Cinders(new Vector2(-side * 5, 2), (t - .56f) * 2.5f, 21);
        }

        void BrandEdge(Stance pose, float cut, int dir, float t)
        {
            Vector2 at = pose.At(0, cut);
            int span = Max(1, R(pose.Width * .72f));
            int hot = t < .13f ? BoneWhite : t < .32f ? GoldHeat : t < .63f ? Flame : Crimson;
            for (int x = -span; x <= span; ++x)
            {
                if (x > Lerp(-span, span, Phase(0, .07f, t))) break;
                var p = at + pose.Right * (x * side);
                Mark(p - pose.Up * dir, Coal);
                Mark(p, t > .61f && x % 2 != 0 ? Coal : hot);
                if (Abs(x) == 1 && t > .15f)
                    Mark(p + pose.Up * dir, t < .65f ? BoneWhite : 0xc79370);
            }
            float fire = Bell(.05f, .46f, t) + .67f * Bell(.43f, .83f, t);
            Flare(at, Size * (dir > 0 ? 12 : 8) * fire, -side * dir * 3, t, 6 + dir);
        }

        // With the point withdrawn, the puncture swells shut, then vents
        // through the back. The shoulders and heels hit before the hole drops.
        void SpitRoast(float t)
        {
            const float pierce = .56f;
            float hit = Bell(0, .19f, t), swell = Bell(.07f, .35f, t);
            float burst = Ease(.245f, .35f, t), launch = Arch(Phase(.25f, .59f, t));
            float down = Ease(.38f, .59f, t), fold = Ease(.645f, .77f, t);
            float brace = burst * (1 - fold);
            float w = Lerp(radius * (1 + .28f * swell), Min(6, radius * .68f), down);
            float h = Lerp(height * (1 - .16f * hit + .08f * swell), Min(31, height * .91f), down);
            var breach = new Vector2(side * (3 * hit - 3 * launch + down),
                Lerp(h * pierce - .5f, w + 3 * brace, down) + Size * (6 * launch + Bell(.59f, .66f, t)));
            float lower = side * (19 * hit - 23 * launch + (90 - 21 * brace) * down + 3 * fold);
            float upper = side * (-42 * hit + 12 * swell + 90 * down + 37 * brace);
            var legs = BurnPivot(breach, pierce, lower, w, h);
            var trunk = BurnPivot(breach, pierce, upper, w, h);
            scorch = .83f * Ease(.14f, .65f, t);
            BodyPixels(legs, top: pierce + .05f);
            BodyPixels(trunk, bottom: pierce - .05f);

            float pressure = Ease(.015f, .23f, t);
            int size = Max(1, R(Min(w, 4 * Size) * pressure));
            if (t > .045f)
            {
                // A genuine opening, including negative space through to the tile.
                int cx = R(breach.x), cy = R(breach.y);
                int edge = burst < .55f ? Flame : t < .59f ? GoldHeat : t < .77f ? Flame : 0xaa5838;
                for (int y = -size; y <= size; ++y)
                for (int x = -size; x <= size; ++x)
                {
                    float d = Sqrt(x * x + y * y) + .65f * Noise(x + y * 7);
                    if (d > size + .7f) continue;
                    if (d < (size - .8f) * burst)
                    {
                        int index = (Base + cy + y) * Side + Side / 2 + cx + x;
                        if ((uint)index < pixels.Length) pixels[index] = default;
                    }
                    else Dot(cx + x, cy + y, d > size - .3f ? Coal : burst > .25f ? edge : BoneWhite);
                }
                for (int i = 0; i < 5 && burst > .1f; ++i)
                {
                    float angle = side * (18 + i * 33 - 63 * down);
                    var root = breach + Axis(angle) * size;
                    var tip = root + Axis(angle - side * 28) * ((i % 2 == 0 ? 4 : 2) * brace + burst * 2);
                    tip.y = Max(0, tip.y);
                    Stroke(root + Vector2.down, tip + Vector2.down, Coal);
                    Stroke(root, tip, t < .59f ? BoneWhite : 0xce9967);
                }
            }
            // A horizontal tongue stays connected even at a shallow angle.
            for (int i = -1; i <= 1; ++i)
            {
                float jet = Bell(.24f + .023f * Abs(i), .53f + .027f * i, t);
                if (jet <= 0) continue;
                var exit = breach + Vector2.up * i;
                var bend = exit + new Vector2(side * 11, 3 * i) * jet;
                var tip = exit + new Vector2(side * (20 - 6 * Abs(i)), (7 + 6 * i) * Size) * jet;
                Tendon(exit, bend, tip, 1, Crimson, i == 0 ? GoldHeat : Flame);
                Tendon(exit, bend, tip, .45f, Flame, BoneWhite);
                Flare(tip, (7 + 2 * i) * jet, 3 * jet * side, t, i + 9);
            }
            if (blood != 0) Spray(new Vector2(0, height * pierce), (t - .259f) * 2.1f, true);
            Cinders(new Vector2(side * 12, height * pierce + 6), (t - .32f) * 2.2f, 8);
            Cinders(new Vector2(side * 2, 4), (t - .58f) * 2.7f, 1);
        }

        // The head keeps moving after the shoulders have run down to the
        // floor. Pale ribs emerge in sequence, then buckle under its weight.
        void SlowWick(float t)
        {
            float gasp = Bell(0, .19f, t), wrench = Bell(.13f, .35f, t);
            float reach = Bell(.32f, .55f, t), kneel = Ease(.22f, .56f, t);
            float melt = Ease(.21f, .68f, t), fold = Ease(.61f, .8f, t);
            float swing = side * (21 * gasp - 34 * wrench + 12 * reach + 83 * fold);
            var legs = Ground(side * kneel, 0, side * 19 * kneel,
                Lerp(1, Min(1, 8 / radius), kneel), Lerp(1, Min(.37f, 8f / height), kneel));
            var seat = legs.At(0, .35f);
            float length = Lerp(height * (1 + .16f * reach), Min(.84f * height, 21), fold);
            var trunk = BurnPivot(seat, .35f, swing, Lerp(radius, Min(3, radius * .48f), melt), length);
            var neck = trunk.At(0, .76f);
            float nod = swing + side * (18 * gasp + 41 * wrench - 42 * reach + 16 * fold);
            var head = BurnPivot(neck, .76f, nod, Lerp(radius, Min(5, radius * .72f), melt), length);
            scorch = .85f * Ease(.08f, .67f, t);
            BodyPixels(legs, top: .37f);
            BodyPixels(trunk, bottom: .34f, top: .78f);
            BodyPixels(head, bottom: .74f);
            if (t < .02f) return;

            float burn = Bell(.02f, .77f, t);
            Flare(head.At(0, .9f), 17 * burn * Size, -side * (4 + 3 * wrench), t, 5);
            Cinders(new Vector2(0, height), (t - .078f) * 1.8f, 7);
            Cinders(new Vector2(side * 6, 4), (t - .6f) * 2.65f, 18);
            for (int i = 0; i < 6; ++i)
            {
                int dir = (i % 2 == 0 ? 1 : -1) * side;
                float age = (t - .052f - .066f * i) / .36f;
                if (age < 0) break;
                var root = trunk.At(dir * .87f, .76f - .074f * i);
                float x = dir * (5 + i * 1.4f) * Size;
                if (age < .79f)
                {
                    float pull = Ease(0, .8f, age);
                    var drip = Vector2.Lerp(root, new Vector2(x, 0), pull * pull);
                    var start = Vector2.Lerp(root, drip, Ease(.43f, .76f, age));
                    Stroke(start + Vector2.left, drip + Vector2.left, Crimson);
                    Stroke(start, drip, GoldHeat);
                    Oval(drip, 1, 1, Flame, BoneWhite, BoneWhite);
                }
                if (age < .69f) continue;
                float spread = Ease(.69f, 1.1f, age);
                Oval(new Vector2(x, 0), 4 * spread, 1, Coal, age < 1 ? Flame : 0x9b5036, 0xe2a06b);
                Flare(new Vector2(x, 1), Bell(.71f, 1.26f, age) * (4 + i), dir * 2, t, i);
            }
            if (melt <= .01f) return;
            var spine = trunk.At(0, .35f + .44f * melt);
            Stroke(seat + Vector2.right, spine + Vector2.right, Coal);
            Stroke(seat, spine, fold < .7f ? GoldHeat : 0xbc7950);
            for (int i = 0; i < 3; ++i)
            {
                float bare = Ease(.12f + .24f * i, .42f + .24f * i, melt);
                if (bare <= 0) break;
                var rib = trunk.At(0, .45f + i * .12f);
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    var span = trunk.Right * (dir * bare * Size * (3 + i - 1.9f * fold));
                    var end = rib + span - trunk.Up * 1.5f;
                    end.y = Max(0, end.y);
                    var bend = rib + span + trunk.Up * 1.25f;
                    Tendon(rib, bend, end, bare, Coal, fold < .85f ? BoneWhite : 0xd59d6c);
                }
            }
        }
    }
}
