using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int Russet=Indigo+64, Lane=Russet+64, Mat=Lane+64, Flag=Mat+64,
            Host=Flag+1, Merchant=Host+1, Market=Merchant+1, Locker=Market+1, Basin=Locker+1,
            Stains=Basin+5, Hearth=Stains+12, Kiln=Hearth+4, Shelf=Kiln+8, Apron=Shelf+1,
            Carpet=Apron+11*7, LowScales=Carpet+11*9, ProppedScales=LowScales+1, Frontier=ProppedScales+1;

        bool camp,firstTent;
        int courtX,courtY;

        static bool SettlementSite(Zone z)
        {
            if (z?.ZoneID is not (FirstTentCompositionPlan.ZoneID or WellmeetCompositionPlan.ZoneID
                    or LastCounterCompositionPlan.ZoneID or StillleafSaltVault.ZoneId)
                || !FlatPixelSettlementGroundCatalog.IsSupportedZone(z)) return false;
            var map=WorldLocationContext.For(z).WorldMap;
            if (z.ZoneID==LastCounterCompositionPlan.ZoneID)
                return map.GetBiome(18,18)==BiomeType.Beating && map.GetPOI(18,18).Faction=="SaccharineConcord"
                    && AreaCompositionScope.IsLastCounterSite(map.GetPOI(18,18));
            if (z.ZoneID==StillleafSaltVault.ZoneId)
                return map.GetBiome(15,15)==BiomeType.Beating && map.GetPOI(15,15).Faction=="PaleCuration"
                    && string.IsNullOrEmpty(map.GetPOI(15,15).Profile);
            return z.ZoneID==FirstTentCompositionPlan.ZoneID
                ? map.GetBiome(5,17)==BiomeType.Beating && AreaCompositionScope.IsFirstTentSite(map.GetPOI(5,17))
                : map.GetBiome(8,16)==BiomeType.Beating && AreaCompositionScope.IsWellmeetSite(map.GetPOI(8,16));
        }

        // Only the designed position of the open court. Never locate a host,
        // a working well or a surviving pole through fog.
        void EnterCamp(Zone z)
        {
            firstTent=z.ZoneID==FirstTentCompositionPlan.ZoneID;
            camp=firstTent || z.ZoneID==WellmeetCompositionPlan.ZoneID;
            counter=z.ZoneID==LastCounterCompositionPlan.ZoneID;
            vault=z.ZoneID==StillleafSaltVault.ZoneId;
            outlying=OutlyingFlat(z);
            if(outlying)
            {
                if(!retreat)
                {
                    // The exposed posts and salt pan share three
                    // sprite rows. Memory uses the common sandstone shapes.
                    drawing=new Color32[Width*H*((Count-Scoured+Columns-1)/Columns)];
                    DrawRetreat();
                    retreat=Upload(Scoured,Count);
                    drawing=null;
                }
                return;
            }
            if(counter || vault)
            {
                if(!frontier)
                {
                    DrawFrontier();
                    frontier=Upload(Frontier,Scoured);
                }
                return;
            }
            LoadSupplement(camp?Indigo:Track);
            courtX=40;courtY=12;
            if(!firstTent)return;
            var plan=FirstTentCompositionPlan.Create(z.ZoneID,WorldLocationContext.For(z).WorldSeed);
            courtX=plan.OathX;courtY=plan.OathY;
        }

        static int GuestFloor(Zone zone,Cell c)
        {
            int result=-1;
            foreach(var e in c.Occupants)
            {
                if (e.BlueprintName is not ("Sand" or "RoadStone" or "StoneFloor" or "Floor" or "Grass")
                    || !FlatPixelFallbackCatalog.CurrentOwner(zone,c,e,out _)) continue;
                if (result>0 || !FlatPixelSettlementGroundCatalog.OrdinaryGround(e))return -1;
                result=e.BlueprintName switch
                {
                    "RoadStone"=>Lane,"Sand"=>1,"Grass"=>-1,_=>Mat
                };
            }
            return result;
        }

        internal bool OnCampCourt(int x,int y) => camp && CourtFrame(x,y) >= 0;

        int CourtFrame(int x,int y)
        {
            int dx=x-courtX,dy=y-courtY;
            if(!camp || Math.Abs(dx)>5 || Math.Abs(dy)>(firstTent?4:3))return -1;
            return (firstTent?Carpet:Apron)+(dy+(firstTent?4:3))*11+dx+5;
        }

        void PaintCamp(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Color tint,bool bare)
        {
            if(flat.Remembered)
            {
                if (Fog.ImportingLegacy && flat.LocalGround)
                    Fog.Observe(x,y,flat.GroundKind switch
                    {
                        FlatPixelGreyboxGround.Road=>SeenTerrain.GuestLane,
                        FlatPixelGreyboxGround.Ground=>SeenTerrain.Sand,
                        FlatPixelGreyboxGround.StoneFloor=>SeenTerrain.GuestRoom,
                        _=>SeenTerrain.Unknown
                    });
                return;
            }

            var kind=SeenTerrain.Unknown;
            int floor=Floor(zone,x,y);
            if(floor>0 && (flat.LocalGround || bare || flat.AmbientBackdrop))
            {
                kind=floor==Lane?SeenTerrain.GuestLane:floor==Mat?SeenTerrain.GuestRoom:SeenTerrain.Sand;
                int frame=floor==Mat?-1:CourtFrame(x,y);
                if(frame<0) frame=floor==1?SandAt(x,y):GroundShape(zone,x,y,floor);
                int mask=floor is Lane or Mat?(frame-floor)&15:0;
                int cloth=shelterSheet?ShelterGround(kind,x,y,mask):-1;
                ground=cloth<0?Get(frame):ShelterPiece(cloth);
                tint=bare || flat.AmbientBackdrop?light:tint*light;
            }
            if(shelterSheet && floor==1)
                Saltwork(zone,x,y,flat,ref ground,ref tint);
            var body=Body(zone,x,y,flat);
            if(body)
            {
                front=body;
                if(flat.Owner.BlueprintName=="TentWall")kind=firstTent?SeenTerrain.OathWall:SeenTerrain.GuestWall;
            }
            Fog.Observe(x,y,kind);
        }

        Tile SiteWell(Entity e,in FlatPixelGreyboxCell flat,int basin)
        {
            // The settlement catalog validates the live site and its
            // visual stage. A rejected receipt cannot claim clean water.
            if(!e.HasPart<WellSitePart>())return Get(basin);
            if(!flat.NativeForeground)return null;
            return e.GetPart<WellSitePart>().VisualStage switch
            {
                RepairStage.Fouled=>Get(basin+1), RepairStage.TemporarilyPurified=>Get(basin+2),
                RepairStage.StableRepair=>Get(basin+3), RepairStage.ImprovedWithCaretaker=>Get(basin+4),
                _=>null
            };
        }

        Tile GuestBody(Zone z,int x,int y,in FlatPixelGreyboxCell flat,RenderPart r)
        {
            var e=flat.Owner;
            if(e.HasTag("Item") || e.GetPart<PhysicsPart>() is not {InInventory:null,Equipped:null}
                || e.GetPart<DestructiblePart>() is { Gone:true })return null;
            if(shelterSheet && Disclosed(z,x,y,e))
            {
                var image=WellmeetBody(z,x,y,flat,r);
                if(image)return image;
            }
            int v=Style(x,y)%4;
            switch(e.BlueprintName)
            {
                case "TentWall" when FlatPixelSharedCampClothCatalog.CanonicalCloth(e):
                    return Get(Shape(z,x,y,firstTent?Russet:Indigo));
                case "GuestClothPole" when FlatPixelSharedCampClothCatalog.CanonicalCloth(e):return Get(Flag);
                case "Player" when r.RenderString=="@" && e.HasTag("Player") && flat.NativeForeground:return Get(Hood);
                case "SaltMaster" when r.RenderString=="@" && e.HasTag("Creature"):return Get(Merchant);
                case "TentRightHost" when r.RenderString=="@" && e.HasTag("Creature"):return Get(Host);
                case "Rock" when flat.NativeForeground:return Get(Boulder+Style(x,y)%8);
                case "DryBrush" when FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(e):return Get(Grass+Style(x,y)%12);
                case "StairsDown" when r.RenderString==">" && e.HasPart<StairsDownPart>():return Get(Stair);
                case "WellmeetGuestLocker" when r.RenderString=="=" && e.HasPart<ContainerPart>():return Get(Locker);
                case "PanScales" when r.RenderString=="s" && e.HasPart<PlaceSiteObjectPart>():
                    // Use the published condition, never a settlement lookup from paint.
                    return r.ColorString switch
                    {
                        "&y"=>Get(LowScales),"&W"=>Get(ProppedScales),"&c" or "&Y"=>Get(Market),_=>null
                    };
                case "AlchemyShelf" when r.RenderString=="n" && r.ColorString=="&G":return Get(Shelf);
                case "Well" when r.RenderString=="O" && e.HasPart<WellPart>():
                    return SiteWell(e,flat,Basin);
                case "WellGroundMarker" when r.RenderString=="." && e.HasTag("WellGroundMarker"):
                    return r.ColorString switch
                    {
                        "&g" or "&w"=>Get(Stains+v),"&c"=>Get(Stains+4+v),
                        "&M" or "&C"=>Get(Stains+8+v),_=>null
                    };
                case "OvenGroundMarker" when r.RenderString=="." && e.HasTag("OvenGroundMarker"):
                    return r.ColorString switch
                    {
                        "&K" or "&y"=>Get(Kiln+v),"&R" or "&W" or "&Y"=>Get(Kiln+4+v),_=>null
                    };
                case "CampfireGroundMarker" when FlatPixelSettlementGroundCatalog.OrdinaryScorch(e):
                    return Get(Hearth+v);
                default:return null;
            }
        }
    }
}
