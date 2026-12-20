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
        private readonly Texture2D texture;
        private Sprite original;
        private int foot, crown;
        private Vector2 approach;
        public Vector2 Entry { get; private set; }
        public readonly Tile Tile;
        public readonly Sprite Frame;
        private bool flipped, headStrike;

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

        // Migrated creatures can occupy a centred 16x16 frame within a
        // 16x24 cell. Most imported creature sheets have Read/Write off.
        // Read just the disclosed frame once when the source changes.
        private bool ReadFrame(Sprite sprite)
        {
            var rect = sprite.rect;
            int height = (int)rect.height;
            int start = (Height - height) / 2 * Width;
            System.Array.Clear(source, 0, source.Length);
            var atlas = sprite.texture;
            if (atlas.isReadable)
            {
                for (int y = 0; y < height; y++)
                for (int x = 0; x < Width; x++)
                    source[start + y * Width + x] = atlas.GetPixel((int)rect.x + x, (int)rect.y + y);
            }
            else
            {
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return false;
                var previous = RenderTexture.active;
                var buffer = RenderTexture.GetTemporary(Width, height, 0, RenderTextureFormat.ARGB32);
                try
                {
                    var size = new Vector2(atlas.width, atlas.height);
                    Graphics.Blit(atlas, buffer, rect.size / size, rect.position / size);
                    RenderTexture.active = buffer;
                    texture.ReadPixels(new Rect(0, 0, Width, height), 0, 0, false);
                    var frame = texture.GetRawTextureData<Color32>();
                    for (int y = 0; y < height; y++)
                    for (int x = 0; x < Width; x++)
                        source[start + y * Width + x] = frame[y * Side + x];
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(buffer);
                }
            }

            foot = Height;
            crown = -1;
            for (int i = 0; i < source.Length; i++)
            {
                if (source[i].a < 128) continue;
                foot = Mathf.Min(foot, i / Width);
                crown = i / Width;
            }
            return crown - foot >= 6;
        }

        public bool Prepare(Sprite sprite, Vector2 direction, bool flip = false, bool overhead = false)
        {
            if (!sprite || !sprite.texture || sprite.packed || sprite.pixelsPerUnit != 16 ||
                sprite.rect.width != 16 || (sprite.rect.height != 24 && (Tile == null || sprite.rect.height != 16)) ||
                sprite.pivot != new Vector2(8, Tile ? sprite.rect.height * .5f : 0)) return false;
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
            System.Array.Clear(pose, 0, pose.Length);
            int last = -1;
            for (int y = foot; y <= crown; y++)
            {
                // On an overhead blow preserve the skull as one rigid piece.
                // The knees and neck give under it. A thrust folds at the ribs.
                float hinge = impact.Overhead ? Mathf.Max(foot + 3, Entry.y - 4) : Entry.y;
                float body = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(foot + 2, hinge, y));
                float head = impact.Overhead ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Entry.y, collar, y));
                int dx = Mathf.RoundToInt(impact.Shift.x * body + tuck * head);
                int dy = Mathf.RoundToInt(impact.Shift.y * body - dip * head - fall * (y - foot) * .42f);
                int row = y + dy + (Side - Height) / 2;
                int pinch = Mathf.RoundToInt(fold * head * (1 - head) * 4);
                // Repeat only the intervening scanline when the body
                // extends. Preserve the central seam while folding inward.
                int first = last < 0 ? row : Mathf.Min(last + 1, row);
                for (int x = 0; x < Width; x++)
                {
                    Color32 ink = source[y * Width + x];
                    if (ink.a == 0) continue;
                    int column = x + (Side - Width) / 2 + (flipped ? -dx : dx);
                    if (x <= 6) column += pinch;
                    else if (x >= 9) column -= pinch;
                    for (int r = first; r <= row; r++) pose[r * Side + column] = ink;
                }
                last = row;
            }
            texture.SetPixels32(pose);
            texture.Apply(false, false);
        }
    }
}
