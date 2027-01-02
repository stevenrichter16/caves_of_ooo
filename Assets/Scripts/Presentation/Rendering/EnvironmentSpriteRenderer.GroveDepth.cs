using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal enum GroveSurface : byte
    {
        Closed, Ground, Grass, Water, Foliage, Tree, Crown, Elder, Building, Interior, InteriorPost
    }

    public partial class EnvironmentSpriteRenderer
    {
        internal bool HasTown(Zone zone) => zone!=null && zone==foliageZone &&
            _activeFog!=null && _activeFog==_peatWorks?.Fog && _peatWorks.VillagePage &&
            _activeFog.Tracks(zone);

        internal DrownedLedgerCompositionPlan DigAt(Zone zone) => HasTown(zone)?_peatWorks.ActiveDig:null;

        internal bool HasMarket(Zone zone) => zone!=null && zone==foliageZone &&
            _activeFog!=null && _activeFog==_peatWorks?.Fog && _peatWorks.CourtShade!=null &&
            _activeFog.Tracks(zone) && PeatWorksRelief.IsStillcord(zone);

        internal GroveImprint GroveFloor => _peatWorks?.FloorPrint;
        // Only a published, current forest canvas can carry poses and
        // ground claims over a stair. Other levels keep their original path.
        internal bool TracksGrove(Zone zone) =>
            zone!=null && zone==foliageZone && _activeFog!=null &&
            _activeFog==_peatWorks?.Fog && _activeFog.Tracks(zone) && GroveFloor?.Clearing.z>0;
        internal byte[] GroveCanopy => _peatWorks?.FloorPrint?.Canopy;
        internal float GroveRayFilter => _peatWorks?.FloorPrint?.RayFilter ?? 0;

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
            if (_peatWorks?.CourtShade is { } court && court[key] && _activeFog==_peatWorks.Fog)
                return GroveSurface.Building;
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
