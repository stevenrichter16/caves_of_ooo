using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // The jaw catches twice. The entire body then tips like a board,
        // catches the ground on the back of the head and stays rigid.
        void Lockjaw(float t)
        {
            float lockUp = Ease(0, .09f, t), snap = Bell(.13f, .185f, t) + Bell(.24f, .3f, t);
            float lean = Ease(.22f, .49f, t), tip = Phase(.386f, .655f, t);
            float smack = tip * tip, knock = Bell(.655f, .75f, t), loose = Ease(.68f, .88f, t);
            float tilt = -3 - 10 * lean - 77 * smack + 9 * knock;
            float stiff = lockUp * (1 - loose);
            var p = Sick(7 * smack, tilt, tilt - 7 * stiff,
                tilt - (24 * stiff + 10 * snap) + 5 * loose, smack, 0, -.1f * stiff);
            var jaw = p.Mouth;
            if (lockUp > 0)
            {
                Stroke(jaw - p.Face.Right * 2, jaw + p.Face.Right, Dregs);
                Mark(jaw - p.Face.Right, Milk);
                if (snap < .6f) Mark(jaw, Milk);
            }
            for (int d = -1; d <= 1; d += 2)
            {
                var elbow = p.Trunk.At(d * .93f, .44f);
                var hand = p.Trunk.At(d * (1.12f + .25f * snap), .31f);
                WeakArm(p, d, hand, elbow, lockUp, stiff * .68f);
            }
            if (SpellFxSettings.Mode == SpellFxMode.Full) Dust((t - .655f) * 1.8f, -side);
        }

        // A latchcoil leaves chalk-coloured rings around the host. Each
        // contraction tightens a different section, ending in a hooked curl.
        void AddersKnot(float t)
        {
            float clench = Bell(0, .18f, t) + .78f * Bell(.25f, .37f, t);
            float hunch = Ease(.04f, .19f, t);
            float tumble = Ease(.32f, .51f, t), hook = Ease(.46f, .68f, t);
            float jerk = Bell(.71f, .78f, t) + .47f * Bell(.835f, .88f, t);
            float hipRise = (3.2f * hook + 1.7f * jerk) * Size;
            var p = Sick(-3 * tumble, -8 * clench + 91 * tumble + 39 * hook,
                9 + 25 * hunch + 13 * clench + 32 * tumble + 17 * jerk,
                18 + 42 * hunch + 12 * clench + 47 * tumble + 31 * hook + 9 * jerk,
                tumble, .44f * clench + .37f * hook, -.12f * hunch, hipRise);
            for (int i = 0; i < 4; i++)
            {
                float u = Phase(.08f * i, .08f * i + .17f, t);
                var part = i < 2 ? p.Feet : p.Trunk;
                float v = i < 2 ? .16f + i * .13f : body.Hip + (i - 2) * .16f + .065f;
                for (int k = -10; k <= R(-10 + 20 * u); k++)
                {
                    var a = part.At(k * .1f, v + .04f * Cos(k * .17f));
                    UnderSkin(a - part.Up, 0x39322c);
                    UnderSkin(a, t > .6f ? 0x929573 : 0xded699);
                }
            }
            WeakArm(p, side, p.Feet.At(0, .14f), p.Trunk.At(side * .93f, .39f), hunch);
        }

        // Paralysis outruns the upper body. One arm braces the drop, then
        // pulls once. The trailing hand slides free and furrows the dirt.
        void DeadWeight(float t)
        {
            float trip = Ease(.01f, .137f, t), stumble = Bell(.095f, .29f, t);
            float hit = Ease(.24f, .39f, t), skid = Ease(.365f, .48f, t);
            float reach = Ease(.41f, .58f, t), pull = Ease(.615f, .758f, t);
            float give = Ease(.77f, .87f, t), fingers = Bell(.865f, .945f, t);
            float effort = Bell(.58f, .76f, t);
            float drag = -3 * trip - 5 * hit + 2 * skid + 5 * pull;
            float spine = 8 + 19 * trip + 12 * stumble + 48 * hit + 16 * give - 9 * effort;
            var p = Sick(drag, 61 * trip + 29 * hit, spine,
                spine - 14 * hit + 12 * give - 12 * effort, hit, .49f * trip * (1 - hit));
            float handX = side * (10 + 7 * reach - 2 * give);
            if (hit > .74f)
            {
                for (int i = 0; i <= R(7 * pull); i++)
                {
                    int x = side * (i - 7);
                    Dot(x, -1, i % 3 == 0 ? 0x91613d : Dregs);
                    if (i != 4) Dot(x, 0, 0x55303a);
                }
            }
            var elbow = p.Trunk.At(side * .9f, .63f);
            elbow = Vector2.Lerp(elbow, new Vector2(handX - side * (3 + pull), 1 + 2 * effort), hit);
            var hand = Vector2.Lerp(p.Trunk.At(side, .43f),
                new Vector2(handX, .75f + 2 * Bell(.395f, .56f, t) + fingers), hit);
            WeakArm(p, side, hand, elbow, trip, reach * (1 - give) + .54f * fingers);
            WeakArm(p, -side, p.Trunk.At(.29f * side, .27f), p.Trunk.At(-side * .6f, .43f), trip);
            if (SpellFxSettings.Mode == SpellFxMode.Full) Dust((t - .385f) * 2, side);
        }

        // A puncture under the ribs darkens. The main vein forks into
        // capillaries, first towards the crown and then down both legs.
        void BlackVein(float t)
        {
            float shunt = Bell(0, .11f, t) + .7f * Bell(.185f, .24f, t);
            float numb = Ease(.18f, .41f, t), fold = Ease(.48f, .64f, t);
            float hang = Ease(.63f, .84f, t);
            var p = Sick(5 * fold, -79 * fold - 9 * hang, -8 - 12 * shunt + 17 * numb + 22 * hang,
                -16 - 16 * shunt - 17 * numb + 112 * hang, .55f * fold + .45f * hang,
                .43f * fold);
            for (int branch = 0; branch < 9; branch++)
            {
                float start = .02f + .033f * branch;
                if (t < start) break;
                float travel = Ease(start, start + .19f, t);
                int dir = branch % 2 == 0 ? 1 : -1;
                float target = branch < 5 ? .97f - .063f * branch : .07f + .035f * (branch - 5);
                float root = branch == 0 ? .46f : .46f + (branch < 5 ? .035f : -.032f) * branch;
                for (int i = 0; i <= R(19 * travel); i++)
                {
                    float u = i / 19f;
                    float up = Lerp(root, target, u);
                    float x = -.22f + .1f * Sin(up * 29) + (branch == 0 ? .14f :
                        dir * (.42f + .15f * (branch % 4)) * u) + .12f * Noise(i / 3 + branch * 7);
                    var part = up < body.Hip ? p.Feet : up < body.Shoulder + .035f ? p.Trunk : p.Face;
                    var vein = part.At(side * x, up);
                    if (branch == 0) UnderSkin(vein - part.Right, 0x58404a);
                    UnderSkin(vein, u > travel - .12f && travel < 1 ? BileLight : Dregs);
                }
            }
            var wound = p.Trunk.At(-side * .25f, .49f);
            UnderSkin(wound, Wine);
            UnderSkin(wound - p.Trunk.Up, Clot);
            WeakArm(p, -side, wound, p.Trunk.At(-side * 1.14f, .34f),
                Ease(0, .12f, t) * (1 - fold));
        }
    }
}
