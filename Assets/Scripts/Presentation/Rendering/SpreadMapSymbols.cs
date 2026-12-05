using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>A transparent presentation layer. The travel tile and all
    /// actors keep their normal coordinates, picking and visibility.</summary>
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
        private readonly Dictionary<SpreadTerrainFeature, Tile> tiles = new Dictionary<SpreadTerrainFeature, Tile>();

        private const int TileWidth = 96, TileHeight = 48;
        private readonly Tilemap paper;
        private readonly TilemapRenderer worldBackground;
        private readonly int previousBackgroundOrder;
        private readonly Dictionary<(BiomeType, int, bool), Tile> grounds = new Dictionary<(BiomeType, int, bool), Tile>();
        private readonly Tilemap outsideRegion;
        private readonly string[,] surfaceIds = new string[WorldMap.Width, WorldMap.Height];
        private readonly Dictionary<(Zone, bool), Tile> exploredGrounds = new Dictionary<(Zone, bool), Tile>();
        private WorldMap sheetWorld;
        private BiomeType? sheetBiome;
        private Vector3 sheetPitch;
        private Tile margin;
        private SpriteRenderer traveler;

        public SpreadMapSymbols(Tilemap main, Tilemap background)
        {
            worldBackground = background != null ? background.GetComponent<TilemapRenderer>() : null;
            previousBackgroundOrder = worldBackground != null ? worldBackground.sortingOrder : -1;
            layer = AddLayer(main, "Regional map symbols", 4);
            paper = AddLayer(main, "World map paper", -1);
            outsideRegion = AddLayer(main, "Outside regional sheet", 6);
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
            if (outsideRegion.gameObject.activeSelf != visible) outsideRegion.gameObject.SetActive(visible);
        }

        public void Paint(Zone zone, WorldMap map, Entity player, bool wholeWorld)
        {
            var occupied = player == null ? null : zone.GetEntityCell(player);
            if (occupied == null) return;
            var (px, py) = WorldMap.ZoneCellToWorldCell(occupied.X, occupied.Y);
            if (px < 0) return;
            BiomeType? region = wholeWorld ? (BiomeType?)null : map.GetBiome(px, py);
            var manager = WorldLocationContext.For(zone);
            layer.ClearAllTiles();
            paper.ClearAllTiles();
            var size = layer.layoutGrid.cellSize;
            var matrix = Matrix4x4.Scale(new Vector3(size.x, size.y * TileWidth / TileHeight, 1f));
            if (sheetWorld != map || sheetBiome != region || sheetPitch != size)
            {
                PaintMargin(map, region, matrix);
                sheetWorld = map;
                sheetBiome = region;
                sheetPitch = size;
            }
            for (int wy = 0; wy < WorldMap.Height; wy++)
                for (int wx = 0; wx < WorldMap.Width; wx++)
                {
                    var (x, y) = WorldMap.WorldCellToZoneCell(wx, wy);
                    var cell = zone.GetCell(x, y);
                    if (cell?.IsVisible != true || !cell.Explored) continue;
                    var pos = new Vector3Int(x, Zone.Height - 1 - y, 0);
                    var biome = map.GetBiome(wx, wy);
                    if (region.HasValue && region.Value != biome) continue;
                    int variant = (wx + 3 * wy) & 1;
                    bool village = DisclosedVillage(cell, map, wx, wy);
                    var key = (biome, variant, village);
                    if (!grounds.TryGetValue(key, out var ground))
                        grounds.Add(key, ground = MakePaper(biome, variant, village));
                    string surfaceId = surfaceIds[wx, wy] ??= WorldMap.ToZoneID(wx, wy, 0);
                    if (manager.CachedZones.TryGetValue(surfaceId, out var surface))
                    {
                        var surveyed = (surface, village);
                        if (!exploredGrounds.TryGetValue(surveyed, out var drawing))
                            exploredGrounds.Add(surveyed, drawing = MakeSurvey(biome, variant, village, surface));
                        if (drawing != null) ground = drawing;
                    }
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

        private void PaintMargin(WorldMap map, BiomeType? biome, Matrix4x4 scale)
        {
            if (margin == null)
            {
                var pixels = new Color32[TileWidth * TileHeight];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(13, 19, 22, 255);
                margin = MakeTile(pixels);
            }
            outsideRegion.ClearAllTiles();
            for (int y = 0; y < Zone.Height; y++)
                for (int x = 0; x < Zone.Width; x++)
                {
                    var (wx, wy) = WorldMap.ZoneCellToWorldCell(x, y);
                    if (wx >= 0 && (!biome.HasValue || map.GetBiome(wx, wy) == biome.Value)) continue;
                    var pos = new Vector3Int(x, Zone.Height - 1 - y, 0);
                    outsideRegion.SetTile(pos, margin);
                    outsideRegion.SetTransformMatrix(pos, scale);
                }
        }

        public void ClearGroundDrawings()
        {
            foreach (var tile in exploredGrounds.Values)
                if (tile != null) ReleaseTile(tile);
            exploredGrounds.Clear();
            sheetWorld = null;
        }

        // Only the position is drawn for the traveler. Keep the actual surface
        // object available to every renderer so an occupied town keeps its mark.
        internal static bool IsMapPlayer(Zone zone, Entity entity) =>
            WorldMap.IsWorldMapZoneID(zone?.ZoneID) && entity?.HasTag("Player") == true;

        internal static Entity DrawnObject(Cell cell)
        {
            var top = cell.GetTopVisibleObject();
            return IsMapPlayer(cell.ParentZone, top) ? FlatPixelGreyboxCatalog.VisibleOwner(cell.ParentZone, cell) : top;
        }

        public void UpdateLocation(Zone zone, Entity player)
        {
            var cell = player == null ? null : zone?.GetEntityCell(player);
            if (cell?.IsVisible != true || !cell.Explored || player.SpatialZone != zone)
            {
                if (traveler != null) traveler.enabled = false;
                return;
            }
            var (wx, wy) = WorldMap.ZoneCellToWorldCell(cell.X, cell.Y);
            if (wx >= 0 && sheetWorld != null && sheetBiome.HasValue && sheetWorld.GetBiome(wx, wy) != sheetBiome.Value)
                Paint(zone, sheetWorld, player, wholeWorld: false);
            if (traveler == null)
            {
                var go = new GameObject("Traveler cell");
                go.layer = layer.gameObject.layer;
                go.transform.SetParent(layer.transform.parent, false);
                traveler = go.AddComponent<SpriteRenderer>();
                var bands = layer.GetComponent<TilemapRenderer>();
                traveler.sortingLayerID = bands.sortingLayerID;
                // Leave the terrain ink above the amber wash.
                traveler.sortingOrder = bands.sortingOrder - 1;
                traveler.sprite = MakeLocationHighlight();
            }
            var pos = new Vector3Int(cell.X, Zone.Height - 1 - cell.Y, 0);
            traveler.transform.position = layer.GetCellCenterWorld(pos);
            var size = layer.layoutGrid.cellSize;
            traveler.transform.localScale = new Vector3(size.x, size.y * TileWidth / TileHeight, 1f);
            traveler.enabled = true;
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

        private static Sprite MakeLocationHighlight()
        {
            var pixels = new Color32[TileWidth * TileHeight];
            var wash = new Color32(253, 183, 67, 75);
            var underline = new Color32(255, 192, 79, 255);
            for (int y = 0; y < TileHeight; y++)
                for (int x = 0; x < TileWidth; x++)
                    pixels[y * TileWidth + x] = y >= 2 && y < 7 && x >= 5 && x < TileWidth - 5
                        ? underline : wash;
            return MakeSprite(pixels, TileWidth, TileHeight, TileWidth);
        }

        // A surface can be cached before the traveler has seen any of it.
        // Both detailed sheets share the regional hatch for those cells.
        private static Tile MakeSurvey(BiomeType biome, int variant, bool village, Zone surface)
        {
            foreach (var cell in surface.Cells)
                if (cell.Explored) return MakePaper(biome, variant, village, surface);
            return null;
        }

        // Unexplored ground retains the region hatch. The only spatial detail
        // comes from explored cells of the saved surface chunk, north at the top.
        private static Tile MakePaper(BiomeType biome, int variant, bool village, Zone surface = null)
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
            if (surface != null) DrawExploredSurface(pixels, surface, fill);
            if (village)
            {
                // A lit gable behind the public village glyph remains readable on
                // every biome, including the traveler's current cell.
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

        private static void DrawExploredSurface(Color32[] pixels, Zone surface, Color32 fill)
        {
            for (int y = 0; y < Zone.Height; y++)
                for (int x = 0; x < Zone.Width; x++)
                {
                    var cell = surface.GetCell(x, y);
                    if (!cell.Explored) continue;
                    Color32 ink = SurfaceInk(cell, fill);
                    // Each of the 80 × 25 samples owns a rectangle; no local
                    // tile is skipped, including both sides of a shared edge.
                    int top = TileHeight - y * TileHeight / Zone.Height;
                    int bottom = TileHeight - (y + 1) * TileHeight / Zone.Height;
                    for (int row = bottom; row < top; row++)
                        for (int col = x * TileWidth / Zone.Width; col < (x + 1) * TileWidth / Zone.Width; col++)
                            pixels[row * TileWidth + col] = ink;
                }
        }

        private static Color32 SurfaceInk(Cell cell, Color32 land)
        {
            // Only durable terrain belongs on this sheet. Actors, cargo, loot,
            // points of interest and harvesting state never select an ink.
            Color32 ink = Color32.Lerp(land, new Color32(179, 186, 137, 255), .47f);
            if (cell.IsInterior) ink = new Color32(160, 146, 121, 255);
            foreach (var obj in cell.Objects)
            {
                if (obj.GetPart<RenderPart>()?.Visible != true || obj.HasTag("Creature") || obj.HasTag("Item")) continue;
                switch (obj.BlueprintName)
                {
                    case "RoadStone": return new Color32(214, 186, 130, 255);
                    case "WaterPuddle": case "DeepWater": case "ShallowWater": return new Color32(80, 157, 184, 255);
                    case "Reeds": return new Color32(86, 142, 124, 255);
                    case "Tree": case "Hedge": return new Color32(52, 112, 65, 255);
                    case "CropRow": case "FlowerField": return new Color32(178, 161, 81, 255);
                    case "StoneFloor": ink = new Color32(155, 150, 132, 255); break;
                    case "Sand": ink = new Color32(187, 164, 111, 255); break;
                }
                if (obj.HasTag("Wall")) return new Color32(110, 110, 109, 255);
            }
            var state = cell.ParentZone.TileState.Get(cell.X, cell.Y);
            if (state != null)
                foreach (var coating in state.Coatings)
                    if (coating.Id == "water" && coating.Turns == ZoneTileState.Permanent)
                        return new Color32(86, 142, 124, 255);
            return ink;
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
            ClearGroundDrawings();
            if (margin != null) ReleaseTile(margin);
            if (outsideRegion != null) Release(outsideRegion.gameObject);
            if (worldBackground != null) worldBackground.sortingOrder = previousBackgroundOrder;
            if (traveler != null)
            {
                Release(traveler.sprite.texture);
                Release(traveler.sprite);
                Release(traveler.gameObject);
            }
            if (layer != null) Release(layer.gameObject);
            if (paper != null) Release(paper.gameObject);
        }

        private static void ReleaseTile(Tile tile)
        {
            Release(tile.sprite.texture);
            Release(tile.sprite);
            Release(tile);
        }

        private static void Release(Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) Object.Destroy(asset); else Object.DestroyImmediate(asset);
        }
    }
}
