using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    internal sealed class FlatPixelStockyard : IDisposable
    {
        readonly Tile adult, kit, empty, occupied;
        readonly Tile loaded = Resources.Load<Tile>("Sprites/Live16x24/stocked-drying-rack");

        internal FlatPixelStockyard()
        {
            var sheet = Resources.Load<Texture2D>("Sprites/Live16x24/stockyard");
            if (sheet == null || sheet.width != 48 || sheet.height != 24) return;
            Tile Frame(string name, int x, bool rack = false, Texture2D source = null)
            {
                // Raise the beam above the worker's head when they share a cell.
                var pivot = new Vector2(.5f, rack ? 8f / 24 : .5f);
                var sprite = Sprite.Create(source ?? sheet, new Rect(x, 0, 16, 24), pivot, 16, 0, SpriteMeshType.FullRect);
                var tile = ScriptableObject.CreateInstance<Tile>();
                sprite.name = tile.name = name;
                sprite.hideFlags = tile.hideFlags = HideFlags.HideAndDontSave;
                tile.sprite = sprite;
                tile.flags = TileFlags.None;
                tile.colliderType = Tile.ColliderType.None;
                return tile;
            }
            adult = Frame("Domestic rabbit", 0);
            kit = Frame("Rabbit kit", 16);
            empty = Frame("Empty drying rack", 32, true);
            if (loaded?.sprite?.texture is { width: 16, height: 24 } texture)
                occupied = Frame("Drying meat", 0, true, texture);
        }

        internal Tile Resolve(Entity owner)
        {
            if (owner?.GetPart<RenderPart>() is not { Visible: true } render || !string.IsNullOrEmpty(render.VisualID)
                || !string.IsNullOrEmpty(render.VisualVariant) || !string.IsNullOrEmpty(render.GlyphVariants)) return null;
            if (owner.BlueprintName == "DomesticRabbit" && render.RenderString == "r" && render.ColorString == "&y"
                && owner.HasTag("Creature") && !owner.HasTag("Player") && owner.GetStatValue("Hitpoints") > 0)
                return owner.GetIntProperty("MatureAt", 0) > WorldClock.CurrentTick ? kit : adult;
            if (render.RenderString == "%" && owner.BlueprintName == "PhysicalObject" && owner.HasTag("SaltingRack"))
                return empty;
            if (render.RenderString == "%" && owner.GetPart<DryingRackPart>() is { } rack)
                return rack.Loaded ? occupied ?? loaded : empty;
            return null;
        }

        public void Dispose()
        {
            // The loaded rack is an existing resource asset.
            foreach (var tile in new[] { adult, kit, empty, occupied })
            {
                if (tile == null) continue;
                if (Application.isPlaying) { Object.Destroy(tile.sprite); Object.Destroy(tile); }
                else { Object.DestroyImmediate(tile.sprite); Object.DestroyImmediate(tile); }
            }
        }
    }
}
