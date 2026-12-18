using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        internal const string Spivenor = "Overworld.16.4.0";

        internal static bool IsSpivenor(Zone zone)
        {
            if (zone?.ZoneID!=Spivenor || !FlatPixelSiteAdmission.IsOrdinarySite(zone,BiomeType.Sodden))
                return false;
            var site=WorldLocationContext.For(zone).WorldMap.GetPOI(16,4);
            return site.Type==POIType.Sinkhole && site.Name=="Spivenor" && string.IsNullOrEmpty(site.Profile);
        }

        internal static bool SpireGroundOwner(Zone zone,Cell cell,Entity owner)
            => IsSpivenor(zone) && (FlatPixelSpreadEnvironmentCatalog.IsEligiblePlant(owner)
                || owner.BlueprintName=="StairsDown" && FlatPixelStumpMaterialsCatalog.OrdinaryWetStair(owner)
                || FlatPixelSinkholeLipCatalog.Canonical(zone,cell,owner));

        // A cleared cell can have no floor entity. Fill only its default
        // black backdrop, never a supplied material or a colored effect.
        internal bool BareSoil(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,ref UnityEngine.Tilemaps.Tile ground)
        {
            if (zone.ZoneID!=Spivenor || flat.Remembered || flat.LocalGround || flat.AmbientBackdrop
                || flat.GroundColor!=UnityEngine.Color.black || zone.TileState.Get(x,y) is { IsEmpty:false })
                return false;
            if (flat.Owner!=null && !(flat.NativeForeground && flat.Owner.BlueprintName is "Player" or "Duckboard")
                && !(flat.Owner.BlueprintName=="SinkholeLip" && RimAt(zone,x,y))) return false;
            ground=At(PeatWorksPalette.Clearing+Pattern(x,y)%8);
            return true;
        }

        static int SpireTree(int x,int y) => PeatWorksPalette.SporeTree+6*(Pattern(x,y)%8);

        // Keep a whole, shorter tree when a canopy would be visibly sliced
        // by a wall, water, cover, an actor, or the edge of the fog.
        static bool CrownSpace(Zone zone,int x,int y)
            => VisibleSource(zone,x,y-1) is { BlueprintName:"Grass" } turf
                && FlatPixelSillRiverCatalog.OrdinaryGrass(turf)
                && zone.TileState.Get(x,y-1) is not { IsEmpty:false };

        // Only join exposed portions of the rim. A foreground occupant, a
        // change of appearance or a break in sight ends the visible ledge.
        static bool RimAt(Zone zone,int x,int y)
            => VisibleSource(zone,x,y) is { BlueprintName:"SinkholeLip" } edge
                && FlatPixelSinkholeLipCatalog.Canonical(zone,zone.GetCell(x,y),edge);

        static int? SpireBody(Zone zone,int x,int y,Entity owner)
        {
            if (owner?.BlueprintName is not ("Tree" or "Bush" or "SinkholeLip")
                || !ReferenceEquals(VisibleSource(zone,x,y),owner)) return null;
            if (FlatPixelSpreadEnvironmentCatalog.IsEligiblePlant(owner))
            {
                if (owner.BlueprintName=="Bush") return PeatWorksPalette.Shrubs+Pattern(x,y)%8;
                return CrownSpace(zone,x,y) ? SpireTree(x,y)+4 : PeatWorksPalette.LowTree+Pattern(x,y)%8;
            }
            if (!FlatPixelSinkholeLipCatalog.Canonical(zone,zone.GetCell(x,y),owner)) return null;
            int mask=(RimAt(zone,x,y-1)?1:0) | (RimAt(zone,x+1,y)?2:0)
                | (RimAt(zone,x,y+1)?4:0) | (RimAt(zone,x-1,y)?8:0);
            return PeatWorksPalette.Rim+16*(Pattern(x,y)%4)+mask;
        }
    }
}
