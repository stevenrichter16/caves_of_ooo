using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public sealed partial class FlatPixelGrovelandsMaterialsCatalog
    {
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
                plant.HasTag("PanRim") || !FlatPixelFallbackCatalog.BasicTerrainParts(plant)) return false;
            var grass=cell.Objects[0]==plant ? cell.Objects[1] : cell.Objects[0];
            if (grass?.BlueprintName!="Grass" || grass.HasTag("PanRim") ||
                !FlatPixelFallbackCatalog.BasicTerrainParts(grass) || !Placed(zone,cell,grass) ||
                !OrdinaryGrass(grass) || !TryResolveForeground(zone,cell.X,cell.Y,plant,out var top))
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
