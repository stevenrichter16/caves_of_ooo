using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // A column of fire carries the rib cage up through the shoulders.
        // The bones fold under the returning weight. The crown rolls clear.
        void Flashover(float t)
        {
            float crouch = Bell(0, .18f, t), rise = Ease(.09f, .27f, t);
            float fall = Phase(.38f, .59f, t), strike = fall * fall;
            float rebound = Bell(.59f, .68f, t);
            float lift = (9 * rise * (1 - strike) + 2 * rebound) * Size;
            float angle = side * (18 * crouch - 6 * rise + 6 * strike);
            var pose = Ground(0, lift, angle, Lerp(1, Min(1, 7 / radius), strike),
                Lerp(1 - .38f * crouch + .17f * rise, 7f / height, strike));
            float rush = Ease(.01f, .17f, t) * (1 - Ease(.26f, .55f, t));
            for (int j = -2; j <= 2 && rush > 0; j++)
                Flare(new Vector2(j * 4 * Size, 0), rush * (j == 0 ? 29 : 21 - 3 * Abs(j)) * Size,
                    -j * 2, t, 17 + j);

            float strip = Ease(.1f, .26f, t);
            scorch = .83f * rise;
            if (t < .1f) { BodyPixels(pose); return; }
            BodyPixels(pose, top: .22f);
            if (strip < 1) BodyPixels(pose, bottom: .22f + .56f * strip, top: .78f);
            var basePt = pose.At(0, .16f);
            var neck = pose.At(0, .78f);
            Stroke(basePt + Vector2.left, neck + Vector2.left, Soot);
            Stroke(basePt, neck, strike < 1 ? Flame : Coal);
            for (int i = 0; i < 4; i++)
            {
                float open = Ease(.1f, .24f, t - i * .038f);
                if (open == 0) break;
                float crush = Ease(.53f + i * .025f, .65f + i * .025f, t);
                var joint = Vector2.Lerp(basePt, neck, .11f + i * .23f);
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    float span = (i is 1 or 2 ? 9 : 7) * Size * open;
                    var bend = joint + new Vector2(dir * span, 5 - 4 * crush);
                    var end = joint + new Vector2(dir * span * (1.22f - .35f * crush),
                        Lerp(-3, .6f + dir * .6f, crush));
                    Tendon(joint, bend, end, 1, Soot, crush < .5f ? BoneWhite : 0xc88556);
                    if (open > .55f && crush == 0)
                        Flare(end, (5 + i) * Bell(.18f, .58f, t), dir, t, i + dir);
                }
                Mark(joint, crush < .7f ? GoldHeat : Crimson);
            }
            float roll = Ease(.54f, .77f, t);
            float tilt = angle + side * (125 * roll - 14 * rebound);
            float crownLength = Lerp(pose.Length, Min(21, height * .93f), roll);
            var skull = new Stance(Vector2.Lerp(neck, new Vector2(side * 8, 4), roll)
                - Axis(tilt) * (.28f * crownLength) + Vector2.up * (3 * Arch(roll)),
                tilt, pose.Width, crownLength);
            BodyPixels(skull, bottom: .78f);
            Cinders(new Vector2(0, 2), Phase(.57f, .93f, t), 33);
            // The blast sheds two-tone flakes which turn edge-on and cool as they descend.
            if (SpellFxSettings.Mode != SpellFxMode.Full) return;
            for (int i = 1; i <= 32; i++)
            {
                float u = (t - .17f - .21f * Noise(i * 3)) / (.35f + .21f * Noise(5 * i));
                if (u <= 0 || u >= 1) continue;
                float x = (Noise(i * 7) - .5f) * 38 * u * (2 - u) + 2 * Sin(10 * u + i);
                float y = (1 - u) * (17 * Size + u * (45 + 34 * Noise(i)));
                Dot(x, y, u < .28f ? GoldHeat : u < .53f ? Flame : 0xb09d95);
                if (Sin(u * 20 + i) > 0) Dot(x + 1, y, Soot);
            }
        }

        // Pyroclasm consumes an existing fire. The sparks stream inwards,
        // the abdomen distends, then the four pieces take different arcs.
        void Boiler(float t)
        {
            const float burst = .34f;
            float seize = Bell(0, .16f, t);
            float swell = Ease(.04f, burst, t) + .13f * Bell(.12f, .21f, t);
            float width = 1 - .2f * seize + .59f * swell;
            var pose = Ground(0, 0, 0, width, 1 - .15f * seize + .22f * swell);
            var gut = pose.At(0, .53f);
            scorch = .38f * swell + .43f * Ease(burst, .77f, t);
            if (t < burst)
            {
                BodyPixels(pose);
                if (SpellFxSettings.Mode == SpellFxMode.Full)
                    for (int i = 0; i < 18; i++)
                    {
                        float f = Phase(.11f * Noise(i), burst, t);
                        var ray = Axis(i * 137 + 87 * f);
                        var p = gut + ray * ((1 - f) * 19);
                        if (p.y > 0 && f > 0) Stroke(p, p + ray * (2 * f), f < .5f ? Flame : GoldHeat);
                    }
            }
            else
            {
                // Keep the actual colours and silhouettes on the torn halves.
                BoilPiece(t - burst, pose, 0, .31f, 0, -side * 3, 6, .26f);
                BoilPiece(t - burst, pose, .74f, 1, 0, side * 6, 16, .44f);
                BoilPiece(t - burst, pose, .31f, .74f, -1, -17, 12, .35f);
                BoilPiece(t - burst, pose, .31f, .74f, 1, 16, 8, .29f);
                Cinders(gut, Phase(burst, .72f, t), 16);
                if (SpellFxSettings.Mode == SpellFxMode.Full)
                    for (int j = 0; j < 14; j++)
                    {
                        float u = Phase(burst, .55f + .19f * Noise(j), t);
                        if (u >= 1) continue;
                        float x = (Noise(j * 7) - .5f) * 42 * u;
                        float y = gut.y * (1 - u) + (3 + 17 * Noise(j * 3)) * Arch(u);
                        Dot(x, y, u < .42f ? Flame : blood == 0 ? Crimson : blood);
                        Dot(x, y - 1, u < .33f ? GoldHeat : Coal);
                    }
            }

            float skin = swell * (1 - Ease(burst, .415f, t));
            if (skin <= .05f) return;
            float w = 8 * Size * skin, h = 7 * Size * skin;
            Oval(gut, w, h, Coal, t < .29f ? Crimson : Flame, GoldHeat);
            for (int j = 0; j < 7; j++)
            {
                var ray = Axis(j * 137);
                var node = gut + new Vector2(w * ray.x, h * ray.y) * .8f;
                var joint = Vector2.Lerp(gut, node, .52f) + Axis(j * 137 + 90) * skin;
                float tear = Ease(.13f + .02f * j, burst, t);
                if (tear > 0) Tendon(node, joint, gut, tear, Crimson, t < .28f ? Flame : BoneWhite);
                if (skin > .55f) Oval(node, 1 + j % 2, 1, Crimson, Flame, GoldHeat);
            }
            if (t > .28f)
            {
                float split = Bell(.28f, .41f, t);
                Oval(gut, w * split, h * split, GoldHeat, BoneWhite, BoneWhite);
            }
        }

        // Pivot each slice about its own mass. Pull a last filament behind
        // the piece until it snaps and leaves a burning cut face.
        void BoilPiece(float age, Stance pose, float low, float high, int half, int dx, float apex, float land)
        {
            float u = Phase(0, land, age);
            float bounce = Arch(Phase(land, land + .104f, age));
            float skid = Ease(land, land + .13f, age);
            float turn = Sign(dx) * (u * 245 + 25 * skid);
            float ax = half * .5f, ay = (low + high) * .5f;
            float w = Lerp(pose.Width, Min(5, radius * .74f), u);
            float h = Lerp(pose.Length, Min(16, height * .83f), u);
            var p = Vector2.Lerp(pose.At(ax, ay), new Vector2(dx, (half == 0 ? w : w * .5f) - .5f), u);
            p += new Vector2(Sign(dx) * 2 * skid, apex * Arch(u) + bounce * 3);
            var piece = new Stance(p - Axis(turn + 90) * (ax * w) - Axis(turn) * ((ay - .5f) * h),
                turn, w, h);
            var wound = piece.At(0, half != 0 ? ay : low == 0 ? high : low);
            if (u < .46f)
            {
                var origin = pose.At(0, .53f);
                var joint = Vector2.Lerp(origin, wound, .5f) + Vector2.down * 6 * u;
                Tendon(wound, joint, origin, 1 - Ease(.23f, .46f, u), Coal, blood == 0 ? Crimson : blood);
            }
            BodyPixels(piece, left: half > 0 ? 0 : -1, right: half < 0 ? 0 : 1, bottom: low, top: high);
            Mark(wound, u < 1 ? GoldHeat : Crimson);
            if (u < 1) Flare(wound, 7 * Arch(u), -Sign(dx) * 4, age, dx + 24);
            Cinders(new Vector2(dx, 1), Phase(land, land + .19f, age), dx + 19);
        }

        // The gust pins the feet in place and pulls four strips from the
        // windward flank, exposing the spine before it breaks forward.
        void Backwash(float t)
        {
            float push = Ease(.01f, .2f, t), strain = Bell(.11f, .48f, t);
            float snap = Ease(.44f, .64f, t), bounce = Bell(.64f, .73f, t);
            float skid = Ease(.62f, .81f, t);
            float tilt = side * (18 * push + 12 * strain + 72 * snap - 13 * bounce);
            float length = Lerp(height * (1 + .13f * strain), Min(21, height * .91f), snap);
            float width = Lerp(radius, Min(6, radius * .62f), snap);
            var heel = new Vector2(-side * 3 * snap + side * 4 * skid, (width - .5f) * snap + bounce * 2);
            var pose = new Stance(heel + Axis(tilt) * ((length - 1) * .5f), tilt, width, length);
            scorch = .77f * Ease(.04f, .46f, t);
            BodyPixels(pose, top: .22f);
            BodyPixels(pose, bottom: .86f);
            var pelvis = pose.At(0, .16f);
            var neck = pose.At(0, .9f);
            if (t >= .1f)
            {
                Stroke(pelvis + Vector2.left, neck + Vector2.left, Soot);
                Stroke(pelvis, neck, Crimson);
                for (int j = 0; j <= 6; j++)
                {
                    var joint = Vector2.Lerp(pelvis, neck, j / 6f);
                    var tip = joint - pose.Right * (side * (j is >= 2 and <= 4 ? 4 : 1));
                    Stroke(joint + Vector2.down, tip + Vector2.down, Soot);
                    Stroke(joint, tip, skid < .6f ? BoneWhite : 0xc49775);
                    Mark(tip - pose.Up, Coal);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float age = t - i * .04f;
                float peel = Ease(.05f, .26f, age), drift = Ease(.3f, .55f, age);
                float land = Ease(.34f, .65f, age);
                float y = .7f - .16f * i;
                float cut = side * (peel * 2 - 1);
                BodyPixels(pose, left: side > 0 ? cut : -1, right: side < 0 ? cut : 1, bottom: y, top: y + .16f);
                if (peel <= 0) continue;
                var root = pose.At(cut * (1 - peel), y + .08f);
                var start = Vector2.Lerp(root, new Vector2(side * (5 + 2 * i), 1 + i % 2), land);
                int span = R(Lerp(21 - 2 * i, 13 - i, drift) * peel);
                for (int j = 0; j <= span && span > 0; j++)
                {
                    float u = j / (float)span;
                    float wave = Sin(9 * u - 31 * t + i) * 2 + 8 - 3 * i;
                    var p = start + new Vector2(side * j, Lerp(u * wave, .88f * Sin(u * 8 + i), land));
                    p.y = Max(1, p.y);
                    int hot = u > .8f ? GoldHeat : Flame;
                    var c = Skin(R((cut - 2 * side * u * peel) * radius), R((y + .07f) * height));
                    Mark(p + Vector2.down, Soot);
                    Mark(p, land > .75f ? Coal : Crimson);
                    if (Sin(u * 12 + i) > -.67f && land < .77f)
                        Put(R(p.x), R(p.y) + 1, c.a < 64 ? Ink(hot) : Tone(c, hot, .36f));
                    if (j == span && drift < 1) Flare(p, 4 * peel, side * 4, t, i);
                }
            }
            Cinders(new Vector2(side * 13, 2), Phase(.61f, .96f, t), 8);
        }
    }
}
