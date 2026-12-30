using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal enum StructureHit : byte { None, Chip, Break, Snag, Tear }

    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            private bool strikingStructure, strikingCloth;

            // The selvedge catches first. Short highlights turn with the
            // unraveling ends as the loose warp falls away from the hand.
            private void ThreadEnds(int x, int y, float t, bool tear)
            {
                if (t < 0 || t >= .94f) return;
                int floor = y < 44 ? 21 : y > 67 ? 69 : 45;
                // A surviving side panel strains between two points on
                // its hem. When it parts, the strip curls over and falls.
                // Stay inside the former panel and clear of the hand.
                if (x > 80 && floor == 45)
                {
                    float f = Mathf.Min(1, t * 1.22f);
                    int a = R(255 * (1 - Smooth(.5f, 1f, f)));
                    int bow = R(4 * (1 - f) * (1 - f));
                    int head = x + 2 + (tear ? R(6 * f) : 0);
                    int mid = head + bow;
                    int pivot = y - (tear ? R(7 * f * f) : 0);
                    int upper = tear ? pivot + 6 - R(5 * f) : y + 6;
                    int lower = tear ? pivot - 4 + R(3 * f) : y - 5;
                    for (int u = -1; u <= 2; u++)
                    {
                        int ink = u == 1 ? 0x656c9d : u == 0 ? 0x464776 : 0x241c36;
                        front.Line(head + u, upper, mid + u, pivot, ink, 1, a);
                        front.Line(mid + u, pivot, head + u + 1, lower, ink, 1, a);
                    }
                    front.Line(head, upper, mid, pivot + 1, 0xb37359, 1, a);
                    front.Dot(mid, pivot + 1, 0xf3ce89, a);
                    front.Line(mid - 1, pivot, mid + 1, pivot - 1, 0x9a3e47, 1, a);
                }
                for (int i = 0; i < (tear ? 3 : 2); i++)
                {
                    float f = (1.08f + i * .13f) * t;
                    if (f >= 1) continue;
                    int alpha = R(255 * (1 - Smooth(.54f, 1, f)));
                    int dir = i == 0 ? -1 : 1;
                    float reach = 1 - (1 - f) * (1 - f);
                    int px = x + dir * (2 + R((i == 1 ? 4 : 7) * reach));
                    int py = y + R((floor - y) * f * f + (i == 1 ? 0 : 16) * f * (1 - f));
                    int bend = R(2 - 5 * f);
                    front.Line(px, py, px + dir, py + bend, 0x252038, 1, alpha);
                    front.Line(px + dir, py + bend, px + dir * 3, py + bend - 1,
                        i == 1 ? 0x693736 : 0x3b3254, 1, alpha);
                    front.Dot(px + dir, py + bend + 1, i == 1 ? 0xf4bb78 : 0x878ac0, alpha);
                }
            }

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
