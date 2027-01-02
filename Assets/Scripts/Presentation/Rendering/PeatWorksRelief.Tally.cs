using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private int? TallyProp(Zone zone,Entity q,int x,int y)
        {
            var cell=zone.GetCell(x,y);
            if(!FlatPixelFallbackCatalog.CurrentOwner(zone,cell,q,out var face))return null;
            if(q.BlueprintName=="Campfire" && FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(q))
                return Art.THob+(q.GetPart<ThermalPart>().IsAflame && !q.GetPart<FuelPart>().IsExhausted?1:0);
            if(q.BlueprintName=="StairsDown" && QuayProp(zone,q)==Art.Descent)return Art.XDown;
            if(!TownFixture(zone,q,cell,out _))return null;
            switch(q.BlueprintName)
            {
                case "TentWall" when FlatPixelSharedCampClothCatalog.CanonicalCloth(q):
                    return town.TallyMaterial(SeenTerrain.GuestWall,x,y,TownJoins(zone,x,y,q.BlueprintName));
                case "MarketStall" when face.RenderString=="=" && face.ColorString=="&y":
                    return Art.XStall+(x>5?0:1);
                case "Crate" when face.RenderString=="0" && face.ColorString=="&y" &&
                        q.GetPart<ContainerPart>()?.ParentEntity==q:
                    return Art.XCrate+(x+y&3);
                case "Bed" when face.RenderString=="=" && face.ColorString=="&W" &&
                        q.GetPart<BedPart>()?.ParentEntity==q:
                    return Art.XCot+(x%4);
                case "Well" when face.RenderString=="O" && q.GetPart<WellPart>() is {} well && well.ParentEntity==q:
                    var pool=q.GetPart<LiquidPoolPart>();
                    if(pool!=null && (pool.ParentEntity!=q || pool.LiquidId!="water"))return null;
                    return Art.XWater+((pool?.Volume??well.Stock)==0?1:0);
                case "WatchLantern" when face.RenderString=="!" && q.GetPart<LightSourcePart>()?.ParentEntity==q:
                    return WarmLamp(zone,q,out _)?Art.XPostLamp:Art.XPostLamp+3;
                case "AlchemyShelf" when face.RenderString=="n" && face.ColorString=="&G" &&
                        q.GetPart<ContainerPart>()?.ParentEntity==q:
                    return Art.XBottle;
                case "Graveyard" when face.RenderString=="+" && face.ColorString=="&K" &&
                        q.GetPart<ContainerPart>()?.ParentEntity==q:
                    return Art.XStone;
                case "Oven" when face.RenderString=="#" && face.ColorString=="&K":return Art.TOven;
                case "Chest":return null;
            }
            return Furniture(q,face,x,y);
        }

        private void PaintTally(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            SeenTerrain seen=SeenTerrain.Unknown;
            if(flat.LocalGround)
            {
                if(Frame(ground,yard,out _))seen=SeenTerrain.Yard;
                else if(Frame(ground,rooms,out int dry) && dry is >=4 and <=7)seen=SeenTerrain.StoneFloor;
                else if(Frame(ground,townRoad,out int path) && path is 32 or 33)seen=SeenTerrain.QuayRoad;
                if(seen!=SeenTerrain.Unknown)
                    ground=town.Get(town.TallyMaterial(seen,x,y,seen==SeenTerrain.QuayRoad?PackedEdges(zone,x,y):0));
            }
            var q=flat.Owner;
            if(front && q!=null)
            {
                if(q.BlueprintName=="Player" && PlainForm(q,"@"))front=At(Art.Traveler);
                else if(PeatWorksFigures.LocalBody(zone,q) is int body && body!=0)
                    front=At(Art.Residents+body-PeatWorksFigures.Watch);
                else if(TallyProp(zone,q,x,y) is int slot)
                {
                    front=town.Get(slot);
                    if(q.BlueprintName=="TentWall")seen=SeenTerrain.GuestWall;
                    if(!flat.AmbientBackdrop && seen==SeenTerrain.Unknown && !detail &&
                        slot==Art.XDown && !flat.LocalGround &&
                        zone.TileState.Get(x,y) is not { IsEmpty:false })
                    {
                        seen=SeenTerrain.Yard;
                        ground=town.Get(Art.TallySoil(x,y));
                    }
                    if(q.GetPart<PhysicsPart>()?.Solid==true)CourtShade[y*Zone.Width+x]=true;
                }
            }
            if(!detail && IsActor(flat) && seen is SeenTerrain.Yard or SeenTerrain.QuayRoad or SeenTerrain.StoneFloor)
                detail=At(Art.Footing);
            Fog?.Observe(x,y,seen);
        }
    }
}
