using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            // These two pack actions have no workbench. Keep the boots planted
            // and let the off hand support the receiving glass or book.
            Vector2 InkStance(float bend, Vector2 support)
            {
                actorX = R(Feet.x);
                actorY = R(Feet.y);
                moving = strike = false;
                crouch = .21f * bend;
                lean = -5 * bend;
                shoulder = Feet + Rotate(new Vector2(2, 12 - 2 * crouch), lean);
                var socket = Feet + Rotate(new Vector2(2, 11 - 2 * crouch), lean);
                var palm = socket + Vector2.ClampMagnitude(support - socket, WorkingReach);
                SleeveAt(socket,WorkBend(socket,palm),palm,false);
                return palm;
            }

            // The neck rotates around the round belly. The meniscus stays
            // level while the glass rolls and the last ink travels to the lip.
            void InkGlass(Vector2 belly, Vector2 lip, float fill, int rim)
            {
                int x = R(belly.x), y = R(belly.y);
                var neck = (lip - belly).normalized;
                var side = new Vector2(neck.y, -neck.x);
                Stroke(belly, lip, Ink, 4);
                Stroke(belly, lip, rim, 2);
                front.Oval(x, y, 4, 4, Ink);
                front.Oval(x, y, 3, 3, rim);
                front.Oval(x, y, 2, 2, Deep);
                int level = R(5 * fill);
                for (int i = 0; i < level; i++)
                {
                    int w = i == 0 || i == 4 ? 1 : 2;
                    front.Box(x - w, y - 2 + i, w * 2 + 1, 1, i == level - 1 ? Purple : Plum);
                }
                front.Line(x + 2, y + 1, x + 1, y + 2, White);
                Stroke(lip - side, lip + side, Ink, 3);
                Stroke(lip - side, lip + side, rim);
            }

            void BottleInk()
            {
                float lift = S(.71f, 1.47f), stow = S(4.07f, 4.79f);
                float roll = S(1.08f, 1.69f) * S(3.52f, 3.02f);
                float show = Bump(3.25f, 3.97f, 4.72f);
                float work = lift * (1 - stow);
                var support = Feet + new Vector2(5 + 4.7f * work, 5 + work + 4 * show);
                var palm = InkStance(.55f * work + .35f * roll, support);
                var receiver = palm + new Vector2(3, .4f);
                var mouth = receiver + Vector2.up * 5;
                var wrist = shoulder + new Vector2(3 + lift, -5 + 11.5f * lift);
                wrist = Vector2.Lerp(wrist, shoulder + new Vector2(1, -5), S(3.22f, 3.95f));
                var bottle = wrist + new Vector2(2, 1);
                var lip = bottle + Rotate(Vector2.up, -112 * roll) * 5;
                InkGlass(receiver, mouth, S(1.84f, 3.15f), Silver);
                Fingers(palm,false);

                // The player inverts a gold-rimmed stock vial over the open
                // writing vial. Catch the leading drop before its level rises.
                if (t >= 1.64f && t < 3.15f)
                {
                    float head = S(1.64f, 1.84f), tail = S(2.94f, 3.15f);
                    var start = Vector2.Lerp(lip, mouth, tail);
                    var end = Vector2.Lerp(lip, mouth, head);
                    Stroke(start, end, Ink, 3);
                    Stroke(start, end, Plum, 2);
                    Stroke(start, end, Purple);
                    var bead = Vector2.Lerp(start, end, Mathf.Repeat(3 * t, 1));
                    front.Dot(R(bead.x), R(bead.y), White);
                }
                // Keep the sleeve at the belt after stowing the empty vial.
                RollShoulder(wrist);
                SleeveAt(shoulder,WorkBend(shoulder,wrist),wrist,true);
                if (t < 3.95f) InkGlass(bottle, lip, 1 - S(1.64f, 2.94f), Gold);
                Fingers(wrist,true);
                if (t >= 3.35f)
                {
                    front.Box(R(mouth.x) - 1, R(mouth.y) + 1, 3, 2, Wood);
                    front.Dot(R(mouth.x), R(mouth.y) + 2, Straw);
                }
                Shine(R(mouth.x) + 4, R(mouth.y) + 2, 3.67f, Purple);
            }

            void ReinkGrimoire()
            {
                float hold = S(.76f, 1.76f) * S(4.73f, 4.03f);
                float open = S(1.19f, 1.83f) * S(4.52f, 3.98f);
                float dip = Bump(.77f, 1.29f, 1.82f);
                var support = Feet + new Vector2(6 + 2.6f * hold, 4 + 1.6f * hold);
                var palm = InkStance(hold * .72f + .2f * dip, support);
                int x = R(palm.x + 2), y = R(palm.y + 3);
                var well = Feet + new Vector2(4, 4);
                var mouth = well + Vector2.up * 5;
                if (t < 1.8f) InkGlass(well, mouth, 1 - .2f * S(1.24f, 1.53f), Silver);

                // Open the leaves about the spine in the supporting palm.
                int half = R(3 + 4 * open);
                front.Box(x - half, y - 4, 2 * half + 1, 10, Ink);
                front.Box(x - half + 1, y - 3, 2 * half - 1, 8, Umber);
                front.Box(x - 1, y - 5, 2, 3, Red);
                if (open > .1f)
                {
                    front.Box(x - half + 1, y - 2, 2 * half - 1, 7, GoldLight);
                    front.Line(x, y - 2, x, y + 4, Tan);
                    for (int i = 0; i < 3; i++)
                        front.Line(x - half + 2, y + 3 - 2 * i, x - 2, y + 3 - 2 * i, Umber);
                }
                else
                {
                    front.Ring(x, y + 1, 2, 2, Gold);
                    front.Dot(x, y + 1, t < 2 ? Ink : Purple);
                }

                Fingers(palm + Vector2.left,false);

                // Lay each stroke under the actual nib. Lift the tip clear
                // on the return so it never leaves a diagonal ink trail.
                var nib = mouth + Vector2.up * (3 * (1 - dip));
                for (int row = 0; row < 3; row++)
                {
                    float start = 1.84f + row * .58f;
                    float write = S(start, start + .36f);
                    var line = new Vector2(x + 2, y + 3 - row * 2);
                    var end = line + Vector2.right * (write * (row == 2 ? 2 : 3));
                    if (write > 0 && half >= 6) Stroke(line, end, Plum);
                    float move = S(row == 0 ? 1.31f : start - .22f, start);
                    nib = Vector2.Lerp(nib, end, move);
                    nib.y += 5 * move * (1 - move);
                }
                float lift = S(3.36f, 3.8f);
                nib = Vector2.Lerp(nib, Feet + new Vector2(11, 12), lift);
                float draw = S(1.31f, 1.86f);
                var axis = Rotate(Vector2.right, Mathf.Lerp(-120, -44, draw) - 12 * S(2.18f, 3) - 9 * lift);
                var wrist = shoulder + Vector2.ClampMagnitude(nib - axis * 6.5f - shoulder, WorkingReach);
                float stow = S(3.84f,4.59f);
                wrist = Vector2.Lerp(wrist,shoulder+new Vector2(2,-5),stow);
                RollShoulder(wrist);
                var elbow = WorkBend(shoulder,wrist);
                SleeveAt(shoulder,elbow,wrist,true);
                // Expose the near sleeve over the left page. The nib and
                // feather cross that sleeve, and the supporting hand stays below.
                for (int i=0; i<6; i++)
                {
                    var p = Vector2.Lerp(elbow,wrist,i/5f);
                    front.Erase(R(p.x),R(p.y));
                    front.Erase(R(p.x),R(p.y)+1);
                }
                if (t < 4.34f)
                {
                    // Flex the feather up over the hand as the nib bears down.
                    var root = wrist - axis * 2;
                    var tail = root - Rotate(axis, -23 * draw) * 6;
                    nib = Vector2.Lerp(nib,wrist+axis*6,stow);
                    Stroke(root, nib, Ink, 3);
                    Stroke(root, nib, Tan);
                    Stroke(root, tail, Ink, 3);
                    Stroke(Vector2.Lerp(root, tail, .3f), Vector2.Lerp(root, tail, .8f), Silver, 3);
                    Stroke(root, tail, White);
                    front.Dot(R(nib.x), R(nib.y), Plum);
                }
                Fingers(wrist,true);
                float charge = Bump(3.32f, 3.71f, 4.09f);
                front.Glow(x + 4, y + 1, 8, Purple, R(170 * charge));
                Shine(x + 5, y + 2, 3.42f, Purple);
            }
        }
    }
}
