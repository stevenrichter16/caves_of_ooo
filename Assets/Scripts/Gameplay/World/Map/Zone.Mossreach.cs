using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string FenMarker="Grovelands.Mossreach";
        internal GrovelandsCompositionPlan PendingFen;
        public bool HasMossreach { get; private set; }

        // Only a freshly populated wilderness fen is eligible. Move one
        // existing voice onto the bank. Always leave another in the water.
        internal void FinishMossreach()
        {
            var site=PendingFen;
            PendingFen=null;
            if(site?.ZoneID!=ZoneID || UpperLayout!=null ||
               !GrovelandsCompositionPlan.IsWildernessZone(ZoneID) || site.Fen==null) return;
            var fen=site.Fen;
            var rooted=new List<Entity>();
            foreach(var seat in fen.Seats)
            {
                var speaker=GetCell(seat.x,seat.y).Objects.Find(e=>e.BlueprintName=="ChoirTendril");
                if(speaker?.GetPart<ConversationPart>()!=null) rooted.Add(speaker);
            }
            if(rooted.Count<2) return;
            var origin=GetCell(Width/2,Height/2);
            if(origin.BlocksMovement() || Wet(origin)) return;
            var dry=SurfaceReach(origin,dry:true,groundOnly:true);
            var locals=new List<Entity>();
            foreach(var e in GetReadOnlyEntities())
                if(e.BlueprintName=="ChoirTendril" || e.HasPart<StairsDownPart>()) locals.Add(e);

            // Look first for a real fork. The shorter alternative follows
            // one bank, with an open end toward the road and a side stair.
            int first=site.Roll(0,0,92)<50 ? 1 : -1;
            for(int pass=0;pass<3;pass++)
            foreach(var voice in rooted)
            for(int flip=0;flip<2;flip++)
            {
                var source=GetEntityCell(voice);
                int sign=source.Y<Height/2 ? 1 : -1;
                int side=flip==0 ? first : -first;
                if(TryBank(voice,source,side,sign,pass)) return;
            }

            bool Wet(Cell c)=>TileState.Get(c.X,c.Y) is { IsEmpty:false };
            bool Free(int x,int y)
            {
                var c=GetCell(x,y);
                return c!=null && dry.Contains(c) && !c.IsInterior && c.Occupants.Count==1
                    && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass";
            }

            bool TryBank(Entity voice,Cell source,int side,int sign,int pass)
            {
                bool fork=pass==0;
                int cx=source.X, lip=source.Y+sign, row=lip+sign;
                var plan=new UpperLevelLayout();
                var fruit=new List<Entity>();
                bool Cap(int x,int y)
                {
                    if(x<3 || x>=Width-3 || y<2 || y>=Height-2 || site.IsApproach(x,y)) return false;
                    var c=GetCell(x,y);
                    if(!Free(x,y))
                    {
                        if(!dry.Contains(c) || c.IsInterior || c.Objects.Count!=2 || c.Occupants.Count!=2 ||
                           c.Objects[0].BlueprintName!="Grass" || c.Objects[1].BlueprintName!="GroveRedGrowth") return false;
                        fruit.Add(c.Objects[1]);
                    }
                    return plan.TryAddSurface(x,y,UpperSupport.Solid);
                }
                bool Flight(int x,int y,int dx,int dy)
                {
                    if(!plan.TrySupport(x-dx,y-dy,out var under) || under!=UpperSupport.Solid ||
                       (x-dx==cx && y-dy==lip) || !Free(x+dx,y+dy) || !Free(x+2*dx,y+2*dy) ||
                       plan.TrySupport(x+2*dx,y+2*dy,out _)) return false;
                    return plan.TryAddStair(x+dx,y+dy,x,y);
                }

                for(int i=-1;i<=1;i++)
                    if(!Cap(cx+i,lip) || !Cap(cx+i,row)) return false;
                int end=cx+side;
                for(int k=2;k<=(pass==2 ? 2 : 4);k++)
                {
                    int x=cx+side*k;
                    if(fork && fen.Wet(x,row)) break;
                    if(!Cap(x,row)) return false;
                    end=x;
                    if(k<4 && Free(x,lip) && !site.IsApproach(x,lip) && !Cap(x,lip)) return false;
                    if(!fork && k>=3 && Free(x+side,row) && Free(x+2*side,row)) break;
                }
                if(fork)
                {
                    // The boards span only open water. Keep the original
                    // coating and the underpass. Land on a second dry root.
                    int length=0;
                    while(fen.Wet(end+side,row))
                    {
                        end+=side;
                        var c=GetCell(end,row);
                        if(++length>6 || end<3 || end>=Width-3 || c.Occupants.Count!=1 ||
                           !TileState.HasCoating(end,row,"water") || site.IsApproach(end,row) ||
                           !plan.TryAddSurface(end,row,UpperSupport.Span)) return false;
                    }
                    if(length<2) return false;
                    end+=side;
                    if(!Cap(end,row)) return false;
                    // A root may turn toward the road immediately on the
                    // other side of a narrow branch.
                    if(Free(end,row+1) && Free(end-side,row+1) &&
                       !site.IsApproach(end,row+1) && !site.IsApproach(end-side,row+1))
                    {
                        if(!Cap(end,row+1) || !Cap(end-side,row+1) || !Flight(end,row+1,0,1)) return false;
                    }
                    else if(!Cap(end+side,row) || !Cap(end+side,lip) ||
                        !Cap(end,lip) || !Flight(end+side,row,side,0)) return false;
                }
                else if(!Flight(end,row,side,0) && !(sign>0 && Flight(end,row,0,1))) return false;
                if(!Flight(cx-side,System.Math.Max(row,lip),0,1) && !Flight(cx-side,row,-side,0) &&
                   !Flight(cx-side,lip,-side,0)) return false;
                if(!InstallUpperLevel(plan,false,fruit)) return false;

                bool keep=false;
                try
                {
                    var seat=GetCell(cx,lip,WalkLevel.Upper);
                    if(!PlaceEntity(voice,seat)) return false;
                    foreach(var plant in fruit)
                    {
                        var c=GetEntityCell(plant);
                        if(!PlaceEntity(plant,GetCell(c.X,c.Y,WalkLevel.Upper))) return false;
                    }
                    var low=SurfaceReach(origin,dry:true,groundOnly:true);
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    if(!low.Contains(GetCell(0,site.WestY)) || !low.Contains(GetCell(Width-1,site.EastY)) ||
                       !low.Contains(GetCell(site.NorthX,0)) || !low.Contains(GetCell(site.SouthX,Height-1))) return false;
                    foreach(var e in locals)
                    {
                        if(e==voice) continue;
                        var c=GetEntityCell(e);
                        if(e.HasPart<StairsDownPart>()) { if(!low.Contains(c)) return false; }
                        else if(!low.Contains(GetCell(c.X-1,c.Y)) && !low.Contains(GetCell(c.X+1,c.Y))
                            && !low.Contains(GetCell(c.X,c.Y-1)) && !low.Contains(GetCell(c.X,c.Y+1))) return false;
                    }
                    var beside=GetCell(cx,row,WalkLevel.Upper);
                    var top=SurfaceReach(beside,sameLevel:true);
                    foreach(var c in UpperCells)
                    {
                        if(c==seat) continue;
                        if(!top.Contains(c)) return false;
                        if(!plan.TryStair(c.X,c.Y,out var f)) continue;
                        var start=GetCell(f.x,f.y);
                        if(!low.Contains(start) || !low.Contains(GetCell(2*f.x-c.X,2*f.y-c.Y)) ||
                           StepDestination(start,c.X,c.Y)!=c || StepDestination(c,f.x,f.y)!=start) return false;
                    }
                    foreach(var c in UpperCells)
                    {
                        var g=GetCell(c.X,c.Y);
                        if(g.IsFoundation) g.Objects[0].SetIntProperty(FenMarker,1);
                    }
                    RegisterSurfaceAccess(plan,fen:true);
                    keep=true;
                    Diag.Record("worldgen","MossreachOpened",payload:new {zoneId=ZoneID,fork,cells=plan.Count});
                    return true;
                }
                finally
                {
                    if(!keep)
                    {
                        RemoveUnoccupiedSurface(plan);
                        PlaceEntity(voice,source);
                        foreach(var plant in fruit)
                        {
                            var c=GetEntityCell(plant);
                            if(c.Level==WalkLevel.Upper) PlaceEntity(plant,GetCell(c.X,c.Y));
                        }
                    }
                }
            }
        }
    }
}
