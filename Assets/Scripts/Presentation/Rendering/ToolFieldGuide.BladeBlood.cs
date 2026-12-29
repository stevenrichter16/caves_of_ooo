using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            // The wound rides the struck row. Detached drops get a fixed
            // launch point so they cannot bob with the defender's recoil.
            void KnifeBlood(MeleeImpact hit, Vector2 target, Vector2 entry, int side)
            {
                float u = hit.Progress;
                if (u <= hit.Contact || u >= .95f) return;
                float pressure = Smooth(hit.Contact, hit.Stop, u);
                var forward = new Vector2(hit.Direction.x * side, hit.Direction.y);
                int alpha = R(255 * pressure * (1 - Smooth(hit.Guard, .95f, u)));
                // A narrow bead grows under the guard as the point seats.
                int x = R(entry.x), y = R(entry.y);
                int length = 1 + R(pressure + 2 * Smooth(hit.Stop, hit.Clear, u));
                front.Line(x, y, x, y - length, BloodShade(hit.Stain), 1, alpha);
                front.Line(x, y, x, y - length + 1, hit.Stain, 1, alpha);
                front.Dot(x, y - length + 1, BloodLight(hit.Stain), alpha);
                if (u < hit.Pull) return;

                // Bridge only the first few pixels of daylight. The thread
                // sags, breaks, then leaves the stained point free to rise.
                var gap = meleeEdge - entry;
                if (u < hit.Clear + .046f && gap.sqrMagnitude < 7 * 7 && Vector2.Dot(gap, meleeEdge - meleeHand) < 0)
                {
                    var sag = (entry + meleeEdge) * .5f + Vector2.down * 1.5f;
                    front.Line(x, y, R(sag.x), R(sag.y), hit.Stain);
                    front.Line(R(sag.x), R(sag.y), R(meleeEdge.x), R(meleeEdge.y), hit.Stain);
                }
                float t = (hit.Elapsed - hit.Clear + .035f) / .245f;
                // On vertical thrusts the hand exits beside the hood.
                var draw = Mathf.Abs(forward.x) < .1f ? Vector2.right : new Vector2(-1, -.42f * forward.y);
                BloodDrop(target, draw * 9 + Vector2.up * 2, t, hit.Stain);
                BloodDrop(target, draw * 6 + Vector2.up * 6, t - .12f, hit.Stain);
                BloodDrop(target, draw * 2, t - .22f, hit.Stain);
            }

            void SwordBlood(MeleeImpact hit, Vector2 target, Vector2 entry, Vector2 across, Vector2 forward, int side)
            {
                float u = hit.Progress;
                if (u >= .95f) return;
                // A short split along the bevel, bounded by the silhouette.
                var cut = (across + .65f * forward).normalized;
                float press = Smooth(hit.Contact, hit.Stop, u);
                int alpha = R(255 * press * (1 - Smooth(hit.Guard, .95f, u)));
                int extent = R(3 * press + 2 * Smooth(hit.Push, hit.Clear, u));
                for (int i = -1; i <= extent; i++)
                {
                    int dx = R(i * cut.x), dy = R(i * cut.y);
                    if (contactSurface != null && !contactSurface.Covers(dx * side, dy)) continue;
                    int x = R(entry.x) + dx, y = R(entry.y) + dy;
                    int color = i == extent ? BloodShade(hit.Stain) : i == 1 ? BloodLight(hit.Stain) : hit.Stain;
                    front.Dot(x, y, color, alpha);
                }

                // In profile carry the spray past the ribs. On other rows
                // follow the blade sideways, clear of the damage number.
                float t = (hit.Elapsed - hit.Contact) / .32f;
                float cast = Mathf.Abs(forward.y) < .5f ? 1 : Mathf.Sign(across.x);
                float lift = 4 + 3 * forward.y + 4 * across.y;
                BloodDrop(target, new Vector2(cast * 20, lift + 8), t, hit.Stain);
                BloodDrop(target, new Vector2(cast * 15, lift), t - .07f, hit.Stain);
                BloodDrop(target, new Vector2(cast * 17, lift + 4), t - .17f, hit.Stain);
                BloodDrop(target, new Vector2(cast * 9, lift - 2), t - .30f, hit.Stain);
            }

            // Two values from the receiver's palette, including non-red blood.
            static int BloodShade(int stain) => (stain & 0xfefefe) >> 1;
            static int BloodLight(int stain) => stain + BloodShade(stain);

            void BloodDrop(Vector2 origin, Vector2 velocity, float t, int stain)
            {
                if (t <= 0 || t >= 1) return;
                // Cast off quickly, then lose horizontal speed as gravity
                // takes over. Stretch the tail along the flight tangent.
                var drag = Vector2.right * (.65f * velocity.x);
                var point = origin + velocity * t + drag * (t * (1 - t)) + Vector2.down * (12 * t * t);
                var tangent = velocity + drag * (1 - 2 * t) + Vector2.down * (24 * t);
                var tail = point - tangent * Mathf.Min(t, .16f * (1 - t));
                int alpha = R(255 * (1 - Smooth(.61f, 1, t)));
                int x = R(point.x), y = R(point.y);
                front.Line(R(tail.x), R(tail.y), x, y, stain, 1, alpha);
                front.Dot(x, y - 1, BloodShade(stain), alpha);
                front.Dot(x, y, BloodLight(stain), alpha);
            }
        }
    }
}
