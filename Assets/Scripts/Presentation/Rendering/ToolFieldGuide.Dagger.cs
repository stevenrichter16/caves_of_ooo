using UnityEngine;
using Bodies = CavesOfOoo.Rendering.PeatWorksFigures.MeleeBodies;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            private float thrustDepth;
            private int thrustStain;

            // Extra time on the front foot as the point meets resistance.
            // Keep pose 5 for the whole stop. Roll the shoulder on the push.
            private static int DaggerPose(float t) => t switch
            {
                < .020f => 0, < .040f => 1, < .057f => 2, < .077f => 3,
                < .102f => 4, < .196f => 5, < .236f => 6, < .272f => 7,
                < .302f => 8, < .334f => 9, _ => 0
            };

            private void DaggerFrame(Vector2 target, MeleeWeaponVisual v, MeleeImpact stab, int facing)
            {
                float t = stab.Progress * MeleeImpact.DaggerDuration;
                meleePhase = DaggerPose(t);
                float wind = Smooth(0, .066f, t);
                float thrust = Mathf.InverseLerp(.066f, (stab.Contact * MeleeImpact.DaggerDuration), t);
                float shove = Smooth((stab.Push * MeleeImpact.DaggerDuration), (stab.Pull * MeleeImpact.DaggerDuration), t);
                float yank = Smooth(.246f, (stab.Guard * MeleeImpact.DaggerDuration), t);
                float guard = Smooth((stab.Guard * MeleeImpact.DaggerDuration), MeleeImpact.DaggerDuration, t);
                float plant = Smooth(.021f, (stab.Contact * MeleeImpact.DaggerDuration), t) * (1 - Smooth(.237f, .322f, t));
                strike = t >= .088f && t < (stab.Clear * MeleeImpact.DaggerDuration);

                // Lead with the point, elbow tucked. In the back view the
                // wrist passes to the right of the hood, the tip angles in.
                var line = target - Feet - Vector2.up * 11;
                float bearing = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                float entryAngle = meleeNorth ? 111 : bearing + 14;
                float readyAngle = meleeNorth ? 75 : 19;
                float loadedAngle = meleeNorth ? 43 : -4;
                float angle = Mathf.Lerp(readyAngle, loadedAngle, wind);
                angle = Mathf.LerpAngle(angle, entryAngle, Smooth(.056f, .109f, t));
                angle = Mathf.LerpAngle(angle, meleeNorth ? 72 : -6, yank);
                angle = Mathf.LerpAngle(angle, readyAngle, guard);
                var along = Rotate(Vector2.right, angle);

                // Step just far enough to keep a bent elbow at the deepest
                // point. Hold the planted soles still until the knife releases.
                var approach = Rotate(Vector2.right, entryAngle);
                var deepest = target - Feet - approach * (v.Length - 4.1f);
                var socket = Bodies.DaggerShoulder(6, false, meleeNorth);
                var step = deepest - socket - Vector2.ClampMagnitude(deepest - socket, 8.3f);
                actorX = R(Feet.x + plant * step.x);
                actorY = R(Feet.y + plant * step.y);
                var pivot = new Vector2(actorX, actorY);
                shoulder = pivot + Bodies.DaggerShoulder(meleePhase, false, meleeNorth);
                farShoulder = pivot + Bodies.DaggerShoulder(meleePhase, true, meleeNorth);

                var entry = target + new Vector2(stab.Shift.x * facing, stab.Shift.y);
                var ready = meleeNorth ? new Vector2(7,12) : new Vector2(2,10);
                var load = meleeNorth ? new Vector2(9,8) : new Vector2(-3,7);
                var check = meleeNorth ? new Vector2(9,13) : new Vector2(0,8);
                var wrist = pivot + Vector2.Lerp(ready, load, wind);
                var inserted = entry - along * (v.Length - stab.Depth);
                wrist = Vector2.Lerp(wrist, inserted, thrust * (.26f + .74f * thrust));
                wrist = Vector2.Lerp(wrist, pivot + check, yank);
                wrist = Vector2.Lerp(wrist, pivot + ready, guard);
                meleeHand = ReachGrip(wrist, shoulder, farShoulder, Vector2.zero);
                meleeEdge = meleeHand + along * v.Length;
                meleeElbow = ElbowAt(shoulder, meleeHand, true);
                farHand = farShoulder + (meleeNorth
                    ? new Vector2(-2 - 2 * plant, 2 - 3 * plant + shove * plant)
                    : new Vector2(3 - 5 * plant, 2 - 4 * plant - shove * plant));
                farElbow = ElbowAt(farShoulder, farHand, false);

                // Project the portion beyond the moving entry plane onto the
                // blade axis. The guard, fist and pommel never shorten.
                thrustDepth = Mathf.Clamp(Vector2.Dot(meleeEdge - entry, along), 0, stab.Depth);
                if (stab.Progress >= stab.Pull && stab.Material == ThrustMaterial.Flesh) thrustStain = stab.Stain;
                DrawSleeve(back, farShoulder, farElbow, farHand, false);
                Gauntlet(back, farHand, 48, false, false);
                DrawSleeve(front, shoulder, meleeElbow, meleeHand, true);
                float glint = stab.Progress >= stab.Stop && stab.Progress <= stab.Push ? stab.Stop : stab.Progress;
                PaintMeleeWeapon(v, meleeHand, angle, v.Length, 3.5f, glint);
                Gauntlet(front, meleeHand, angle, true, false);
                if (stab.Progress >= stab.Contact) ThrustDebris(stab, target, entry, approach);
            }

            private void ThrustDebris(MeleeImpact stab, Vector2 origin, Vector2 entry, Vector2 along)
            {
                float t = stab.Progress;
                bool flesh = stab.Material == ThrustMaterial.Flesh;
                if (flesh && t < .91f)
                {
                    int x = R(entry.x), y = R(entry.y);
                    int opacity = R(255 * (1 - Smooth(stab.Clear + .04f,.91f,t)));
                    front.Line(x, y, x, y - 1, 0x490d1a, 1, opacity);
                    front.Dot(x, y, stab.Stain, opacity);
                    if (t > stab.Push) front.Dot(x, y - 2, stab.Stain, opacity);
                }
                // Flecks leave with the point. Hard surfaces chip or spark on
                // first contact instead, with no stain on the withdrawing edge.
                float age = flesh ? (t - (stab.Clear - .04f)) / .24f : (t - stab.Contact) / .21f;
                if (age <= 0 || age >= 1) return;
                int accent = stab.Material switch
                {
                    ThrustMaterial.Flesh => stab.Stain,
                    ThrustMaterial.Metal => GoldLight,
                    ThrustMaterial.Bone => 0xe9d5b1,
                    _ => 0xb8b0a6
                };
                var normal = new Vector2(-along.y, along.x);
                for (int i = 0; i < 5; i++)
                {
                    float a = age - .046f * i;
                    if (a <= 0) continue;
                    float speed = i % 2 == 0 ? 8 : 5;
                    var velocity = normal * (i * 3.5f - 5) - along * speed;
                    if (meleeNorth) velocity.x += 4;
                    var p = origin + velocity * a + Vector2.down * (6 * a * a);
                    int opacity = R(255 * (1 - a * a));
                    int color = i % 2 == 1 && flesh ? 0x650f21 : accent;
                    front.Dot(R(p.x), R(p.y), color, opacity);
                    if (i == 2 || i == 4)
                        front.Dot(R(p.x - along.x), R(p.y - along.y), color, opacity / 2);
                }
            }
        }
    }
}
