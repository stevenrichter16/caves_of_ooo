using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // The simulation still owns the gas, including its shade glyph for text
    // mode. The flat view draws each cloud above the disclosed terrain.
    internal sealed partial class BloomSporeArt : System.IDisposable
    {
        internal static bool Animated(Entity owner)
            => owner != null && owner.HasTag("Gas")
                && owner.GetPart<GasPoolPart>() is { } pool && pool.ParentEntity == owner
                && (pool.GasId, owner.BlueprintName) is
                    ("bloom-spores", "bloom-sporesCloud") or ("fungal-spores", "fungal-sporesCloud")
                    or ("poison-vapor", "poison-vaporCloud") or ("marsh-gas", "marsh-gasCloud")
                    or ("cryo-mist", "cryo-mistCloud") or ("stun-vapor", "stun-vaporCloud")
                    or ("confusion-vapor", "confusion-vaporCloud") or ("sleep-vapor", "sleep-vaporCloud")
                    or ("plasma-gas", "plasma-gasCloud")
                && owner.GetPart<RenderPart>() is { Visible: true, RenderString: { Length: 1 } glyph } render
                && render.ParentEntity == owner && glyph[0] is >= GasVisuals.SHADE_LIGHT and <= GasVisuals.SHADE_DARK
                && string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant)
                && string.IsNullOrEmpty(render.GlyphVariants) && !owner.HasTag("Terrain")
                && !owner.HasPart<SpatialFootprintPart>();

        internal static bool BlocksGround(Entity owner) => owner.HasPart<GasPoolPart>() && !Animated(owner);

        // Three density bands share one point-filtered sheet. Only sprites
        // change between turns. Repainting a tile never restarts the drift.
        const int Width = 16, Height = 24, Frames = 64, Columns = 8, Bands = 3;
        const int Stride = Width * Columns;
        readonly Dictionary<string, Sprite[]> sheets = new();
        readonly List<SpriteRenderer> planes = new();
        float clock;
        int count;

        // Build only the kinds of gas that enter the field of view.
        static Sprite[] Bake(string kind)
        {
            var frames = new Sprite[Frames * Bands];
            var sheet = new Texture2D(Stride, Height * frames.Length / Columns, TextureFormat.RGBA32, false)
            {
                name = kind == "bloom-spores" ? "Bloom spore drift" : kind,
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[sheet.width * sheet.height];
            for (int i = 0; i < frames.Length; ++i)
            {
                int x = i % Columns * Width, y = i / Columns * Height;
                if (kind == "bloom-spores") Paint(pixels, x + y * Stride, i % Frames, i / Frames);
                else PaintCloud(pixels, x + y * Stride, i % Frames, i / Frames, kind);
                frames[i] = Sprite.Create(sheet, new Rect(x, y, Width, Height), new Vector2(.5f, 0),
                    16, 0, SpriteMeshType.FullRect);
                frames[i].hideFlags = HideFlags.HideAndDontSave;
            }
            sheet.SetPixels32(pixels);
            sheet.Apply(false, false);
            return frames;
        }

        // Larger two-tone seeds drift slowly past the tiny flecks. Each mote
        // unfurls and thins independently, so the loop has no common reset.
        static void Paint(Color32[] pixels, int origin, int frame, int band)
        {
            for (int i = 6 + 4 * band - 1; i >= 0; --i)
            {
                bool seed = i % 3 == 0;
                float age = Mathf.Repeat(frame * (seed ? 1f : 2f) / Frames + i * .618034f, 1);
                float size = Mathf.Min(1, Mathf.Min(age, 1 - age) * 6);
                float phase = 2 * Mathf.PI * (age + i * .37f);
                float lane = (i * 7 % 13 - 6) * .88f;
                int x = Mathf.Clamp(Mathf.RoundToInt(7.5f + lane * (.65f + .35f * size)
                    + 1.55f * Mathf.Sin(phase) + .65f * Mathf.Sin(2 * phase)), 1, Width - 2);
                int y = Mathf.Clamp(Mathf.RoundToInt(2 + age * (17 + i % 5) + Mathf.Sin(phase + i) * 1.3f), 1, Height - 1);
                int p = origin + x + y * Stride;
                if (size < .12f) continue;
                byte alpha = (byte)(size * 255);
                if (seed)
                {
                    pixels[p - Stride] = new Color32(76, 23, 81, alpha);
                    pixels[p + 1] = new Color32(176, 76, 171, alpha);
                    if (size > .8f)
                    {
                        pixels[p + 1 - Stride] = new Color32(112, 45, 120, alpha);
                        pixels[p - 1] = new Color32(95, 44, 103, (byte)(alpha / 2));
                    }
                    pixels[p] = new Color32(255, 218, 247, alpha);
                }
                else
                {
                    pixels[p] = i % 2 == 0 ? new Color32(228, 144, 248, alpha)
                        : new Color32(255, 185, 219, alpha);
                    if (i % 3 == 1) pixels[p - Stride] = new Color32(104, 47, 122, alpha);
                }
            }
        }

        // A forced refresh (delta == 0) also reconciles additions, moves,
        // occlusion and removals on the same frame as a full or dirty paint.
        internal bool Present(Zone zone, Tilemap map, Material unlit, float delta)
        {
            int before = (int)clock;
            clock = Mathf.Repeat(clock + delta * 16, Frames);
            if (delta > 0 && before == (int)clock) return count > 0;
            int used = 0;
            var owners = zone.GetReadOnlyEntitiesWithPart<GasPoolPart>();
            for (int i = 0; i < owners.Count; ++i)
            {
                var owner = owners[i];
                if (!Animated(owner)) continue;
                var cell = zone.GetEntityCell(owner);
                if (cell == null || !cell.ShowsOccupant(owner) ||
                    !FlatPixelFallbackCatalog.CurrentOwner(zone, cell, owner, out _)) continue;
                var pool = owner.GetPart<GasPoolPart>();
                if (pool.Density <= 0) continue;
                if (!sheets.TryGetValue(pool.GasId, out var frames))
                    sheets.Add(pool.GasId, frames = Bake(pool.GasId));
                if (used == planes.Count)
                {
                    var plane = new GameObject("Gas cloud", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                    plane.gameObject.layer = GameplayRenderLayers.WorldLayer;
                    plane.transform.SetParent(map.transform, false);
                    plane.sortingOrder = AnimatedEntityRenderer.BodySortingOrder + 1;
                    if (unlit) plane.sharedMaterial = unlit;
                    planes.Add(plane);
                }
                var view = planes[used++];
                var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
                Vector3 anchor = (map.CellToWorld(pos) + map.CellToWorld(pos + Vector3Int.right)) * .5f;
                if (zone.UpperLayout != null) anchor.y += ArchwayArt.FootHeight(cell) / 16f;
                if (view.transform.position != anchor) view.transform.position = anchor;
                int band = GasVisuals.GlyphForDensity(pool.Density) - GasVisuals.SHADE_LIGHT;
                int phase = ((int)clock + cell.X * 23 + cell.Y * 13) % Frames;
                var sprite = frames[phase + Frames * band];
                if (!view.sprite || view.sprite.texture != sprite.texture)
                    view.name = pool.GasId == "bloom-spores" ? "Bloom spores" : "Gas cloud";
                if (view.sprite != sprite) view.sprite = sprite;
                if (!view.enabled) view.enabled = true;
            }
            HideAfter(used);
            return used > 0;
        }

        internal void HideAfter(int used = 0)
        {
            for (int i = used; i < count; ++i)
                if (planes[i]) planes[i].enabled = false;
            count = used;
        }

        public void Dispose()
        {
            HideAfter();
            foreach (var plane in planes) if (plane) Release(plane.gameObject);
            foreach (var frames in sheets.Values)
            {
                var sheet = frames[0].texture;
                foreach (var frame in frames) Release(frame);
                Release(sheet);
            }
            sheets.Clear();
        }

        static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Object.Destroy(obj); else Object.DestroyImmediate(obj);
        }
    }
}
