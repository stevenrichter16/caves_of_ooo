using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // One scratch surface per renderer. Neither the shared atlas nor other
    // instances of the same creature are altered. Padding leaves room for
    // the head and shoulders to pass the original tile edge.
    internal sealed class MeleeTargetBody : System.IDisposable
    {
        private const int Width = 16, Height = 24, Side = 32;
        private readonly Color32[] source = new Color32[Width * Height];
        private readonly Color32[] pose = new Color32[Side * Side];
        private readonly BodySample sample = new();
        private readonly Texture2D texture;
        private Sprite original;
        private int foot, crown;
        internal int SoleRows => (5 * (crown - foot) + 20) / 21;
        private Vector2 approach;
        public Vector2 Entry { get; private set; }
        public readonly Tile Tile;
        public readonly Sprite Frame;
        private bool flipped, headStrike;

        internal Color32 Pixel(int x, int y) => source[y * Width + x];
        internal bool Removed(LimbRegion loss, int x, int y)
            => LimbSilhouette.Removed(loss, x, y, foot, crown);

        internal bool ReadSilhouette(Sprite sprite)
        {
            if (!sprite || !sprite.texture) return false;
            if (original == sprite) return true;
            original = null;
            if (!ReadFrame(sprite)) return false;
            original = sprite;
            return true;
        }

        public MeleeTargetBody(bool tile = true)
        {
            texture = new Texture2D(Side, Side, TextureFormat.RGBA32, false)
            {
                name = "Melee contact", hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            Frame = Sprite.Create(texture, new Rect(0, 0, Side, Side),
                new Vector2(.5f, tile ? .5f : .125f), 16, 0, SpriteMeshType.FullRect);
            Frame.hideFlags = HideFlags.HideAndDontSave;
            if (tile)
            {
                Tile = ScriptableObject.CreateInstance<Tile>();
                Tile.hideFlags = HideFlags.HideAndDontSave;
                Tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
                Tile.sprite = Frame;
            }
        }

        public void Dispose()
        {
            sample.Dispose();
            if (Application.isPlaying)
            {
                Object.Destroy(Frame);
                if (Tile) Object.Destroy(Tile);
                Object.Destroy(texture);
            }
            else
            {
                Object.DestroyImmediate(Frame);
                if (Tile) Object.DestroyImmediate(Tile);
                Object.DestroyImmediate(texture);
            }
        }

        // Contact poses have a fixed 16x24 canvas. The same logical size
        // can come from a packed or higher-density sheet.
        private bool ReadFrame(Sprite sprite)
        {
            if (!sample.Read(sprite) || sample.Width != Width ||
                sample.Height != 16 && sample.Height != Height) return false;
            int start = (Height - sample.Height) / 2;
            System.Array.Clear(source, 0, source.Length);
            for (int y = 0; y < sample.Height; ++y)
            for (int x = 0; x < Width; ++x)
                source[(start + y) * Width + x] = sample.Pixel(x, y);
            foot = start + sample.Foot;
            crown = start + sample.Crown;
            return crown - foot >= 6;
        }

        public bool Prepare(Sprite sprite, Vector2 direction, bool flip = false, bool overhead = false)
        {
            if (!sprite || !sprite.texture) return false;
            float scale = 16f / sprite.pixelsPerUnit;
            if (sprite.pivot * scale != new Vector2(8, Tile ? sprite.rect.height * scale * .5f : 0) ||
                !Tile && sprite.rect.height * scale != Height) return false;
            if (original == sprite && approach == direction && flipped == flip && headStrike == overhead) return true;
            flipped = flip;
            if (original != sprite)
            {
                original = null;
                if (!ReadFrame(sprite)) return false;
            }

            // Strike the facing edge of the ribs. For a northward impact,
            // aim beside the hood on the attacker's knife-hand side.
            bool vertical = Mathf.Abs(direction.x) < .01f;
            int xAim = vertical ? 2 : direction.x > 0 ? -4 : 4;
            int yAim = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(foot, crown, vertical ? .35f : .45f)), 8, 13);
            // Start at the highest substantial row, skipping lone plume,
            // antler and outline pixels. Keep the strike on the facing side.
            if (overhead)
            {
                int top = crown;
                for (; top > foot + 4; top--)
                {
                    int solid = 0;
                    for (int x = 2; x < 14; x++)
                        if (source[top * Width + x].a >= 160) solid++;
                    if (solid >= 4) break;
                }
                xAim = vertical ? 3 : direction.x > 0 ? -3 : 3;
                yAim = top - (vertical ? 4 : 1);
            }
            int score = int.MaxValue;
            for (int y = overhead ? foot + 3 : 8; y <= (overhead ? crown : 13); y++)
            for (int x = -5; x <= 5; x++)
            {
                if (source[y * Width + (flipped ? 7 - x : 8 + x)].a < 160) continue;
                int cost = Mathf.Abs(x - xAim) * (vertical ? 2 : 1) + Mathf.Abs(y - yAim) * 3;
                if (cost >= score) continue;
                score = cost;
                Entry = new Vector2(x, y);
            }
            if (score == int.MaxValue) { original = null; return false; }
            original = sprite;
            headStrike = overhead;
            approach = direction;
            return true;
        }

        public bool Covers(int dx, int dy)
        {
            int x = (int)Entry.x + dx;
            int y = (int)Entry.y + dy;
            return x >= -8 && x < 8 && (uint)y < Height &&
                source[y * Width + (flipped ? 7 - x : 8 + x)].a >= 128;
        }

        public void Bend(MeleeImpact impact, float fall)
        {
            float give = impact.Material switch
            {
                ThrustMaterial.Metal => .32f,
                ThrustMaterial.Bone => .65f,
                ThrustMaterial.Other => .7f,
                _ => 1f
            };
            // Compression and tug already account for impact material.
            float fold = impact.Material == ThrustMaterial.Other ? .7f * impact.Compression : impact.Compression;
            float headTurn = impact.North ? 1f : impact.Direction.x;
            float tuck = headTurn * (.85f * give * impact.Recoil - .55f * impact.Tug - 1.12f * fold);
            float dip = Mathf.Min((crown - Entry.y) * .4f, 1.4f * fold + .38f * impact.Tug);
            float collar = Mathf.Max(Entry.y + 1, crown - 1);
            float waist = impact.Sword ? Mathf.Min(Entry.y - 1, Mathf.Lerp(foot, crown, .38f)) : foot + 2;
            float hinge = impact.HeadStrike ? Mathf.Max(foot + 3, Entry.y - 4) : Entry.y;
            if (impact.Sword)
            {
                // Keep the skull rigid above the collar. On the reverse
                // view the struck row stays put and only the torso turns.
                collar = Mathf.Max(Entry.y + 1, Mathf.Lerp(foot, crown, .72f));
                tuck = impact.SwordShoulders.x - impact.Shift.x;
                dip = impact.Shift.y - impact.SwordShoulders.y;
            }
            var check = CriticalStrikeArt.Reaction(impact) * give;
            System.Array.Clear(pose, 0, pose.Length);
            int last = -1;
            for (int y = foot; y <= crown; y++)
            {
                // On a head strike preserve the skull as one rigid piece.
                // The knees and neck give under it. A thrust folds at the ribs.
                float body = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(waist, hinge, y));
                float head = impact.HeadStrike ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Entry.y, collar, y));
                float shoulders = impact.HeadStrike ? body : head;
                int dx = Mathf.RoundToInt(impact.Shift.x * body + tuck * head + check.x * shoulders);
                int dy = Mathf.RoundToInt(impact.Shift.y * body - dip * head + check.y * shoulders - fall * (y - foot) * .42f);
                if ((impact.Loss & LimbRegion.Feet) == LimbRegion.Feet)
                    dy -= Mathf.RoundToInt(SoleRows * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(impact.Contact, impact.Pull, impact.Progress)));
                int row = Mathf.Clamp(y + dy + (Side - Height) / 2, 0, Side - 1);
                int pinch = impact.Sword ? 0 : Mathf.RoundToInt(fold * head * (1 - head) * 4);
                // Repeat only the intervening scanline when the body
                // extends. Preserve the central seam while folding inward.
                int first = last < 0 ? row : Mathf.Min(last + 1, row);
                for (int x = 0; x < Width; x++)
                {
                    Color32 ink = source[y * Width + x];
                    if (ink.a == 0 || Removed(impact.Loss, x, y)) continue;
                    int column = x + (Side - Width) / 2 + (flipped ? -dx : dx);
                    if (x <= 6) column += pinch;
                    else if (x >= 9) column -= pinch;
                    if ((uint)column >= Side) continue;
                    for (int r = first; r <= row; r++) pose[r * Side + column] = ink;
                }
                last = row;
            }
            texture.SetPixels32(pose);
            texture.Apply(false, false);
        }
    }
}
