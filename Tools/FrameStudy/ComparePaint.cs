using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.Tilemaps;

// Disposable Flat16x24 validation player only. This deliberately forces a full
// paint and allocates two complete snapshots, so keep it out of timing runs.
public static class ComparePaint
{
    static readonly BoundsInt Area = new BoundsInt(0, 0, 0, Zone.Width, Zone.Height, 1);

    readonly struct Paint
    {
        readonly int tileId, spriteId;
        readonly Color color;
        readonly Matrix4x4 transform;

        public Paint(Tilemap map, Vector3Int pos, TileBase tile)
        {
            tileId = tile.GetInstanceID();
            // A generated Tile wrapper can change while its sprite stays the
            // same. Animated TileBase owners are compared by asset identity,
            // never by the current playback frame.
            spriteId = tile is Tile t && t.sprite ? t.sprite.GetInstanceID() : 0;
            color = map.GetColor(pos);
            transform = map.GetTransformMatrix(pos);
        }

        public bool Matches(Paint other) =>
            (spriteId != 0 ? spriteId == other.spriteId : tileId == other.tileId && other.spriteId == 0)
            && color.Equals(other.color) && transform.Equals(other.transform);

        public override string ToString() => tileId == 0 ? "empty" :
            $"tile={tileId} sprite={spriteId} color={color.ToString("R")} matrix={transform.ToString("R").Replace('\n', ' ')}";
    }

    static Dictionary<string, Paint[]> Capture(ZoneRenderer renderer)
    {
        var layers = new Dictionary<string, Paint[]>();
        var grid = renderer.GetComponentInParent<Grid>();
        // Include nested building layers, foliage, FX and the terrain overlay
        // on the default layer. The two popup maps share this grid. Other UI
        // and the ASCII-only fine water animation live on separate grids.
        foreach (var map in grid.GetComponentsInChildren<Tilemap>(true))
        {
            if (map == renderer.PopupBgTilemap || map == renderer.PopupFgTilemap)
                continue;

            var tiles = map.GetTilesBlock(Area);
            var cells = new Paint[tiles.Length];
            for (int i = 0; i < tiles.Length; ++i)
            {
                if (!tiles[i]) continue;
                var pos = new Vector3Int(i % Zone.Width, i / Zone.Width, 0);
                cells[i] = new Paint(map, pos, tiles[i]);
            }
            string name = map.name;
            if (layers.ContainsKey(name)) name += "#" + map.GetInstanceID();
            layers.Add(name, cells);
        }
        return layers;
    }

    public static void Check(ZoneRenderer renderer, string phase, int step)
    {
        string tag = $"[ComparePaint] phase={phase} step={step}";
        try
        {
            if (!renderer || renderer.CurrentZone == null || !renderer.GetComponentInParent<Grid>())
            {
                Debug.Log($"{tag} skipped missing world grid or zone");
                return;
            }
            var actual = Capture(renderer);
            renderer.RenderZone();
            var reference = Capture(renderer);
            var names = new SortedSet<string>(actual.Keys, StringComparer.Ordinal);
            names.UnionWith(reference.Keys);

            int total = 0;
            foreach (string name in names)
            {
                actual.TryGetValue(name, out var before);
                reference.TryGetValue(name, out var after);
                int mismatches = 0;
                for (int i = 0; i < Zone.Width * Zone.Height; ++i)
                {
                    Paint a = before == null ? default : before[i];
                    Paint b = after == null ? default : after[i];
                    if (a.Matches(b)) continue;
                    if (++mismatches <= 3)
                        Debug.Log($"{tag} map={name} tile=({i % Zone.Width},{i / Zone.Width}) zoneY={Zone.Height - 1 - i / Zone.Width} incremental=[{a}] full=[{b}]");
                }
                if (mismatches > 0 || before == null || after == null)
                    Debug.Log($"{tag} map={name} mismatches={mismatches} presentBefore={before != null} presentAfter={after != null}");
                total += mismatches;
            }
            Debug.Log($"{tag} maps={names.Count} cells={names.Count * Zone.Width * Zone.Height} mismatches={total}");
        }
        catch (Exception error)
        {
            Debug.Log($"{tag} failed {error}");
        }
    }
}
