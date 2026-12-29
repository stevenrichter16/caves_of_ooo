using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Each key gives the independent angles of legs, ribcage and head.
        // Travel and lift are displacements of the feet on a 20px figure.
        readonly struct Key
        {
            public readonly float At, Legs, Ribs, Head, Length, Travel, Lift, Tear;

            public Key(float at, float legs, float ribs, float head,
                float length = 1, float travel = 0, float lift = 0, float tear = 0)
            {
                At = at; Legs = legs; Ribs = ribs; Head = head;
                Length = length; Travel = travel; Lift = lift; Tear = tear;
            }

            public static Key Between(Key a, Key b, float t, bool dropping = false)
            {
                float u = Mathf.InverseLerp(a.At, b.At, t);
                u = dropping ? u * u : u * u * (3 - 2 * u);
                float Mix(float x, float y) => x + (y - x) * u;
                return new Key(t, Mix(a.Legs, b.Legs), Mix(a.Ribs, b.Ribs), Mix(a.Head, b.Head),
                    Mix(a.Length, b.Length), Mix(a.Travel, b.Travel), Mix(a.Lift, b.Lift), Mix(a.Tear, b.Tear));
            }
        }

        // The first performance uses the original planted-foot fall. The
        // other two have authored recoil, loss of balance and landing keys.
        void Physical(float t)
        {
            if (Variant == 0) { PlantedFall(t); return; }
            bool second = Variant == 1;
            Key hit, give, land;
            switch (Style)
            {
                case DeathStyle.Stab:
                    if (second) // A gasp, then a rigid backward fall.
                    {
                        hit = new(.11f, -7, 28, 57, 1.06f, 0, 1);
                        give = new(.34f, 15, 42, 17, .91f, -2);
                        land = new(.49f, 83, 102, 87, .87f, -8);
                    }
                    else // Buckle sharply around the wound, try to rise once.
                    {
                        hit = new(.10f, 27, -58, -84, .74f);
                        give = new(.30f, 60, -26, -50, .66f, -1);
                        land = new(.44f, 122, -69, -111, .75f, 2);
                    }
                    break;
                case DeathStyle.Impale:
                    if (second) // Tugs the ribs back towards the point.
                    {
                        hit = new(.10f, 18, -39, -54, .95f, -2, 2);
                        give = new(.23f, 7, -56, -36, .92f, 1);
                        land = new(.38f, -63, -102, -99, .88f, 8);
                    }
                    else // Thrown clear, heels leave the floor first.
                    {
                        hit = new(.14f, -39, 46, 87, 1, 6, 5);
                        give = new(.24f, 6, 80, 119, .9f, 3, 3);
                        land = new(.37f, 51, 115, 111, .86f, -4);
                    }
                    break;
                case DeathStyle.Slash:
                    if (second) // Ribs shear across the hips before the knees fold.
                    {
                        hit = new(.08f, -14, 15, -15, 1, 0, 0, 4);
                        give = new(.27f, -32, 48, 71, .91f, 2, 0, 6);
                        land = new(.46f, -97, 83, 106, .89f, -4, 0, 4);
                    }
                    else // A brief upright pause, then the head goes first.
                    {
                        hit = new(.07f, -8, 12, 41, 1, 0, 1);
                        give = new(.36f, -19, -32, -64, .95f, 3);
                        land = new(.50f, -107, -73, -88, .84f, 8);
                    }
                    break;
                case DeathStyle.Chop:
                    if (second) // Drop to the heels and fold the crown under.
                    {
                        hit = new(.075f, 19, -34, -69, .55f);
                        give = new(.15f, 64, -66, -95, .56f, -1);
                        land = new(.26f, 93, -86, -135, .7f, 1);
                    }
                    else // A sideways wrench opens the far shoulder.
                    {
                        hit = new(.06f, -16, 43, 79, .79f, 1, 1);
                        give = new(.17f, 22, 52, 94, .83f, 1);
                        land = new(.30f, 76, 106, 109, .78f, -6);
                    }
                    break;
                case DeathStyle.Blow:
                    if (second) // Back arches around the blow, neck hits first.
                    {
                        hit = new(.09f, -12, 52, 106, 1, 4, 3);
                        give = new(.16f, 32, 78, 140, .95f, 0, 4);
                        land = new(.28f, 59, 93, 128, .9f, -5);
                    }
                    else // Whiplash, the feet skid out past the head.
                    {
                        hit = new(.085f, 28, 8, 64, .8f, 2);
                        give = new(.22f, -12, -36, -4, .83f, 5);
                        land = new(.36f, -76, -93, -110, .91f, 10);
                    }
                    break;
                case DeathStyle.Crush:
                    if (second) // The head sinks between the shoulders.
                    {
                        hit = new(.066f, -22, 8, 41, .43f);
                        give = new(.14f, -58, 66, 127, .47f, 1);
                        land = new(.21f, -86, 76, 133, .62f, -2);
                    }
                    else // Heels kick up after the first impact.
                    {
                        hit = new(.08f, 30, -47, -73, .58f);
                        give = new(.18f, -18, -90, -126, .85f, 3, 3);
                        land = new(.29f, -103, -81, -92, .78f, 8);
                    }
                    break;
                default: // Stagger
                    if (second) // Two failed attempts to keep the knees under the body.
                    {
                        hit = new(.12f, 12, -28, -48, .8f);
                        give = new(.38f, -32, 12, -22, .67f, 1);
                        land = new(.59f, -54, -119, -81, .87f, 7);
                    }
                    else // A stiff, chin-up knockout, followed by a loose neck.
                    {
                        hit = new(.09f, 7, 16, 59, 1, 0, 1);
                        give = new(.26f, 25, 41, 72, 1, -2);
                        land = new(.43f, 96, 91, 64, .95f, -9);
                    }
                    break;
            }
            Key Pose(float time) => time < hit.At ? Key.Between(new Key(0, 0, 0, 0), hit, time) :
                time < give.At ? Key.Between(hit, give, time) : Key.Between(give, land, time, true);

            var at = BrokenFall(Pose(t), land.At, true);
            if (blood != 0)
            {
                bool blunt = Style is DeathStyle.Stagger or DeathStyle.Blow or DeathStyle.Crush;
                float start = blunt ? land.At : hit.At * .43f;
                // Sample the wound at ejection. Once airborne the drops must
                // follow their own arc even as the victim tumbles underneath.
                Wound(at, t, hit.At, t - land.At, blunt);
                Spray(BrokenFall(Pose(start), land.At, false), t - start, blunt);
                if ((Style is DeathStyle.Stab or DeathStyle.Impale) && t > start + .17f)
                    Spray(BrokenFall(Pose(start + .17f), land.At, false), t - start - .17f, false, true);
            }
            Dust(t - land.At, side);
        }

        void PlantedFall(float t)
        {
            float snap = Bell(0, .18f, t);
            float bow = Bell(.03f, .39f, t);
            float lean = 0, dip = 0, lift = 0, sway = 0, slip = 0;
            float start = .13f, end = .48f;
            int dir = side;
            switch (Style)
            {
                case DeathStyle.Stab:
                    dir = -side;
                    lean = -36 * bow;
                    dip = .28f * bow;
                    start = .22f; end = .55f;
                    break;
                case DeathStyle.Impale:
                    lean = 21 * bow;
                    sway = 4 * bow;
                    lift = 2 * snap;
                    start = .17f; end = .50f;
                    break;
                case DeathStyle.Slash:
                    slip = 3 * bow;
                    lean = 10 * snap - 13 * bow;
                    dip = .12f * bow;
                    start = .22f; end = .52f;
                    break;
                case DeathStyle.Chop:
                    dir = -side;
                    lean = -31 * snap;
                    dip = .36f * snap;
                    start = .04f; end = .29f;
                    break;
                case DeathStyle.Blow:
                    lift = 3 * snap; sway = 4 * snap; lean = 37 * snap;
                    start = .04f; end = .32f;
                    break;
                case DeathStyle.Crush:
                    dip = .55f * Bell(0, .29f, t); lean = -12 * snap;
                    start = .025f; end = .23f;
                    break;
                case DeathStyle.Stagger:
                    lean = 23 * snap - 18 * bow; sway = 3 * bow;
                    start = .26f; end = .57f;
                    break;
            }
            float phase = Mathf.InverseLerp(start, end, t);
            float bounce = Bell(end, end + .115f, t);
            Fall(phase - .06f * bounce, lean * side, lift, dip, sway * side, dir, slip * side);
            if (blood != 0 && Style is DeathStyle.Stab or DeathStyle.Impale or DeathStyle.Slash or DeathStyle.Chop)
            {
                bool cut = Style is DeathStyle.Slash or DeathStyle.Chop;
                float h = cut ? shoulder : hip + 1;
                for (int i = 0; i < (cut ? 11 : 6); ++i)
                {
                    float age = t - i * .009f;
                    if (age < 0) continue;
                    float v = Noise(i + 2);
                    float x = (cut ? side : -side) * (2 + (9 + 32 * v) * age);
                    float y = h + (v * 25 - 5) * age - 96 * age * age;
                    if (y >= 0) Dot(x, y, i % 3 == 0 ? 0x591523 : blood);
                }
            }
            Dust(t - end, dir);
        }


        static Vector2 Axis(float angle)
        {
            float a = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        Vector2 BrokenFall(Key key, float land, bool draw)
        {
            float t = key.At, age = t - land;
            float impact = Ease(land - .092f, land, t);
            float bounce = Bell(0, .128f, age);
            float twitch = Bell(.15f, .24f, age);
            float scale = Mathf.Clamp(height / 20f, .55f, 1.4f);
            float kick = Style is DeathStyle.Blow or DeathStyle.Impale ? 2.4f :
                Style == DeathStyle.Crush ? .45f : 1.2f;
            float legs = side * (key.Legs - 11 * Mathf.Sign(key.Legs) * bounce);
            float ribs = side * key.Ribs;
            float head = side * (key.Head - Mathf.Sign(key.Head) * (13 * bounce + 7 * twitch));
            float length = key.Length;
            float thick = 1 - (Style == DeathStyle.Crush ? .49f : .36f) * impact;
            float gap = key.Tear * scale;
            var baseHip = Axis(legs) * (hip * length);
            var topHip = baseHip + Vector2.right * (side * gap);
            var neck = topHip + Axis(ribs) * ((shoulder - hip) * length);
            var crown = neck + Axis(head) * ((height - shoulder) * length);
            // Pin the lowest joint to the floor. A folded neck can reach the
            // ground before the hips, and the feet then swing over the body.
            float low = Mathf.Min(0, Mathf.Min(baseHip.y, Mathf.Min(neck.y, crown.y)));
            float floor = Mathf.Min(3, radius * .42f) * impact;
            var sole = new Vector2(side * key.Travel * scale,
                floor - low + (key.Lift + kick * bounce) * scale);
            baseHip += sole;
            topHip += sole;
            neck += sole;
            if (draw)
            {
                Segment(0, (int)hip + 1, sole, legs, length, thick, .38f * impact);
                Segment((int)hip, (int)shoulder + 1, topHip, ribs, length, thick, .25f * impact);
                Segment((int)shoulder, height, neck, head, length, thick, .19f * impact);
                if (blood != 0 && gap > .5f) TornWaist(baseHip, topHip, t);
            }
            return Style switch
            {
                DeathStyle.Stab => Vector2.Lerp(topHip, neck, .29f),
                DeathStyle.Impale => Vector2.Lerp(topHip, neck, .55f),
                DeathStyle.Slash => gap > .5f ? topHip : neck,
                DeathStyle.Chop => neck,
                _ => neck + Axis(head) * ((height - shoulder) * length * .47f)
            };
        }

        // Two thin strands stretch between the halves of the cut. They stay
        // part of the victim's image and never create a second pickup.
        void TornWaist(Vector2 lower, Vector2 upper, float t)
        {
            int width = Mathf.Max(1, R(Vector2.Distance(lower, upper)));
            for (int i = 0; i <= width; ++i)
            {
                float u = i / (float)width;
                var at = Vector2.Lerp(lower, upper, u);
                float drop = 4 * u * (1 - u) * (1 + 2 * Ease(.08f, .32f, t));
                Dot(at.x, at.y - drop, blood);
                Dot(at.x, at.y - drop - 1, (blood & 0xfefefe) >> 1);
                if (i < width / 2 || t < .2f || i > width - 2)
                    Put(R(at.x), R(at.y + 1 - drop * .3f), Tone(Ink(blood), 0xffdb97, .46f));
            }
        }

        int BleedDirection => (Style == DeathStyle.Impale && Variant == 2 || Style == DeathStyle.Slash) ? side : -side;

        void Spray(Vector2 at, float elapsed, bool blunt, bool second = false)
        {
            if (elapsed < 0 || elapsed > .55f) return;
            float size = Mathf.Min(1, height / 14f) * (second ? .65f : 1);
            int dark = (blood & 0xfefefe) >> 1;
            int count = Style == DeathStyle.Stagger ? 4 : second ? 5 : blunt ? 12 : 16;
            int dir = BleedDirection;
            for (int i = 0; i < count; ++i)
            {
                float v = Noise(13 * i + (int)Style);
                float a = elapsed - i * .006f;
                if (a < 0) continue;
                int sign = blunt && (i & 1) != 0 ? -dir : dir;
                float x = at.x + sign * (1 + a * (14 + 27 * v)) * size;
                float y = at.y + a * (13 + (blunt ? 10 : 21) * Noise(i * 2 + 5)) * size - 155 * a * a;
                if (y < 0) continue;
                Dot(x, y, i % 4 == 0 ? dark : blood);
                if (i % 5 == 1 && a < .19f) Dot(x - sign, y - 1, dark);
            }
        }

        void Wound(Vector2 at, float t, float hit, float age, bool blunt)
        {
            if (t < .033f) return;
            int dark = (blood & 0xfefefe) >> 1;
            int dir = BleedDirection;
            float size = Mathf.Min(1, height / 14f);
            float open = Ease(.03f, hit + .04f, t);
            int width = R((Style == DeathStyle.Stagger ? 1 : blunt ? 2 : 3) * open * size);
            if (width > 0)
            {
                // A short oblique incision opens to a pale edge, then darkens.
                for (int i = -width; i <= width; ++i)
                {
                    int x = R(at.x) + i, y = R(at.y + i * (Variant == 1 ? .48f : -.46f) * side);
                    Dot(x, y - 1, dark);
                    Dot(x, y, Mathf.Abs(i) == width ? dark : blood);
                    if (i == 0 && age < .12f && Style != DeathStyle.Stagger)
                        Put(x, y + 1, Tone(Ink(blood), 0xffdf9d, .57f));
                }
            }
            if (age < 0) return;
            // A bead falls from the wound, then creeps out along the floor.
            int reach = R(size * Ease(0, .24f, age) * (blunt ? 4 : 6));
            for (int i = 0; i <= reach; ++i)
            {
                float x = at.x + dir * i;
                Dot(x, 0, dark);
                if (i < reach - 1) Dot(x, 1, blood);
            }
            if (reach > 2) Dot(at.x + dir * (reach + 2), 1, blood);
        }
    }
}
