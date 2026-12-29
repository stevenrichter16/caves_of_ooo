using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // The coating drains off faster than the skeleton falls. The skull
        // stays suspended for a beat after the ribs have scissored shut.
        void BareFrame(float t)
        {
            float eat = Ease(-.02f, .44f, t);
            float bones = Ease(.50f, .75f, t), fold = Ease(.64f,.82f,t);
            float plummet = Phase(.57f, .82f, t);
            float thud = Bell(.82f, .905f, t);
            float width = Min(4.5f, .63f * radius);
            var top = new Vector2(side * (Bell(-.02f, .21f, t) + 5 * fold), Lerp(height * .81f, 3, plummet * plummet) + thud * 2);
            if (t >= .065f && blood != 0)
            {
                if (acidHands)
                {
                    var waist = new Vector2(-side * bones * 2, Lerp(height * body.Hip, 1, bones));
                    var neck = new Vector2(side * fold, Lerp(height * body.Shoulder, 2.3f, fold));
                    BareBone(waist, neck);
                    foreach (int d in ArcSides)
                    {
                        var foot = new Vector2(d * (width * .73f + 6 * bones), .5f);
                        BareBone(waist + Vector2.right * d, foot);
                        var shoulderAt = neck + new Vector2(d * width, -.6f);
                        var elbow = shoulderAt + new Vector2(d * 1.5f, -3 * (1 - bones));
                        var wrist = new Vector2(d * (4 + 7 * bones), Max(1, waist.y - 1));
                        BareBone(shoulderAt, elbow);
                        BareBone(elbow, wrist);
                        for (int i = 0; i < 3; i++)
                        {
                            var root = neck - Vector2.up * i * 2 * (1 - fold * .74f);
                            var edge = root + new Vector2(d * (width - .6f * i), -.65f);
                            Tendon(root, edge + Vector2.up, edge - Vector2.up, 1, Meat, Enamel);
                        }
                    }
                    if (plummet < .43f) BareBone(neck, top);
                    else if (plummet < .9f)
                        Runoff(top - Vector2.up * 2, (plummet - .43f) * 2.2f, Raw, Wet);
                    // Dark sockets and a broken lower row of teeth.
                    Oval(top, 3, 3, Pitch, 0xeac58d, Enamel);
                    Stroke(top + new Vector2(-1, 2), top + new Vector2(1, 2), Enamel);
                    foreach (int d in ArcSides)
                    {
                        var orbit = top + Vector2.right * d;
                        Mark(orbit, Pitch);
                        Mark(orbit + Vector2.right * d, Pitch);
                        Mark(orbit + Vector2.down * 2, Enamel);
                    }
                    Mark(top + Vector2.down, Meat);
                }
                else
                {
                    // A low spine and arched ribs follow a broad animal's
                    // outline. Never put a human skull on a replacement body.
                    float y = Lerp(height * .57f, 2, bones);
                    float half = Min(12, radius * .68f);
                    BareBone(new Vector2(-half, y), new Vector2(half, y));
                    for (int i = -2; i <= 2; i++)
                    {
                        Vector2 root = new Vector2(i * half * .4f, y);
                        Vector2 end = new Vector2(root.x + 1 + i * bones, 1);
                        Tendon(root, root + new Vector2(2, 1), end, 1, Meat, Enamel);
                    }
                    Oval(new Vector2(half * side, Lerp(height * .62f, 2, plummet)), 2, 2, Meat, Marrow, Enamel);
                }
            }
            var pose = Ground(0, 0, side * Bell(-.02f, .21f, t) * 4);
            if (blood != 0) BodyPixels(pose, cut: AcidCut.Skin, depth: -1 + (radius + 4) * eat);
            else
            {
                // A non-flesh core breaks down into its own fragments.
                foreach (int d in ArcSides)
                {
                    var shard = Ground(4 * d * bones, 0, d * 68 * bones, 1 - .4f * bones, 1 - .58f * fold);
                    BodyPixels(shard, .25f * bones, left: d < 0 ? -1 : 0, right: d < 0 ? 0 : 1,
                        cut: AcidCut.Skin, depth: -1 + radius * .53f * eat);
                }
            }
            for (int i = -3; i <= 3; i++)
                Runoff(pose.At(i * .29f, .8f - .14f * Abs(i)), (t - .05f - Noise(5 * i) * .22f) * 3, Raw, Vitriol);
            SpatterAcid(new Vector2(side * 5, 1), Phase(.82f,.99f,t), 5);
        }

        // Hide the actual submerged rows. The upper body and the hand sink
        // at different rates so the fingers are the last legible gesture.
        void LastHand(float t)
        {
            float dip = .32f * Ease(-.04f, .20f, t) + .46f * Ease(.21f, .48f, t) + .34f * Ease(.45f, .65f, t);
            float reach = Ease(.12f, .34f, t);
            float struggle = Bell(.44f, .53f, t) - .65f * Bell(.53f, .62f, t);
            float sink = Ease(.6f, .86f, t);
            float last = Ease(.80f,.94f,t);
            float angle = -side * (11 * Bell(0, .22f, t) + 8 * reach);
            var pose = Ground(0, -dip * height, angle);
            BodyPixels(pose, cut: AcidCut.Bath, depth: dip * height + .95f);
            float edge = Min(7, radius);
            if (acidHands && t > .09f)
            {
                var shoulderAt = pose.At(.48f * side, body.Shoulder);
                shoulderAt.y = Max(1, shoulderAt.y);
                var elbow = new Vector2(side * edge, Max(1, shoulderAt.y - 3 + 2 * reach));
                var wrist = new Vector2(side * (edge - 1 + 1.1f * struggle),
                    Lerp(elbow.y - 2.5f, Min(15, height * .8f) - 5 * dip, reach) - 7 * sink - 6 * last);
                var lift = side * (89 * (1 - reach) - 10 - 16 * struggle + 28 * sink);
                if (reach < 1) PyreArm(shoulderAt, elbow, wrist, side, .18f, reach);
                else
                {
                    if (elbow.y > 1) BareBone(shoulderAt, elbow);
                    BareBone(elbow, wrist);
                    if (sink < .61f) Stroke(elbow - Vector2.right, wrist - Vector2.right, Raw);
                    AcidPalm(wrist, lift, 1 - sink, sink < .32f ? 0xf3ad84 : Enamel, 1.5f);
                }
            }
            else if (!acidHands && reach > 0)
            {
                // Preserve the last protruding part of the animal itself.
                var lastPiece = Ground(3 * side, -height * (.42f + .67f * sink), 18 * side);
                BodyPixels(lastPiece, .25f, left: -.45f, right: .5f, bottom: .54f,
                    cut: AcidCut.Bath, depth: height * (.45f + .7f * sink));
            }
            // Clip the articulated fingers at the acid's surface.
            System.Array.Clear(pixels, 0, Side * (Base + 1));
            float wave = Ease(.1f, .44f, t);
            for (int i = -R(10 * wave); i <= R(10 * wave); i++)
            {
                float y = 1 + (1 - last) * (1 + Sin(i * .73f + 24 * t));
                Dot(i, y, i % 4 == 0 ? Glint : Vitriol);
                Dot(i, y - 1, Tarnish);
            }
            SpatterAcid(Vector2.up, Phase(.44f, .69f, t), 10);
            SpatterAcid(new Vector2(edge * side, 1), Phase(.87f, .99f, t), 4);
        }
    }
}
