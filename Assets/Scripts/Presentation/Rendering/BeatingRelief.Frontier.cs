using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int PostWall=Frontier, PaleWall=PostWall+64, Haul=PaleWall+64, Depot=Haul+64,
            Archive=Depot+64, Dust=Archive+64, Seal=Dust+48, Chips=Seal+1, BankWell=Chips+4,
            Scorch=BankWell+5, Files=Scorch+4, Indexer=Files+1, Consul=Indexer+1, Freight=Consul+1,
            DoorFrame=Freight+1, Landing=DoorFrame+4;
        bool counter,vault;

        static int DustAt(int x,int y)=>Dust+x%8+(y%6)*8;

        static int FreightFrame(int x,int y,int frame)
        {
            int i=x-37,j=y-11;
            return (uint)i<7 && (uint)j<3?Landing+j*7+i:frame;
        }

        int FrontierFloor(Zone z,Cell c,int x,int y)
        {
            if(z.TileState.Get(x,y) is {IsEmpty:false})return -1;
            int result=-1;
            foreach(var e in c.Occupants)
            {
                if(e.BlueprintName is not ("Sand" or "Floor" or "StoneFloor" or "RoadStone" or "Grass")
                    || !FlatPixelFallbackCatalog.CurrentOwner(z,c,e,out _))continue;
                if(result>0 || !FlatPixelSettlementGroundCatalog.OrdinaryGround(e))return -1;
                if(e.BlueprintName=="Grass")return -1;
                if(e.BlueprintName=="StoneFloor")result=counter?Depot:Archive;
                else if(vault)result=1;
                // A scuffed freight lane across the common open approach of all
                // three formations. It runs out under the notice. No route state.
                else result=(y==12 && x<=56) || (Math.Abs(y-12)<=1 && Math.Abs(x-40)<=3) ? Haul:Dust;
            }
            return result;
        }

        void PaintFrontier(Zone z,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Color tint,bool bare)
        {
            if(flat.Remembered)
            {
                if(Fog.ImportingLegacy && flat.LocalGround)
                    Fog.Observe(x,y,flat.NativeForeground && flat.Owner?.BlueprintName=="SandstoneWall"
                        ? counter?SeenTerrain.CounterWall:SeenTerrain.ArchiveWall
                        : counter?SeenTerrain.FrontierDust:SeenTerrain.Sand);
                return;
            }
            SeenTerrain kind=SeenTerrain.Unknown;
            if(vault && flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Water && ground && ground.sprite)
            {
                // The settlement river sheet is indexed by disclosed dry banks.
                // Unknown neighbors never contribute a bank.
                int banks=(int)ground.sprite.rect.x/W;
                if((uint)banks>=16){Fog.Observe(x,y,SeenTerrain.Unknown);return;}
                ground=Get(Join(Pool,x,y,15^banks));
                // A deep river below chalk-colored rooms. Tint only the
                // underlying clear water, including under a live figure.
                tint*=light*new Color(.74f,.83f,.87f,1);
                kind=SeenTerrain.VaultRiver;
            }
            else if(vault && flat.Owner?.BlueprintName=="WaterPuddle"
                && !flat.NativeForeground && flat.ForegroundTile
                && FlatPixelSillRiverCatalog.ExposedOilyWater(z,x,y,flat.Owner))
            {
                // Show a distinct film over water. Never remember a temporary
                // slick, and leave actors and other coatings to their owners.
                ground=Get(Ripples+Style(x,y));
                front=Get(Join(Slick,x,y,0));
                tint=light;
                kind=SeenTerrain.VaultRiver;
            }
            else if(flat.LocalGround || bare || flat.AmbientBackdrop)
            {
                int floor=Floor(z,x,y);
                if(floor>0)
                {
                    int frame=floor==1?SandAt(x,y):floor==Dust?DustAt(x,y):GroundShape(z,x,y,floor);
                    int slip=vault && shelterSheet && floor==1?SaltYard(x,y):-1;
                    if(vault && shelterSheet && floor==1 && flat.Owner?.BlueprintName!="Sand")
                    {
                        var step=z.GetCell(x,y);
                        foreach(var e in step.Occupants)
                            if(e.BlueprintName=="VillageDoor" && e.GetPart<DoorPart>() is { QuarterTurns:>=0 and <4 } pivot &&
                                pivot.ParentEntity==e && FlatPixelFallbackCatalog.CurrentOwner(z,step,e,out var render) &&
                                render.RenderString is "/" or "+" && string.IsNullOrEmpty(render.VisualID) &&
                                string.IsNullOrEmpty(render.VisualVariant) && string.IsNullOrEmpty(render.GlyphVariants))
                            {
                                slip=IndexSill+(pivot.QuarterTurns&1);
                                break;
                            }
                    }
                    ground=slip>=0?ShelterPiece(slip):Get(floor==Haul?FreightFrame(x,y,frame):frame);
                    tint=bare || flat.AmbientBackdrop?light:tint*light;
                    kind=floor switch
                    {
                        Dust=>SeenTerrain.FrontierDust,Haul=>SeenTerrain.FreightLane,
                        Depot=>SeenTerrain.StoreFloor,Archive=>SeenTerrain.ArchiveFloor,_=>SeenTerrain.Sand
                    };
                }
            }
            var body=Body(z,x,y,flat);
            if(body)
            {
                front=body;
                if(flat.Owner.BlueprintName=="SandstoneWall")
                    kind=counter?SeenTerrain.CounterWall:SeenTerrain.ArchiveWall;
            }
            Fog.Observe(x,y,kind);
        }

        Tile FrontierBody(Zone z,int x,int y,in FlatPixelGreyboxCell flat,RenderPart r)
        {
            var e=flat.Owner;
            if(e.HasTag("Item") || e.GetPart<PhysicsPart>() is not { InInventory:null,Equipped:null }
                || e.GetPart<DestructiblePart>() is { Gone:true })return null;
            if(vault && shelterSheet && !e.HasTag("Player") && string.IsNullOrEmpty(r.GlyphVariants) &&
                FlatPixelFallbackCatalog.CurrentOwner(z,z.GetCell(x,y),e,out _))
            {
                switch(e.BlueprintName)
                {
                    case StillleafSaltVault.CabinetBlueprint when r.RenderString=="=" && r.ColorString=="&W" &&
                        e.GetPart<ContainerPart>() is {} file && file.ParentEntity==e && e.ID==StillleafSaltVault.CabinetId:
                        return file.IsLocked?Get(Files):ShelterPiece(OpenFile);
                    case "Bed" when r.RenderString=="=" && r.ColorString=="&W" && e.GetPart<BedPart>()?.ParentEntity==e:
                        return ShelterPiece(IndexBed);
                    case "Shrine" when r.RenderString=="_" && r.ColorString=="&Y" && r.RenderLayer==2:
                        return ShelterPiece(IndexAltar);
                    case "Well" when r.RenderString=="O" && !e.HasPart<WellSitePart>() &&
                        e.GetPart<WellPart>() is {} well && well.ParentEntity==e:
                        var water=e.GetPart<LiquidPoolPart>();
                        if(water!=null && (water.ParentEntity!=e || water.LiquidId!="water"))return null;
                        return ShelterPiece(IndexWater+((water?.Volume??well.Stock)==0?1:0));
                    case "Oven" when r.RenderString=="#" && r.ColorString=="&K" && r.RenderLayer==1 &&
                        !e.HasPart<OvenSitePart>():
                        return ShelterPiece(Flue+2);
                    case "WatchLantern" when r.RenderString=="!" && r.ColorString=="&K" && r.RenderLayer==1 &&
                        !e.HasPart<LanternSitePart>() && e.GetPart<LightSourcePart>()?.ParentEntity==e:
                        return ShelterPiece(Lantern+(PeatWorksRelief.WarmLamp(z,e,out _)?2:0));
                    case "Chest" when r.RenderString=="=" && r.ColorString=="&w" && r.RenderLayer==1 &&
                        e.GetPart<ContainerPart>()?.ParentEntity==e:
                        return ShelterPiece(IndexBox);
                    case "Sack" when r.RenderString=="u" && r.ColorString=="&w" && r.RenderLayer==1 &&
                        e.GetPart<ContainerPart>()?.ParentEntity==e:
                        return ShelterPiece(IndexSack);
                    case "Oven": case "WatchLantern": case "Chair": case "WoodenBarrel":
                        return ShelterBody(z,x,y,flat,r);
                }
                if(e.HasTag("Creature") && ShelterBody(z,x,y,flat,r) is Tile resident)return resident;
            }
            int v=Style(x,y)%4;
            switch(e.BlueprintName)
            {
                case "Player" when flat.NativeForeground && e.HasTag("Player") && r.RenderString=="@":return Get(Hood);
                case "SandstoneWall" when FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(e,x,y)>=0:
                    return Get(Shape(z,x,y,counter?PostWall:PaleWall));
                case "VillageDoor" when vault && r.RenderString is "/" or "+"
                    && e.GetPart<DoorPart>() is {QuarterTurns:>=0 and <4} door
                    && !e.HasPart<RepairablePart>() && !e.HasPart<SealedLibraryBarrierPart>()
                    && !e.HasPart<MorrowfastDoorPart>():
                    return Get(DoorFrame+2*(door.QuarterTurns&1)+(door.IsClosed?1:0));
                case "Rubble" when counter && r.RenderString=="," && e.HasTag("Terrain"):return Get(Chips+v);
                case "DryBrush" when FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(e):return Get(Grass+Style(x,y)%12);
                case "LastCounterSign" when counter && r.RenderString=="I" && e.HasTag("Furniture"):return Get(Seal);
                case "Crate" when counter && r.RenderString=="0" && e.HasPart<ContainerPart>():return Get(Freight);
                case "SaccharineEnvoy" when counter && r.RenderString=="@" && e.HasTag("Creature"):return Get(Consul);
                case StillleafSaltVault.IndexerBlueprint when vault:return null;
                case "StairsDown" when r.RenderString==">" && e.HasPart<StairsDownPart>():return Get(Stair);
                case "CampfireGroundMarker" when FlatPixelSettlementGroundCatalog.OrdinaryScorch(e):return Get(Scorch+v);
                case "Well" when r.RenderString=="O" && e.HasPart<WellPart>():return SiteWell(e,flat,BankWell);
                default:return null;
            }
        }
    }
}
