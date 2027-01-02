using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // The seeded plan names the yards. It cannot put back a missing
        // timber, a damaged service, a relocated board or a forgotten item.
        private GantryCompositionPlan crossing;
        private int crossingSeed;
        private readonly Texture2D townRoad=Resources.Load<Texture2D>(FlatPixelBeatingMaterialsCatalog.ResourcePath);

        private void PrepareGantry(Zone zone)
        {
            int seed=WorldLocationContext.For(zone).WorldSeed;
            if(crossing!=null && crossingSeed==seed)return;
            crossingSeed=seed;
            crossing=GantryCompositionPlan.Create(zone.ZoneID,seed);
        }

        private GantryCompositionPlan.Room GantryRoom(int x,int y)
        {
            for(int i=0;i<crossing.Rooms.Count;i++)
            {
                var r=crossing.Rooms[i];
                if(x>=r.X && y>=r.Y && x<r.X+r.Width && y<r.Y+r.Height)return r;
            }
            return null;
        }

        static int CurrentRoad(Zone zone,int x,int y)
        {
            bool Here(int u,int v)
            {
                var c=zone.GetCell(u,v);
                if(c is not {IsVisible:true,Explored:true} || c.ParentZone!=zone ||
                    zone.TileState.Get(u,v) is {IsEmpty:false})return false;
                foreach(var owner in c.Occupants)
                    if(owner.BlueprintName=="RoadStone" && FlatPixelFallbackCatalog.CurrentOwner(zone,c,owner,out _) &&
                        FlatPixelSettlementGroundCatalog.OrdinaryGround(owner)) return true;
                return false;
            }
            return (Here(x,y-1)?1:0)|(Here(x+1,y)?2:0)|(Here(x,y+1)?4:0)|(Here(x-1,y)?8:0);
        }

        private int? GantryRule(Zone zone,Entity owner,int x,int y,out SeenTerrain body)
        {
            body=SeenTerrain.Unknown;
            string name=owner.BlueprintName;
            if(name=="Campfire" && FlatPixelFallbackCatalog.CurrentOwner(zone,zone.GetCell(x,y),owner,out _) &&
                FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(owner))
                return Art.THob+(owner.GetPart<ThermalPart>().IsAflame &&
                    !owner.GetPart<FuelPart>().IsExhausted ? 1:0);
            if(!TownFixture(zone,owner,zone.GetCell(x,y),out var r))return null;
            int random=Art.TownGrain(x,y);
            switch(name)
            {
                case "GantryTimberWall":
                case "TentWall":
                    if(!GantryCompositionBuilder.Valid(owner,name))return null;
                    var room=GantryRoom(x,y);
                    bool plan=room!=null && crossing.ObjectAt(x,y)==name;
                    int mask=TownJoins(zone,x,y,name);
                    body=name=="TentWall"?SeenTerrain.GuestWall:SeenTerrain.StoneWall;
                    if(!plan)return (name=="TentWall"?Art.GCloth:Art.GHome)+mask;
                    int centre=room.X+room.Width/2;
                    int dx=x-centre;
                    bool front=y==room.DoorY;
                    bool edge=y==room.Y || y==room.Y+room.Height-1;
                    switch(room.Role)
                    {
                        case "ExchangeFloor":
                            if(edge && !front && dx is >=-5 and <=5 && (mask&10)==10)
                                return Art.GPress+dx+5;
                            return Art.GHoney+mask;
                        case "RegistryOffice":
                            if(edge && !front && dx is >=-4 and <=4 && (mask&10)==10)
                                return Art.GPaper+dx+4;
                            if(front && Math.Abs(dx)==2)return Art.GFolio+(dx<0?0:1);
                            return Art.GRegistry+mask;
                        case "CaravanRest":
                            if(edge && (mask&10)==10)
                            {
                                if(front && Math.Abs(dx) is >=3 and <=8)
                                    return Art.GSail+4*(dx<0?dx+8:dx-3);
                                if(!front && dx is >=-5 and <=6)return Art.GSail+4*((dx+5)%6);
                            }
                            return Art.GCloth+mask;
                        default:return Art.GHome+mask;
                    }
                case "GantryRegistryDesk":
                    return GantryCompositionBuilder.Valid(owner,name)?Art.GDesk:null;
                case "GantryWayboard":
                    return GantryCompositionBuilder.Valid(owner,name)?Art.GBoard:null;
                case "GantryExchangeCounter":
                    if(!GantryCompositionBuilder.Valid(owner,name))return null;
                    int joins=TownJoins(zone,x,y,name);
                    return Art.GCounter+((joins&2)!=0?0:(joins&8)!=0?1:2);
                case "GuestClothPole":
                    if(!GantryCompositionBuilder.Valid(owner,name) ||
                        !FlatPixelSharedCampClothCatalog.CanonicalCloth(owner))return null;
                    return r.ColorString=="&y"?Art.GTear:Art.GPole;
                case "Well":
                    if(r.RenderString!="O" || owner.GetPart<WellPart>() is not { } well || well.ParentEntity!=owner)
                        return null;
                    var pool=owner.GetPart<LiquidPoolPart>();
                    if(pool!=null && (pool.ParentEntity!=owner || pool.LiquidId!="water"))return null;
                    return (pool?.Volume ?? well.Stock)!=0 ? Art.GWell : Art.GEmpty;
                case "TinkersForge":
                    return r.RenderString=="n" && owner.HasPart<ForgePart>()?Art.GBellows:null;
                case "Bed":
                    if(!owner.HasPart<BedPart>() || r.RenderString!="=")return null;
                    return GantryRoom(x,y)?.Role=="CaravanRest"?Art.GRoll+(random&1):Art.TBed+(random&3);
                case "Rock":return GantryCompositionBuilder.Valid(owner,name)?Art.GFlint+(random&1):null;
                case "Bush":return GantryCompositionBuilder.Valid(owner,name)?Art.GScrub+(random&3):null;
                case "Oven":return r.RenderString=="#"?Art.TOven+1:null;
                case "WatchLantern":
                    return r.RenderString=="!"&&owner.HasPart<LightSourcePart>()?
                        Art.TSignal+(WarmLamp(zone,owner,out _)?2:0):null;
                case "SpreadFieldGate":
                case "Hedge":return SillFixture(zone,owner,x,y);
            }
            return Furniture(owner,r,x,y);
        }

        // Keep every new extension below the player and actors. Each short
        // gesture steps back independently from real work, weather and sight.
        private int GantryLip(Zone zone,int x,int y)
        {
            if(x is <33 or >35 || y!=9)return -1;
            if(VisibleSource(zone,34,10,"GantryWayboard") is not {BlueprintName:"GantryWayboard"} q ||
                !GantryCompositionBuilder.Valid(q,q.BlueprintName))return -1;
            if(VisibleSource(zone,34,9)?.BlueprintName!="Grass")return -1;
            return Art.GPoint+3*(y-9)+x-33;
        }

        private void PaintGantry(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            var q=flat.Owner;
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround && Frame(ground,rooms,out int dry) && dry<8)
            {
                if(dry<4)
                {
                    seen=SeenTerrain.Grass;
                    ground=town.Get(Art.CrossTurf(x,y));
                }
                else
                {
                    seen=SeenTerrain.StoneFloor;
                    var room=GantryRoom(x,y);
                    ground=town.Get(Art.CrossFloor(x,y,room));
                }
            }
            else if(flat.LocalGround && Frame(ground,townRoad,out int paid) && paid is 32 or 33)
            {
                seen=SeenTerrain.QuayRoad;
                var room=GantryRoom(x,y);
                int link=CurrentRoad(zone,x,y);
                int surface=Art.CrossRoad(x,y,link);
                if(room!=null && y==room.DoorY && x>room.X && x<room.X+room.Width-1)
                {
                    // Continue the rug only if the matching interior board
                    // is actually disclosed. Keep the width of the trade hall.
                    int inward=y==room.Y?1:-1;
                    var landing=zone.GetCell(x,y+inward);
                    if(landing is {IsVisible:true,Explored:true} &&
                        zone.TileState.Get(x,y+inward) is not {IsEmpty:false})
                    {
                        foreach(var floor in landing.Occupants)
                        {
                            if(floor.BlueprintName!="StoneFloor" ||
                                !FlatPixelFallbackCatalog.CurrentOwner(zone,landing,floor,out _) ||
                                !FlatPixelSettlementGroundCatalog.OrdinaryGround(floor))continue;
                            if(room.Role=="ExchangeFloor")
                                surface=Art.GEntries+x-room.X-1;
                            else if(Math.Abs(x-room.DoorX)<2 && room.Role!="Household")
                                surface=Art.GThreshold+(inward<0?0:3)+x-room.DoorX+1;
                            break;
                        }
                    }
                }
                ground=town.Get(surface);
            }
            if(front && q!=null)
            {
                int resident=PeatWorksFigures.LocalBody(zone,q);
                if(q.BlueprintName=="Player" && PlainForm(q,"@")) front=At(Art.Traveler);
                else if(resident!=0) front=At(Art.Residents+resident-PeatWorksFigures.Watch);
                else if(GantryRule(zone,q,x,y,out var wall) is int piece)
                {
                    front=town.Get(piece);
                    if(wall!=SeenTerrain.Unknown)seen=wall;
                    if(wall!=SeenTerrain.Unknown || q.BlueprintName is "GantryWayboard" or "Well" or "Oven" or
                        "GantryExchangeCounter" or "Hedge" or "GantryRegistryDesk")
                        CourtShade[y*Zone.Width+x]=true;
                }
                else if(q.BlueprintName=="StairsDown" && QuayProp(zone,q) is int step)front=At(step);
            }
            else if(!detail && !front && seen==SeenTerrain.Grass && q?.BlueprintName=="Grass")
            {
                int edge=GantryLip(zone,x,y);
                if(edge>=0)front=town.Get(edge);
            }
            Fog?.Observe(x,y,seen);
        }
    }
}
