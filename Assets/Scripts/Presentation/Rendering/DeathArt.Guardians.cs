using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Rubble remembers a wall. Individual stones line up, lose
        // their support, and fall in courses, not as a single sprite.
        void Masonry(float t)
        {
            if (Variant == 0)
            {
                float build = Ease(.02f, .53f, t);
                var p = Ground(0, 0, 0, 1 - .26f * build, 1 - .64f * build);
                BodyPixels(p, .58f * build);
                for (int i = 0; i < 12; ++i)
                {
                    int row = i / 3, col = i % 3 - 1;
                    float u = Ease(.015f + .034f * i, .23f + .036f * i, t);
                    if (u <= 0) continue;
                    float age = t - .73f - row * .072f - Noise(i) * .12f;
                    float fall = Phase(0, .33f, age);
                    float x = Mathf.Lerp(col * 4, col * 7 + (row % 2 == 1 ? 1 : -1), u);
                    float y = Mathf.Lerp((row + 1) * height * .18f, 2 + row * 5, u);
                    x += (col * 4 + (Noise(i + 3) - .5f) * 9) * fall;
                    y = Mathf.Lerp(y + 3 * Arch(u), 1 + i % 2 * 2, fall * fall)
                        + 2 * Bell(.33f, .5f, age);
                    Block(x, y, 3 * u, 2 * u * (1 - .45f * fall), i);
                    if (i == 10 && fall < .82f)
                    {
                        // A familiar pair of eyes looks out of the top course.
                        for (int d = -1; d <= 1; d += 2)
                        {
                            Dot(x + d, y, 0xafffe2);
                            Dot(x + d, y - 1, 0x326d67);
                        }
                    }
                }
                Dust(t - 1.12f, -side);
            }
            else if (Variant == 1)
            {
                // A last committed swing. The fist hits first. Its weight
                // drags the rest of the stone over the shoulder.
                float lift = Ease(.04f, .42f, t);
                float slam = Ease(.43f, .66f, t);
                float drag = Ease(.55f, 1.06f, t);
                float jolt = Bell(.65f, .88f, t);
                var p = Ground(side * (-4 * lift + 7 * drag), jolt * 3, side * (-31 * lift + 119 * drag),
                    1 - .54f * drag, 1 - .18f * drag);
                BodyPixels(p, .33f * drag);
                if (lift <= 0) return;
                var shoulderRock = p.At(.54f * side, .61f);
                var fist = Vector2.Lerp(shoulderRock, new Vector2(side * (-8 + 21 * slam),
                    Mathf.Lerp(23 * Size, 3, slam)), lift);
                var elbow = Curve(shoulderRock, new Vector2(14 * side, 28 * Size * (1 - drag)), fist, .54f);
                for (int i = 1; i < 6; ++i)
                {
                    var stone = Curve(shoulderRock, elbow, fist, i * .18f);
                    Block(stone.x, stone.y, 2 * lift, 2 * lift, i);
                }
                Block(fist.x, fist.y, 4 * lift, 3 * lift, 1);
                for (int i = 0; i < 3; i++)
                    Block(fist.x + (i - 1) * 3 * lift, fist.y - 1, lift, lift, i + 1);
                Dust(t - .65f, side);
                Dust(t - 1.04f, -side);
                for (int i = 0; i < 11 && t > .64f; ++i)
                {
                    float u = Phase(.64f, .97f + .4f * Noise(i), t);
                    Dot(side * (13 + (11 - i * 3) * u), (4 + 8 * Noise(i)) * Arch(u), 0xe2c489);
                }
            }
            else
            {
                // A quartz seam comes apart against gravity. The core
                // drops straight through the suspended plates.
                float rise = Ease(.03f, .47f, t);
                for (int j = 0; j < 5; ++j)
                {
                    float detach = Ease(.02f + j * .055f, .33f + j * .056f, t);
                    float age = t - .56f - .105f * j;
                    float drop = Phase(0, .27f, age);
                    float sway = (j % 2 == 0 ? side : -side) * detach;
                    float shift = (3 + j * 2.25f) * detach * (1 - drop * drop);
                    var band = Ground(sway * (4 - drop * 3), shift + 2 * Bell(.27f, .38f, age), 0,
                        1 + .18f * drop, 1 - .5f * drop);
                    BodyPixels(band, .4f * drop, bottom: .2f * j, top: .2f * (j + 1));
                    if (detach > .48f && drop < .93f)
                        Stroke(band.At(-.44f, j * .2f), band.At(.42f, j * .2f), 0xb1f1bc);
                }
                if (rise > 0)
                {
                    float u = Phase(.51f, .89f, t);
                    var core = new Vector2(0, 2 + rise * 14 * (1 - u * u));
                    Oval(core, 2 * rise, 3 * rise, 0x234747, 0x59c9b0, 0xeaffcd);
                }
                Dust(t - 1.18f, side);
            }
        }

        void Block(float x, float y, float w, float h, int index)
        {
            int rx = R(w), ry = R(h);
            for (int j = -ry; j <= ry; j++)
            for (int i = -rx; i <= rx; i++)
            {
                if (j + y < 0 || Mathf.Abs(i) == rx && Mathf.Abs(j) == ry && rx > 1) continue;
                int ink = j == ry ? 0xd1ac6a : j == -ry || i == rx ? 0x342722 :
                    i == -rx || (i * 3 + index + j) % 9 == 0 ? 0x735235 :
                    index % 2 == 0 ? 0x9b7c50 : 0xab8857;
                Dot(x + i, y + j, ink);
            }
        }

        void WardIron(float t)
        {
            if (Variant == 0)
            {
                // Seal the remembered doorway. Its two leaves clap together,
                // briefly latch, then tip out of the frame towards the floor.
                float lift = Ease(.02f, .31f, t);
                float shut = Ease(.4f, .57f, t);
                float pitch = Ease(.81f, 1.19f, t);
                var p = Ground(0, 0, 0, 1 - .5f * shut, 1 - .72f * pitch);
                BodyPixels(p, .51f * lift);
                if (lift <= 0) return;
                for (int d = -1; d <= 1; d += 2)
                {
                    float x = d * (4 + 6 * lift - 6 * shut);
                    float h = (8 + 8 * Size) * lift * (1 - .77f * pitch);
                    int wide = R(4 * lift + 3 * pitch);
                    for (int j = 0; j <= R(h); ++j)
                    for (int i = -wide; i <= wide; ++i)
                    {
                        int rim = i * d;
                        bool strap = j == 3 || j == R(h) - 3;
                        int ink = Mathf.Abs(i) == wide || j == 0 ? 0x272335 :
                            j == R(h) ? 0xffe9af :
                            strap && Mathf.Abs(i) == wide - 2 ? 0xffda88 :
                            strap ? 0x996441 :
                            rim == 1 - wide || rim == wide - 1 ? 0xcc9556 :
                            rim == 0 ? 0x473747 :
                            (i - j) % 6 == 0 ? 0xb9a6a1 : rim < 0 ? 0x776b7a : 0x605464;
                        Dot(x + d * pitch * 3 + i, j, ink);
                    }
                }
                if (shut > 0)
                {
                    var seal = new Vector2(0, (5 + 4 * Size) * (1 - .76f * pitch));
                    Oval(seal, 3 * shut, 3 * shut, 0x492336, pitch < .5f ? 0xdf4932 : 0x783636, 0xfbc178);
                    Mark(seal, 0x382736);
                    Mark(seal + Vector2.down, 0x382736);
                    if (t < .9f) Spark(seal, seal + Vector2.up * (15 * Bell(.48f, .89f, t)), t, 3);
                }
                Dust(t - 1.14f, side);
            }
            else if (Variant == 1)
            {
                // Each grounded contact fails separately. The weight swings
                // between them until both electrodes go cold.
                float left = Bell(.025f, .5f, t), right = Bell(.39f, .86f, t);
                float fall = Ease(.72f, 1.18f, t);
                float shake = right - left;
                var p = Ground(side * (5 * shake - 4 * fall), 4 * (left + right),
                    side * (32 * shake - 81 * fall), 1 - .53f * fall, 1 - .18f * fall);
                BodyPixels(p, fall * .39f);
                for (int d = -1; d <= 1; d += 2)
                {
                    float reach = Ease(0, .17f, t);
                    var socket = p.At(d * .57f, .56f);
                    var tip = Vector2.Lerp(socket, new Vector2(d * (13 - 3 * fall), 1), reach);
                    float hot = d == side ? right : left;
                    if (hot > .18f)
                    {
                        Spark(socket, tip, t, d);
                        Spark(tip, p.At(0, .85f), t, d + 3);
                    }
                    else Stroke(socket, tip, 0x534457);
                    if (reach > 0) Oval(tip, 2 * reach, reach, 0x392839, hot > .12f ? 0xf0ffff : 0x958592, 0xfcb56d);
                }
                Dust(t - 1.16f, side);
            }
            else
            {
                float split = Ease(.09f, .54f, t);
                float fall = Ease(.68f, 1.12f, t);
                float drop = Phase(.75f, 1.12f, t);
                var eye = new Vector2(0, 1 + (1 - drop * drop) * (height * .58f + 12 * split)
                    + 4 * Bell(1.12f, 1.36f, t) + Bell(1.36f, 1.49f, t));
                for (int d = -1; d <= 1; d += 2)
                {
                    var p = Ground(d * 8 * split, 0, d * (24 * split + 58 * fall),
                        1 - .44f * fall, 1 - .34f * fall);
                    BodyPixels(p, .4f * fall, d < 0 ? -1 : 0, d < 0 ? 0 : 1);
                    var root = p.At(d * .21f, .49f);
                    if (split > .2f && t < .81f + d * .08f) Spark(root, eye, t, 3 + d);
                }
                if (split > 0)
                {
                    Oval(eye, 3 * split, 3 * split, 0x35223c, 0xb48754, 0xffde83);
                    Oval(eye, 2 * split, 2 * split, 0x56223c, t > 1.29f ? 0x91333d : 0xff4932, 0xffad54);
                    if (t < 1.21f) Mark(eye, 0xfff6b5);
                }
            }
        }

        void Spark(Vector2 root, Vector2 end, float t, int salt)
        {
            var q = root;
            for (int i = 1; i <= 7; ++i)
            {
                float u = i / 7f;
                int k = salt * 31 + i * 13 + Mathf.FloorToInt(t * 16) * 7;
                var v = Vector2.Lerp(root, end, u)
                    + Arch(u) * new Vector2(Noise(k) - .5f, Noise(k * 3) - .5f) * 6;
                v.y = Mathf.Max(1, v.y);
                Stroke(q + Vector2.down, v + Vector2.down, 0x547ccf);
                Stroke(q, v, 0xdcfff5);
                q = v;
            }
        }
    }
}
