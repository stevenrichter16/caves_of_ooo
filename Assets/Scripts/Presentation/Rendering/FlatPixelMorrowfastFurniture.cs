using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>Clipped pieces of the town's painted outdoor furniture, below the actual foreground
    /// owner. The atlas follows the definition's owner and footprint order. Collision decides
    /// which pieces exist now, independently of the art and of the position of the anchor icon.</summary>
    internal sealed class FlatPixelMorrowfastFurniture : IDisposable
    {
        private const string ResourcePath = "Sprites/Live16x24/morrowfast-furniture";
        private readonly List<MorrowfastSceneDefinition.OwnerSpec> specs = new();
        private readonly Dictionary<int, int> anchors = new();
        private readonly Dictionary<int, (MorrowfastSceneDefinition.OwnerSpec spec, Tile tile)> pieces = new();
        private readonly Tile[] tiles;
        private readonly Entity[] disclosed;
        private Zone observedZone;

        internal FlatPixelMorrowfastFurniture()
        {
            var definition = MorrowfastSceneDefinition.Load();
            if (definition == null) return;
            int count = 0;
            foreach (var spec in definition.owners)
            {
                if (!spec.blocksMovement || !string.IsNullOrEmpty(spec.roomId) || spec.footprint.Length < 2) continue;
                specs.Add(spec);
                count += spec.footprint.Length;
            }
            tiles = FlatPixelSettlementGroundCatalog.Frames(Resources.Load<Texture2D>(ResourcePath),
                count, 0, count, "Morrowfast furniture");
            if (tiles == null) return;
            disclosed = new Entity[specs.Count];
            int index = 0;
            for (int i = 0; i < specs.Count; i++)
            {
                var spec = specs[i];
                anchors.Add(spec.anchorY * Zone.Width + spec.anchorX, i);
                foreach (var point in spec.footprint)
                    pieces.Add(point.y * Zone.Width + point.x, (spec, tiles[index++]));
            }
        }

        internal Tile Decoration(Zone zone, Cell cell)
        {
            if (tiles == null || !pieces.TryGetValue(cell.Y * Zone.Width + cell.X, out var piece)) return null;
            if (observedZone != zone) Observe(zone, null);
            var owner = MorrowfastSceneRuntime.DisclosedFootprintOwner(zone, cell);
            return owner?.GetPart<MorrowfastPropPart>()?.ComponentId == piece.spec.id ? piece.tile : null;
        }

        // Even a single dirty anchor can invalidate a remote piece outside the normal 3x3 redraw.
        internal void IncludeFootprint(Zone zone, int dirtyKey, HashSet<int> draw)
        {
            if (!anchors.TryGetValue(dirtyKey, out int i)) return;
            var spec = specs[i];
            disclosed[i] = CurrentAnchor(zone, spec);
            foreach (var point in spec.footprint) draw.Add(point.y * Zone.Width + point.x);
        }

        private static Entity CurrentAnchor(Zone zone, MorrowfastSceneDefinition.OwnerSpec spec)
        {
            var owner = MorrowfastSceneRuntime.FindOwner(zone, spec.id);
            return MorrowfastSceneRuntime.DisclosedFootprintAnchor(zone, spec, owner) ? owner : null;
        }

        // Visibility and custody can change without movement. Poll only the twelve known anchors;
        // a quiet frame does not enumerate the map or repaint unchanged furniture.
        internal void Observe(Zone zone, Action<int, int, string> dirty)
        {
            if (tiles == null || zone?.ZoneID != MorrowfastSceneRuntime.ZoneID) { observedZone = null; return; }
            bool sameZone = observedZone == zone;
            observedZone = zone;
            for (int i = 0; i < specs.Count; i++)
            {
                var spec = specs[i];
                var current = CurrentAnchor(zone, spec);
                if (sameZone && current != disclosed[i] && dirty != null)
                    dirty(spec.anchorX, spec.anchorY, "Morrowfast furniture visibility");
                disclosed[i] = current;
            }
        }

        public void Dispose()
        {
            if (tiles == null) return;
            foreach (var tile in tiles)
            {
                if (Application.isPlaying) { UnityEngine.Object.Destroy(tile.sprite); UnityEngine.Object.Destroy(tile); }
                else { UnityEngine.Object.DestroyImmediate(tile.sprite); UnityEngine.Object.DestroyImmediate(tile); }
            }
        }
    }
}
