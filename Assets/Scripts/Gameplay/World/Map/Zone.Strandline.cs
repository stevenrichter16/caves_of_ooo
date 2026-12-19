using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string ShoreMarker="Beating.Strandline";
        internal BeatingCompositionPlan PendingLens;
        internal int StrandlineKind { get; private set; }
        public bool HasStrandline => StrandlineKind!=0;

        // Before wilderness scatter, set aside just one candidate. Never
        // paint over a late arrival. Fit again against the final occupants.
        internal void ReserveStrandline(BeatingCompositionPlan site)
        {
            if(site.NaturalLens) FindStrandline(site,null);
        }

        // Fit one finite salt exposure to a real, populated shore. The lower
        // way around it must still work if the whole upper floor is occupied.
        internal void FinishStrandline(EntityFactory factory)
        {
            var site=PendingLens;
            PendingLens=null;
            if(site==null || !site.NaturalLens || site.ZoneID!=ZoneID || UpperLayout!=null ||
               !factory.Blueprints.ContainsKey("PaleSaltVein")) return;
            FindStrandline(site,factory);
        }

        void FindStrandline(BeatingCompositionPlan site,EntityFactory factory)
        {
            bool reserve=factory==null;
            var origin=GetCell(Width/2,Height/2);
            if(origin.IsInterior || origin.BlocksMovement() || Wet(origin)) return;
            var dry=reserve ? null : SurfaceReach(origin,dry:true,groundOnly:true);
            int choice=FormationSelector.StableIndex(ZoneID,997)^site.Seed;
            int first=(choice&2)==0 ? 1 : -1;
            for(int pass=0;pass<2;pass++)
            {
                bool arc=((choice+pass)&1)==0;
                for(int shift=0;shift<4;shift++)
                for(int flip=0;flip<2;flip++)
                {
                    int side=flip==0 ? first : -first;
                    if(TryRise(arc,side,shift)) return;
                }
            }

            bool Wet(Cell c)=>TileState.Get(c.X,c.Y) is { IsEmpty:false };
            bool Bare(int x,int y)
            {
                if(x<3 || x>=Width-3 || y<2 || y>=Height-2 || site.IsApproach(x,y) ||
                   Math.Abs(x-40)<=3 && Math.Abs(y-12)<=2) return false;
                var c=GetCell(x,y);
                return (reserve || dry.Contains(c)) && !c.IsInterior && c.Occupants.Count==1 &&
                    c.Objects.Count==1 && c.Objects[0].BlueprintName=="Sand" && !Wet(c);
            }

            bool TryRise(bool arc,int side,int shift)
            {
                var water=site.Basin(arc ? (side<0 ? 0 : 2) : 1);
                int dir=arc ? -side : side;
                int sx=water.x+dir*((int)water.rx+(arc ? 4 : 2)+shift/2);
                int sy=arc ? 6+shift%2 : water.y-shift%2;
                var plan=new UpperLevelLayout();
                var support=new List<Entity>();
                Cell socket;
                bool Cap(int x,int y)
                {
                    if(!Bare(x,y) || !plan.TryAddSurface(x,y,UpperSupport.Solid)) return false;
                    support.Add(GetCell(x,y).Objects[0]);
                    return true;
                }
                bool Flight(int x,int y,int dx,int dy)
                {
                    return Bare(x+dx,y+dy) && Bare(x+2*dx,y+2*dy) &&
                        plan.TrySupport(x-dx,y-dy,out _) && plan.TryAddStair(x+dx,y+dy,x,y);
                }

                if(arc)
                {
                    // The crescent follows the inner end of a northern pool.
                    // Its two horns turn back toward the exposed chalk.
                    int[] inner={-3,-2,-1,0,0,-1,-2};
                    int[] outer={0,1,2,3,3,2,1};
                    for(int row=0;row<inner.Length;row++)
                    for(int i=inner[row];i<=outer[row];i++)
                        if(!Cap(sx+dir*i,sy-4+row)) return false;
                    if(!Flight(sx+dir*2,sy-2,dir,0) || !Flight(sx,sy+2,0,1)) return false;
                    socket=GetCell(sx+dir,sy);
                }
                else
                {
                    // From the south pool a low tongue narrows into the dry
                    // neck between basins. Keep both ends wide enough to turn.
                    int length=9+(choice>>2&1)*2;
                    int Mid(int i)=>sy-(i>=3 ? 1 : 0)-(i>=7 ? 1 : 0);
                    for(int i=0;i<length;i++)
                    {
                        int back=i==0 || i==length-1 || i==7 && length==9 ? 0 : 1;
                        int front=i==length-1 ? 0 : i>=3 && i<=5 ? 2 : 1;
                        for(int y=Mid(i)-back;y<=Mid(i)+front;y++)
                            if(!Cap(sx+dir*i,y)) return false;
                    }
                    if(!Flight(sx+dir*(length-1),Mid(length-1),dir,0) ||
                       !Flight(sx+dir,Mid(1)+1,0,1)) return false;
                    socket=GetCell(sx+dir*4,Mid(4));
                }
                // Keep the shoreline flat and legible on every side. A raised
                // rear edge must never bury a pool, object or work position.
                bool byWater=false;
                foreach(var entry in plan.Supports)
                {
                    var (x,y)=entry.Key;
                    if(!plan.TrySupport(x,y-1,out _) && GetCell(x,y-1).Objects.Count!=1) return false;
                    for(int dx=-1;dx<=1;dx++)
                    for(int dy=-1;dy<=1;dy++)
                        if(site.IsWater(x+dx,y+dy)) return false;
                    if(GetCell(x-dir*3,y).Objects.Exists(e=>e.BlueprintName=="BrinePool") ||
                       GetCell(x-dir*4,y).Objects.Exists(e=>e.BlueprintName=="BrinePool")) byWater=true;
                }
                if(!byWater) return false;
                if(reserve)
                {
                    foreach(var entry in plan.Supports)
                    {
                        var (x,y)=entry.Key;
                        GenReservedCells.Add((x,y));
                        GenReservedCells.Add((x,y-1));
                        if(!plan.TryStair(x,y,out var f)) continue;
                        GenReservedCells.Add(f);
                        GenReservedCells.Add((2*f.x-x,2*f.y-y));
                    }
                    return true;
                }
                if(!InstallUpperLevel(plan,false,support)) return false;
                Entity vein=null;
                bool keep=false;
                try
                {
                    var low=SurfaceReach(origin,dry:true,groundOnly:true);
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    if(!low.Contains(GetCell(0,site.WestY)) || !low.Contains(GetCell(Width-1,site.EastY)) ||
                       !low.Contains(GetCell(site.NorthX,0)) || !low.Contains(GetCell(site.SouthX,Height-1)) ||
                       !low.Contains(GetCell(site.FocalX,site.FocalY))) return false;
                    foreach(var e in GetReadOnlyEntities())
                        if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e))) return false;
                    vein=factory.CreateEntity("PaleSaltVein");
                    if(vein?.GetPart<HarvestablePart>()?.YieldBlueprint!="PaleSalt" ||
                       !AddEntity(vein,socket.X,socket.Y,WalkLevel.Upper)) return false;
                    var source=GetEntityCell(vein);
                    if(!source.BlocksMovement()) return false;
                    // Prove one continuous work floor with the solid seam in
                    // place. After harvest the opened cell joins that floor.
                    var beside=GetCell(source.X+dir,source.Y,WalkLevel.Upper);
                    if(beside==null || beside.BlocksMovement()) return false;
                    var work=SurfaceReach(beside,sameLevel:true);
                    foreach(var c in UpperCells)
                    {
                        if(c==source) continue;
                        if(!work.Contains(c)) return false;
                        if(!plan.TryStair(c.X,c.Y,out var foot)) continue;
                        var start=GetCell(foot.x,foot.y);
                        if(!low.Contains(start) || !low.Contains(GetCell(2*foot.x-c.X,2*foot.y-c.Y)) ||
                           StepDestination(start,c.X,c.Y)!=c || StepDestination(c,foot.x,foot.y)!=start) return false;
                    }
                    StrandlineKind=arc ? 1 : 2;
                    foreach(var sand in support)
                    {
                        sand.SetIntProperty(SaltMarker,GetEntityCell(sand)==socket ? 2 : 1);
                        sand.SetIntProperty(ShoreMarker,StrandlineKind);
                    }
                    RegisterSurfaceAccess(plan,salt:true);
                    keep=true;
                    Diag.Record("worldgen","StrandlineOpened",payload:new {zoneId=ZoneID,arc,cells=plan.Count});
                    return true;
                }
                finally
                {
                    if(!keep)
                    {
                        if(vein!=null && GetEntityCell(vein)!=null) RemoveEntity(vein);
                        RemoveUnoccupiedSurface(plan);
                    }
                }
            }
        }
    }
}
