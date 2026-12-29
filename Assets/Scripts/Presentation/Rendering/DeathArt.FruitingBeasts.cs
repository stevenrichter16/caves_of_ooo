using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Stand the growth on the sampled back, even for a replacement sprite.
        // Only the resting pose is bounded by the smaller corpse canvas.
        Stance BeastPose(float x, float lift, float turn, float breadth, float length, float rest)
            => Ground(x, lift, turn, Lerp(breadth, Min(breadth, 13 / radius), rest),
                Lerp(length, Min(length, 6f / height), rest));

        void BeastSpores(Vector2 origin, float age, int seed, int color, float spread, float rise)
        {
            if (age < 0 || age > .58f || SpellFxSettings.Mode != SpellFxMode.Full) return;
            for (int i = 0; i < 7; i++)
            {
                float u = age / (.35f + .23f * Noise(i + seed));
                if (u >= 1) continue;
                var mote = origin + new Vector2((Noise(i * 7 + seed) - .5f) * u * spread,
                    u * (rise * (.55f + Noise(i * 3 + 9) * .45f) - 12 * u));
                if (mote.y < 0) continue;
                if (u < .3f && i % 2 == 0) Mark(mote + Vector2.down, color);
                Mark(mote, u < .3f ? 0xfff5c8 : color);
            }
        }

        // Each stitch pries the next one open. The last one kicks the
        // whole animal off its feet. Five broken combs fold with the fall.
        void RunningStitch(float t)
        {
            int facing = flip ? -1 : 1;
            float gather = Bell(.02f, .43f, t);
            float fly = Phase(.29f, .85f, t);
            float jolt = Bell(.85f, 1.01f, t);
            float skid = Ease(.83f, 1.12f, t);
            float land = Ease(.77f, .94f, t);
            float tip = side * (-21 * Bell(.21f, .57f, t) + 34 * Bell(.53f, .95f, t) - 7 * jolt);
            var pose = BeastPose(side * (4 * fly + 2 * skid), Size * (9 * Arch(fly) + 2 * jolt),
                tip, 1 - .19f * gather + .16f * land, 1 - .48f * gather - .55f * land, land);
            BodyPixels(pose, .38f * land);
            Dust(t - .85f, side);
            for (int i = 0; i < 5; ++i)
            {
                float age = t - .06f - i * .095f;
                if (age <= 0) continue;
                float open = Ease(0, .23f, age);
                float snap = Bell(.12f, .39f, age);
                float wilt = Ease(.92f + .07f * i, 1.33f + .07f * i, t);
                float along = facing * (i - 2) * .34f;
                var root = pose.At(along, .61f);
                float turn = along * 51 - side * (22 * Arch(fly) + 57 * wilt);
                float length = Lerp(Size * (i % 2 == 0 ? 14 : 9) + snap * 4, 5, wilt);
                var tipPoint = root + Axis(turn) * (length * open);
                tipPoint.y = Max(1, tipPoint.y);
                var elbow = root + Axis(turn + 23 * facing) * (length * .56f * open);
                elbow.y = Max(1, elbow.y);
                for (int j = 0; j <= 26; j++)
                {
                    var p = Curve(root, elbow, tipPoint, j / 26f);
                    Mark(p + Vector2.down, 0x102d3b);
                    Mark(p, j < 4 ? 0xb63951 : j < 16 || wilt > .75f ? 0x177361 : 0x6befae);
                    if (j < 8 || j % 4 != 0 || open < .48f) continue;
                    int d = j % 8 == 0 ? 1 : -1;
                    float reach = (5 - j * .11f) * open * (1 - .55f * wilt);
                    var barb = p + Axis(turn + 58 * d) * reach;
                    Stroke(p, barb, wilt > .6f ? 0x268771 : 0x96ffc7);
                    if (j < 17) Mark(barb, 0xcfff69);
                }
                Mark(tipPoint, wilt < .5f ? 0xe2ff95 : 0xbcd37a);
                BeastSpores(new Vector2(side * 3 + along * 15, 20 - i), age - .30f, 3 + i, 0xbfff79, 18, 11);
            }
        }

        // Two jaws rise outside the fore and hind paws. The teeth point
        // inward as the roots cross over the shoulders and yank them down.
        void BriarSnare(float t)
        {
            float caught = Ease(.02f, .24f, t);
            float fight = Bell(.18f, .69f, t);
            float clamp = Ease(.49f, .70f, t);
            float yank = Ease(.68f, .84f, t);
            float spring = Bell(.83f, 1.02f, t);
            float settle = Ease(1.02f, 1.52f, t);
            var pose = BeastPose(side * (2 * caught - 4 * fight - 2 * yank), 0,
                side * (31 * fight - 31 * Bell(.57f, .91f, t) + 9 * spring),
                1 - .24f * clamp + .4f * yank, 1 - .23f * caught + .24f * fight - .39f * yank + .12f * spring, yank);
            BodyPixels(pose, .42f * yank);
            if (t < .04f) return;
            Dust(t - .83f, -side);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                float age = t - (dir == side ? .04f : .11f);
                float reach = Ease(0, .41f, age);
                var heel = pose.At(dir * .48f, .16f);
                var foot = new Vector2(dir * Min(13, radius + 3), 0);
                Stroke(heel, Vector2.Lerp(heel, foot, caught), 0x78133a);
                float lift = Lerp(16 * Size, 4 + dir, yank);
                var bend = new Vector2(dir * (23 - 12 * clamp + 4 * settle), lift + 4 - 3 * settle);
                var tip = new Vector2(dir * (11 - 16 * clamp + 3 * settle), lift - 2 + 2 * spring);
                int count = R(reach * 40);
                for (int j = 0; j <= count; ++j)
                {
                    var p = Curve(foot, bend, tip, j / 40f);
                    Mark(p + Vector2.down, 0x350e2a);
                    Mark(p + Vector2.right * dir, 0x781236);
                    Mark(p, j > count - 3 && age < .6f ? 0xffcad0 : settle > .7f ? 0xb63246 : 0xf62c49);
                    if (j < 7 || j % 7 != 0) continue;
                    var tooth = p + new Vector2(-dir * (4 - 3 * clamp), -1 - 3 * clamp) * (1 - settle * .48f);
                    Stroke(p, tooth, 0x822238);
                    Mark(tooth, 0xffbd99);
                }
                BeastSpores(new Vector2(dir * 4, 6), t - .74f, dir + 6, 0xff5d78, 30, 11);
                if (t > 1.05f)
                {
                    float bud = Ease(1.05f, 1.48f, t);
                    var end = foot + new Vector2(dir * 2, 4) * bud;
                    Stroke(foot, end, 0xf57678);
                    Cap(end.x, end.y, bud, Bell(1.32f, 1.63f, t));
                }
            }
        }

        // Keep the throat attached as the heavy rack drives the snout
        // into the soil. A last upward toss rings the bells on the tines.
        void Bellwether(float t)
        {
            int facing = flip ? -1 : 1;
            float bow = Ease(.06f, .48f, t);
            float toss = Ease(.48f, .70f, t);
            float hang = Bell(.48f, 1.09f, t);
            float down = Ease(.83f, 1.12f, t);
            float breakOff = Ease(1.11f, 1.64f, t);
            float nod = 27 * bow - 57 * toss + 30 * down;
            var pose = BeastPose(-facing * 2 * hang, 0, facing * nod, 1 + .13f * down,
                1 - .34f * bow + .38f * hang - .22f * down, down);
            var neck = pose.At(facing * .27f, .55f);
            float chin = facing * (nod + 21 * (bow - toss) - 20 * hang + 6 * Bell(1.11f, 1.28f, t));
            var head = new Stance(neck - Axis(chin + 90) * (facing * .27f * pose.Width)
                - Axis(chin) * (.05f * pose.Length), chin, pose.Width, pose.Length);
            BodyPixels(pose, .37f * down, facing < 0 ? -.38f : -1, facing < 0 ? 1 : .38f);
            BodyPixels(head, .29f * down, facing < 0 ? -1 : .15f, facing < 0 ? -.15f : 1);
            Dust(t - 1.1f, facing);
            var root = head.At(facing * .48f, .84f);
            root.y = Max(1, root.y);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                float growth = Ease(.04f, .52f, t);
                if (growth <= 0) continue;
                float angle = chin * .69f + dir * (37 + 52 * breakOff);
                float span = growth * Lerp(16 * Size, 10, breakOff);
                var bend = root + Axis(angle + dir * 34) * (.65f * span);
                bend.y = Max(1, bend.y);
                var end = root + Axis(angle - dir * 12) * span;
                for (int j = 0; j <= 34; ++j)
                {
                    var p = Curve(root, bend, end, j / 34f);
                    Mark(p + Vector2.down, 0x552443);
                    Mark(p, breakOff > .74f ? 0xc18455 : 0xffd996);
                    if (j % 8 != 2 || j < 9) continue;
                    int sign = j % 16 == 2 ? 1 : -1;
                    var tip = p + Axis(angle + dir * sign * 48) * (growth * (7 - j * .07f) * (1 - .53f * breakOff));
                    tip.y = Max(1, tip.y);
                    Stroke(p + Vector2.down, tip + Vector2.down, 0x7e394a);
                    Stroke(p, tip, 0xffbd50);
                    if (growth < .7f) continue;
                    var bell = tip + new Vector2(facing * 2 * Sin((t - .62f) * 17) * hang, -2);
                    bell.y = Max(1, bell.y);
                    Stroke(tip, bell, 0xffeb93);
                    Oval(bell, 1, 1, 0xad653e, 0xffbd34, 0xfffee0);
                }
                BeastSpores(new Vector2(dir * 8, 23), t - .69f, dir + 8, 0xffcf52, 28, 21);
            }
        }

        // The coat tears down its center. Four puffballs escape at different
        // angles, bounce once, roll on their rims and root where they stop.
        void PuffballLitter(float t)
        {
            float tuck = Bell(.02f, .31f, t);
            float swell = Ease(.13f, .51f, t);
            float burst = Ease(.50f, .66f, t);
            float land = Ease(.66f, .95f, t);
            float air = Arch(Phase(.52f, .92f, t));
            for (int dir = -1; dir <= 1; dir += 2)
            {
                var half = BeastPose(dir * (2 * burst + land), air * 4, dir * (28 * air + 6 * land),
                    1 + .21f * swell - .31f * burst, 1 - .27f * tuck + .44f * swell - .65f * burst - .41f * land, land);
                BodyPixels(half, .44f * burst, dir < 0 ? -1 : 0, dir < 0 ? 0 : 1);
                if (swell > .1f)
                {
                    var a = half.At(dir * .06f, .35f);
                    var b = half.At(dir * .06f, .35f + swell * .49f);
                    Stroke(a, b, burst < .4f ? 0xc485f1 : 0x71213c);
                }
            }
            float core = swell * (1 - burst);
            if (core > .1f)
                Oval(new Vector2(0, height * (.5f + .33f * swell)), 4 * core, 5 * core, 0x35234f, 0x9450c0, 0x9dfbff);
            Dust(t - .92f, -side);
            for (int i = 0; i < 4; ++i)
            {
                int dir = (i % 2 == 0 ? 1 : -1) * side;
                bool far = i < 2;
                float age = t - .51f - i * .044f;
                if (age < 0) continue;
                float firstLand = far ? .54f : .39f;
                float u = Phase(0, firstLand, age);
                float bounce = Arch(Phase(firstLand, firstLand + .21f, age));
                float roll = Ease(firstLand, .86f, age);
                float grow = Ease(.70f, 1.11f, age);
                var p = new Vector2(dir * ((far ? 14 : 3) * u + (far ? 4 : 2) * roll),
                    Lerp(height * .81f, 2, u) + Arch(u) * (far ? 11 : 6) + bounce * 3);
                Stroke(p, p + Vector2.up * (grow * 6), 0x331b4e);
                Stroke(p + Vector2.left, p + new Vector2(-1, grow * 6), 0xc68ff2);
                var cap = p + Vector2.up * (grow * (far ? 5 : 7));
                Oval(cap, 2 + grow, 2 - grow, 0x291c47, 0x9560cd, 0xcbafff);
                var glint = Axis(dir * (u * 290 + roll * 430)) * 1.5f;
                Mark(cap + glint, 0x9ffaff);
                if (grow > .33f)
                {
                    Stroke(cap + new Vector2(-3, -1), cap + new Vector2(3, -1), 0x5de8ff);
                    Mark(cap + Vector2.down * 2, 0xebd7ff);
                }
                BeastSpores(new Vector2(dir * (far ? 18 : 5), far ? 6 : 8), (age - .88f) * 2.2f, i, 0x84f7ff, 13, 14);
            }
        }
    }
}
