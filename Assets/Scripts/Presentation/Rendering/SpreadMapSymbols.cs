using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>A transparent presentation layer. The travel tile and all
    /// actors keep their normal coordinates, sprite, picking and visibility.</summary>
    internal sealed class SpreadMapSymbols
    {
        private struct Sign
        {
            public SpreadTerrainFeature Factor;
            public int X, Y;
            public Color32 Ink;
            public string[] Rows;

            public Sign(SpreadTerrainFeature factor, int x, int y, Color32 ink, params string[] rows)
            {
                Factor = factor; X = x; Y = y; Ink = ink; Rows = rows;
            }
        }

        // Fixed slots. Reading priority changes which three are drawn when crowded.
        private static readonly Sign[] legend =
        {
            new Sign(SpreadTerrainFeature.Crossing, 1, 1, new Color32(255,207,132,255),
                "##...##", "#######", "#######", "##...##", "##...##"),
            new Sign(SpreadTerrainFeature.Road, 1, 0, new Color32(218,191,164,255),
                "...##.#", "..##.##", "..##.##", ".##.##.", ".##.##.", "##.##..", "#.##..."),
            new Sign(SpreadTerrainFeature.River, 0, 1, new Color32(120,222,254,255),
                ".###...", "##.####", ".....##", ".......", ".###...", "##.####", ".....##"),
            new Sign(SpreadTerrainFeature.Wetland, 2, 1, new Color32(145,236,200,255),
                "##..##.", "##..##.", ".#.#.#.", ".#.#.##", "..#####", "...###.", ".#####."),
            new Sign(SpreadTerrainFeature.Woodland, 0, 0, new Color32(182,230,120,255),
                "...#...", "..###..", ".#####.", "..###..", "#######", "#######", "..##..."),
            new Sign(SpreadTerrainFeature.Fields, 2, 0, new Color32(248,217,98,255),
                "..#####", ".#####.", ".......", "..#####", ".#####.", ".......", ".######")
        };

        private readonly Tilemap layer;
        private SpriteRenderer occupiedVillage;
        private readonly Dictionary<(SpreadTerrainFeature, int), Tile> tiles = new Dictionary<(SpreadTerrainFeature, int), Tile>();

        public SpreadMapSymbols(Tilemap main)
        {
            var go = new GameObject("Regional map symbols");
            go.layer = main.gameObject.layer;
            go.transform.SetParent(main.transform.parent, false);
            go.transform.localPosition = main.transform.localPosition;
            go.transform.localRotation = main.transform.localRotation;
            go.transform.localScale = main.transform.localScale;
            layer = go.AddComponent<Tilemap>();
            layer.tileAnchor = main.tileAnchor;
            var renderer = go.AddComponent<TilemapRenderer>();
            var baseRenderer = main.GetComponent<TilemapRenderer>();
            renderer.sortingLayerID = baseRenderer.sortingLayerID;
            renderer.sortingOrder = baseRenderer.sortingOrder + 4;
        }

        public void SetVisible(bool visible)
        {
            if (layer.gameObject.activeSelf != visible) layer.gameObject.SetActive(visible);
        }

        public void Paint(Zone zone, WorldMap map)
        {
            layer.ClearAllTiles();
            var cellSize = layer.layoutGrid.cellSize;
            int height = Mathf.Clamp(Mathf.RoundToInt(64 * cellSize.y / Mathf.Max(.01f, cellSize.x)), 48, 128);
            for (int wy = 0; wy < WorldMap.Height; wy++)
                for (int wx = 0; wx < WorldMap.Width; wx++)
                {
                    var (x, y) = WorldMap.WorldCellToZoneCell(wx, wy);
                    var cell = zone.GetCell(x, y);
                    if (cell?.IsVisible != true || !cell.Explored) continue;
                    var region = map.SpreadGeography.At(wx, wy);
                    if (region == null) continue;
                    var key = (region.Features, height);
                    if (!tiles.TryGetValue(key, out var tile)) tiles.Add(key, tile = MakeTile(region.Features, height));
                    layer.SetTile(new Vector3Int(x, Zone.Height - 1 - y, 0), tile);
                }
        }

        // The normal player replaces the terrain glyph on its own square.
        // Repeat the disclosed village's familiar ! in the free middle-right slot.
        public void UpdateOccupiedVillage(Zone zone, Entity player, WorldMap map)
        {
            var cell = player == null ? null : zone?.GetEntityCell(player);
            bool shown = false;
            if (cell?.IsVisible == true && cell.Explored && player?.SpatialZone == zone)
            {
                var (x, y) = WorldMap.ZoneCellToWorldCell(cell.X, cell.Y);
                if (map?.GetPOI(x, y)?.Type == POIType.Village)
                {
                    foreach (var floor in cell.Objects)
                    {
                        var marker = floor.GetPart<WorldMapCellPart>();
                        var render = floor.GetPart<RenderPart>();
                        if (marker == null || marker.WorldX != x || marker.WorldY != y || floor.SpatialZone != zone
                            || render?.Visible != true || render.RenderString != "!") continue;
                        shown = true;
                        break;
                    }
                }
            }
            if (!shown)
            {
                if (occupiedVillage != null) occupiedVillage.enabled = false;
                return;
            }
            if (occupiedVillage == null)
            {
                var go = new GameObject("Occupied village");
                go.layer = layer.gameObject.layer;
                go.transform.SetParent(layer.transform, false);
                occupiedVillage = go.AddComponent<SpriteRenderer>();
                var bands = layer.GetComponent<TilemapRenderer>();
                occupiedVillage.sortingLayerID = bands.sortingLayerID;
                occupiedVillage.sortingOrder = bands.sortingOrder + 1;
                occupiedVillage.sprite = MakeVillageSign();
            }
            var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
            Vector3 center = layer.GetCellCenterWorld(pos);
            Vector3 step = layer.GetCellCenterWorld(pos + Vector3Int.right) - center;
            occupiedVillage.transform.position = center + .36f * step;
            occupiedVillage.enabled = true;
        }

        private static Sprite MakeVillageSign()
        {
            const int width = 14, height = 25;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    bool ink = x >= 4 && x <= 9 && (y >= 3 && y <= 7 || y >= 11 && y <= 21);
                    pixels[y * width + x] = ink ? new Color32(254, 217, 114, 255) : new Color32(20, 26, 24, 230);
                }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 64, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Tile MakeTile(SpreadTerrainFeature factors, int height)
        {
            const int width = 64, scale = 2;
            var pixels = new Color32[width * height];
            var boundary = new Color32(183, 188, 157, 72);
            for (int x = 0; x < width; x++) pixels[x] = boundary;
            for (int y = 0; y < height; y++) pixels[y * width] = boundary;

            int drawn = 0;
            foreach (var sign in legend)
            {
                if ((factors & sign.Factor) == 0) continue;
                int left = 4 + sign.X * 21;
                int bottom = sign.Y == 0 ? 4 : height - 4 - 7 * scale;
                for (int y = -2; y < 7 * scale + 2; y++)
                    for (int x = -2; x < 7 * scale + 2; x++)
                    {
                        int row = 6 - y / scale;
                        bool ink = y >= 0 && y < 7 * scale && row < sign.Rows.Length
                            && x >= 0 && x < sign.Rows[row].Length * scale && sign.Rows[row][x / scale] == '#';
                        pixels[(bottom + y) * width + left + x] = ink ? sign.Ink : new Color32(17, 27, 28, 240);
                    }
                if (++drawn == 3) break;
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), width,
                0, SpriteMeshType.FullRect);
            tile.sprite.hideFlags = HideFlags.HideAndDontSave;
            tile.colliderType = Tile.ColliderType.None;
            return tile;
        }

        public void Dispose()
        {
            foreach (var tile in tiles.Values)
            {
                Release(tile.sprite.texture);
                Release(tile.sprite);
                Release(tile);
            }
            if (occupiedVillage != null)
            {
                Release(occupiedVillage.sprite.texture);
                Release(occupiedVillage.sprite);
            }
            if (layer != null) Release(layer.gameObject);
        }

        private static void Release(Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) Object.Destroy(asset); else Object.DestroyImmediate(asset);
        }
    }
}
