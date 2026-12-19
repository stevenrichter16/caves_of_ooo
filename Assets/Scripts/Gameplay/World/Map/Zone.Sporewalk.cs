using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string SporeMarker="Grovelands.Sporewalk";
        internal GrovelandsCompositionPlan PendingWall;
        public bool HasSporewalk { get; private set; }

        // Only the original log can justify this rise. Keep the wall, its
        // breakable corners and the clear strip next to it on the lower floor.
        internal void FinishSporewalk()
        {
            var site=PendingWall;
            PendingWall=null;
            if(site?.ZoneID!=ZoneID || UpperLayout!=null || site.Wall==null ||
                !GrovelandsCompositionPlan.IsWildernessZone(ZoneID)) return;
            var origin=GetCell(Width/2,Height/2);
            if(origin.BlocksMovement() || Wet(origin)) return;
            var logs=new List<Entity>();
            var caves=new List<Cell>();
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.BlueprintName=="HollowLog" && e.HasPart<ContainerPart>()) logs.Add(e);
                if(e.HasPart<StairsDownPart>()) caves.Add(GetEntityCell(e));
            }
            if(logs.Count==0) return;
            var dry=SurfaceReach(origin,dry:true,groundOnly:true);
            var wall=site.Wall;
            // A log just behind a long face rewards cutting through the wall.
            // Do not turn the last step of that shortcut into a foundation.
            bool Face(int x,int y)=>GetCell(x,y)?.Objects.Exists(e=>e.BlueprintName=="FruitingBody")==true;
            bool BehindFace(Cell c)
            {
                foreach(int d in new[]{-2,2})
                {
                    if(Face(c.X,c.Y+d) && Face(c.X-1,c.Y+d) && Face(c.X+1,c.Y+d) ||
                       Face(c.X+d,c.Y) && Face(c.X+d,c.Y-1) && Face(c.X+d,c.Y+1)) return true;
                }
                return false;
            }
            // Prefer a long shoulder at a bend. Only use the shorter shape
            // when a trunk, the road or the next return interrupts the turf.
            logs.Sort((a,b)=>Rank(a).CompareTo(Rank(b)));
            int Rank(Entity e)
            {
                var c=GetEntityCell(e);
                return (site.Roll(c.X,c.Y,202)*Height+c.Y)*Width+c.X;
            }
            // At most four cardinal steps. A neighboring bend on the far
            // side of a living barrier cannot claim this log.
            bool SameSide(int x,int y,Cell start)
            {
                if(x==start.X && y==start.Y) return true;
                if(!dry.Contains(GetCell(x,y))) return false;
                return x!=start.X && SameSide(x+System.Math.Sign(start.X-x),y,start)
                    || y!=start.Y && SameSide(x,y+System.Math.Sign(start.Y-y),start);
            }
            for(int distance=0;distance<=4;distance++)
            foreach(var log in logs)
            {
                var source=GetEntityCell(log);
                if(source.X<3 || source.X>=Width-3 || source.Y<3 || source.Y>=Height-3 || Wet(source) ||
                   source.Objects.Count!=2 || source.Occupants.Count!=2 || source.Objects[0].BlueprintName!="Grass" ||
                   BehindFace(source)) continue;
                // Logs gather on the dry side of a bend. On first generation
                // only, look along the same bank when roots crowd the old spot.
                for(int dx=-distance;dx<=distance;dx++)
                {
                    int step=distance-System.Math.Abs(dx);
                    for(int k=0;k<=(step==0 ? 0 : 1);k++)
                    {
                        int x=source.X+dx,y=source.Y+(k==0 ? step : -step);
                        if(distance>0 && (!Turf(x,y) || wall.Distance(x,y)>4 || !SameSide(x,y,source))) continue;
                        var at=GetCell(x,y);
                        if(wall.Reserved(x,y) || BehindFace(at)) continue;
                        int turn=site.Roll(x,y,203)<50?1:-1;
                        foreach(int length in new[]{5,4})
                        foreach(int dy in new[]{1,-1})
                        for(int i=0;i<length-2;i++)
                        {
                            int offset=turn==1 ? i+1 : length-2-i;
                            if(TryShoulder(log,at,x-offset,length,dy)) return;
                        }
                    }
                }
            }

            bool Wet(Cell c)=>TileState.Get(c.X,c.Y) is { IsEmpty:false };
            bool Open(int x,int y)
            {
                var c=GetCell(x,y);
                return c!=null && dry.Contains(c) && !c.IsInterior && c.Objects.Count==1 &&
                    c.Occupants.Count==1 && c.Objects[0].BlueprintName=="Grass";
            }
            bool Turf(int x,int y)=>x>2 && x<Width-3 && y>2 && y<Height-3 &&
                !wall.Reserved(x,y) && wall.Distance(x,y)<=6 && Open(x,y);

            bool TryShoulder(Entity log,Cell seat,int left,int length,int dy)
            {
                var source=GetEntityCell(log);
                int y=seat.Y+dy,right=left+length-1;
                for(int x=left;x<=right;x++) if(!Turf(x,y)) return false;
                var plan=new UpperLevelLayout();
                for(int x=left;x<=right;x++) plan.TryAddSurface(x,y,UpperSupport.Solid);
                plan.TryAddSurface(seat.X,seat.Y,UpperSupport.Solid);
                // Follow the edge of the fungus beside the log. The narrow
                // ends leave the living wall accessible from both faces.
                foreach(int d in new[]{-1,1})
                for(int x=seat.X+d;x>=left && x<=right;x+=d)
                {
                    if(!Turf(x,seat.Y) || (x==left || x==right) && wall.Distance(x,seat.Y)>3) break;
                    plan.TryAddSurface(x,seat.Y,UpperSupport.Solid);
                }
                if(plan.Count<7) return false;
                // A clear step back from each landing leaves room to turn.
                // A side flight can still fit when a front step meets cover.
                bool Flight(int x,int direction)
                {
                    bool Side()=>Open(x+direction,y) && Open(x+2*direction,y) &&
                        plan.TryAddStair(x+direction,y,x,y);
                    bool Front()=>plan.TrySupport(x,y-1,out _) && Open(x,y+1) && Open(x,y+2)
                        && plan.TryAddStair(x,y+1,x,y);
                    return wall.Distance(x,y)<wall.Distance(x,y+1) ? Front() || Side() : Side() || Front();
                }
                if(!Flight(left,-1) || !Flight(right,1)) return false;
                foreach(var pair in plan.Supports)
                {
                    var (x,v)=pair.Key;
                    if(!plan.TrySupport(x,v-1,out _) && !Open(x,v-1)) return false;
                }
                if(!InstallUpperLevel(plan,false,new List<Entity>{log})) return false;
                bool keep=false;
                try
                {
                    var stump=GetCell(seat.X,seat.Y,WalkLevel.Upper);
                    if(!PlaceEntity(log,stump)) return false;
                    var low=SurfaceReach(origin,dry:true,groundOnly:true);
                    if(!source.IsFoundation && !low.Contains(source)) return false;
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    if(!low.Contains(GetCell(0,site.WestY)) || !low.Contains(GetCell(Width-1,site.EastY)) ||
                       !low.Contains(GetCell(site.NorthX,0)) || !low.Contains(GetCell(site.SouthX,Height-1))) return false;
                    foreach(var c in caves) if(!low.Contains(c)) return false;
                    foreach(var other in logs)
                    {
                        if(other==log) continue;
                        var c=GetEntityCell(other);
                        if(!low.Contains(GetCell(c.X-1,c.Y)) && !low.Contains(GetCell(c.X+1,c.Y)) &&
                           !low.Contains(GetCell(c.X,c.Y-1)) && !low.Contains(GetCell(c.X,c.Y+1))) return false;
                    }
                    var work=GetCell(seat.X,y,WalkLevel.Upper);
                    var top=SurfaceReach(work,sameLevel:true);
                    foreach(var c in UpperCells)
                    {
                        if(c!=stump && !top.Contains(c)) return false;
                        if(!plan.TryStair(c.X,c.Y,out var f)) continue;
                        var start=GetCell(f.x,f.y);
                        if(!low.Contains(start) || !low.Contains(GetCell(2*f.x-c.X,2*f.y-c.Y)) ||
                           !top.Contains(GetCell(2*c.X-f.x,2*c.Y-f.y,WalkLevel.Upper)) ||
                           StepDestination(start,c.X,c.Y)!=c || StepDestination(c,f.x,f.y)!=start) return false;
                    }
                    foreach(var pair in plan.Supports)
                        GetCell(pair.Key.x,pair.Key.y).Objects[0].SetIntProperty(SporeMarker,1);
                    RegisterSurfaceAccess(plan,spore:true);
                    keep=true;
                    Diag.Record("worldgen","SporewalkOpened",payload:new {zoneId=ZoneID,cells=plan.Count});
                    return true;
                }
                finally
                {
                    if(!keep)
                    {
                        RemoveUnoccupiedSurface(plan);
                        if(GetEntityCell(log)!=source) PlaceEntity(log,source);
                    }
                }
            }
        }
    }
}
