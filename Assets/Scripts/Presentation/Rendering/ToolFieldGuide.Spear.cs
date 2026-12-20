using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            private static int SpearPose(float u) => u switch
            {
                < .055f => 0, < .11f => 1, < .18f => 2, < .265f => 3, < .37f => 4,
                < .61f => 5, < .71f => 6, < .805f => 7, < .89f => 8, < .96f => 9, _ => 0
            };

            private void SpearFrame(Vector2 target, MeleeWeaponVisual v, MeleeImpact stab, int facing, bool landed)
            {
                float u = stab.Progress;
                // A missed thrust runs past the mark and comes straight back.
                float pose = landed ? u : u + .12f * Smooth(stab.Contact, .55f, u) * (1 - Smooth(.65f, 1, u));
                meleePhase = SpearPose(pose);
                float wind = Smooth(0, .215f, u);
                float drive = Mathf.InverseLerp(.215f, stab.Contact, u);
                float release = Smooth(landed ? .752f : .52f, landed ? stab.Guard : .74f, u);
                float reset = Smooth(landed ? stab.Guard : .74f, 1, u);
                float plant = Smooth(.075f, stab.Contact, u) * (1 - Smooth(.736f, .932f, pose));
                strike = u >= .30f && pose < stab.Clear;

                // The point stays on line through the impact stop and the shove.
                // From behind, the shaft runs past the outside of the right hip.
                var line = target - Feet - Vector2.up * 10;
                float aim = meleeNorth ? 111 : Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                float readyAngle = meleeNorth ? 73 : 14;
                float angle = Mathf.Lerp(readyAngle, meleeNorth ? 77 : 8, wind);
                angle = Mathf.LerpAngle(angle, aim, Smooth(.165f, stab.Contact, u));
                angle = Mathf.LerpAngle(angle, meleeNorth ? 83 : 0, release);
                angle = Mathf.LerpAngle(angle, readyAngle, reset);
                var axis = Rotate(Vector2.right, angle);
                var approach = Rotate(Vector2.right, aim);

                // Fix the rear glove to the wood. The guide hand lets the shaft
                // slide through, closing the grip spacing until it catches.
                float reach = v.Length + (meleeNorth ? 2.75f : -1f);
                float depth = landed ? stab.Depth : 2.5f * Smooth(stab.Contact, .53f, u);
                float spacing = Mathf.Lerp(7, 8, wind) - 1.5f * drive - 1.5f * depth / 3.8f;
                spacing = Mathf.Lerp(Mathf.Lerp(spacing, 8, release), 7, reset);
                var separation = axis * spacing;

                // Solve one planted step for the deepest extension. Keep both
                // soles stationary while the knee and shoulders move over them.
                var deepest = target - Feet + approach * (3.8f - reach + 5) + line.normalized - Vector2.up * .85f;
                var step = deepest - ReachGrip(deepest, Socket(v.Motion, 6, false),
                    Socket(v.Motion, 6, true), approach * 5);
                actorX = R(Feet.x + plant * step.x);
                actorY = R(Feet.y + plant * step.y);
                var pivot = new Vector2(actorX, actorY);
                shoulder = pivot + Socket(v.Motion, meleePhase, false);
                farShoulder = pivot + Socket(v.Motion, meleePhase, true);

                var entry = target + (landed ? new Vector2(stab.Shift.x * facing, stab.Shift.y)
                    : new Vector2(-approach.y, approach.x) * 3);
                var ready = meleeNorth ? new Vector2(7, 8) : new Vector2(-4, 7);
                var load = meleeNorth ? new Vector2(7, 6) : new Vector2(-7.25f, 7);
                var check = meleeNorth ? new Vector2(7, 7) : new Vector2(-6, 7);
                var wrist = pivot + Vector2.Lerp(ready, load, wind);
                wrist = Vector2.Lerp(wrist, entry - axis * (reach - depth), drive * (.22f + .78f * drive));
                wrist = Vector2.Lerp(wrist, pivot + check, release);
                wrist = Vector2.Lerp(wrist, pivot + ready, reset);
                farHand = ReachGrip(wrist + separation, shoulder, farShoulder, separation);
                meleeHand = farHand - separation;
                meleeEdge = meleeHand + axis * reach;
                meleeElbow = ElbowAt(shoulder, meleeHand, true, fixedBend: true);
                farElbow = ElbowAt(farShoulder, farHand, false, fixedBend: true);

                if (landed)
                {
                    thrustDepth = Mathf.Clamp(Vector2.Dot(meleeEdge - entry, axis), 0, depth);
                    if (u >= stab.Pull && stab.Material == ThrustMaterial.Flesh) thrustStain = stab.Stain;
                }
                DrawSleeve(back, farShoulder, farElbow, farHand, false);
                // Keep the sleeve on the traveler's side of the pack.
                DrawSleeve(meleeNorth ? back : front, shoulder, meleeElbow, meleeHand, true);
                float glint = landed && u >= stab.Stop && u <= stab.Push ? stab.Stop : u;
                float exposed = reach - spacing;
                PaintMeleeWeapon(v, farHand, angle, exposed, v.Length + 10 - exposed, glint);
                Gauntlet(meleeNorth ? back : front, farHand, angle, false, false);
                Gauntlet(front, meleeHand, angle, true, false);
                if (landed && u >= stab.Contact) ThrustDebris(stab, target, entry, approach);
            }
        }
    }
}
