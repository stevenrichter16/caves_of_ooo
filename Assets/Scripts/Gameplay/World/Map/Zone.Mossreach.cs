using System;
using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string FenMarker="Grovelands.Mossreach";
        internal GrovelandsCompositionPlan PendingFen;

        // A bank behind a wet neck can be passable to waders yet isolated
        // on foot. Reserve it from later dry-ground placements before the
        // cave builder commits both ends of a descent.
        internal bool[,] DryGroveGround(GrovelandsCompositionPlan site)
        {
            var ground=new bool[Width,Height];
            var dry = SurfaceReach(GetCell(0,site.WestY),dry:true,groundOnly:true);
            foreach(var c in dry) ground[c.X,c.Y]=true;
            return ground;
        }

        public bool HasMossreach { get; private set; }

        sealed class FenBank
        {
            public Cell Seed, Source;
            public Entity Voice;
            public readonly List<Cell> Land=new();
            public readonly List<Cell> Boards=new();
            public readonly List<Entity> Fruit=new();
            public (Cell top,Cell foot) First,Second;
            public int Score;
        }

        // Work from the populated shoreline. A single voice stays in the pool.
        // Where two banks fit, a second harvest must have its own dry return.
        internal void FinishMossreach()
        {
            var site=PendingFen;
            PendingFen=null;
            if(site?.ZoneID!=ZoneID || UpperLayout!=null ||
               !GrovelandsCompositionPlan.IsWildernessZone(ZoneID) || site.Fen==null) return;

            var fen=site.Fen;
            var origin=GetCell(0,site.WestY);
            if(origin.BlocksMovement() || TileState.Get(origin.X,origin.Y) is { IsEmpty:false }) return;
            var dry=SurfaceReach(origin,dry:true,groundOnly:true);
            var locals=new List<Entity>();
            var rooted=new List<Entity>();
            var harvest=new List<Cell>();
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.BlueprintName is "ChoirTendril" or "HollowLog" or "WovenBasket" or "Sack" or "Bedroll"
                    || e.HasPart<StairsDownPart>()) locals.Add(e);
                if(e.BlueprintName!="ChoirTendril" && e.BlueprintName!="GroveRedGrowth") continue;
                var c=GetEntityCell(e);
                if(e.BlueprintName=="ChoirTendril" && fen.Seats.Contains((c.X,c.Y)) &&
                   TileState.HasCoating(c.X,c.Y,"water") && e.GetPart<ConversationPart>()!=null) rooted.Add(e);
                if(e.BlueprintName=="GroveRedGrowth" && dry.Contains(c)) harvest.Add(c);
            }
            if(rooted.Count==0) return;
            // Reuse the ground graph during generation. A shape that cuts a
            // pocket off the road can often give one strip back to the shore.
            // Number each flood instead of rebuilding the reachable set for
            // every proposal. The padded border and wet tiles have stamp -1.
            const int stride=Width+2;
            var marks=new int[stride*(Height+2)];
            var pending=new int[dry.Count];
            int Index(Cell c)=>(c.Y+1)*stride+c.X+1;
            Array.Fill(marks,-1);
            foreach(var c in dry) marks[Index(c)]=0;
            int stamp=0;
            bool Reached(Cell c)=>c!=null && marks[Index(c)]==stamp;
            int Remaining(HashSet<Cell> covered)
            {
                ++stamp;
                foreach(var c in covered) marks[Index(c)]=-1;
                pending[0]=Index(origin);
                marks[pending[0]]=stamp;
                int n=1;
                void Enqueue(int i)
                {
                    if(marks[i]<0 || marks[i]==stamp) return;
                    marks[i]=stamp;
                    pending[n++]=i;
                }
                for(int k=0;k<n;k++)
                {
                    int at=pending[k];
                    Enqueue(at-1); Enqueue(at+1); Enqueue(at-stride); Enqueue(at+stride);
                }
                foreach(var c in covered) marks[Index(c)]=0;
                return dry.Count-n-covered.Count;
            }

            var candidates=new List<FenBank>();
            var steps=new (int x,int y)[]{(1,0),(-1,0),(0,1),(0,-1)};
            if(rooted.Count>1)
                foreach(var e in rooted)
                {
                    var c=GetEntityCell(e);
                    Propose(GetCell(c.X,c.Y+(c.Y<Height/2 ? 1 : -1)),e,c);
                }
            foreach(var c in harvest) Propose(c,null,null);
            if(OpenBanks()) return;

            // A crowded inside bend may have no room for two clear flights.
            // Follow the same shore to the nearest usable shoulder. Only move
            // a real plant, never across water. A failed fit leaves it home.
            var ends=new Queue<(Cell home,Cell at,int distance)>();
            var visited=new HashSet<Cell>();
            foreach(var c in harvest)
                if(Usable(c) && visited.Add(c)) ends.Enqueue((c,c,0));
            while(ends.Count>0)
            {
                var (home,at,distance)=ends.Dequeue();
                if(distance<12)
                    foreach(var d in steps)
                    {
                        var next=GetCell(at.X+d.x,at.Y+d.y);
                        if(dry.Contains(next) && fen.Distance(next.X,next.Y)<=7 && visited.Add(next))
                            ends.Enqueue((home,next,distance+1));
                    }
                if(at==home || !Clear(at) || !Usable(at) || fen.Distance(at.X,at.Y)>5) continue;
                var plant=home.Objects[1];
                if(!PlaceEntity(plant,at)) continue;
                candidates.Clear();
                Propose(at,null,null,true);
                if(OpenBanks()) return;
                PlaceEntity(plant,home);
            }

            bool OpenBanks()
            {
                candidates.Sort((a,b)=>b.Score.CompareTo(a.Score));
                foreach(var first in candidates)
                {
                    foreach(var second in candidates)
                    {
                        if(second.Voice!=null || second.Land.Count<10 ||
                           Distance(first.Seed,second.Seed)<17) continue;
                        if(TryOpen(first,second)) return true;
                    }
                    if(TryOpen(first,null)) return true;
                }
                return false;
            }

            int Distance(Cell a,Cell b)=>Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y);

            bool Clear(Cell c)=>c!=null && dry.Contains(c) && !c.IsInterior && c.Occupants.Count==1 &&
                c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass";

            bool Usable(Cell c)
            {
                if(c==null || c.X<3 || c.X>=Width-3 || c.Y<2 || c.Y>=Height-2 || site.IsApproach(c.X,c.Y))
                    return false;
                return Clear(c) || dry.Contains(c) && !c.IsInterior && c.Occupants.Count==2 &&
                    c.Objects.Count==2 && c.Objects[0].BlueprintName=="Grass" && c.Objects[1].BlueprintName=="GroveRedGrowth";
            }

            void Propose(Cell seed,Entity voice,Cell source,bool narrow=false)
            {
                if(!Usable(seed) || voice!=null && !Clear(seed)) return;
                // Let each bend set the width. Try a narrow shoulder when a
                // long bank would close a path beside a shelf or a resident.
                int roll=site.Roll(seed.X,seed.Y,92);
                for(int pass=0;pass<(narrow?4:3);pass++)
                {
                    int radius=pass==0 ? 6+roll%4 : pass==1 ? 4 : pass==2 ? 2 : 3;
                    int depth=4-pass;
                    var b=new FenBank{Seed=seed,Source=source,Voice=voice};
                    var cells=new HashSet<Cell>();
                    void Grow(Cell root,int length)
                    {
                        int start=b.Land.Count;
                        cells.Add(root);
                        b.Land.Add(root);
                        for(int k=start;k<b.Land.Count;k++)
                        {
                            var c=b.Land[k];
                            foreach(var d in steps)
                            {
                                var q=GetCell(c.X+d.x,c.Y+d.y);
                                if(cells.Contains(q) || !Usable(q)) continue;
                                int x=Math.Abs(q.X-root.X), y=Math.Abs(q.Y-root.Y);
                                if(x>length || y>depth || x+y>length+1 || fen.Distance(q.X,q.Y)>(narrow ? 5 : depth+1)) continue;
                                cells.Add(q);
                                b.Land.Add(q);
                            }
                        }
                    }
                    Grow(seed,radius);
                    if(b.Land.Count<6) continue;
                    if(pass<2) Cross();
                    if(!Trim() || !Flights()) continue;
                    Smooth();
                    if(b.Boards.Count>0)
                    {
                        var left=b.Boards[0]; var right=b.Boards[b.Boards.Count-1];
                        if(!cells.Contains(GetCell(Math.Min(left.X,right.X)-1,left.Y)) ||
                           !cells.Contains(GetCell(Math.Max(left.X,right.X)+1,left.Y))) continue;
                    }
                    foreach(var c in b.Land) if(c.Objects.Count==2) b.Fruit.Add(c.Objects[1]);
                    b.Score=(voice!=null ? 200 : 0)+(b.Boards.Count>0 ? 70 : 0)+
                        b.Fruit.Count*18+Math.Min(b.Land.Count,36)+roll%7;
                    candidates.Add(b);

                    // Drop thin, empty spurs only where a traveler could
                    // still get to the newly uncovered piece of low ground.
                    void Smooth()
                    {
                        for(int i=b.Land.Count-1;i>=0 && b.Land.Count>8;i--)
                        {
                            var c=b.Land[i];
                            bool Landing((Cell top,Cell foot) f)=>c==f.top ||
                                c.X==2*f.top.X-f.foot.X && c.Y==2*f.top.Y-f.foot.Y;
                            if(c==seed || !Clear(c) || Landing(b.First) || Landing(b.Second)) continue;
                            int joins=0;
                            bool edge=false;
                            foreach(var d in steps)
                            {
                                var q=GetCell(c.X+d.x,c.Y+d.y);
                                if(cells.Contains(q) || b.Boards.Contains(q)) joins++;
                                else if(dry.Contains(q)) edge=true;
                            }
                            if(joins>=2 || !edge) continue;
                            b.Land.RemoveAt(i);
                            cells.Remove(c);
                        }
                    }

                    bool Trim()
                    {
                        for(int cut=0;cut<8;cut++)
                        {
                            int isolated=Remaining(cells);
                            Cell release=null;
                            int best=-1;
                            foreach(var resident in locals)
                            {
                                if(resident==voice || resident.HasPart<StairsDownPart>()) continue;
                                var at=GetEntityCell(resident);
                                if(Array.Exists(steps,d=>Reached(GetCell(at.X+d.x,at.Y+d.y)))) continue;
                                foreach(var d in steps)
                                {
                                    var q=GetCell(at.X+d.x,at.Y+d.y);
                                    if(cells.Contains(q) && q!=seed) release=q;
                                }
                                if(release!=null) break;
                            }
                            if(release==null)
                            {
                                if(isolated==0) return b.Land.Count>=6;
                                foreach(var c in b.Land)
                                {
                                    if(c==seed) continue;
                                    int score=Distance(c,seed);
                                    bool lost=false;
                                    foreach(var d in steps)
                                    {
                                        var q=GetCell(c.X+d.x,c.Y+d.y);
                                        if(Reached(q)) score+=30;
                                        else if(dry.Contains(q) && !cells.Contains(q)) lost=true;
                                    }
                                    if(lost && score>best) { best=score; release=c; }
                                }
                            }
                            if(release==null) return false;
                            cells.Remove(release);
                            b.Land.Remove(release);
                            // A cut for a dry path can leave a little lobe
                            // detached from the landing. Give that lobe back
                            // to the ground too, before choosing the stairs.
                            if(b.Boards.Count==0)
                            {
                                var connected=new List<Cell>{seed};
                                cells.Clear();
                                cells.Add(seed);
                                for(int j=0;j<connected.Count;j++)
                                {
                                    var c=connected[j];
                                    foreach(var d in steps)
                                    {
                                        var q=GetCell(c.X+d.x,c.Y+d.y);
                                        if(b.Land.Contains(q) && cells.Add(q)) connected.Add(q);
                                    }
                                }
                                b.Land.RemoveAll(c=>!cells.Contains(c));
                            }
                        }
                        return false;
                    }

                    // A lengthwise span over a fork. Both roots must carry
                    // flights. Never cover a voice, a vent or a dry passage.
                    void Cross()
                    {
                        int best=0,dir=0;
                        Cell start=null,stop=null;
                        foreach(var c in b.Land)
                        for(int side=-1;side<=1;side+=2)
                        {
                            if(voice!=null && c==seed) continue;
                            int x=c.X+side,y=c.Y,n=0;
                            while(n<7 && x>=3 && x<Width-3 && fen.Wet(x,y) &&
                                  !site.IsApproach(x,y) && GetCell(x,y).Occupants.Count==1 &&
                                  TileState.HasCoating(x,y,"water")) { n++; x+=side; }
                            var far=GetCell(x,y);
                            if(n<2 || n>6 || !Usable(far) || cells.Contains(far)) continue;
                            int score=30-3*n-Math.Abs(seed.Y-y);
                            if(score<=best) continue;
                            best=score; start=c; stop=far; dir=side;
                        }
                        if(stop==null) return;
                        for(int x=start.X+dir;x!=stop.X;x+=dir) b.Boards.Add(GetCell(x,start.Y));
                        Grow(stop,3);
                    }

                    bool Flights()
                    {
                        var exits=new List<(Cell top,Cell foot)>();
                        foreach(var c in b.Land)
                        {
                            if(!Clear(c) || voice!=null && c==seed) continue;
                            foreach(var d in steps)
                            {
                                if(d.y<0) continue;
                                var inner=GetCell(c.X-d.x,c.Y-d.y);
                                var foot=GetCell(c.X+d.x,c.Y+d.y);
                                var approach=GetCell(c.X+2*d.x,c.Y+2*d.y);
                                if(!cells.Contains(inner) || voice!=null && inner==seed ||
                                   !Clear(foot) || !Clear(approach) || cells.Contains(foot) || cells.Contains(approach)) continue;
                                exits.Add((c,foot));
                            }
                        }
                        int best=0;
                        for(int i=0;i<exits.Count;i++)
                        for(int j=0;j<i;j++)
                        {
                            var a=exits[i]; var z=exits[j];
                            if(Distance(a.top,z.top)<2 || Distance(a.foot,z.foot)<2) continue;
                            if(b.Boards.Count>0)
                            {
                                int mid=b.Boards[0].X;
                                if((a.top.X-mid)*(z.top.X-mid)>=0) continue;
                            }
                            int score=Distance(a.top,z.top)+Distance(a.foot,z.foot);
                            if(a.top.X==a.foot.X || z.top.X==z.foot.X) score+=2;
                            if(a.top.X-a.foot.X!=z.top.X-z.foot.X) score+=4;
                            if(a.top.Y==a.foot.Y && z.top.Y==z.foot.Y && Math.Abs(a.foot.Y-z.foot.Y)<=1
                                && Math.Abs(a.foot.X-z.foot.X)<=2) score=1;
                            if(score<=best) continue;
                            best=score;
                            b.First=a; b.Second=z;
                        }
                        return best>0;
                    }
                }
            }

            bool TryOpen(FenBank a,FenBank b)
            {
                var plan=new UpperLevelLayout();
                var fruit=new List<Entity>();
                bool Add(FenBank bank)
                {
                    foreach(var c in bank.Land)
                        if(!plan.TryAddSurface(c.X,c.Y,UpperSupport.Solid)) return false;
                    foreach(var c in bank.Boards)
                        if(!plan.TryAddSurface(c.X,c.Y,UpperSupport.Span)) return false;
                    fruit.AddRange(bank.Fruit);
                    bool Stair((Cell top,Cell foot) f)=>plan.TryAddStair(f.foot.X,f.foot.Y,f.top.X,f.top.Y);
                    return Stair(bank.First) && Stair(bank.Second);
                }
                if(!Add(a) || b!=null && !Add(b) || !InstallUpperLevel(plan,false,fruit)) return false;

                bool keep=false;
                try
                {
                    // Check the actual stairs and the entire remaining dry
                    // floor before moving anything. The three pools stay low.
                    var low=SurfaceReach(origin,dry:true,groundOnly:true);
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    if(!low.Contains(GetCell(0,site.WestY)) || !low.Contains(GetCell(Width-1,site.EastY)) ||
                       !low.Contains(GetCell(site.NorthX,0)) || !low.Contains(GetCell(site.SouthX,Height-1))) return false;
                    foreach(var e in locals)
                    {
                        if(e==a.Voice) continue;
                        var c=GetEntityCell(e);
                        if(e.HasPart<StairsDownPart>()) { if(!low.Contains(c)) return false; }
                        else if(!low.Contains(GetCell(c.X-1,c.Y)) && !low.Contains(GetCell(c.X+1,c.Y))
                            && !low.Contains(GetCell(c.X,c.Y-1)) && !low.Contains(GetCell(c.X,c.Y+1))) return false;
                    }
                    Cell Top(Cell c)=>GetCell(c.X,c.Y,WalkLevel.Upper);
                    if(a.Voice!=null && !PlaceEntity(a.Voice,Top(a.Seed))) return false;
                    foreach(var plant in fruit)
                        if(!PlaceEntity(plant,Top(GetEntityCell(plant)))) return false;

                    bool Valid(FenBank bank)
                    {
                        var high=SurfaceReach(Top(bank.First.top),sameLevel:true);
                        if(high.Count!=bank.Land.Count+bank.Boards.Count-(bank.Voice!=null ? 1 : 0)) return false;
                        if(bank.Voice!=null && !Array.Exists(steps,d=>high.Contains(GetCell(bank.Seed.X+d.x,bank.Seed.Y+d.y,WalkLevel.Upper)))) return false;
                        bool Open((Cell top,Cell foot) f)
                        {
                            var top=Top(f.top);
                            var foot=f.foot;
                            return low.Contains(foot) && low.Contains(GetCell(2*foot.X-top.X,2*foot.Y-top.Y))
                                && high.Contains(top) && high.Contains(GetCell(2*top.X-foot.X,2*top.Y-foot.Y,WalkLevel.Upper))
                                && StepDestination(foot,top.X,top.Y)==top && StepDestination(top,foot.X,foot.Y)==foot;
                        }
                        return Open(bank.First) && Open(bank.Second);
                    }
                    if(!Valid(a) || b!=null && !Valid(b)) return false;
                    foreach(var c in UpperCells)
                    {
                        var g=GetCell(c.X,c.Y);
                        if(g.IsFoundation) g.Objects[0].SetIntProperty(FenMarker,1);
                    }
                    RegisterSurfaceAccess(plan,fen:true);
                    keep=true;
                    Diag.Record("worldgen","MossreachOpened",payload:new {zoneId=ZoneID,banks=b==null?1:2,cells=plan.Count});
                    return true;
                }
                finally
                {
                    if(!keep)
                    {
                        RemoveUnoccupiedSurface(plan);
                        if(a.Voice!=null && GetEntityCell(a.Voice)!=a.Source) PlaceEntity(a.Voice,a.Source);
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
