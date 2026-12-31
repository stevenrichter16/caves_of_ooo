using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        static readonly int BrushMap = Shader.PropertyToID("_Brush");
        const byte Covered = 10; // 13 and 14 belong to the plant behind a walker.
        Texture2D brushMap;
        bool brushDirty;

        internal readonly RegionalAtmosphere.FootDust Dust = new();

        // Reactions use the committed movement event. An upper walk must
        // never disturb the grass, water or earth on the road below.
        internal void TerrainStep(Entity actor, Zone zone, int x, int y, int nx, int ny,
            AnimatedEntityRenderer actors = null)
        {
            if (zone == null || zone != foliageZone || !RenderingEnabled || !FlatPixelGreyboxEnabled
                || targetWind.z == 0 || actor == null || Mathf.Max(Mathf.Abs(nx-x), Mathf.Abs(ny-y)) != 1
                || zone.GetCell(x,y) == null || zone.GetCell(nx,ny) == null) return;
            var to = zone.GetEntityCell(actor);
            if (to == null || to.X != nx || to.Y != ny || !Walker(actor) || actor.HasTag("Flying")
                || !WorldResourceActions.DisclosedGroundOccupant(actor, zone, to)
                || to.GetTopVisibleObject() != actor) return;
            var from = zone.StepDestination(to,x,y);
            if (from == null || from.Level != to.Level) return;
            bool upper = to.Level == WalkLevel.Upper;
            if (!upper && (ArchwayArt.FootHeight(to) > 0 || ArchwayArt.FootHeight(from) > 0)) return;
            int source = (Zone.Height-1-y)*Zone.Width+x;
            int destination = (Zone.Height-1-ny)*Zone.Width+nx;
            bool small = CellStride.IsSmall(actor);
            if (!upper)
            {
                WaterStep(actor, source, destination, nx-x, y-ny, actors);
                Dust.Step(actor, actors, source, destination, nx-x, ny-y, small);
            }
            float size = small ? .69f : 1f;
            float now = Time.unscaledTime;
            if (from.IsVisible && from.Explored)
                Brush(source, upper, nx-x, y-ny, size*.82f, now, from);
            // The old cell releases first. A bounding animal spends a little
            // longer in the air before pushing through the next clump.
            Brush(destination, upper, nx-x, y-ny, size, now + (small ? .072f : .034f));
        }

        static bool Walker(Entity e) => e != null && !e.HasTag("Corpse") && !e.HasTag("Item")
            && (e.HasTag("Creature") || e.HasTag("Player") || e.HasPart<BrainPart>());

        // A stamp is the bearing, weight and time of the touch. Upload only
        // when someone passes. The presentation clock runs the entire return.
        void Brush(int slot, bool upper, int dx, int dy, float weight, float start, Cell leaving = null)
        {
            var art = windArt[slot];
            byte kind = upper ? art.a : art.g;
            if (kind != Rush && kind != Shrub && kind != Covered+Rush && kind != Covered+Shrub
                && (upper || !IsTurf(art.r)))
            {
                // On loading a save the walker may already cover this plant.
                // The next paint will supply the native frame as they leave.
                if (leaving == null || leaving.IsInterior) return;
                var revealed = leaving.GetTopVisibleObject();
                if (PlantProfile(revealed) is not (Rush or Shrub)
                    || !FlatPixelFallbackCatalog.CurrentOwner(foliageZone, leaving, revealed, out _)) return;
            }
            if (!brushMap)
            {
                // Ground and terrace, followed by the preceding touch on each.
                brushMap = new Texture2D(Zone.Width, 4*Zone.Height, TextureFormat.RGBAFloat, false, true)
                {
                    name = "Footsteps in foliage", hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                ClearBrushMap();
            }
            int x = slot % Zone.Width, row = slot / Zone.Width + (upper ? Zone.Height : 0);
            var last = brushMap.GetPixel(x,row);
            // A quick stride through a cell is one continuous bend. When
            // someone reverses, let the new push pick up the old sway.
            if (leaving != null && last.b > 0 && start-last.a < .24f) return;
            brushMap.SetPixel(x, row+2*Zone.Height, last);
            brushMap.SetPixel(x, row, new Color(dx, dy, weight, start));
            brushDirty = true;
        }

        void ClearBrushMap()
        {
            if (!brushMap) return;
            var pixels = brushMap.GetRawTextureData<Color>();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = default;
            brushDirty = true;
        }

        static bool CoveredGrass(Cell cell, Entity owner)
        {
            if (!Walker(owner)) return false;
            foreach (var floor in cell.Objects)
                if (floor.BlueprintName == "Grass" && floor.IntProperties.Count == 0
                    && !floor.HasPart<LiquidPoolPart>() && FlatPixelFallbackCatalog.CurrentOwner(cell.ParentZone, cell, floor, out _))
                    return true;
            return false;
        }

        // The top owner changes at the start of a step. Retain the exact
        // painted tile, including its native frames, behind the moving body.
        readonly struct Stand
        {
            internal readonly Entity Owner;
            internal readonly Tile Tile;
            internal readonly Color Tint;
            internal Stand(Entity owner, Tile tile, Color tint)
            { Owner = owner; Tile = tile; Tint = tint; }
        }
        readonly Dictionary<int, Stand> stands = new();
        Tilemap undergrowth, upperGrowth, lowLeaves, upperLeaves;
        readonly WindLayer groundBrush = new(), deckBrush = new();
        readonly WindLayer groundTips = new(true), deckTips = new(true);

        // A walker can take the foreground while PaintStand still draws the
        // reeds. A cached stand alone is not proof of visible undergrowth.
        internal Entity CoveredReed(Zone zone, int slot)
            => windArt[slot].g == Covered + Rush && zone == foliageZone
                && RenderingEnabled && FlatPixelGreyboxEnabled
                && stands.TryGetValue(slot, out var stand) && stand.Tile
                && stand.Owner?.BlueprintName == "Reeds" ? stand.Owner : null;

        // A single strip of the same plant sits in front of the ankles.
        // Its material samples the same pose as the leaves behind the body.
        void EnsureBrushLayers(bool upper)
        {
            if (upper)
            {
                if (upperGrowth) return;
                upperGrowth = LeafLayer("Terrace undergrowth", AnimatedEntityRenderer.BodySortingOrder-1);
                upperLeaves = LeafLayer("Terrace leaf tips", AnimatedEntityRenderer.BodySortingOrder+1);
                upperLeaves.transform.localPosition = upperGrowth.transform.localPosition = upperObjects.transform.localPosition;
                upperLeaves.gameObject.SetActive(false);
            }
            else if (!undergrowth)
            {
                undergrowth = LeafLayer("Undergrowth", OverlaySortingOrder-1);
                lowLeaves = LeafLayer("Low leaf tips", AnimatedEntityRenderer.BodySortingOrder+1);
                lowLeaves.gameObject.SetActive(false);
            }
        }

        void PaintStand(Vector3Int pos, Cell cell, in Stand current, byte previous, ref byte kind, bool upper)
        {
            int key = pos.x + Zone.Width * (pos.y + (upper ? Zone.Height : 0));
            bool covered = previous == Covered+Rush || previous == Covered+Shrub;
            var back = upper ? upperGrowth : undergrowth;
            var tips = upper ? upperLeaves : lowLeaves;
            if (!upper && previous==FootFire && back)
            {
                PutUpper(back,pos,null,Color.white);
                PutUpper(tips,pos,null,Color.white);
            }
            if (current.Tile)
            {
                stands[key] = current;
                // Keep the near leaves across the departing foot. The shader
                // fades them out before the next repaint of this cell.
                if (covered && back)
                {
                    PutUpper(back, pos, null, Color.white);
                    PutUpper(tips, pos, current.Tile, current.Tint);
                }
                return;
            }
            bool visitor = current.Owner != null && kind == 0 && cell is { IsInterior:false }
                && WorldResourceActions.DisclosedGroundOccupant(current.Owner, foliageZone, cell);
            // A standing fire can start, burn lower or expire underfoot,
            // including when a save opened with the walker already there.
            // Never carry the last dry silhouette through an ignition.
            if (visitor && !upper && DrawingFlats && _beating.FireUnderfoot(foliageZone,cell) is Tile fuel)
            {
                EnsureBrushLayers(false);
                stands.Remove(key);
                kind=FootFire;
                PutUpper(undergrowth,pos,fuel,Color.white);
                PutUpper(lowLeaves,pos,fuel,Color.white);
                return;
            }
            bool retained=stands.TryGetValue(key, out var old);
            bool fenReed=visitor && !upper && PaintingFen && (!retained || old.Owner.BlueprintName=="Reeds");
            if (fenReed)
            {
                var reed=PeatWorksRelief.ReedUnderfoot(foliageZone,cell);
                if (reed==null && !retained) return;
                old=reed==null ? default : new Stand(reed,_peatWorks.ReedTile(foliageZone,reed,cell.X,cell.Y),Color.white);
                if (old.Tile) stands[key]=old;
            }
            else if (!retained)
            {
                // A saved game can open with the traveller already in the orchard.
                if (!visitor || upperZone != foliageZone || !foliageZone.HasHoneyBank) return;
                foreach (var e in cell.Objects)
                    if (e.BlueprintName == "BerryBush" && FlatPixelFallbackCatalog.CurrentOwner(foliageZone, cell, e, out _))
                    {
                        old = new Stand(e, upperArt.Item(e), current.Tint);
                        break;
                    }
                if (!old.Tile) return;
                stands[key] = old;
            }
            var plant = old.Owner;
            byte response = PlantProfile(plant);
            if (visitor && response is Rush or Shrub && old.Tile
                && FlatPixelFallbackCatalog.CurrentOwner(foliageZone, cell, plant, out _))
            {
                var tile = old.Tile;
                if (plant.BlueprintName == "BerryBush" && (upper || foliageZone.HasHoneyBank) && upperZone == foliageZone)
                    tile = upperArt.Item(plant);
                else if (!fenReed && plant.HasPart<ReedNurseryPart>() && _peatWorks != null)
                    tile = _peatWorks.ReedTile(foliageZone, plant, cell.X, cell.Y);
                if (tile)
                {
                    EnsureBrushLayers(upper);
                    kind = (byte)(Covered + response);
                    var tint = upper ? current.Tint : old.Tint;
                    PutUpper(upper ? upperGrowth : undergrowth, pos, tile, tint);
                    PutUpper(upper ? upperLeaves : lowLeaves, pos, tile, tint);
                    return;
                }
            }
            stands.Remove(key);
            if (covered && back) PutUpper(back, pos, null, Color.white);
            if (tips) PutUpper(tips, pos, null, Color.white);
        }
    }
}
