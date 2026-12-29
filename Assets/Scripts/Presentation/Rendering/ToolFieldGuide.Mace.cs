using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            private void MaceFrame(Vector2 target, MeleeWeaponVisual v, float u, MeleeImpact hit, int facing, bool landed)
            {
                var line = target - Feet - Vector2.up * 11;
                // Hits supply a world-space impulse. Misses and study frames
                // already have their target in the right-facing drawing plane.
                var direction = hit.Active ? new Vector2(hit.Direction.x * facing, hit.Direction.y) : line.normalized;
                float wind = Smooth(0, .245f, u);
                float drive = Mathf.InverseLerp(.245f, v.Contact, u);
                float release = landed ? hit.Pull : v.Contact + .115f;
                float bounce = Smooth(release, release + .145f, u);
                float reset = Smooth(release + .13f, .98f, u);
                meleePhase = u switch
                {
                    < .055f => 0, < .13f => 1, < .20f => 2, < .31f => 3, < .418f => 4,
                    _ when u < v.Contact + .045f => 5,
                    _ when bounce < .34f => 6,
                    _ when bounce < .94f => 7,
                    _ when reset < .48f => 8,
                    _ when reset < .94f => 9,
                    _ => 0
                };
                strike = drive > .38f && bounce < 1;

                // Swing up from behind the hip. From the back, swing in
                // around the right shoulder and keep the other fist wide.
                float bearing = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                bool rising = line.y > 10;
                bool down = v.AimsHigh(direction);
                float aim = meleeNorth ? 109 : bearing + (down ? -10 : rising ? 8 : 19);
                var axis = Rotate(Vector2.right, aim);

                // Plant for the furthest point of compression. Reserve a
                // little bend for rounding the stance and the struck row.
                var press = direction * 2 + Vector2.up * Mathf.Abs(direction.x);
                var span = target - Feet + press - axis * v.Length - Socket(v.Motion, 6, false);
                var step = span - Vector2.ClampMagnitude(span, 7.55f);
                float plant = Smooth(.12f, .41f, u) * (1 - Smooth(.71f, .935f, u));
                actorX = R(Feet.x + step.x * plant);
                actorY = R(Feet.y + step.y * plant);
                var pivot = new Vector2(actorX, actorY);
                shoulder = pivot + Socket(v.Motion, meleePhase, false);
                farShoulder = pivot + Socket(v.Motion, meleePhase, true);

                var ready = meleeNorth ? new Vector2(7, 11) : new Vector2(1, 10);
                var load = meleeNorth ? new Vector2(10, 9) : new Vector2(-7, 8);
                float rest = meleeNorth ? 44 : -137;
                float cocked = meleeNorth ? -28 : down ? -198 : rising ? -155 : -174;
                float angle = Mathf.Lerp(rest, cocked, wind);
                float turn = down ? drive * drive * drive : drive * (.28f + .72f * drive);
                angle = Mathf.Lerp(angle, aim, turn);
                var wrist = pivot + Vector2.Lerp(ready, load, wind);
                var entry = target + new Vector2(hit.Shift.x * facing, hit.Shift.y);
                if (!landed)
                {
                    // Carry the weight past the empty line without braking.
                    entry = target - direction * 5;
                    angle += 52 * Mathf.InverseLerp(v.Contact, release, u);
                }
                wrist = Vector2.Lerp(wrist, entry - axis * v.Length, drive * drive);
                // Lift the hand to clear the ground at the bottom of the
                // arc, then leave the final approach for the contact frame.
                var arc = meleeNorth ? new Vector2(3, 3) : down ? Vector2.left : new Vector2(-1, 6);
                wrist += arc * Mathf.Sin(drive * Mathf.PI);
                var reserve = down ? Vector2.right * 4 : direction * 2.5f;
                wrist -= reserve * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.7f, 1, drive));

                // Reverse the steel first. The arm catches the weight on the
                // way down and the pack settles a beat after the shoulder.
                var check = pivot + (meleeNorth ? new Vector2(10, 14)
                    : rising ? new Vector2(4, 13) : new Vector2(0, 9));
                float catchAngle = meleeNorth ? 26 : rising ? -4 : down ? -154 : -54;
                angle = Mathf.Lerp(angle, catchAngle, bounce);
                angle = Mathf.Lerp(angle, rest, reset);
                wrist = Vector2.Lerp(wrist, check, bounce);
                wrist = Vector2.Lerp(wrist, pivot + ready, reset);
                if (!meleeNorth) wrist.y += 3 * Mathf.Sin(reset * Mathf.PI);
                meleeHand = ReachGrip(wrist, shoulder, farShoulder, Vector2.zero);
                meleeEdge = meleeHand + Rotate(Vector2.right * v.Length, angle);
                float counter = Smooth(.20f, .445f, u) * (1 - Smooth(.58f, .88f, u));
                float guard = wind * (1 - reset);
                farHand = farShoulder + (meleeNorth
                    ? new Vector2(-3 - 2 * counter, 1 + guard - 4 * counter)
                    : new Vector2(3 + guard, 1 + guard + (rising ? -6 : 1) * counter));
                if (!landed && hit.Active)
                {
                    // Only the free hand connected on this turn.
                    float punch = Smooth(.36f, v.Contact, u) * (1 - Smooth(hit.Stop, hit.Clear, u));
                    var fist = farShoulder + Vector2.ClampMagnitude(target - farShoulder, ArmReach);
                    farHand = Vector2.Lerp(farHand, fist, punch);
                }
                meleeElbow = ElbowAt(shoulder, meleeHand, true, fixedBend: true);
                farElbow = ElbowAt(farShoulder, farHand, false, fixedBend: true);

                if (landed) MaceImpactWave(target, direction, hit.Elapsed - hit.Contact);
                DrawSleeve(back, farShoulder, farElbow, farHand, false);
                Gauntlet(back, farHand, 48, false, false);
                DrawSleeve(front, shoulder, meleeElbow, meleeHand, true);
                PaintMeleeWeapon(v, meleeHand, angle, v.Length, 3.5f, u);
                Gauntlet(front, meleeHand, angle, true, false);
                if (landed && u >= hit.Contact)
                    MeleeDebris(v, target, bearing, u, hit.Material == ThrustMaterial.Metal);
            }

            private void MaceImpactWave(Vector2 target, Vector2 direction, float sinceContact)
            {
                // Leave a thin arc at first contact as the flanges press forward.
                float age = sinceContact / .18f;
                if (age < 0 || age >= 1) return;
                int radius = R(3 + 7 * age * (1.7f - .7f * age));
                int opacity = R(160 * (1 - age));
                for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                {
                    if (Mathf.Abs(x * x + y * y - radius * radius) > radius) continue;
                    float ahead = (x * direction.x + y * direction.y) / radius;
                    if (ahead < -.3f) continue;
                    front.Dot(R(target.x) + x, R(target.y) + y, White, opacity);
                }
            }
        }
    }
}
