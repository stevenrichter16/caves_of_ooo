using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;
using Yard = CavesOfOoo.Rendering.PeatWorksPalette.Shipyard;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        static int PeatJoins(Zone z,int x,int y)
        {
            bool Bank(int i,int j) => VisibleSource(z,i,j) is { BlueprintName:"PeatBank" } e &&
                FlatPixelSoddenTravelCatalog.IsSettlementFixture(e,i,j);
            return (Bank(x,y-1)?1:0)|(Bank(x+1,y)?2:0)|(Bank(x,y+1)?4:0)|(Bank(x-1,y)?8:0);
        }

        private int? YardFixture(Zone z,Entity e,int x,int y)
        {
            var site=z.GetCell(x,y);
            if(!FlatPixelFallbackCatalog.CurrentOwner(z,site,e,out var face))return null;
            int n=Art.TownGrain(x,y);
            if(e.BlueprintName=="Campfire" && FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(e))
                return Art.THob+(BeatingRelief.LiveCampfire(e)?1:0);
            if(e.BlueprintName=="Duckboard" && FlatPixelSoddenTravelCatalog.IsDisclosedBoard(z,site,e,out _))
                return Yard.Walk(x,y,BoardMask(z,x,y));
            if(e.BlueprintName=="Reeds" && FlatPixelSoddenTravelCatalog.IsSettlementFixture(e,x,y))
                return Yard.Rush+4*(n&7);
            if(!TownFixture(z,e,site,out _))return null;
            switch(e.BlueprintName)
            {
                case "SandstoneWall" when FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(e,x,y)>=0:
                    return town.HungFrame(x,y,TownJoins(z,x,y,e.BlueprintName));
                case "PeatBank" when FlatPixelSoddenTravelCatalog.IsSettlementFixture(e,x,y):
                    return Yard.Rim(x,y,PeatJoins(z,x,y));
                case "BoatFrame" when face.RenderString==")" && SumpholdCompositionBuilder.Valid(e,e.BlueprintName):
                    return Yard.Bow+(x<Zone.Width/2?0:1);
                case "TollRolls" when face.RenderString=="I" && SumpholdCompositionBuilder.Valid(e,e.BlueprintName):
                    return Yard.Rolls;
                case "Well" when face.RenderString=="O" && e.GetPart<WellPart>() is {} well && well.ParentEntity==e:
                    var pool=e.GetPart<LiquidPoolPart>();
                    if(pool!=null && (pool.ParentEntity!=e || pool.LiquidId!="water"))return null;
                    return Yard.Pump+((pool?.Volume??well.Stock)==0?1:0);
                case "WatchLantern" when face.RenderString=="!" && e.GetPart<LightSourcePart>()?.ParentEntity==e:
                    return WarmLamp(z,e,out _)?Yard.Watch:Yard.Watch+3;
                case "Oven" when face.RenderString=="#":return Art.TOven+1;
                case "Shrine" when face.RenderString=="_" && e.GetPart<SanctuaryPart>()?.ParentEntity==e:return Yard.Tin;
                case "Crate" when face.RenderString=="0" && e.GetPart<ContainerPart>()?.ParentEntity==e:
                    return Yard.Packing+(y>12?1:0);
                case "Bed" when face.RenderString=="=" && e.GetPart<BedPart>()?.ParentEntity==e:
                    return Yard.Bed+(n&3);
                case "Chair" when face.RenderString=="h" && e.GetPart<ChairPart>()?.ParentEntity==e:return Art.TChair+(n&1);
                case "AlchemyShelf" when VialCabinet(e,face):return Yard.Vials;
                case "WoodenBarrel" when face.RenderString=="0" && e.GetPart<ContainerPart>()?.ParentEntity==e:return Art.TBarrel;
            }
            return null;
        }

        private int HullWork(Zone z,int x,int y)
        {
            if(z.TileState.Get(x,y) is { IsEmpty:false })return -1;
            bool Active(int a,int b)
            {
                var owner=VisibleSource(z,a,b,"BoatFrame");
                return owner?.BlueprintName=="BoatFrame" && YardFixture(z,owner,a,b)!=null;
            }
            if(Active(x,y+1))return Yard.RaisedBow+(x<Zone.Width/2?0:1);
            if(Active(x,y-1))return Yard.Shaving+(x<Zone.Width/2?1:4);
            if(Active(x-1,y))return Yard.Shaving+(x-1<Zone.Width/2?0:3);
            if(Active(x+1,y))return Yard.Shaving+(x+1<Zone.Width/2?2:5);
            return -1;
        }

        void PaintShipyard(Zone z,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround)
            {
                if(Frame(ground,yard,out _))
                {
                    // These are existing maintenance tracks, including the
                    // short return to each open-fronted house.
                    if(Footway(x,y))
                    {
                        int joins=(Footway(x,y-1)?1:0)|(Footway(x+1,y)?2:0)|
                            (Footway(x,y+1)?4:0)|(Footway(x-1,y)?8:0);
                        ground=town.Get(town.HaulingLine(x,y,joins));
                        seen=SeenTerrain.QuayRoad;
                    }
                    else
                    {
                        ground=town.Get(town.YardEarth(x,y));
                        seen=SeenTerrain.Yard;
                    }
                }
                else if(Frame(ground,rooms,out int room) && room is >=4 and <=7)
                {
                    ground=town.Get(town.BoatRoom(x,y));
                    seen=SeenTerrain.StoneFloor;
                }
                else if(Frame(ground,road,out int way) && way is 16 or 17)
                {
                    ground=town.Get(town.HaulingLine(x,y,10));
                    seen=SeenTerrain.QuayRoad;
                }
                else if(flat.GroundKind==FlatPixelGreyboxGround.Water && Frame(ground,canal,out int wave))
                {
                    ground=town.Get(Yard.Water(x,y,wave&15));
                    seen=SeenTerrain.Canal;
                }
            }
            var e=flat.Owner;
            if(front && e!=null)
            {
                int actor=PeatWorksFigures.LocalBody(z,e);
                if(actor!=0)front=At(Art.Residents+actor-PeatWorksFigures.Watch);
                else if(e.BlueprintName=="Player" && PlainForm(e,"@"))front=At(Art.Traveler);
                else if(e.BlueprintName=="SariSnake" && PlainForm(e,"s"))front=At(Art.Snake);
                else if(e.BlueprintName=="StairsDown" && QuayProp(z,e)==Art.Descent)front=At(Art.Descent);
                else if(YardFixture(z,e,x,y) is int mark)
                {
                    if(e.BlueprintName=="Duckboard" && !Frame(front,jetty,out _))mark=-1;
                    if(mark>=0)
                    {
                        front=town.Get(mark);
                        switch(e.BlueprintName)
                        {
                            case "SandstoneWall":seen=SeenTerrain.Sandstone;break;
                            case "Duckboard":seen=SeenTerrain.Duckboard;break;
                            case "PeatBank":seen=SeenTerrain.PeatBank;break;
                        }
                        if(e.GetPart<PhysicsPart>()?.Solid==true)CourtShade[y*Zone.Width+x]=true;
                    }
                }
            }
            if(!detail && e!=null && FlatPixelSoddenTravelCatalog.BoardCover(e) &&
                FlatPixelSoddenTravelCatalog.IsDisclosedBoard(z,z.GetCell(x,y),e,out _))
            {
                seen=SeenTerrain.Duckboard;
                detail=town.Get(Yard.Walk(x,y,BoardMask(z,x,y)));
            }
            // The tall stem belongs to the lower fixture alone. A person or
            // item in front of it keeps the foreground and its own commands.
            if(!detail && seen==SeenTerrain.Yard &&
                (!front && e?.BlueprintName=="Floor" || e!=null && FlatPixelSoddenTravelCatalog.BoardCover(e)))
            {
                int extra=HullWork(z,x,y);
                if(extra>=0)detail=town.Get(extra);
            }
            if(!detail && IsActor(flat) && seen is not (SeenTerrain.Canal or SeenTerrain.Unknown or SeenTerrain.Sandstone))
                detail=At(Art.Footing);
            Fog?.Observe(x,y,seen);
        }
    }
}
