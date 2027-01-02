using CavesOfOoo.Core;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;
using Road = CavesOfOoo.Rendering.PeatWorksPalette.EastRoad;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // The lamp is passable. A passing actor must not turn off the wick.
        // Check the installation, not just the component's enabled flag.
        internal static bool EastLamp(Zone zone,Cell cell,Entity post,out bool lit)
        {
            lit=false;
            return zone?.ZoneID==SlipEastLighting.ZoneId && post?.BlueprintName==SlipEastLighting.Blueprint &&
                cell is { IsVisible:true, Explored:true, Level:WalkLevel.Ground } &&
                cell.ShowsOccupant(post) && TownFixture(zone,post,cell,out var face) &&
                face is { RenderString:"!", RenderLayer:1, ColorString:"&K" } &&
                post.GetPart<PhysicsPart>()?.Solid==false &&
                post.GetPart<PlaceConditionLightPart>() is { Condition:SlipEastLighting.Condition,
                    LightsAuthoredGround:true } part && part.ParentEntity==post &&
                part.SiteX==cell.X && part.SiteY==cell.Y && part.TryReadState(zone,out lit);
        }

        private int? SlipFixture(Zone z,Entity e,int x,int y)
        {
            var cell=z.GetCell(x,y);
            if(!FlatPixelFallbackCatalog.CurrentOwner(z,cell,e,out var face))return null;
            if(e.BlueprintName=="Campfire" && FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(e))
                return Art.THob+(BeatingRelief.LiveCampfire(e)?1:0);
            if(e.BlueprintName=="StairsDown" && QuayProp(z,e)==Art.Descent)return Road.Stair;
            if(e.BlueprintName==SlipEastLighting.Blueprint)
                return EastLamp(z,cell,e,out bool lit)?(lit?Road.Wick:Road.Empty):null;
            if(!TownFixture(z,e,cell,out _))return null;
            switch(e.BlueprintName)
            {
                case "Chest":return null;
                case "VineWall" when FlatPixelSillEnvelopeCatalog.ForegroundFrame(e)==0:
                    return Road.Screen(x,y,TownJoins(z,x,y,"VineWall"));
                case "VillageDoor":
                    int door=FlatPixelSillEnvelopeCatalog.ForegroundFrame(e);
                    return door is >=16 and <=19?Road.Exit+door-16:null;
                case "SlipNameWall" when face is { RenderString:"?", ColorString:"&Y", RenderLayer:3 } &&
                    e.GetPart<ReadableDocumentPart>() is {DocumentId:"slip-eastwall"} text &&
                    text.ParentEntity==e && e.GetPart<PhysicsPart>()?.Solid==true:
                    return Road.Chalk;
                case "WatchLantern" when face.RenderString=="!" && e.GetPart<LightSourcePart>()?.ParentEntity==e:
                    return WarmLamp(z,e,out _)?Road.Beacon:Road.Beacon+3;
                case "Well" when face.RenderString=="O" && e.GetPart<WellPart>() is {} well &&
                    well.ParentEntity==e:
                    var pool=e.GetPart<LiquidPoolPart>();
                    if(pool!=null && (pool.ParentEntity!=e || pool.LiquidId!="water"))return null;
                    return (pool?.Volume??well.Stock)==0?Road.EmptyWell:Road.Windlass;
                case "Oven" when face.RenderString=="#":return Art.TOven+1;
                case "TinkersForge" when face is { RenderString:"n", ColorString:"&R", RenderLayer:5 }:
                    return Road.Forge;
                case "AlchemyShelf" when VialCabinet(e,face):return Road.Glass;
            }
            return Furniture(e,face,x,y);
        }

        private void PaintSlip(Zone z,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            var e=flat.Owner;
            var cell=z.GetCell(x,y);
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround && Frame(ground,rooms,out int dry) && dry<8)
            {
                seen=dry<4?SeenTerrain.Yard:SeenTerrain.StoneFloor;
                int floor=dry>=4?Road.Inside(x,y):FlatPixelSillRiverCatalog.VisibleRiver(z,x,y+1)
                    ?Road.Bank(x):Road.Ground(x,y);
                ground=town.Get(floor);
            }
            else if(flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Water &&
                Frame(ground,sillWater,out int edge) && edge<16)
            {
                seen=SeenTerrain.Canal;
                ground=town.Get(Road.Channel(x,y,edge&15));
            }
            if(seen==SeenTerrain.Canal && !front && !detail)detail=FordDetail(z,cell,e);
            if(front && e!=null)
            {
                int body=PeatWorksFigures.LocalBody(z,e);
                if(e.BlueprintName=="Player" && PlainForm(e,"@"))front=At(Art.Traveler);
                else if(body!=0)front=At(Art.Residents+body-PeatWorksFigures.Watch);
                else if(SlipFixture(z,e,x,y) is int part)
                {
                    if(part==Road.Stair && !flat.AmbientBackdrop && !detail && !flat.LocalGround &&
                        z.TileState.Get(x,y) is not { IsEmpty:false })
                        ground=town.Get(Road.Ground(x,y));
                    front=town.Get(part);
                    if(e.BlueprintName=="VineWall")seen=SeenTerrain.GuestWall;
                    if(e.GetPart<PhysicsPart>()?.Solid==true &&
                        e.BlueprintName is "VineWall" or "Well" or "Oven" or "SlipNameWall" or "WatchLantern")
                        CourtShade[y*Zone.Width+x]=true;
                }
            }
            if(!detail && cell!=null && seen==SeenTerrain.Yard && e!=null &&
                FlatPixelSoddenTravelCatalog.BoardCover(e) && FlatPixelFallbackCatalog.CurrentOwner(z,cell,e,out _))
                foreach(var post in cell.Objects)
                    if(EastLamp(z,cell,post,out bool lit))
                    {
                        detail=town.Get(lit?Road.Wick:Road.Empty);
                        break;
                    }
            if(!detail && IsActor(flat) && seen is SeenTerrain.Yard or SeenTerrain.StoneFloor)
                detail=At(Art.Footing);
            Fog?.Observe(x,y,seen);
        }
    }
}
