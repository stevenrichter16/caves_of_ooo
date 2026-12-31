using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace CavesOfOoo.Rendering
{
    // Read the disclosed sprite in the game's 16-pixel world grid. Retain
    // transparent margins and the authored pivot, including on short bodies.
    // Facing belongs to the renderer so a single sample works on either side.
    internal sealed class BodySample : System.IDisposable
    {
        internal int Width { get; private set; }
        internal int Height { get; private set; }
        internal int Left { get; private set; }
        internal int Right { get; private set; }
        internal int Foot { get; private set; }
        internal int Crown { get; private set; }
        internal Vector2 Pivot { get; private set; }
        internal float Hip { get; private set; }
        internal float Shoulder { get; private set; }

        // Optional art direction for unusual proportions. Register on sprite
        // creation, once per frame, as fractions of the occupied height.
        private sealed class Landmarks
        {
            internal float Hip, Shoulder;
        }
        private static readonly ConditionalWeakTable<Sprite, Landmarks> profiles = new();

        internal static void SetLandmarks(Sprite frame, float hip, float shoulder)
        {
            if (!frame) throw new System.ArgumentNullException(nameof(frame));
            if (!(hip > 0 && hip < shoulder && shoulder < 1))
                throw new System.ArgumentException("Body landmarks must satisfy 0 < hip < shoulder < 1.");
            profiles.Remove(frame);
            profiles.Add(frame, new Landmarks { Hip = hip, Shoulder = shoulder });
        }

        private Sprite source;
        private Texture2D sheet, readback;
        private uint revision;
        private Color32[] pixels;

        internal Color32 Pixel(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height
            ? pixels[y * Width + x] : default;

        internal bool Read(Sprite sprite)
        {
            var atlas = sprite ? sprite.texture : null;
            if (!atlas || !(sprite.pixelsPerUnit > 0)) return Clear();
            profiles.TryGetValue(sprite, out var marks);
            Hip = marks?.Hip ?? .36f;
            Shoulder = marks?.Shoulder ?? .64f;
            if (source == sprite && sheet == atlas && revision == atlas.updateCount) return true;

            var rect = sprite.rect;
            float scale = 16f / sprite.pixelsPerUnit;
            Width = Mathf.RoundToInt(rect.width * scale);
            Height = Mathf.RoundToInt(rect.height * scale);
            Pivot = sprite.pivot * scale;
            if (Width < 1 || Height < 2 || Width > 256 || Height > 256) return Clear();
            if (pixels == null || pixels.Length < Width * Height) pixels = new Color32[Width * Height];
            if (sprite.packed)
            {
                if (!ReadPacked(sprite, atlas)) return Clear();
            }
            else if (!PeatWorksPalette.CopyBody(atlas,rect,Width,Height,pixels))
            {
                // Sample texel centers. A 32x48 replacement at 32 PPU and
                // its 16x24 predecessor land on exactly the same grid.
                var frame = atlas.isReadable ? atlas : ReadRegion(atlas, rect);
                if (!frame) return Clear();
                int ox = frame == atlas ? (int)rect.x : 0;
                int oy = frame == atlas ? (int)rect.y : 0;
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    pixels[y * Width + x] = frame.GetPixel(ox + (int)((x + .5f) * rect.width / Width),
                        oy + (int)((y + .5f) * rect.height / Height));
            }

            Left = Width; Foot = Height; Right = Crown = -1;
            for (int i = 0; i < Width * Height; i++)
            {
                // Ignore translucent ground shadows when locating joints.
                if (pixels[i].a < 128) continue;
                Left = Mathf.Min(Left, i % Width);
                Right = Mathf.Max(Right, i % Width);
                Foot = Mathf.Min(Foot, i / Width);
                Crown = i / Width;
            }
            if (Crown <= Foot) return Clear();
            source = sprite;
            sheet = atlas;
            revision = atlas.updateCount;
            return true;
        }

        // A tight or rotated packed sprite may have other sprites inside
        // its atlas rectangle. Recover only texels inside its own triangles.
        private bool ReadPacked(Sprite sprite, Texture2D atlas)
        {
            var points = sprite.vertices;
            var indices = sprite.triangles;
            var uv = sprite.uv;
            if (indices.Length == 0) return false;
            Vector2 size = new(atlas.width, atlas.height);
            Vector2 min = size, max = Vector2.zero;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = points[i] * 16f + Pivot;
                uv[i] = Vector2.Scale(uv[i], size);
                min = Vector2.Min(min, uv[i]);
                max = Vector2.Max(max, uv[i]);
            }
            var bounds = Rect.MinMaxRect(Mathf.Floor(min.x), Mathf.Floor(min.y),
                Mathf.Ceil(max.x), Mathf.Ceil(max.y));
            var frame = atlas.isReadable ? atlas : ReadRegion(atlas, bounds);
            if (!frame) return false;
            var offset = frame == atlas ? Vector2.zero : bounds.position;
            System.Array.Clear(pixels, 0, Width * Height);
            for (int i = 0; i < indices.Length; i += 3)
            {
                int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                var ab = points[b] - points[a];
                var ac = points[c] - points[a];
                float area = Cross(ab, ac);
                if (Mathf.Abs(area) < .00001f) continue;
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var p = new Vector2(x + .5f, y + .5f) - points[a];
                    float u = Cross(p, ac) / area, v = Cross(ab, p) / area;
                    if (u < -.00001f || v < -.00001f || u + v > 1.00001f) continue;
                    var texel = uv[a] + u * (uv[b] - uv[a]) + v * (uv[c] - uv[a]) - offset;
                    pixels[y * Width + x] = frame.GetPixel((int)texel.x, (int)texel.y);
                }
            }
            return true;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // Imported sheets can keep Read/Write disabled. Cache one small
        // staging texture per sampler and leave the shared atlas untouched.
        private Texture2D ReadRegion(Texture2D atlas, Rect rect)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            int width = (int)rect.width, height = (int)rect.height;
            if (width <= 0 || height <= 0) return null;
            if (!readback || readback.width != width || readback.height != height)
            {
                ReleaseTexture();
                readback = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave, name = "Body frame"
                };
            }
            var previous = RenderTexture.active;
            var buffer = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            try
            {
                var size = new Vector2(atlas.width, atlas.height);
                Graphics.Blit(atlas, buffer, rect.size / size, rect.position / size);
                RenderTexture.active = buffer;
                readback.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                return readback;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(buffer);
            }
        }

        private bool Clear()
        {
            source = null;
            sheet = null;
            Width = Height = Left = Foot = 0;
            Right = Crown = -1;
            Pivot = default;
            return false;
        }

        private void ReleaseTexture()
        {
            if (!readback) return;
            if (Application.isPlaying) Object.Destroy(readback);
            else Object.DestroyImmediate(readback);
            readback = null;
        }

        public void Dispose()
        {
            Clear();
            ReleaseTexture();
            pixels = null;
        }
    }
}
