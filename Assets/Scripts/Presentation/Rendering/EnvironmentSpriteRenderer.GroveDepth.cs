using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal enum GroveSurface : byte
    {
        Closed, Ground, Grass, Water, Foliage, Tree, Crown, Elder
    }

    public partial class EnvironmentSpriteRenderer
    {
        internal GroveImprint GroveFloor => _peatWorks?.FloorPrint;
        // Only a published, current forest canvas can carry poses and
        // ground claims over a stair. Other levels keep their original path.
        internal bool TracksGrove(Zone zone) =>
            zone!=null && zone==foliageZone && _activeFog!=null &&
            _activeFog==_peatWorks?.Fog && _activeFog.Tracks(zone) && GroveFloor?.Clearing.z>0;
        internal byte[] GroveCanopy => _peatWorks?.FloorPrint?.Canopy;
        internal float GroveRayFilter => _peatWorks?.FloorPrint?.RayFilter ?? 0;

        // Only a neighbor added for joins can arrive here. Keep an already
        // empty, dry patch when both the old and new drawings have no join.
        // Still include this key in the fog fringe and upper-floor passes.
        bool KeepsOpenMoss(Zone zone, int key, UnityEngine.Vector3Int pos, Cell cell)
        {
            if (!_paintArt.GroveStand || cell is not { IsVisible:true, Explored:true, IsInterior:false, IsFoundation:false }
                || cell.Objects.Count!=1 || _contact.Cell==cell || _struck.Cell==cell
                || (zone.UpperLayout!=null && zone.GetCell(cell.X,cell.Y,WalkLevel.Upper)!=null)) return false;
            var plants=windArt[pos.y*Zone.Width+pos.x];
            if (plants.r!=(ForestBed|Grass) || plants.g!=0 || plants.b!=0 || plants.a!=0) return false;
            ref readonly var receipt=ref _flatPaintReceipts[key];
            if (receipt.Zone!=zone || receipt.Cell!=cell || !receipt.AuthoredBed || receipt.WaterBed ||
                receipt.Owner!=cell.Objects[0] || receipt.Owner.IntProperties.Count!=0 ||
                zone.LastSeenTerrain[key]!=SeenTerrain.Grass ||
                !_paintArt.GrovelandsMaterials.TryBareNeighbor(zone,cell,receipt.Owner,out var bare) ||
                !_peatWorks.OpenMoss(zone,cell,bare.GroundTile,out var ground)) return false;
            if (_flatStateOwner==null || _flatStateOwner.CurrentZone!=zone ||
                !_claims.ContainsKey(pos) || !_bgClaims.TryGetValue(pos,out var held) ||
                held.Written!=ground || _bgTilemap.GetTile(pos)!=ground) return false;
            var color=_flatStateOwner.ResolveFlatGroundColor(bare.GroundColor,cell.X,cell.Y,true,false);
            return _bgTilemap.GetColor(pos).Equals(color) &&
                _bgTilemap.GetTransformMatrix(pos)==UnityEngine.Matrix4x4.identity &&
                !_overlayTilemap.HasTile(pos) && !_mainTilemap.HasTile(pos) &&
                (!_flatGroundShadowTilemap || !_flatGroundShadowTilemap.HasTile(pos)) &&
                (!_flatGroundDecorationTilemap || !_flatGroundDecorationTilemap.HasTile(pos));
        }

        // Only the root tile belongs to the occupied square. The upper
        // trunk is drawn on a separate mesh that can run off the screen.
        internal UnityEngine.Sprite NearbyRoots(Zone zone, Cell cell)
        {
            if (zone!=foliageZone || !elders || leaves==null || cell.Level!=WalkLevel.Ground ||
                ReferenceEquals(leaves[cell.Y*Zone.Width+cell.X].Elder,null)) return null;
            return elders.GetSprite(new UnityEngine.Vector3Int(cell.X,Zone.Height-1-cell.Y,0));
        }

        // Both full and incremental paints have already resolved the submitted
        // surfaces. Leaves are in zone order, wind and water in tilemap order.
        internal GroveSurface GroveAt(Zone zone, int key, int slot)
        {
            if (zone != foliageZone || !RenderingEnabled || !FlatPixelGreyboxEnabled)
                return GroveSurface.Closed;
            if (leaves != null && !ReferenceEquals(leaves[key].Elder, null))
                return GroveSurface.Elder;
            var art = windArt[slot];
            if (art.g == Crown) return GroveSurface.Crown;
            if (art.g == Tree) return GroveSurface.Tree;
            if (WetSlot(slot)) return GroveSurface.Water;
            if (art.b != 0 || art.g is Herb or Rush or Shrub || art.g == Covered + Rush || art.g == Covered + Shrub)
                return GroveSurface.Foliage;
            return IsTurf(art.r) ? GroveSurface.Grass : GroveSurface.Ground;
        }
    }
}
