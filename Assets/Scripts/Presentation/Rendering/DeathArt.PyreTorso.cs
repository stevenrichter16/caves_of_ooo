using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Pressure buys a moment. The hands tighten again when blood
        // seeps through, then one slips away as the body curls around it.
        void HoldFast(float t)
        {
            float jolt = Bell(0, .13f, t);
            float guard = Ease(.03f, .18f, t);
            float doubleOver = Ease(.105f, .29f, t);
            float tighten = Bell(.30f, .46f, t);
            float buckle = Ease(.385f, .62f, t);
            float fall = Ease(.55f, .716f, t);
            float fold = Ease(.63f, .76f, t);
            float slack = Ease(.68f, .875f, t);
            float bend = -13 * jolt + 33 * doubleOver - 9 * tighten - 10 * buckle + 53 * fall;
            float chin = bend + 29 * doubleOver + 12 * fold;
            scorch = .77f * Ease(.09f, .75f, t);
            var (chest, _) = PyrePose(2 * jolt + 1.5f * buckle, 33 * buckle + 18 * fall,
                -66 * buckle - 42 * fold, bend, chin, fall);
            var cut = chest.At(-side * .14f, body.Hip + .105f);
            float wound = Ease(.065f, .24f, t);
            if (wound > 0)
            {
                var seam = chest.Right * (wound * Min(3, radius * .62f));
                Stroke(cut - seam, cut + seam, 0x460f1c);
                Stroke(cut - seam + Vector2.down, cut + seam + Vector2.down, blood);
                Mark(cut - seam, 0xd24533);
                Flare(cut - side * seam, 7 * Bell(.015f, .43f, t), -side * 3, t, 12);
                Flare(cut + side * seam, 4 * Bell(.095f, .48f, t), side * 2, t, 6);
            }
            for (int d = -1; d <= 1; d += 2)
            {
                float catchUp = d == side ? guard : Ease(.105f, .225f, t);
                var joint = chest.At(d * .54f, body.Shoulder);
                var palm = cut + (chest.Right * d - chest.Up) * (1.15f - .81f * tighten);
                palm = Vector2.Lerp(chest.At(d * .98f, .32f), palm, catchUp);
                if (d == side) palm = Vector2.Lerp(palm, new Vector2(side * 11, 1), slack);
                var elbow = (joint + palm) * .5f + new Vector2(d * (2 + 1.6f * catchUp - tighten), -2);
                Clutch(joint, elbow, palm, Ease(.17f, .34f, t));
                if (d != side)
                    Flare(elbow, 6 * Bell(.22f, .685f, t), d * 2, t, 14);
            }

            // Two uneven drops leave the hands. Keep the release point
            // fixed while the torso folds, so a drop falls straight down.
            if (blood != 0 && t > .20f)
            {
                Stroke(cut, cut + Vector2.down * (1 + 2 * Ease(.20f, .36f, t)), 0x761628);
                Mark(cut + Vector2.down, 0xc52829);
                for (int i = 0; i < 2; ++i)
                {
                    float drop = Phase(.24f + .135f * i, .34f + .135f * i, t);
                    if (drop > 0 && drop < 1)
                        Dot(side * i, (1 - drop * drop) * height * .34f, blood);
                }
            }
            Seep(0, Ease(.34f, .61f, t), -side);
            Seep(2 * side, Ease(.62f, .95f, t), side);
            Flare(chest.At(-side * .46f, .54f), 4 * Bell(.595f, .82f, t), -side * 2, t, 16);
            Wisp(cut, Phase(.12f, .415f, t), -side);
            Wisp(chest.At(-side * .51f, .58f), Phase(.69f, .94f, t), -side);
        }

        // Two full pulls and a third, failed reach. While one palm is
        // moving forward, the other stays planted in world coordinates.
        void AshCrawl(float t)
        {
            float recoil = Bell(0, .155f, t), loss = Ease(.035f, .25f, t);
            float catchFall = Ease(.10f, .28f, t), shock = Bell(.28f, .37f, t);
            float drag = 5 * Ease(.385f, .49f, t) + 5 * Ease(.565f, .69f, t) + 2 * Ease(.745f, .8f, t);
            float push = Bell(.33f, .495f, t) + Bell(.53f, .69f, t) + .44f * Bell(.7f, .795f, t);
            float sink = Ease(.72f, .815f, t);
            float tilt = side * (-18 * recoil + 64 * catchFall + 14 * shock - 21 * push + 25 * sink);
            float width = Lerp(radius, Min(4.5f, radius * .71f), catchFall);
            float length = Lerp(height, Min(22, height * .94f), catchFall);
            var stump = new Vector2(side * (-5 * catchFall + drag),
                Lerp(.38f * height - .5f, 2, catchFall) + 1.4f * sink);
            var back = BurnPivot(stump, .38f, tilt, width, length);
            var neck = back.At(0, .74f);
            var head = BurnPivot(neck, .74f, tilt + side * (14 * shock - 16 * push + 5 * sink), width, length);
            scorch = .73f * loss;

            if (loss < 1)
            {
                var legs = BurnPivot(stump, .38f, side * (8 * recoil - 33 * catchFall), radius, height);
                BodyPixels(legs, bottom: .39f * loss, top: .39f);
                for (int d = -1; d <= 1; d += 2)
                    Flare(legs.At(.48f * d, .34f * loss), 11 * Bell(0, .25f, t), 4 * d, t, 8 + d);
            }
            if (loss > 0)
            {
                float smear = Ease(.13f, .28f, t);
                for (int d = -1; d <= 1; d += 2)
                {
                    var ash = new Vector2(d * 3, 1);
                    Oval(ash, 3 * loss, 1, Soot, Coal, t < .33f ? Flame : 0x795047);
                    Flare(ash, (8 + 2 * d) * Bell(.11f, .46f, t), -2 * side, t, 4 + d);
                }
                int tail = R(-11 * smear);
                int tip = R(side * stump.x + 2);
                for (int i = tail; i <= tip; ++i)
                {
                    float thick = Min(1, (i - tail + 1) * .2f) * smear;
                    Dot(side * i, -1, 0x4e1022);
                    Dot(side * i, 0, blood);
                    if (Noise(i * 7) < thick) Dot(side * i, 1, i % 4 == 0 ? 0xe83e3c : 0x7f1428);
                    if (i % 5 == 0) Dot(side * i, -2, 0x891427);
                }
                // The vertebrae drag behind the pelvis, leaving wet ash.
                for (int i = 0; i <= 7; ++i)
                {
                    var p = stump + new Vector2(-side * i * loss, -.35f * i + push * Sin(i));
                    p.y = Max(1, p.y);
                    Mark(p + Vector2.down, 0x6a1124);
                    Mark(p, i % 2 == 0 ? BoneWhite : Crimson);
                    if (i % 2 == 0) Mark(p + Vector2.up, 0xa95641);
                    if (i == 4) Flare(p, 8 * Bell(.18f, .68f, t), -side * 3, t, 11);
                }
                Cinders(new Vector2(-side * 6, 2), Phase(.15f, .54f, t), 17);
                Cinders(new Vector2(0, 2), Phase(.47f, .91f, t), 23);
            }
            for (int i = 0; i < 2; ++i)
            {
                bool near = i == 1;
                int d = near ? side : -side;
                var joint = back.At(d * .43f, .66f);
                float swing = near ? Bell(.445f, .565f, t) : Bell(.29f, .385f, t) + Bell(.55f, .685f, t);
                float reach = near ? 5 + 7 * Ease(.445f, .565f, t) + 7 * Ease(.695f, .775f, t)
                    : 1 + 6 * Ease(.29f, .385f, t) + 7 * Ease(.55f, .685f, t);
                float twitch = near ? Bell(.825f, .86f, t) + .65f * Bell(.875f, .91f, t) : 0;
                var hand = Vector2.Lerp(back.At(.9f * d, .32f),
                    new Vector2(side * reach, 1 + 3 * swing + twitch), catchFall);
                var elbow = (joint + hand) * .5f + new Vector2(Lerp(d * 2, -side * 2, catchFall),
                    -1 - 1.4f * push + swing);
                elbow.y = Max(1, elbow.y);
                PyreArm(joint, elbow, hand, d, scorch, Clamp01(catchFall - .65f * push - .72f * twitch));
                if (near) continue;
                BodyPixels(back, left: -.61f, right: .61f, bottom: .36f, top: .76f);
                BodyPixels(head, bottom: .73f);
            }
        }
    }
}
