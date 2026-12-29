using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // A curtain of tissue slips from the crown. The hands catch it for
        // a moment before the exposed head and neck go through as well.
        void FaceSlough(float t)
        {
            float grab = Ease(.02f, .22f, t), sink = Ease(.52f, .88f, t);
            float slip = Ease(.25f, .58f, t), shock = Bell(-.01f, .17f, t);
            float depth = 1 + height * (.25f * grab + .24f * slip + .68f * sink);
            var pose = Ground(0, 0, side * (7 * shock - 6 * slip) * (1 - sink), 1 + .26f * sink, 1 - .73f * sink);
            BodyPixels(pose, .3f * sink, cut: AcidCut.Crown, depth: depth);
            if (t < .8f)
            {
                for (int i = -2; i <= 2; i++)
                {
                    float v = t - Noise(23 + i * 5) * .17f;
                    var p = pose.At(i * .32f, 1 - depth / height + .04f);
                    Runoff(p, (v - .02f) / .43f, i % 2 == 0 ? Raw : Tarnish, i == 0 ? Glint : Wet);
                    Runoff(p, (v - .33f) / .25f, Raw, Vitriol);
                }
            }
            if (acidHands && t < .78f)
            {
                foreach (int d in ArcSides)
                {
                    var root = pose.At(d * .56f, body.Shoulder);
                    var wrist = pose.At(d * (.7f - .32f * grab), .38f + .38f * grab - .42f * slip);
                    var elbow = pose.At(d * (1 + .28f * grab), .43f + .1f * grab - .24f * slip);
                    PyreArm(root, elbow, wrist, d, .25f * grab + .69f * slip, .5f * grab);
                }
                if (grab > .64f)
                {
                    var chin = pose.At(0, .79f - .45f * slip);
                    if (slip > 0 && sink < .58f)
                    {
                        foreach (int d in ArcSides)
                        {
                            var eye = pose.At(.22f * d, .74f - .18f * slip - .14f * sink);
                            Stroke(eye, chin + Vector2.right * d, d == side ? Raw : Wet);
                            Mark(eye, d == side ? Enamel : Meat);
                        }
                    }
                    Oval(chin, 2.4f, 2 - .8f * slip, Meat, Raw, Wet);
                    Mark(chin + Vector2.left, Pitch);
                    Mark(chin + Vector2.right, Pitch);
                    Runoff(chin + Vector2.down, Phase(.25f, .68f, t), Raw, Wet);
                }
            }
            SpatterAcid(Vector2.up, Phase(.68f, .93f, t), 9);
        }

        // Hold the open space between the ribs. Break the bridges one after
        // another, then let the intact head fall through the hole.
        void HollowChest(float t)
        {
            float eat = Ease(-.05f, .40f, t);
            float crumple = Ease(.48f, .71f, t), fall = Phase(.53f, .75f, t);
            float drop = fall * fall, rebound = Bell(.75f, .84f, t);
            float hole = .55f + eat * Min(radius * .82f, height * .27f) + crumple * 1.7f;
            float joint = (body.Hip + body.Shoulder) * .5f + .03f;
            var legs = Ground(0, 0, 0, 1 + crumple * .52f, 1 - crumple * .84f);
            var neck = new Vector2(side * (drop * 2 - Bell(0, .21f, t)), Lerp(joint * height, 0, drop) + rebound);
            var top = BurnPivot(neck, joint, -side * 32 * drop, radius * (1 - drop * .22f), height * (1 - drop * .3f));
            BodyPixels(legs, crumple * .4f, top: joint, cut: AcidCut.Ribs, depth: hole);
            BodyPixels(top, drop * .24f, bottom: joint, cut: AcidCut.Ribs, depth: hole);
            if (t > .08f && t < .62f)
            {
                for (int row = -1; row <= 1; ++row)
                {
                    float part = Ease(.32f + row * .074f, .46f + row * .074f, t);
                    if (part >= 1 || hole < 1.7f * Abs(row)) continue;
                    foreach (int d in ArcSides)
                    {
                        var root = new Vector2(d * hole * .88f, joint * height + row * 2);
                        var tip = new Vector2(d * (.2f + hole * part), root.y - 3 * part);
                        Tendon(root, (root + tip) * .5f + Vector2.up, tip, 1 - part, Meat, blood == 0 ? Tarnish : Enamel);
                        if (part > 0) Runoff(tip, part, Raw, Wet);
                    }
                }
            }
            SpatterAcid(Vector2.up, Phase(.72f, .96f, t), 11);
        }

        // The feet stay behind as the shins are eaten away. The isolated
        // splints buckle under the torso. It hits chin first and skids.
        void SoftKnees(float t)
        {
            float etch = Ease(-.03f, .31f, t), drop = Ease(.35f, .57f, t);
            float tip = Ease(.44f, .71f, t), skid = Ease(.68f, .87f, t);
            float cut = body.Hip + .02f, rise = height * cut;
            float breadth = Lerp(radius, Min(radius * .68f, 4.2f), tip);
            float angle = side * (tip * 91 - 8 * Bell(.71f,.8f,t) + 8 * Bell(.16f,.55f,t));
            float travel = side * (tip * 1.2f + skid * 2);
            float at = rise * (1 - drop) + tip * (breadth - .4f) + Bell(.71f, .81f, t);
            var pose = BurnPivot(new Vector2(travel, at), cut, angle, breadth, Lerp(height, Min(21, height), tip));
            foreach (int d in ArcSides)
            {
                var baseAt = new Vector2(d * Min(4, radius * .47f), 1);
                if (blood != 0 && etch > .1f && drop < .95f)
                    BareBone(baseAt, pose.At(d * .43f, cut));
                if (t > .18f) Oval(baseAt, 1.5f, 1, Meat, Raw, Tarnish);
            }
            BodyPixels(Ground(0, 0, 0), top: cut, cut: AcidCut.Feet, depth: 1 + (rise + radius * .3f) * etch);
            BodyPixels(pose, .24f * skid, bottom: cut, cut: AcidCut.Feet, depth: rise * etch + 2 * skid);
            if (acidHands && t > .29f)
            {
                var arm = pose.At(.43f * side, body.Shoulder);
                var palm = new Vector2(side * (7 + tip * 5 + 3 * skid), Max(.7f, at - 2 * drop));
                PyreArm(arm, new Vector2(travel + 4 * side, Max(.6f, at - 3)), palm, side, .74f * skid, 1 - skid);
            }
            SpatterAcid(new Vector2(8 * side, 1), Phase(.69f,.94f,t), 8);
        }

        // The lower jaw hangs from two unequal threads. One snaps, the jaw
        // swings clear on the second and lands separately from the body.
        void LooseJaw(float t)
        {
            float gasp = Ease(-.02f, .21f, t), pull = Ease(.18f, .42f, t);
            float fall = Phase(.45f, .63f, t), tip = Ease(.55f, .82f, t);
            float arch = Bell(.04f, .65f, t);
            var pose = Ground(-side * tip * 2, Bell(.82f, .9f, t), -side * (82 * tip + 10 * arch),
                1 - .42f * tip, Lerp(1, Min(1, 20f / height), tip));
            BodyPixels(pose, .29f * tip, cut: AcidCut.Mouth, depth: .45f + 1.7f * gasp + .66f * pull);
            var mouth = pose.At(.30f * side, .73f);
            if (acidHands && gasp > .32f)
            {
                // Teeth stay anchored to the face when the mandible drops.
                Stroke(pose.At(-.25f * side, .62f), pose.At(-.25f * side, .79f), Meat);
                for (int i = 0; i < 3; i++)
                    Mark(mouth + pose.Up + pose.Right * side * i, i == 1 ? Marrow : Enamel);
            }
            var jaw = mouth + new Vector2(side * (1 + 2.6f * pull), -1.5f * gasp - 3.7f * pull);
            float hop = Bell(.63f, .75f, t);
            jaw = Vector2.Lerp(jaw, new Vector2(side * (7 + tip * 2), 1.4f), fall * fall) + Vector2.up * (hop * 2);
            if (t > .085f)
            {
                foreach (int d in ArcSides)
                {
                    var a = mouth + Vector2.right * d * 2;
                    var b = jaw + new Vector2(d * 2, d == side ? 1 + 2 * pull * (1 - fall) : 0);
                    float snap = d == side ? .43f : .25f;
                    if (t < snap) Stroke(a, b, d == side ? Wet : Raw);
                    Runoff(a, (t - snap) * 4.6f, Raw, Wet);
                    Stroke(b, jaw - Vector2.up, Meat);
                    Stroke(b + Vector2.up, jaw, acidHands ? Enamel : Tarnish);
                    if (acidHands) Mark(jaw + Vector2.up + d * Vector2.right, Enamel);
                }
                Mark(jaw - Vector2.up, Raw);
            }
            SpatterAcid(new Vector2(side * 7, 1), Phase(.62f, .78f, t), 5);
        }
    }
}
