using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private TineCompositionPlan lakeside;
        private int lakeSeed;

        private void PrepareTine(Zone zone)
        {
            int seed=WorldLocationContext.For(zone).WorldSeed;
            if(lakeside!=null && lakeSeed==seed)return;
            lakeSeed=seed;
            lakeside=TineCompositionPlan.Create(zone.ZoneID,seed);
        }

        private TineCompositionPlan.Room ShoreRoom(int x,int y)
        {
            for(int i=0;i<lakeside.Rooms.Count;i++)
            {
                var house=lakeside.Rooms[i];
                if(x>=house.X && y>=house.Y && x<house.X+house.Width && y<house.Y+house.Height)
                    return house;
            }
            return null;
        }

        internal static bool ShorePool(Zone zone,int x,int y)
        {
            var c=zone.GetCell(x,y);
            if(c is not {IsVisible:true,Explored:true} || !FlatPixelSillRiverCatalog.PermanentWater(zone.TileState.Get(x,y)))return false;
            bool water=false;
            foreach(var item in c.Occupants)
            {
                if(item.BlueprintName=="WaterPuddle")
                {
                    if(water || !FlatPixelFallbackCatalog.CurrentOwner(zone,c,item,out _) ||
                        !FlatPixelSillRiverCatalog.OrdinaryPool(item))return false;
                    water=true;
                }
                else if(item.HasPart<LiquidPoolPart>() || item.HasTag("Wall"))return false;
            }
            return water;
        }

        private static int ShoreBed(Zone zone,int x,int y)
        {
            int edges=(ShorePool(zone,x,y-1)?1:0)|(ShorePool(zone,x+1,y)?2:0)|
                (ShorePool(zone,x,y+1)?4:0)|(ShorePool(zone,x-1,y)?8:0);
            return edges==0 ? Art.TineSilt(x,y) : Art.LSurf+edges;
        }

        private int? LakeProp(Zone zone,Entity q,int x,int y)
        {
            string bp=q.BlueprintName;
            int n=Art.TownGrain(x,y);
            if(bp=="CrunchyLocket" && q.HasTag("Item") &&
                q.GetPart<PhysicsPart>() is { Takeable:true,InInventory:null,Equipped:null } ph &&
                ph.ParentEntity==q && FlatPixelFallbackCatalog.CurrentOwner(zone,zone.GetCell(x,y),q,out var token) &&
                token.ColorString=="&Y" && PlainForm(q,"*") && q.HasPart<CompleteObjectiveOnTaken>())
                return Art.LCoin;
            if(bp=="Campfire" && FlatPixelFallbackCatalog.CurrentOwner(zone,zone.GetCell(x,y),q,out _) &&
                FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(q))
                return Art.THob+(q.GetPart<ThermalPart>().IsAflame &&
                    !q.GetPart<FuelPart>().IsExhausted ? 1:0);
            if(bp=="Reeds" && TineCompositionBuilder.Valid(q,bp) &&
                FlatPixelFallbackCatalog.CurrentOwner(zone,zone.GetCell(x,y),q,out var stalk) &&
                string.IsNullOrEmpty(stalk.VisualID) && string.IsNullOrEmpty(stalk.VisualVariant) &&
                (string.IsNullOrEmpty(stalk.GlyphVariants)||stalk.GlyphVariants=="|!"))
                return Art.LReed+(n&7);
            if(!TownFixture(zone,q,zone.GetCell(x,y),out var r))return null;
            if(q.BlueprintName=="AlchemyShelf" && VialCabinet(q,r))return Art.TineVials;
            switch(bp)
            {
                case "SandstoneWall":
                    if(!TineCompositionBuilder.Valid(q,bp))return null;
                    int mask=TownJoins(zone,x,y,bp);
                    var room=ShoreRoom(x,y);
                    if(room!=null && lakeside.ObjectAt(x,y)==bp)
                    {
                        int d=x-room.DoorX;
                        bool backed=y!=room.DoorY && (y==room.Y||y==room.Y+room.Height-1);
                        if(backed && (mask&10)==10)
                        {
                            if(room.Role=="ShoreStore" && d is >=-5 and <=5)return Art.LCatch+d+5;
                            if(room.Role=="ScribeRetreat" && d is >=-4 and <=4)return Art.LPapers+d+4;
                            if(room.Role=="LakeHouse" && d is >=-3 and <=3)return Art.LWeave+d+3;
                        }
                        if(y==room.DoorY && Math.Abs(d)==2)
                            return Art.LLintel+2*Art.LakeRoomIndex(room)+(d>0?1:0);
                    }
                    return Art.LWall+mask;
                case "FishingWeir":
                    if(r.RenderString!="w" || q.GetPart<PlaceSiteObjectPart>() is not { } work ||
                        work.ParentEntity!=q)return null;
                    return r.ColorString switch { "&C"=>Art.LTrap, "&W"=>Art.LTrap+1, "&c"=>Art.LTrap+2, _=>null };
                case "Well":
                    if(r.RenderString!="O" || q.GetPart<WellPart>() is not { } w || w.ParentEntity!=q)return null;
                    var liquid=q.GetPart<LiquidPoolPart>();
                    if(liquid!=null && (liquid.ParentEntity!=q || liquid.LiquidId!="water"))return null;
                    return Art.LDraw+((liquid?.Volume ?? w.Stock)==0?1:0);
                case "TinkersForge":
                    return r.RenderString=="n" && q.HasPart<ForgePart>()?Art.TAnvil:null;
                case "Bush": return TineCompositionBuilder.Valid(q,bp)?Art.LBush+(n&3):null;
                case "Tree": return TineCompositionBuilder.Valid(q,bp)?Art.LWillow+(n&3):null;
                case "BoatFrame": return TineCompositionBuilder.Valid(q,bp)?
                    (lakeside.FormationName=="EasternCove"?Art.LKeel:Art.LHull)+HullIndex(x,y):null;
                case "Oven":return r.RenderString=="#"?Art.TOven+1:null;
                case "WatchLantern":return r.RenderString=="!" && q.HasPart<LightSourcePart>()?
                    Art.TSignal+(WarmLamp(zone,q,out _)?2:0):null;
                case "Shrine":return r.RenderString=="_" && q.HasPart<SanctuaryPart>()?Art.LTablet:null;
            }
            return Furniture(q,r,x,y);
        }

        private int HullIndex(int x,int y)
        {
            // Both slips face the same lake in any one village. The
            // maker of each hull keeps a different working pattern.
            for(int i=0;i<lakeside.Profile.Count;i++)
            {
                var site=lakeside.Profile[i];
                if(site.X==x && site.Y==y)return i&1;
            }
            return Art.TownGrain(x,y)&1;
        }

        private void PaintTine(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            var seen=SeenTerrain.Unknown;
            var q=flat.Owner;
            if(flat.LocalGround)
            {
                if(Frame(ground,yard,out _))
                {
                    seen=SeenTerrain.Yard;
                    ground=town.Get(ShoreBed(zone,x,y));
                }
                else if(Frame(ground,rooms,out int dry) && dry is >=4 and <=7)
                {
                    seen=SeenTerrain.StoneFloor;
                    ground=town.Get(Art.TineRoom(x,y,ShoreRoom(x,y)));
                }
                else if(Frame(ground,townRoad,out int way) && way is 32 or 33)
                {
                    seen=SeenTerrain.QuayRoad;
                    ground=town.Get(Art.TineRoad(x,y,CurrentRoad(zone,x,y)));
                }
                else if(flat.GroundKind==FlatPixelGreyboxGround.Water && Frame(ground,canal,out int lake))
                {
                    seen=SeenTerrain.Canal;
                    ground=town.Get(Art.TineWater(x,y,lake&15));
                }
            }

            bool boardFace=q?.BlueprintName=="Duckboard" && Frame(front,travel,out _);
            // Settlement boards normally arrive as foreground. A moving actor
            // or loose item becomes foreground instead. Recover only the
            // disclosed, intact planks, never a board from the original plan.
            bool covered=Frame(detail,travel,out int coveredSlot) && coveredSlot<16 ||
                !detail && FlatPixelSoddenTravelCatalog.BoardCover(q) &&
                FlatPixelSoddenTravelCatalog.IsDisclosedBoard(zone,zone.GetCell(x,y),q,out _);
            if((boardFace||covered) && RealSlip(zone,x,y))
            {
                // Never take the target off a board. Keep the dry planks
                // in the same layer as the original underfoot material.
                int mask=(RealSlip(zone,x,y-1)?1:0)|(RealSlip(zone,x+1,y)?2:0)|
                    (RealSlip(zone,x,y+1)?4:0)|(RealSlip(zone,x-1,y)?8:0);
                bool across=lakeside.FormationName=="EasternCove";
                bool second=across ? y>=Zone.Height/2 : x>=Zone.Width/2;
                int basePart=across?Art.LCross:second?Art.LPitch:Art.LPlank;
                var part=town.Get(across && second ? Art.LChestnut+mask :
                    basePart+16*(Art.TownGrain(x,y)&1)+mask);
                seen=SeenTerrain.Duckboard;
                if(covered)detail=part;
                if(boardFace)front=part;
            }
            if(front && q!=null && !boardFace)
            {
                int body=PeatWorksFigures.LocalBody(zone,q);
                if(q.BlueprintName=="Player" && PlainForm(q,"@"))front=At(Art.Traveler);
                else if(body!=0)front=At(Art.Residents+body-PeatWorksFigures.Watch);
                else if(LakeProp(zone,q,x,y) is int part)
                {
                    front=town.Get(part);
                    if(q.BlueprintName=="SandstoneWall")seen=SeenTerrain.Sandstone;
                    if(q.BlueprintName is "SandstoneWall" or "Tree" or "BoatFrame" or "Reeds" or
                        "Well" or "Oven" or "Crate" or "Bush" or "WatchLantern")CourtShade[y*Zone.Width+x]=true;
                }
                else if(q.BlueprintName=="StairsDown" && QuayProp(zone,q) is int step)front=At(step);
            }
            if(!detail && !boardFace && !covered)
            {
                if(shoreClear(q,front))
                {
                    int extra=LakeOverhang(zone,x,y);
                    if(extra>=0)
                    {
                        if(!front)front=town.Get(extra);
                        else detail=town.Get(extra);
                    }
                }
                // Uprights sit on the end planks. Their upper portions
                // occupy a few pixels of the visible water beyond.
                else if(!front && q?.BlueprintName=="WaterPuddle" && seen==SeenTerrain.Canal &&
                    lakeside.FormationName=="NorthernInlet" && lakeside.ObjectAt(x,y+1)=="Duckboard" &&
                    RealSlip(zone,x,y+1))
                {
                    bool left=lakeside.ObjectAt(x-1,y+1)!="Duckboard";
                    bool right=lakeside.ObjectAt(x+1,y+1)!="Duckboard";
                    detail=town.Get(left!=right?Art.LTie+(left?0:1)+(x>=Zone.Width/2?2:0):Art.LWash);
                }
                else if(!front && q?.BlueprintName=="WaterPuddle" && seen==SeenTerrain.Canal)
                {
                    int side=RealSlip(zone,x-1,y)?1:RealSlip(zone,x+1,y)?3:
                        RealSlip(zone,x,y-1)?2:RealSlip(zone,x,y+1)?0:-1;
                    if(side>=0)detail=town.Get(Art.LWash+4*side);
                }
            }

            static bool shoreClear(Entity owner,Tile face) => !face &&
                owner?.BlueprintName is ("Floor" or "RoadStone") ||
                FlatPixelSoddenTravelCatalog.BoardCover(owner);
            Fog?.Observe(x,y,seen);
        }

        private static bool RealSlip(Zone zone,int x,int y)
        {
            var c=zone.GetCell(x,y);
            if(c is not {IsVisible:true,Explored:true} || c.ParentZone!=zone ||
                zone.TileState.Get(x,y) is {IsEmpty:false})return false;
            foreach(var owner in c.Occupants)
                if(owner.BlueprintName=="Duckboard" &&
                   FlatPixelFallbackCatalog.CurrentOwner(zone,c,owner,out _) &&
                   FlatPixelSoddenTravelCatalog.IsSettlementFixture(owner,x,y))return true;
            return false;
        }

        private int LakeOverhang(Zone zone,int x,int y)
        {
            if(lakeside.FormationName=="EasternCove" || zone.TileState.Get(x,y) is {IsEmpty:false})return -1;
            for(int i=0;i<lakeside.Profile.Count;i++)
            {
                var b=lakeside.Profile[i];
                if(b.Blueprint!="BoatFrame" || b.Y!=y || Math.Abs(x-b.X)!=1)continue;
                if(VisibleSource(zone,b.X,b.Y) is not {BlueprintName:"BoatFrame"} frame ||
                    !TineCompositionBuilder.Valid(frame,"BoatFrame"))continue;
                int offset=2*(i&1)+(x<b.X?0:1);
                bool south=lakeside.FormationName=="SouthernReach";
                if(RealSlip(zone,x,y+(south?1:-1)))return Art.LFoot+offset+(south?4:0);
                return Art.LWing+offset;
            }
            return -1;
        }
    }
}
