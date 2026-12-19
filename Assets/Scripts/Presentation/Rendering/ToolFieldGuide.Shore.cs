using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal bool drinking;

            // Keep the tail on the actual creel until the fingers meet it. The
            // terrain then shows the remaining stock and only the catch moves.
            void TakeFish(Vector2 rim, Vector2 carry, float reach)
            {
                var tail = rim + new Vector2(0, 5);
                if (t < FixtureContact)
                {
                    Grip(Vector2.Lerp(carry, tail, reach));
                    return;
                }

                float lift = S(FixtureContact, 3.12f);
                float tuck = S(2.92f, 4.44f);
                var palm = Vector2.Lerp(tail + Vector2.up * (5 * lift), carry, tuck);
                // Draw the fish tail-first, with its nose still inside the
                // basket. Roll it into the palm only once it clears the lip.
                float turn = S(2.62f, 3.54f);
                var axis = Rotate(Vector2.down, 90 * turn);
                var fin = new Vector2(-axis.y, axis.x);
                var nose = palm + axis * (4 + 3*lift);
                var fork = palm - axis * 2 + fin * Wave(1, 14);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var tip = fork - axis * 2 + fin * (2 * sign);
                    Stroke(palm, tip, Ink, 3);
                    Stroke(palm, tip, Gold);
                }
                Stroke(fork, nose, Ink, 4);
                Stroke(palm + axis * 2, nose - axis, Ink, 6);
                Stroke(fork, nose, Water, 2);
                Stroke(palm + axis * 2, nose - axis, Silver, 4);
                Stroke(palm + axis * 2 + fin, nose - axis + fin, White);
                var eye = nose - axis;
                front.Dot(R(eye.x), R(eye.y), Ink);
                Grip(palm - fin * 2);
                for (int i = 0; i < 3; i++)
                {
                    float fall = (t - FixtureContact - .21f * i) * 1.7f;
                    if (fall < 0 || fall >= 1) continue;
                    front.Box(R(rim.x) - 3 + 3*i, R(rim.y + 4 - 11*fall*fall), 1, 2, Foam, R(230*(1-fall)));
                }
            }

            void DrinkGourd()
            {
                // Tilt about the lips, following the head as the body rocks back.
                float raise = S(.93f, 1.95f) * S(4.33f, 3.18f);
                float tip = S(1.79f, 2.48f) * S(3.51f, 2.9f);
                Reach(Feet, 0);
                lean = 8 * tip;
                shoulder = Feet + Rotate(new Vector2(2,12), lean);
                var lips = Feet + Rotate(new Vector2(4,14), lean);
                var mouth = Vector2.Lerp(Feet + new Vector2(8,10), lips, raise);
                var neck = Rotate(Vector2.up, 12 + 55*raise + 48*tip);
                Gourd(mouth, neck, 1 - S(2.1f, 3.06f));
            }

            // The mouth is the pivot at both pool and lips. The same hand
            // follows the rigid vessel as it turns upright after the dip.
            void Gourd(Vector2 mouth, Vector2 neck, float level)
            {
                bool cup = tool == Tool.RaingourdCup;
                bool sun = tool == Tool.SunbladderShell;
                var across = new Vector2(neck.y, -neck.x);
                var body = mouth - neck * (cup ? 2.5f : 5);
                int x = R(body.x), y = R(body.y);
                if (cup)
                {
                    front.Oval(x, y, 5, 4, Ink);
                    front.Oval(x, y, 4, 3, Tan);
                    var a = mouth - across * 5;
                    var b = mouth + across * 5;
                    Stroke(a, b, Ink, 4);
                    Stroke(a, b, Gold, 2);
                    Stroke(a + across, b - across, level > .4f ? Water : Umber);
                }
                else
                {
                    front.Oval(x, y, 5, 5, Ink);
                    front.Oval(x, y, 4, 4, sun ? Fire : Green);
                    Stroke(body, mouth, Ink, 5);
                    Stroke(body, mouth, sun ? Gold : Leaf, 3);
                    Stroke(mouth - across * 2, mouth + across * 2, Ink, 2);
                    Stroke(mouth - across, mouth + across, level > .4f ? Water : Straw);
                    front.Line(x + 2, y + 2, x + 3, y, GoldLight);
                }
                Grip(body + new Vector2(-3, -1));
            }
        }
    }
}
