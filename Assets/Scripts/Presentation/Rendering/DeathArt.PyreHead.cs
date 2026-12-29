using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // A reflex to the flash. Both hands stay on the face, even when
        // the elbows take the weight of the fall.
        void BlindReach(float t)
        {
            float flinch = Bell(0, .24f, t);
            float clutch = Ease(.105f, .235f, t);
            float shudder = Bell(.24f, .34f, t) - .7f * Bell(.355f, .43f, t);
            float knees = Ease(.345f, .52f, t);
            float sag = Ease(.51f, .68f, t);
            float fall = Ease(.66f, .822f, t);
            float settle = Ease(.8f, .898f, t);
            float bend = -15 * flinch + 8 * clutch + 6 * shudder + 21 * sag + 59 * fall;
            float chin = bend - 8 * flinch + 8 * clutch + 9 * shudder + 13 * sag - 14 * settle;
            scorch = .8f * Ease(.08f, .85f, t);
            var (chest, head) = PyrePose(-2 * knees - 2 * fall,
                76 * knees + 11 * fall, -9 * knees + 84 * fall, bend, chin, fall);
            var face = head.At(0, .815f);
            var temple = head.At(-side * .62f, .875f);
            Flare(temple, 8 * Bell(.01f, .42f, t), -side * 2, t, 2);
            Flare(head.At(side * .62f, .79f), 6 * Bell(.12f, .46f, t), side * 2, t, 11);
            Flare(chest.At(-side * .61f, .59f), 5 * Bell(.33f, .67f, t), -side, t, 8);

            // Spread the elbows as the wrists come in. The slight delay
            // between the palms leaves the initial flinch visible.
            for (int d = -1; d <= 1; d += 2)
            {
                float raise = Ease(.025f, .147f, t - (d == side ? .034f : 0));
                var shoulder = chest.At(d * .54f, body.Shoulder);
                var cheek = face + head.Right * (d * 2) - head.Up;
                var wrist = Vector2.Lerp(chest.At(d * .89f, .32f), cheek, raise);
                wrist.y = Max(.5f, wrist.y);
                var elbow = shoulder + new Vector2(d * (1 + 2.1f * raise - 1.4f * sag),
                    -3 - .7f * raise + .55f * d * side);
                elbow = Vector2.Lerp(elbow, new Vector2(side * 7 + d * 2, 1), fall);
                Clutch(shoulder, elbow, wrist);
                if (raise > .2f)
                    ShieldPalm(wrist, d, head, raise, settle);
            }
            Seep(10 * side, Ease(.79f, .955f, t), side);
            Wisp(temple, Phase(.19f, .47f, t), -side);
            Wisp(head.At(-side * .59f, .86f), Phase(.76f, .96f, t), side);
        }

        // Fingertips follow the brow as the head turns. Leave a dark
        // seam between the palms so the two hands read at sprite scale.
        void ShieldPalm(Vector2 wrist, int d, Stance head, float raise, float settle)
        {
            var up = head.Up * raise;
            var outside = head.Right * d;
            var fingers = wrist + up * (d == side ? 2.7f : 3);
            int skin = settle > .4f ? 0x914335 : 0xd67b5a;
            int light = settle > .4f ? 0xbc6544 : 0xf8b78d;
            Stroke(wrist + 2 * outside, fingers + 2 * outside - up, Soot);
            Stroke(wrist - 2 * outside, fingers - 2 * outside, 0x4e1920);
            Stroke(wrist - outside, fingers - outside - up, skin);
            Stroke(wrist + outside, fingers + outside - up, 0x993f2b);
            Stroke(wrist, fingers, skin);
            Stroke(wrist + up, fingers, light);
            Mark(fingers + outside - up, light);
            Mark(wrist - outside, 0xcf5738);
        }

        // The second attempt to beat out a burning shoulder is weaker.
        // The knees hit together. The hand drops, leaving the head bowed.
        void Smother(float t)
        {
            float flinch = Bell(0, .18f, t);
            float lift = Ease(.02f, .135f, t);
            float beat = Ease(.13f, .182f, t) - Ease(.219f, .267f, t)
                + .71f * (Ease(.28f, .35f, t) - Ease(.375f, .43f, t));
            float fail = Ease(.39f, .51f, t);
            float kneel = Ease(.435f, .565f, t);
            float sag = Ease(.60f, .82f, t);
            float drop = Ease(.57f, .735f, t);
            float slump = Ease(.715f, .89f, t);
            float bend = -13 * flinch + 8 * beat - 10 * fail + 12 * kneel + 42 * sag;
            float chin = bend + 21 * lift - 34 * fail + 21 * kneel + 52 * slump;
            scorch = .91f * Ease(.095f, .735f, t);
            var (chest, head) = PyrePose(-kneel, 89 * kneel, -16 * kneel - 47 * sag,
                bend, chin, .48f * sag);
            var seam = chest.At(-side * .55f, body.Shoulder);
            var shoulder = chest.At(side * .55f, body.Shoulder);
            float heat = Bell(0, .61f, t) * (1 - .82f * beat);
            Flare(seam, 10 * heat, -3 * side, t, 13);
            Flare(seam + Vector2.down * 3, (6 - 3 * beat) * Bell(.11f, .71f, t), -4 * side, t, 5);
            if (lift > .37f)
            {
                Stroke(seam, chest.At(-side * .6f, .41f), 0x481627);
                Mark(seam, heat > .35f ? Flame : 0x9f3024);
            }
            var burnt = Vector2.Lerp(chest.At(-side * .86f, .31f),
                new Vector2(-side * 4, 1), Ease(.38f, .59f, t));
            Clutch(seam, (seam + burnt) * .5f + new Vector2(-side * 2, 0), burnt);

            var hand = Vector2.Lerp(chest.At(side * .89f, .3f),
                Vector2.Lerp(shoulder + new Vector2(side, 2), seam, beat), lift);
            hand = Vector2.Lerp(hand, chest.At(.1f * side, .56f), fail);
            hand = Vector2.Lerp(hand, new Vector2(side * 7, 1), drop);
            var elbow = (shoulder + hand) * .5f + new Vector2(side * (2 - beat), -2);
            Clutch(shoulder, elbow, hand, fail);
            Wisp(seam, Phase(.23f, .51f, t), -side);
            Wisp(seam, Phase(.55f, .94f, t), -side);
            if (sag > .45f && blood != 0)
            {
                var lip = head.At(side * .35f, .77f);
                Stroke(lip, lip + Vector2.down * (1 + slump), 0x711629);
                Mark(lip + Vector2.down * (1 + slump), blood);
            }
        }
    }
}
