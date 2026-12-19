using System;
using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string SaltMarker="Beating.SaltShelf";
        internal BeatingCompositionPlan PendingSaltPan;
        public bool HasSaltShelf { get; private set; }

        internal static bool SaltFoundation(Cell ground,Entity owner)
            => ground.Objects.Count==1 && owner?.BlueprintName=="Sand" &&
                owner.GetIntProperty(SaltMarker) is 1 or 2 && !owner.HasTag("Solid") &&
                !owner.HasTag("Creature") && owner.GetPart<PhysicsPart>()?.Solid!=true;

        internal bool WasSaltDeposit(int x,int y)
            => HasSaltShelf && GetCell(x,y)?.Objects is { Count:>0 } cells && cells[0].GetIntProperty(SaltMarker)==2;

        // Only the original vein may reclaim its authored socket on
        // transaction rollback. Normal solid placement stays forbidden.
        internal bool RestoreHarvestSource(Entity source,Cell c)
        {
            if(c.ParentZone!=this) return false;
            bool wood=HasHeartwood && source.BlueprintName=="TepuiboneVein";
            if(c.Level!=WalkLevel.Upper || !wood && (!HasSaltShelf || source.BlueprintName!="PaleSaltVein"))
                return AddEntity(source,c.X,c.Y,c.Level);
            var ground=GetCell(c.X,c.Y);
            if(ground.Objects.Count==0 || ground.Objects[0].GetIntProperty(wood?WoodMarker:SaltMarker)!=2 ||
               c.BlocksMovement() || !surfaceAccess.Remove((c.X,c.Y))) return false;
            try { return AddEntity(source,c.X,c.Y,c.Level); }
            finally { surfaceAccess.Add((c.X,c.Y)); }
        }

        // Only a fresh, fully populated pan is considered. The outcrops, salt
        // trays and chips stay at their original coordinates and keep their IDs.
        internal void FinishSaltPan()
        {
            var site=PendingSaltPan;
            PendingSaltPan=null;
            if (UpperLayout!=null || site==null || site.ZoneID!=ZoneID || site.Formation!=Formation.SaltPan) return;
            var origin=GetCell(Width/2,Height/2);
            if(origin.BlocksMovement()) return;
            var seams=new List<Cell>();
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.BlueprintName!="PaleSaltVein" || e.GetPart<HarvestablePart>()?.YieldBlueprint!="PaleSalt") continue;
                var c=GetEntityCell(e);
                if(site.ObjectAt(c.X,c.Y)=="PaleSaltVein") seams.Add(c);
            }
            if(seams.Count<2) return;
            seams.Sort((a,b)=>a.X!=b.X ? a.X-b.X : a.Y-b.Y);
            // Join close exposures along the same stratum. A long open
            // crossing instead gets opposing shoulders, each worked separately.
            var first=seams[0];
            var last=seams[seams.Count-1];
            var before=SurfaceReach(origin);
            for(int i=1;i<seams.Count;i++)
            {
                var a=seams[i-1];
                var b=seams[i];
                if(b.X-a.X is >=4 and <=9 && Math.Abs(b.Y-a.Y)<=3 && (a.X<40)==(b.X<40)
                    && TryRaise(a,b,false)) return;
            }
            if(last.X-first.X>=30 && TryRaise(first,last,true)) return;
            if(Math.Abs(first.X-40)<Math.Abs(last.X-40)) seams.Reverse();
            foreach(var c in seams) if(TryRaise(c,c,false)) return;

            bool TryRaise(Cell left,Cell right,bool split)
            {
                var plan=new UpperLevelLayout();
                var lift=new List<Entity>();
                if(!Shoulder(left,split ? left : right)) return false;
                if(split && !Shoulder(right,right)) return false;
                if(!InstallUpperLevel(plan,false,lift)) return false;
                var moved=new List<(Entity owner,Cell cell)>();
                bool keep=false;
                try
                {
                    foreach(var e in lift)
                    {
                        // Sand owns the underlying material and save marker.
                        if(e.BlueprintName=="Sand") continue;
                        var c=GetEntityCell(e);
                        if(!PlaceEntity(e,GetCell(c.X,c.Y,WalkLevel.Upper))) return false;
                        moved.Add((e,c));
                    }
                    // First prove the exposed low road with every step up
                    // disabled. Neither the cave nor a second vein can be cut off.
                    var low=SurfaceReach(origin,groundOnly:true);
                    foreach(var c in before) if(!c.IsFoundation && !low.Contains(c)) return false;
                    if(!low.Contains(GetCell(0,site.WestY)) || !low.Contains(GetCell(Width-1,site.EastY)) ||
                       !low.Contains(GetCell(site.NorthX,0)) || !low.Contains(GetCell(site.SouthX,Height-1)) ||
                       !low.Contains(GetCell(site.FocalX,site.FocalY))) return false;
                    foreach(var e in GetReadOnlyEntities())
                        if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e))) return false;

                    var all=SurfaceReach(origin);
                    foreach(var c in UpperCells)
                    {
                        if(!all.Contains(c) && !c.Objects.Exists(e=>e.BlueprintName=="PaleSaltVein")) return false;
                        if(plan.TryStair(c.X,c.Y,out var foot) && !low.Contains(GetCell(foot.x,foot.y))) return false;
                    }
                    foreach(var seam in seams)
                    {
                        var level=seam.IsFoundation ? WalkLevel.Upper : WalkLevel.Ground;
                        bool Work(int dx,int dy)=>all.Contains(GetCell(seam.X+dx,seam.Y+dy,level));
                        if(!Work(-1,0) && !Work(1,0) && !Work(0,-1) && !Work(0,1)) return false;
                    }
                    foreach(var c in UpperCells)
                        GetCell(c.X,c.Y).Objects[0].SetIntProperty(SaltMarker,c.BlocksMovement() ? 2 : 1);
                    RegisterSurfaceAccess(plan,salt:true);
                    keep=true;
                    Diag.Record("worldgen","SaltShelfInstalled",payload:new {zoneId=ZoneID,split,cells=plan.Count});
                    return true;
                }
                finally
                {
                    if(!keep)
                    {
                        RemoveUnoccupiedSurface(plan);
                        foreach(var pair in moved) PlaceEntity(pair.owner,pair.cell);
                    }
                }

                bool Shoulder(Cell a,Cell b)
                {
                    // Follow the deposits. Shorten each end and stop against
                    // existing lanes, installations and non-mineral occupants.
                    bool spur=a==b && (a.X+site.Seed)%3!=0;
                    int x0=a.X-(spur ? 5 : 4),x1=b.X+(spur ? 3 : 4);
                    var top=new HashSet<(int x,int y)>();
                    for(int x=x0;x<=x1;x++)
                    {
                        int mid=a.Y+(int)Math.Round((b.Y-a.Y)*Math.Clamp((x-a.X)/(double)Math.Max(1,b.X-a.X),0,1));
                        int edge=Math.Min(x-x0,x1-x);
                        int north=edge==0 ? 0 : edge<3 ? 1 : 2;
                        int south=edge==0 ? 0 : edge<2 || x>b.X ? 1 : 2;
                        if(spur)
                        {
                            if(x<=a.X-2) mid--;
                            if(x==a.X-2) north--;
                            if(x==a.X+2) south++;
                        }
                        for(int y=mid-north;y<=mid+south;y++)
                        {
                            if(x<3 || x>=Width-3 || y<2 || y>=Height-2 || site.IsApproach(x,y) ||
                               Math.Abs(x-40)<=6 && Math.Abs(y-12)<=4 || TileState.Get(x,y) is { IsEmpty:false }) continue;
                            var c=GetCell(x,y);
                            if(c.Objects.Count==0 || c.Objects[0].BlueprintName!="Sand") continue;
                            bool valid=true;
                            for(int i=1;i<c.Objects.Count;i++)
                            {
                                var e=c.Objects[i];
                                if(e.BlueprintName=="PaleSaltVein" && (c==a || c==b) ||
                                   e.BlueprintName=="SaltCrust" || e.BlueprintName=="Rubble" &&
                                   (BeatingTrace)e.GetIntProperty(BeatingPassageBuilder.Trace) is BeatingTrace.SortingBed or BeatingTrace.Jar) continue;
                                valid=false;break;
                            }
                            if(valid) top.Add((x,y));
                        }
                    }
                    // A clipped column can leave a lone point sticking out
                    // into an otherwise straight rim. Keep deposit sockets.
                    var trim=new List<(int,int)>();
                    foreach(var (x,y) in top)
                        if(!top.Contains((x-1,y)) && !top.Contains((x+1,y))
                            && GetCell(x,y)!=a && GetCell(x,y)!=b) trim.Add((x,y));
                    foreach(var p in trim) top.Remove(p);
                    if(!top.Contains((a.X,a.Y)) || !top.Contains((b.X,b.Y))) return false;

                    // Take only the connected lobe around this seam. All work
                    // cells and both treads must connect even before mining.
                    bool Open(int x,int y)=>top.Contains((x,y)) && !GetCell(x,y).BlocksMovement();
                    var work=new List<(int x,int y)>();
                    var seen=new HashSet<(int,int)>();
                    void Visit(int x,int y)
                    {
                        if(Open(x,y) && seen.Add((x,y))) work.Add((x,y));
                    }
                    Visit(a.X,a.Y+1);
                    if(work.Count==0) Visit(a.X,a.Y-1);
                    if(work.Count==0) Visit(a.X+1,a.Y);
                    for(int i=0;i<work.Count;i++)
                    {
                        var (x,y)=work[i];
                        Visit(x-1,y);Visit(x+1,y);Visit(x,y-1);Visit(x,y+1);
                    }
                    if(work.Count<14 || work.Count+ (a==b ? 1 : 2)!=top.Count) return false;
                    foreach(var pos in work) if(!plan.TryAddSurface(pos.x,pos.y,UpperSupport.Solid)) return false;
                    if(!plan.TryAddSurface(a.X,a.Y,UpperSupport.Solid) ||
                       a!=b && !plan.TryAddSurface(b.X,b.Y,UpperSupport.Solid)) return false;
                    foreach(var (x,y) in top)
                    {
                        var objects=GetCell(x,y).Objects;
                        lift.AddRange(objects);
                    }

                    bool Clear(int x,int y)
                    {
                        var c=GetCell(x,y);
                        return c!=null && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Sand" &&
                            !plan.TrySupport(x,y,out _) && !plan.TryStair(x,y,out _) &&
                            TileState.Get(x,y) is not { IsEmpty:false };
                    }
                    // One flight faces the camera. Prefer a side cut towards
                    // the pan for the other, with a second front cut as fallback.
                    int side=a.X<40 ? 1 : -1;
                    int near=side>0 ? b.X : a.X, far=side>0 ? a.X : b.X;
                    bool Flight(int dx,int dy,int aim,out int stair,int avoid=-100)
                    {
                        int best=int.MaxValue,sy=0;
                        stair=0;
                        foreach(var (x,y) in work)
                        {
                            int score=Math.Abs(x-aim)*4+Math.Abs(y-a.Y);
                            if(score>=best || Math.Abs(avoid-x)<3 || !Open(x-dx,y-dy) || GetCell(x,y).Objects.Count!=1 ||
                               !Clear(x+dx,y+dy) || !Clear(x+2*dx,y+2*dy)) continue;
                            best=score;stair=x;sy=y;
                        }
                        return best!=int.MaxValue && plan.TryAddStair(stair+dx,sy+dy,stair,sy);
                    }
                    return Flight(0,1,far-side,out int front) &&
                        (Flight(side,0,near+4*side,out _,front) || Flight(0,1,near+2*side,out _,front));
                }
            }
        }
    }
}
