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
            new Sign(SpreadTerrainFeature.Crossing, 21, 37, new Color32(255,207,132,255),
                "#.....#", "#######", "#.....#", "#######", "#.....#"),
            new Sign(SpreadTerrainFeature.River, 4, 37, new Color32(112,214,248,255),
                "..##...", ".#..#.#", "#....#.", ".......", "..##...", ".#..#.#", "#....#."),
            new Sign(SpreadTerrainFeature.Wetland, 37, 37, new Color32(144,217,178,255),
                ".#...#.", ".#.#.#.", "...#...", "#..#..#", ".#.#.#.", "..###..", ".#####."),
            new Sign(SpreadTerrainFeature.Woodland, 4, 4, new Color32(179,226,113,255),
                "...#...", "..###..", ".#####.", "..###..", "#######", "...#...", "...#..."),
            new Sign(SpreadTerrainFeature.Fields, 37, 4, new Color32(245,211,104,255),
                "..#####", ".#.....", "..#####", ".#.....", "..#####", ".#....."),
            new Sign(SpreadTerrainFeature.Road, 21, 4, new Color32(224,198,165,255),
                "..#.#..", "..#.#..", "..#.#..", "..#.#..", "..#.#..", "..#.#..", "..#.#..")
        };

        private readonly Tilemap layer;
        private readonly Dictionary<SpreadTerrainFeature, Tile> tiles = new Dictionary<SpreadTerrainFeature, Tile>();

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
            for (int wy = 0; wy < WorldMap.Height; wy++)
                for (int wx = 0; wx < WorldMap.Width; wx++)
                {
                    var (x, y) = WorldMap.WorldCellToZoneCell(wx, wy);
                    var cell = zone.GetCell(x, y);
                    if (cell?.IsVisible != true || !cell.Explored) continue;
                    var factors = map.SpreadGeography.At(wx, wy)?.Features ?? SpreadTerrainFeature.None;
                    if (factors == SpreadTerrainFeature.None) continue;
                    if (!tiles.TryGetValue(factors, out var tile)) tiles.Add(factors, tile = MakeTile(factors));
                    layer.SetTile(new Vector3Int(x, Zone.Height - 1 - y, 0), tile);
                }
        }

        private static Tile MakeTile(SpreadTerrainFeature factors)
        {
            const int size = 48;
            var pixels = new Color32[size * size];
            int drawn = 0;
            foreach (var sign in legend)
            {
                if ((factors & sign.Factor) == 0) continue;
                for (int y = -1; y <= sign.Rows.Length; y++)
                    for (int x = -1; x <= sign.Rows[0].Length; x++)
                    {
                        bool ink = y >= 0 && y < sign.Rows.Length && x >= 0 && x < sign.Rows[y].Length
                            && sign.Rows[y][x] == '#';
                        pixels[(sign.Y + sign.Rows.Length - 1 - y) * size + sign.X + x] =
                            ink ? sign.Ink : new Color32(15, 24, 24, 230);
                    }
                if (++drawn == 3) break;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.hideFlags = HideFlags.HideAndDontSave;
            tile.sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size,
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
            Release(layer.gameObject);
        }

        private static void Release(Object asset)
        {
            if (Application.isPlaying) Object.Destroy(asset); else Object.DestroyImmediate(asset);
        }
    }
}
