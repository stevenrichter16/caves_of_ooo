using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FlatPixelGrovelandsMaterialsCatalog
    {
        // None of these three concrete parts handles Render. Recheck the
        // live types on each use so even a replacement subclass opts out.
        internal static bool PlainGrassParts(Entity owner) =>
            owner?.BlueprintName == "Grass" && owner.Parts.Count == 3 &&
            owner.Parts[0]?.GetType() == typeof(RenderPart) &&
            owner.Parts[1]?.GetType() == typeof(PhysicsPart) &&
            owner.Parts[2]?.GetType() == typeof(ExaminablePart);

        // Exact, live subset of OrdinaryGrass for a sight boundary that can
        // cross several hundred cells at once. Reject extra tags, reordered
        // or replaced parts, subclasses and occupancy changes. The general
        // selector still handles all other plants and every covered floor.
        internal static bool SimpleGrass(Entity owner)
        {
            if (!PlainGrassParts(owner) || owner.Tags.Count != 3) return false;
            var render = (RenderPart)owner.Parts[0];
            var physics = (PhysicsPart)owner.Parts[1];
            return render.ParentEntity == owner && render.Visible && render.RenderLayer == 0 &&
                render.RenderString == "." && render.GlyphVariants == "...,.'`" &&
                string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant) &&
                physics.ParentEntity == owner && !physics.Solid && !physics.Takeable &&
                physics.InInventory == null && physics.Equipped == null &&
                owner.HasTag("Terrain") && owner.HasTag("Vegetation") && owner.HasTag("Plantable");
        }

        // No competing owner or material. Keep the same fallback ink, sight,
        // placement and floor rules, without looking up a glyph we discard.
        internal bool TrySingleBed(Zone zone, int x, int y, out FlatPixelGreyboxCell result)
        {
            result = default;
            var cell = zone.GetCell(x, y);
            if (cell is not { Explored:true, IsFoundation:false } || cell.Objects.Count != 1 ||
                cell.SpatialOwners != null || cell.SpatialAnchors != null ||
                cell.X != x || cell.Y != y || cell.ParentZone != zone || cell.Level != WalkLevel.Ground)
                return false;
            var grass = cell.Objects[0];
            if (!SimpleGrass(grass) || grass.SpatialZone != zone || zone.GetEntityCell(grass) != cell ||
                disposed || selector == null || !selector.Ready(zone) || !admits(zone) ||
                IsBelowSurface(zone) || zone.ZoneID == MarketLandingSite.ZoneID) return false;
            // Recalling a static floor never examines its current coating.
            bool memory = !cell.IsVisible;
            bool wet = false;
            if (!memory && zone.TileState.Get(x, y) is { IsEmpty:false } state)
            {
                // Exactly one unowned permanent coating. Keep covered pools,
                // temporary films, mixtures and hazards on the full selector.
                if (water == null || grass.IntProperties.Count != 0 ||
                    state.Heat != 0 || state.Cold != 0 || state.Charge != 0 ||
                    state.Residues.Count != 0 || !string.IsNullOrEmpty(state.Cloud) ||
                    state.Coatings.Count != 1 ||
                    state.Coatings[0] is not { Id:"water", Turns:ZoneTileState.Permanent } layer ||
                    !string.IsNullOrEmpty(layer.ProjectionOwnerId)) return false;
                wet = true;
            }
            var bed = wet ? WaterAt(zone, x, y) : GrassAt(zone, x, y);
            if (!bed) return false;
            var ink = FlatPixelFallbackCatalog.ForegroundColor((RenderPart)grass.Parts[0]);
            var tint = Color.white;
            if (memory)
            {
                ink *= .35f;
                ink.a = 1;
                tint = new Color(.35f, .35f, .35f, 1);
            }
            result = new FlatPixelGreyboxCell(bed, null, tint, ink, grass,
                FlatPixelGreyboxKind.Ground, wet ? FlatPixelGreyboxGround.Water : FlatPixelGreyboxGround.Ground,
                memory, false, localGround:true);
            return true;
        }

        // A pass can resolve several hundred neighbors at a new sight edge.
        // A two-object plant over grass has no competing deposit or user
        // of the bed. Keep the real selector, current plant checks, actual
        // vine joins and crown. Never remember a previous answer for them.
        internal bool TryDryStand(Zone zone, Cell cell, in FlatPixelGreyboxCell selected,
            out FlatPixelGreyboxCell result)
        {
            result=default;
            var plant=selected.Owner;
            if (selected.Remembered || selected.ForegroundTile is SeasonalStandTile ||
                plant?.BlueprintName is not ("Bush" or "VineWall" or "FruitingBody" or "Tree") ||
                cell.Objects.Count!=2 || cell.SpatialOwners!=null || cell.SpatialAnchors!=null ||
                zone.TileState.Get(cell.X,cell.Y) is { IsEmpty:false } ||
                plant.HasTag("PanRim") || !FlatPixelFallbackCatalog.BasicTerrainParts(plant,allowTimber:true)) return false;
            var grass=cell.Objects[0]==plant ? cell.Objects[1] : cell.Objects[0];
            if (grass?.BlueprintName!="Grass" || grass.HasTag("PanRim") ||
                !FlatPixelFallbackCatalog.BasicTerrainParts(grass) || !Placed(zone,cell,grass) ||
                !OrdinaryGrass(grass) || !ReadyCell(zone,cell.X,cell.Y,out var current) || current != cell ||
                !SelectedForeground(zone,cell,plant,out var top))
                return false;
            var bed=GrassAt(zone,cell.X,cell.Y);
            if (!bed) return false;
            result=new FlatPixelGreyboxCell(bed,top,Color.white,Color.white,plant,selected.Kind,
                FlatPixelGreyboxGround.Ground,false,selected.BlocksMovement,
                nativeForeground:true,localGround:true);
            return true;
        }

        // Only an expanded neighbor can arrive here. This is a new drawing
        // of its own bare grass, including any overhanging branches. No
        // gameplay event, actor, light or fluid can be carried over.
        internal bool TryBareNeighbor(Zone zone, Cell cell, Entity grass, out FlatPixelGreyboxCell result)
        {
            result=default;
            if (grass?.BlueprintName!="Grass" || cell is not { IsVisible:true, Explored:true } ||
                cell.Objects.Count!=1 || cell.Objects[0]!=grass || cell.SpatialOwners!=null ||
                cell.SpatialAnchors!=null || grass.HasTag("PanRim") ||
                zone.TileState.Get(cell.X,cell.Y) is { IsEmpty:false } ||
                !ReadyCell(zone,cell.X,cell.Y,out var actual) || cell!=actual ||
                !FlatPixelFallbackCatalog.BasicTerrainParts(grass) || !Placed(zone,cell,grass) ||
                !OrdinaryGrass(grass)) return false;
            var bed=GrassAt(zone,cell.X,cell.Y);
            if (!bed) return false;
            result=new FlatPixelGreyboxCell(bed,null,Color.white,Color.white,grass,
                FlatPixelGreyboxKind.Ground,FlatPixelGreyboxGround.Ground,false,false,localGround:true);
            return true;
        }
    }
}
