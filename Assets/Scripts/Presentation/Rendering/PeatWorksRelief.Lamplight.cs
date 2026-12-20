using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        internal Tile LampwellPetals(Zone zone)
        {
            // On return from underground the visible matter pass can precede
            // BeginFog. The caller has already checked the cell's visibility.
            if(!PeatWorksRelief.IsLampwellMouth(zone))return null;
            _peatWorks ??= new PeatWorksRelief();
            return _peatWorks.FallenPetals;
        }
    }

    internal sealed partial class PeatWorksRelief
    {
        internal const string LampwellMouth="Overworld.12.3.0";

        internal static bool IsLampwellMouth(Zone zone)
        {
            if (zone?.ZoneID!=LampwellMouth || !FlatPixelSiteAdmission.IsOrdinarySite(zone,BiomeType.Spread))
                return false;
            var poi=WorldLocationContext.For(zone).WorldMap.GetPOI(12,3);
            return poi.Type==POIType.Sinkhole && poi.Name=="Lampwell" && string.IsNullOrEmpty(poi.Profile);
        }

        // Use the actual solid cells, including holes left by connectivity
        // repair. Never infer a wall from the original ellipse or from memory.
        static int? LampwellBody(Zone zone,int x,int y,Entity owner)
        {
            if (owner==null || VisibleSource(zone,x,y)!=owner) return null;
            int v=Pattern(x,y);
            switch (owner.BlueprintName)
            {
                case "SinkholeLip" when FlatPixelSinkholeLipCatalog.Canonical(zone,zone.GetCell(x,y),owner):
                    int mask=(RimAt(zone,x,y-1)?1:0)|(RimAt(zone,x+1,y)?2:0)
                        |(RimAt(zone,x,y+1)?4:0)|(RimAt(zone,x-1,y)?8:0);
                    if (mask==10 && v%4!=0) mask=15+v%4;
                    if (mask==0 && v%3!=0) mask=18+v%3;
                    return PeatWorksPalette.LampRim+mask;
                case "StairsDown" when FieldDescent(owner).HasValue: return PeatWorksPalette.LampSteps;
                case "Tree" when FlatPixelSpreadEnvironmentCatalog.IsEligiblePlant(owner):
                    return PeatWorksPalette.CroftTree+v%5;
                case "Bush" when FlatPixelSpreadEnvironmentCatalog.IsEligiblePlant(owner):
                    return PeatWorksPalette.CroftBrush+v%4;
                case "DryBrush" when FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(owner):
                    return PeatWorksPalette.KindlingTuft+v%4+(owner.GetPart<DestructiblePart>()?.HP<=2?4:0);
                case "SteamVent" when FlatPixelSpreadEnvironmentCatalog.IsEligibleFixture(owner):
                    return PeatWorksPalette.FenVent+(v&1);
                case "CopperPipe": case "PeatBog": return JoinedBank(zone,x,y,owner);
                default: return FieldBody(owner,x,y);
            }
        }

        internal Tile FallenPetals=>At(PeatWorksPalette.PetalDrift);

        void PaintLampwell(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,ref Tile ground,ref Tile front)
        {
            var owner=flat.Owner;
            // Airborne effects, loose petals and temperature keep their own
            // overlay. A liquid coating still owns the underlying material.
            bool turf=!flat.Remembered && owner!=null && HasMarshGrass(zone,owner)
                && zone.TileState.Get(x,y) is not { Coatings: { Count: >0 } };
            Fog.Observe(x,y,turf?SeenTerrain.Grass:SeenTerrain.Unknown);
            if (turf) ground=At(FieldGrass(x,y));
            if (!flat.Remembered && LampwellBody(zone,x,y,owner) is int frame)
                front=At(frame);
        }
    }
}
