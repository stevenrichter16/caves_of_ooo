using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal enum StoneBlow : byte { None, Chip, Break }

    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            private bool strikingStone;

            // Local to the held-weapon sheet. Two small dull clay flakes
            // and the fleck of light between them fall back down the face.
            // Only a real collapse frees the second splintered lip.
            private void Spall(int x, int y, float t, bool collapse)
            {
                if (t < 0 || t >= .94f) return;
                int floor = y < 44 ? 21 : y > 67 ? 69 : 45;
                int count = collapse ? 6 : 3;
                for (int i = 0; i < count; i++)
                {
                    float f = t * (1.11f + (i % 3) * .14f);
                    if (f >= 1) continue;
                    int rise = i switch { 0 => 7, 1 => 4, 2 => 2, 3 => 5, 4 => 9, _ => 3 };
                    int drift = i switch { 0 => 4, 1 => -3, 2 => 6, 3 => -6, 4 => 1, _ => 8 };
                    int px = x + R(drift * (.23f + .77f * f));
                    int py = y + R(4 * rise * f * (1 - f) + (floor - y) * f * f);
                    int alpha = R(255 * (1 - Smooth(.68f, 1, f)));
                    front.Dot(px, py, 0x592b37, alpha);
                    front.Dot(px, py + 1, i == 1 ? 0xd5844d : 0xffe6ac, alpha);
                    if (i % 3 == 0)
                    {
                        front.Dot(px + 1, py, 0x733b37, alpha);
                        front.Dot(px + 1, py + 1, 0xe49659, alpha);
                    }
                }
            }
        }
    }
}
