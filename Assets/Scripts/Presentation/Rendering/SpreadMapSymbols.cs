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
            new Sign(SpreadTerrainFeature.Crossing, 0, 1, new Color32(255,207,132,255),
                ".....##", ".....##", ".......", "..###..", "..###..", "##.....", "##....."),
            new Sign(SpreadTerrainFeature.Road, 0, 0, new Color32(218,191,164,255),
                "...##.#", "..##.##", "..##.##", ".##.##.", ".##.##.", "##.##..", "#.##..."),
            new Sign(SpreadTerrainFeature.River, 2, 1, new Color32(120,222,254,255),
                ".###...", "##.####", ".....##", ".......", ".###...", "##.####", ".....##"),
            new Sign(SpreadTerrainFeature.Wetland, 1, 1, new Color32(145,236,200,255),
                "##..##.", "##..##.", ".#.#.#.", ".#.#.##", "..#####", "...###.", ".#####."),
            new Sign(SpreadTerrainFeature.Woodland, 2, 0, new Color32(182,230,120,255),
                "...#...", "..###..", ".#####.", "..###..", "#######", "#######", "..##..."),
            new Sign(SpreadTerrainFeature.Fields, 1, 0, new Color32(248,217,98,255),
                "..#####", ".#####.", ".......", "..#####", ".#####.", ".......", ".######")
        };

        private readonly Tilemap layer;
        private SpriteRenderer occupiedVillage;
        private readonly Dictionary<SpreadTerrainFeature, Tile> tiles = new Dictionary<SpreadTerrainFeature, Tile>();

        private const int TileWidth = 96, TileHeight = 48;
        private readonly Tilemap paper;
        private readonly TilemapRenderer worldBackground;
        private readonly int previousBackgroundOrder;
        private readonly Dictionary<(BiomeType, int, bool), Tile> grounds = new Dictionary<(BiomeType, int, bool), Tile>();
        private SpriteRenderer traveler;

        public SpreadMapSymbols(Tilemap main, Tilemap background)
        {
            worldBackground = background != null ? background.GetComponent<TilemapRenderer>() : null;
            previousBackgroundOrder = worldBackground != null ? worldBackground.sortingOrder : -1;
            layer = AddLayer(main, "Regional map symbols", 4);
            paper = AddLayer(main, "World map paper", -1);
        }

        private static Tilemap AddLayer(Tilemap main, string name, int order)
        {
            var go = new GameObject(name);
            go.layer = main.gameObject.layer;
            go.transform.SetParent(main.transform.parent, false);
            go.transform.localPosition = main.transform.localPosition;
            go.transform.localRotation = main.transform.localRotation;
            go.transform.localScale = main.transform.localScale;
            var map = go.AddComponent<Tilemap>();
            map.tileAnchor = main.tileAnchor;
            var renderer = go.AddComponent<TilemapRenderer>();
            var baseRenderer = main.GetComponent<TilemapRenderer>();
            renderer.sortingLayerID = baseRenderer.sortingLayerID;
            renderer.sortingOrder = baseRenderer.sortingOrder + order;
            return map;
        }

        public void SetVisible(bool visible)
        {
            if (worldBackground != null)
                worldBackground.sortingOrder = visible ? paper.GetComponent<TilemapRenderer>().sortingOrder - 1 : previousBackgroundOrder;
            if (layer.gameObject.activeSelf != visible) layer.gameObject.SetActive(visible);
            if (paper.gameObject.activeSelf != visible) paper.gameObject.SetActive(visible);
        }

        public void Paint(Zone zone, WorldMap map)
        {
            layer.ClearAllTiles();
            paper.ClearAllTiles();
            var size = layer.layoutGrid.cellSize;
            var matrix = Matrix4x4.Scale(new Vector3(size.x, size.y * TileWidth / TileHeight, 1f));
            for (int wy = 0; wy < WorldMap.Height; wy++)
                for (int wx = 0; wx < WorldMap.Width; wx++)
                {
                    var (x, y) = WorldMap.WorldCellToZoneCell(wx, wy);
                    var cell = zone.GetCell(x, y);
                    if (cell?.IsVisible != true || !cell.Explored) continue;
                    var pos = new Vector3Int(x, Zone.Height - 1 - y, 0);
                    var biome = map.GetBiome(wx, wy);
                    int variant = (wx + 3 * wy) & 1;
                    bool village = DisclosedVillage(cell, map, wx, wy);
                    var key = (biome, variant, village);
                    if (!grounds.TryGetValue(key, out var ground))
                        grounds.Add(key, ground = MakePaper(biome, variant, village));
                    paper.SetTile(pos, ground);
                    paper.SetTransformMatrix(pos, matrix);
                    var factors = map.SpreadGeography?.At(wx, wy)?.MapFeatures ?? SpreadTerrainFeature.None;
                    if (factors == SpreadTerrainFeature.None) continue;
                    if (!tiles.TryGetValue(factors, out var tile))
                        tiles.Add(factors, tile = MakeSigns(factors));
                    layer.SetTile(pos, tile);
                    layer.SetTransformMatrix(pos, matrix);
                }
        }

        // The normal player replaces the terrain glyph on its own square.
        // Repeat the disclosed village's familiar ! in the free middle-right slot.
        public void UpdateOccupiedVillage(Zone zone, Entity player, WorldMap map)
        {
            var cell = player == null ? null : zone?.GetEntityCell(player);
            bool located = cell?.IsVisible == true && cell.Explored && player?.SpatialZone == zone;
            if (located)
            {
                if (traveler == null) traveler = AddMarker("Traveler", MakeTravelerSign());
                traveler.transform.position = layer.GetCellCenterWorld(new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0));
                traveler.enabled = true;
            }
            else if (traveler != null) traveler.enabled = false;
            var (wx, wy) = located ? WorldMap.ZoneCellToWorldCell(cell.X, cell.Y) : (-1,-1);
            bool shown = located && DisclosedVillage(cell, map, wx, wy);
            if (!shown)
            {
                if (occupiedVillage != null) occupiedVillage.enabled = false;
                return;
            }
            if (occupiedVillage == null) occupiedVillage = AddMarker("Occupied village", MakeVillageSign());
            var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
            Vector3 center = layer.GetCellCenterWorld(pos);
            Vector3 step = layer.GetCellCenterWorld(pos + Vector3Int.right) - center;
            occupiedVillage.transform.position = center + .21f * step;
            occupiedVillage.enabled = true;
        }

        private static bool DisclosedVillage(Cell cell, WorldMap map, int wx, int wy)
        {
            if (map?.GetPOI(wx, wy)?.Type != POIType.Village) return false;
            foreach (var floor in cell.Objects)
            {
                var marker = floor.GetPart<WorldMapCellPart>();
                var render = floor.GetPart<RenderPart>();
                if (marker != null && marker.WorldX == wx && marker.WorldY == wy && floor.SpatialZone == cell.ParentZone
                    && render?.Visible == true && render.RenderString == "!") return true;
            }
            return false;
        }

        private SpriteRenderer AddMarker(string name, Sprite sprite)
        {
            var go = new GameObject(name);
            go.layer = layer.gameObject.layer;
            go.transform.SetParent(layer.transform, false);
            var marker = go.AddComponent<SpriteRenderer>();
            var bands = layer.GetComponent<TilemapRenderer>();
            marker.sortingLayerID = bands.sortingLayerID;
            marker.sortingOrder = bands.sortingOrder + 1;
            marker.sprite = sprite;
            return marker;
        }

        private static Sprite MakeTravelerSign()
        {
            const int w = 28, h = 32;
            var pixels = new Color32[w*h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x), dy = Mathf.Min(y, h - 1 - y);
                    if (dx < 3 && dy < 9 || dy < 3 && dx < 9)
                        pixels[y*w+x] = dx == 0 || dy == 0 ? new Color32(24,24,25,255) : new Color32(255,224,140,255);
                }
            return MakeSprite(pixels, w, h, 24f);
        }

        private static Sprite MakeVillageSign()
        {
            const int width = 14, height = 25;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    bool ink = x >= 4 && x <= 9 && (y >= 3 && y <= 7 || y >= 11 && y <= 21);
                    pixels[y * width + x] = ink ? new Color32(254,217,114,255) : new Color32(20,26,24,245);
                }
            return MakeSprite(pixels, width, height, 38f);
        }

        // The backdrop is a cartographic hatch for a whole biome. Its strokes
        // deliberately do not trace any river, road or stand of local trees.
        private static Tile MakePaper(BiomeType biome, int variant, bool village)
        {
            Color32 fill;
            int hatch;
            switch (biome)
            {
                case BiomeType.Spread: fill = new Color32(48,64,43,255); hatch = 0; break;
                case BiomeType.Sodden: fill = new Color32(28,67,71,255); hatch = 1; break;
                case BiomeType.Grovelands: fill = new Color32(44,64,53,255); hatch = 2; break;
                case BiomeType.Beating: fill = new Color32(91,73,49,255); hatch = 3; break;
                case BiomeType.Overwrit: fill = new Color32(80,78,64,255); hatch = 4; break;
                case BiomeType.Stump: fill = new Color32(64,50,47,255); hatch = 5; break;
                default: fill = new Color32(58,59,59,255); hatch = 0; break;
            }
            var pixels = new Color32[TileWidth * TileHeight];
            var grain = Color32.Lerp(fill, new Color32(201,206,172,255), .18f);
            var ruling = Color32.Lerp(fill, new Color32(9,15,18,255), .54f);
            for (int y = 0; y < TileHeight; y++)
                for (int x = 0; x < TileWidth; x++)
                {
                    int u = (x + 13 * (y / 14) + variant * 9) % 35, v = (y + variant * 6) % 14;
                    bool hatchInk;
                    switch (hatch)
                    {
                        case 1: hatchInk = u < 11 && v == 5 || u < 5 && v == 7; break;
                        case 2: hatchInk = u < 6 && (v == 11 - u || v == 2 + u); break;
                        case 3: hatchInk = u < 9 && v == 10 - u / 2; break;
                        case 4: hatchInk = u == 5 && v >= 3 && v <= 8 || v == 6 && u >= 3 && u <= 7; break;
                        case 5: hatchInk = u < 10 && v == 4 + u / 3 || u < 4 && v == 7; break;
                        default: hatchInk = u < 5 && v == 7 - u / 2 || u == 8 && v == 5; break;
                    }
                    pixels[y * TileWidth + x] = x < 2 || y < 2 ? ruling : hatchInk ? grain : fill;
                }
            if (village)
            {
                // A lit gable behind the public village glyph remains readable on
                // every biome. The occupied player's sprite and brackets draw above it.
                string[] roof = {
                    ".....##.....", "....####....", "...######...", "..##....##..",
                    ".##......##.", "###......###", "..#......#..", "..#......#..",
                    "..#......#..", "..########.."
                };
                for (int row = 0; row < roof.Length; row++)
                    for (int col = 0; col < roof[row].Length; col++)
                        for (int dy = 0; dy < 2; dy++)
                            for (int dx = 0; dx < 2; dx++)
                            {
                                int i = (33 - 2 * row - dy) * TileWidth + 36 + 2 * col + dx;
                                if (roof[row][col] == '#') pixels[i] = new Color32(248,211,135,255);
                                else if (row >= 4 && col >= 3 && col <= 8) pixels[i] = new Color32(44,39,31,255);
                            }
            }
            return MakeTile(pixels);
        }

        private static Tile MakeSigns(SpreadTerrainFeature factors)
        {
            var pixels = new Color32[TileWidth * TileHeight];
            int drawn = 0;
            foreach (var sign in legend)
            {
                if ((factors & sign.Factor) == 0) continue;
                bool middle = sign.X == 1;
                int scaleX = 3, scaleY = middle ? 2 : 3;
                int left = sign.X == 0 ? 4 : middle ? 38 : 72;
                int bottom = sign.Y == 0 ? 2 : TileHeight - 2 - 7 * scaleY;
                int cols = 7 * scaleX, rows = 7 * scaleY;
                for (int y = -1; y <= rows; y++)
                    for (int x = -2; x < cols + 2; x++)
                    {
                        int row = 6 - y / scaleY;
                        bool ink = y >= 0 && y < rows && row < sign.Rows.Length
                            && x >= 0 && x < sign.Rows[row].Length * scaleX && sign.Rows[row][x / scaleX] == '#';
                        pixels[(bottom + y) * TileWidth + left + x] = ink ? sign.Ink : new Color32(17,27,28,245);
                    }
                if (++drawn == 3) break;
            }
            return MakeTile(pixels);
        }

        private static Sprite MakeSprite(Color32[] pixels, int width, int height, float ppu)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f,.5f), ppu,
                0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Tile MakeTile(Color32[] pixels)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.sprite = MakeSprite(pixels, TileWidth, TileHeight, TileWidth);
            tile.flags = TileFlags.None;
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
            foreach (var ground in grounds.Values)
            {
                Release(ground.sprite.texture);
                Release(ground.sprite);
                Release(ground);
            }
            if (worldBackground != null) worldBackground.sortingOrder = previousBackgroundOrder;
            if (traveler != null)
            {
                Release(traveler.sprite.texture);
                Release(traveler.sprite);
            }
            if (occupiedVillage != null)
            {
                Release(occupiedVillage.sprite.texture);
                Release(occupiedVillage.sprite);
            }
            if (layer != null) Release(layer.gameObject);
            if (paper != null) Release(paper.gameObject);
        }

        private static void Release(Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) Object.Destroy(asset); else Object.DestroyImmediate(asset);
        }
    }
}
