using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string StationMarker="Beating.Waystation";
        internal const string StationCloth="Beating.StationCloth";
        internal BeatingCompositionPlan PendingWaystation;
        int StationKind;
        public bool HasWaystation => StationKind!=0;
        public bool IsWaterCourt => StationKind==1;

        internal static bool WaystationFoundation(Cell ground,Entity owner)
            => ground.Objects.Count==1 && owner?.BlueprintName=="Sand" &&
               owner.GetIntProperty(StationMarker) is 1 or 2 && !owner.HasTag("Solid") &&
               !owner.HasTag("Creature") && owner.GetPart<PhysicsPart>()?.Solid!=true;

        // Choose a shoulder after all waysites, wells, camps, approaches and
        // creatures are known. The water and its note always stay downstairs.
        internal void FinishWaystation(EntityFactory factory)
        {
            var site=PendingWaystation;
            PendingWaystation=null;
            if(site==null || site.Formation!=Formation.CaravanRoad || site.ZoneID!=ZoneID ||
               UpperLayout!=null || !factory.Blueprints.ContainsKey("CampAwning")) return;
            var origin=GetCell(Width/2,Height/2);
            if(origin.BlocksMovement()) return;
            var before=SurfaceReach(origin,groundOnly:true);
            var wells=new List<Cell>();
            var caves=new List<Cell>();
            var lane=new HashSet<Cell>();
            foreach(var e in GetReadOnlyEntities())
            {
                var cell=GetEntityCell(e);
                if(e.HasPart<StairsDownPart>()) caves.Add(cell);
                if(e.BlueprintName is "Well" or "Cistern" &&
                   e.GetPart<WellPart>() is { IsUsable:true,HasWater:true }) wells.Add(cell);
                if(e.BlueprintName=="RoadStone" && site.IsRoad(cell.X,cell.Y)) lane.Add(cell);
            }
            if(lane.Count==0) return;
            bool water=wells.Count>0;
            if(water ? !factory.Blueprints.ContainsKey("Waterskin") :
                !factory.Blueprints.ContainsKey("WovenBasket") || !factory.Blueprints.ContainsKey("KnotflaxBandage")) return;

            // Score only dry bare patches beside actual paving. Leave the full
            // width of the passing bay and every marked approach on its own level.
            bool Bare(int x,int y,bool runout=false)
            {
                var c=GetCell(x,y);
                return c!=null && before.Contains(c) && !c.IsInterior && c.Objects.Count==1 &&
                    (c.Objects[0].BlueprintName=="Sand" || runout && c.Objects[0].BlueprintName=="RoadStone") &&
                    (runout || !site.IsRoad(x,y) && !site.IsApproach(x,y)) &&
                    TileState.Get(x,y) is not { IsEmpty:false };
            }
            int width=water ? 5 : 8;
            var choices=new List<(int cost,int x,int y,int side,int depth)>();
            for(int depth=4;depth>=(water ? 3 : 4);depth--)
            for(int y=2;y<=Height-6;y++)
            for(int x=3;x<=Width-width-3;x++)
            {
                int mid=x+width/2,cut=y+depth-2;
                if(!Bare(mid,y+1)) continue;
                // At a well, turn one flight towards the draw point. A long
                // freighting yard instead has side entries at opposite ends.
                int near=99,side=1;
                if(water)
                {
                    foreach(var w in wells)
                    {
                        int dx=w.X<mid ? x-w.X : w.X-x-width+1;
                        int dy=Math.Abs(w.Y-cut);
                        int score=dx+2*dy;
                        if(dx<3 || dx>10 || dy>5 || score>=near) continue;
                        near=score;side=w.X<mid ? -1 : 1;
                    }
                    if(near==99) continue;
                }
                else near=Math.Abs(mid-40)+Math.Abs(y+2-12);
                int gap=99;
                for(int d=1;d<=6;d++)
                {
                    if(lane.Contains(GetCell(mid,y-d)) || lane.Contains(GetCell(mid,y+depth-1+d)) ||
                       lane.Contains(GetCell(x-d,cut)) || lane.Contains(GetCell(x+width-1+d,cut)))
                    { gap=d;break; }
                }
                if(gap>6) continue;
                bool clear=true;
                for(int i=0;i<width && clear;i++)
                for(int j=0;j<depth;j++)
                    if(!Bare(x+i,y+j)) { clear=false;break; }
                // The lifted rear course overlaps the row behind it on screen.
                // Leave cairns, signs and other low landmarks fully visible.
                for(int i=0;i<width && clear;i++)
                    if(GetCell(x+i,y-1).Objects.Count!=1) clear=false;
                if(!clear) continue;
                bool Flight(int i,int dx) => Bare(i+dx,cut) && Bare(i+2*dx,cut,true);
                int right=x+width-1;
                if(!Flight(side==1 ? right : x,side)) continue;
                if(water ? !Bare(mid,y+depth) || !Bare(mid,y+depth+1,true) : !Flight(x,-1)) continue;
                // A water court should lead out to the lane. Never build
                // between a well and the road on the same line of approach.
                int aim=water && lane.Contains(GetCell(mid,y+depth+2)) ? -3 : 0;
                choices.Add((near*2+Math.Abs(gap-3)*3+aim+(depth==3 ? 8 : 0),x,y,side,depth));
            }
            choices.Sort();
            foreach(var option in choices)
                if(TryCourt(option.x,option.y,option.side,option.depth)) return;

            bool TryCourt(int x,int y,int side,int depth)
            {
                var plan=new UpperLevelLayout();
                var sand=new List<Entity>();
                for(int j=0;j<depth;j++)
                for(int i=0;i<width;i++)
                {
                    // Chamfer the front of the water court. The longer court
                    // has an open loading notch and a shorter cloth wing.
                    if(water ? j==3 && (i==0 || i==4) :
                        j==3 && i>=5 || j==0 && i>=6) continue;
                    if(!plan.TryAddSurface(x+i,y+j,UpperSupport.Solid)) return false;
                    sand.Add(GetCell(x+i,y+j).Objects[0]);
                }
                int end=side==1 ? x+width-1 : x,cut=y+depth-2;
                if(!plan.TryAddStair(end+side,cut,end,cut)) return false;
                if(water ? !plan.TryAddStair(x+2,y+depth,x+2,y+depth-1) :
                    !plan.TryAddStair(x-1,y+2,x,y+2)) return false;
                if(!InstallUpperLevel(plan,false,sand)) return false;
                bool kept=false;
                Entity stock=null,sail=null;
                try
                {
                    var low=SurfaceReach(origin,groundOnly:true);
                    foreach(var c in before) if(!c.IsFoundation && !low.Contains(c)) return false;
                    if(!low.Contains(GetCell(0,site.WestY)) || !low.Contains(GetCell(Width-1,site.EastY)) ||
                       !low.Contains(GetCell(site.NorthX,0)) || !low.Contains(GetCell(site.SouthX,Height-1)) ||
                       !low.Contains(GetCell(site.FocalX,site.FocalY))) return false;
                    foreach(var c in caves) if(!low.Contains(c)) return false;
                    foreach(var c in UpperCells)
                        if(plan.TryStair(c.X,c.Y,out var foot) && !low.Contains(GetCell(foot.x,foot.y))) return false;
                    int peg=x+(water ? 2 : 1);
                    sail=FixedCanopy(factory,StationCloth,"caravan sail",
                        "A striped suncloth on a pair of posts. The nine paving stones beneath it shelter travelers from glare and dives.");
                    if(sail==null || !AddEntity(sail,peg,y+1,WalkLevel.Upper)) return false;
                    if(water)
                    {
                        // One traveler's ration, separate from the well's stock.
                        stock=factory.CreateEntity("Waterskin");
                        if(stock?.GetPart<WaterskinPart>() is not WaterskinPart skin || skin.Capacity<1) return false;
                        skin.Charges=1;
                    }
                    else
                    {
                        stock=factory.CreateEntity("WovenBasket");
                        if(stock?.GetPart<ContainerPart>()?.AddItem(factory.CreateEntity("KnotflaxBandage"))!=true) return false;
                    }
                    // Leave the posts and both stair landings clear.
                    int supplyX=water ? peg-(depth==3 ? side : 0) : x+6;
                    if(!AddEntity(stock,supplyX,y+(water ? 2 : 1),WalkLevel.Upper)) return false;
                    var all=SurfaceReach(origin);
                    int shade=0;
                    foreach(var c in UpperCells)
                    {
                        if(!all.Contains(c) || c.BlocksMovement()) return false;
                        if(ShadePart.CoversFromAbove(this,c)) shade++;
                    }
                    if(shade!=9) return false;
                    foreach(var owner in sand) owner.SetIntProperty(StationMarker,water ? 1 : 2);
                    RegisterSurfaceAccess(plan,station:water ? 1 : 2);
                    kept=true;
                    Diag.Record("worldgen","WaystationOpened",payload:new { zoneId=ZoneID, water,x,y });
                    return true;
                }
                finally
                {
                    if(!kept)
                    {
                        if(stock?.SpatialZone==this) RemoveEntity(stock);
                        if(sail?.SpatialZone==this) RemoveEntity(sail);
                        RemoveUnoccupiedSurface(plan);
                    }
                }
            }
        }
    }
}
