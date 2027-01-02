using System;
using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string SpringMarker="Grovelands.Springwell";
        const string LairRootMarker="Grovelands.LairRootBank";
        internal CinderholdCompositionPlan PendingDepot;
        public bool HasSupplyYard=>HasSpringwell && ZoneID==CinderholdCompositionPlan.ZoneID;

        internal void FinishDepot()
        {
            var plan=PendingDepot;
            PendingDepot=null;
            if(UpperLayout==null && plan!=null && ZoneID==CinderholdCompositionPlan.ZoneID)
                new GroveBanks(this,plan).FitDepot();
        }

        internal void FinishCairn()
        {
            if(UpperLayout==null) new GroveBanks(this).FitMouth();
        }

        internal string SpringBankName(int x,int y) =>
            ZoneID == BroadstepPlan.ZoneID && GroveVillage.Market.Built(this)
                ? (x < 40 ? "Guest bank" : "Market bank") :
            HasSupplyYard ? (y<12 ? "North receiving yard" : "Inn supply yard") :
            ZoneID=="Overworld.5.4.0" ? "Pilgrim bank" :
            ZoneID=="Overworld.4.6.0" ? "Shelter bank" :
            ZoneID=="Overworld.2.7.0" ? "Shale bank" :
            GetCell(x,y).Objects[0].GetIntProperty(LairRootMarker)==1 ? "Root bank" : "Spring bank";
        internal GrovelandsCompositionPlan PendingSpring;
        internal Entity PendingGroveCache;
        public bool HasSpringwell { get; private set; }

        internal void FinishSpringwell()
        {
            var site=PendingSpring;
            var stock=PendingGroveCache;
            PendingSpring=null;
            PendingGroveCache=null;
            if(site?.Spring==null || site.ZoneID!=ZoneID || UpperLayout!=null ||
               !GrovelandsCompositionPlan.IsWildernessZone(ZoneID)) return;
            new GroveBanks(this,site,stock).Fit();
        }

        // A generation-only search. Existing banks use the saved supports,
        // stair pairs and grass marker, never a fresh placement roll.
        sealed class GroveBanks
        {
            readonly Zone z;
            readonly GrovelandsCompositionPlan site;
            readonly CinderholdCompositionPlan depot;
            readonly Entity stock;
            readonly Cell start,seep;
            readonly List<Cell> required=new();
            readonly List<Entity> places=new();
            readonly List<Cell> red=new(), voices=new(), stores=new();
            readonly List<Bank> offers=new();
            readonly HashSet<Cell> dry;
            static readonly (int x,int y)[] Directions={(1,0),(-1,0),(0,1),(0,-1)};

            sealed class Bank
            {
                internal readonly List<Cell> Turf=new();
                internal readonly List<Entity> Lift=new();
                internal Cell Anchor;
                internal (Cell top,Cell foot) First,Second;
                internal int Fruit,Score;
                internal bool Talk,Store;
            }

            internal GroveBanks(Zone zone,GrovelandsCompositionPlan plan,Entity cache)
            {
                z=zone;
                site=plan;
                stock=cache;
                seep=z.GetCell(site.FocalX,site.FocalY);
                start=stock==null ? z.GetCell(0,site.WestY) : z.GetCell(40,12);
                dry=z.SurfaceReach(start,dry:true,groundOnly:true);
            }

            static int Distance(Cell a,Cell b)=>Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y);
            bool Wet(Cell c)=>z.TileState.Get(c.X,c.Y) is { IsEmpty:false };
            bool Clear(Cell c)=>c!=null && dry.Contains(c) && !c.IsInterior && c.Objects.Count==1 &&
                c.Occupants.Count==1 && c.Objects[0].BlueprintName=="Grass";
            bool Beside(Cell c,HashSet<Cell> route)
            {
                foreach(var d in Directions)
                    if(route.Contains(z.GetCell(c.X+d.x,c.Y+d.y,c.Level))) return true;
                return false;
            }

            // A named sinkhole has no ordinary wilderness plan or spring.
            // Use the actual stone court and the way down as the route roots.
            internal GroveBanks(Zone mouth)
            {
                z=mouth;
                start=z.GetCell(40,12);
                dry=z.SurfaceReach(start,dry:true,groundOnly:true);
            }

            internal GroveBanks(Zone town,CinderholdCompositionPlan plan)
            {
                z=town;
                depot=plan;
                start=z.GetCell(39,11);
                dry=z.SurfaceReach(start,dry:true,groundOnly:true);
            }

            internal void FitDepot()
            {
                if(start.BlocksMovement() || Wet(start)) return;
                foreach(var room in depot.Rooms) required.Add(z.GetCell(room.DoorX,room.DoorY));
                required.Add(z.GetCell(34,15));
                foreach(var e in z.GetReadOnlyEntities())
                {
                    var c=z.GetEntityCell(e);
                    if(e.HasPart<StairsDownPart>()) required.Add(c);
                    if(e.BlueprintName is not ("WeaponRack" or "AlchemyShelf" or "WoodenBarrel" or "Sack" or "Crate")
                       || c.IsInterior || depot.ObjectAt(c.X,c.Y)!=null ||
                       e.GetPart<ContainerPart>()?.Contents.Count is not >0) continue;
                    stores.Add(c);
                }
                foreach(var anchor in stores)
                {
                    if(anchor.Y<9)
                    {
                        // Wrap the outside of the office, leaving the pump
                        // and the well square together on the low road.
                        Offer(anchor,c=>c.X>=32 && c.X<=39 && c.Y>=2 && c.Y<=6 &&
                            (c.Y<=4 || c.X>=34) && c.X+c.Y<=44);
                    }
                    else
                    {
                        // A long loading head and a return beside the inn.
                        Offer(anchor,c=>c.X>=44 && c.X<=51 && c.Y>=17 && c.Y<=22 &&
                            (c.Y<=19 || c.X>=47) && c.X+c.Y<=72 && c.X+c.Y>=62);
                    }
                }
                offers.Sort((a,b)=>b.Score.CompareTo(a.Score));
                foreach(var a in offers)
                {
                    if(!a.Store || a.Turf.Count<10) continue;
                    foreach(var b in offers)
                        if(b.Store && b.Turf.Count>=10 && (a.Anchor.Y<9)!=(b.Anchor.Y<9) && Open(a,b)) return;
                    if(Open(a,null)) return;
                }
            }

            internal void FitMouth()
            {
                if(start.BlocksMovement() || Wet(start)) return;
                foreach(var e in z.GetReadOnlyEntities())
                {
                    var c=z.GetEntityCell(e);
                    if(e.HasPart<StairsDownPart>()) required.Add(c);
                    if(e.BlueprintName is not ("WovenBasket" or "Sack" or "HollowLog")) continue;
                    places.Add(e);
                    if(e.GetPart<ContainerPart>()?.Contents.Count>0) stores.Add(c);
                }
                if(required.Count!=1 || !dry.Contains(required[0]) || stores.Count==0) return;
                foreach(var c in stores) TraceRim(c);
                if(OpenRim()) return;

                // Stock may have landed against a trunk or border. On first
                // generation only, allow one loose wilderness container to
                // settle nearby, on the same side. Leave live growth alone.
                for(int radius=1;radius<=5;radius++)
                for(int i=0;i<stores.Count;i++)
                {
                    var home=stores[i];
                    if(home.Occupants.Count!=2 || home.Objects.Count!=2 || home.IsInterior || Wet(home) ||
                        home.Objects[0].BlueprintName!="Grass" || !places.Contains(home.Objects[1])) continue;
                    var load=home.Objects[1];
                    for(int dx=-radius;dx<=radius;dx++)
                    for(int dy=-radius;dy<=radius;dy++)
                    {
                        if(Math.Abs(dx)+Math.Abs(dy)!=radius) continue;
                        var spot=z.GetCell(home.X+dx,home.Y+dy);
                        if(!Clear(spot) || !CanLift(spot) || !Clear(z.GetCell(spot.X,spot.Y-1)) ||
                            (home.Y<12)!=(spot.Y<12) || (home.X<40)!=(spot.X<40) || !z.PlaceEntity(load,spot)) continue;
                        stores[i]=spot;
                        offers.Clear();
                        TraceRim(spot);
                        if(OpenRim()) return;
                        z.PlaceEntity(load,home);
                        stores[i]=home;
                    }
                }
            }

            void TraceRim(Cell c)
            {
                int along=c.X<40 ? 1:-1;
                for(int side=-1;side<=1;side+=2)
                for(int pass=0;pass<3;pass++)
                {
                    int sign=side;
                    Offer(c,q=>
                    {
                        int u=(q.X-c.X)*along, v=(q.Y-c.Y)*sign;
                        int w=Math.Abs(u);
                        if(pass==2) return w<=3 && v>=0 && v<=2 && v+w<=4;
                        if(pass==1) return u>=-2 && u<=6 && v>=-1 && v<=2 && w+Math.Abs(v)<=6;
                        // Cathedral groves frame a broad gathering space
                        // which narrows toward the open pilgrimage aisle.
                        if(z.ZoneID=="Overworld.5.4.0")
                            return w<=7 && v>=-1 && v<=3 && w+Math.Abs(v-1)<=7 && (v>0 || u<2);
                        // Follow the returning tip of a shelter belt. Keep
                        // the open court between the two ends at ground level.
                        if(z.ZoneID=="Overworld.4.6.0")
                            return u>=-7 && u<=5 && v>=-1 && v<=3 &&
                                (v<=1 || u<=-2 || u>=3) && w+Math.Abs(v)<=8;
                        // The dry bank bends around Ginmere's brush collar.
                        int arc=(u+3)*(u+3)/13;
                        return u>=-6 && u<=5 && v>=arc-1 && v<=arc+2 && v+w<=8;
                    });
                }
            }

            bool OpenRim()
            {
                offers.Sort((a,b)=>b.Score.CompareTo(a.Score));
                foreach(var a in offers)
                {
                    if(!a.Store || a.Turf.Count<8 || a.Lift.Count>=places.Count) continue;
                    foreach(var b in offers)
                    {
                        if(!b.Store || b.Turf.Count<10 || Distance(a.Anchor,b.Anchor)<17 ||
                            a.Lift.Count+b.Lift.Count>=places.Count) continue;
                        if(Open(a,b)) return true;
                    }
                    if(Open(a,null)) return true;
                }
                return false;
            }

            internal void Fit()
            {
                if(start.BlocksMovement() || Wet(start)) return;
                foreach(var e in z.GetReadOnlyEntities())
                {
                    if(e.HasPart<StairsDownPart>()) required.Add(z.GetEntityCell(e));
                    if(e!=stock && !(e.BlueprintName is "GroveSign" or "Bedroll" or "WovenBasket" or "Sack"
                        or "HollowLog" or "ChoirTendril" or "GroveRedGrowth")) continue;
                    places.Add(e);
                    if(stock!=null) continue;
                    var c=z.GetEntityCell(e);
                    if(e.BlueprintName=="ChoirTendril" && e.HasPart<ConversationPart>()) voices.Add(c);
                    if(e.BlueprintName=="GroveRedGrowth" && e.GetPart<HarvestablePart>()?.YieldBlueprint=="GroveRed")
                        red.Add(c);
                    if((e.BlueprintName is "WovenBasket" or "Sack" or "HollowLog") &&
                       e.GetPart<ContainerPart>()?.Contents.Count>0) stores.Add(c);
                }
                if(stock==null)
                {
                    if(red.Count<2 || !seep.Objects.Exists(e=>e.BlueprintName=="GroveSeep") ||
                       !z.TileState.HasCoating(seep.X,seep.Y,"water")) return;
                    required.Add(z.GetCell(Width-1,site.EastY));
                    required.Add(z.GetCell(site.NorthX,0));
                    required.Add(z.GetCell(site.SouthX,Height-1));
                    foreach(var d in Directions) required.Add(z.GetCell(seep.X+d.x,seep.Y+d.y));
                    foreach(var c in required) if(!dry.Contains(c)) return;
                    // A traveler's pack belongs beside the bedroll.
                    stores.RemoveAll(c=>places.Exists(e=>e.BlueprintName=="Bedroll" && Distance(c,z.GetEntityCell(e))<=2));
                    foreach(var c in voices) Follow(c);
                    foreach(var c in red) Follow(c);
                    foreach(var c in stores) Follow(c);
                }
                else
                {
                    if(!places.Contains(stock) || stock.GetProperty("LairApproachCacheSurface")!=z.ZoneID ||
                       stock.GetPart<ContainerPart>()==null || required.Count!=1 || !dry.Contains(required[0])) return;
                    Entrance();
                }

                if(TryOffers() || stock!=null) return;

                // Tight hollows sometimes need the aisle to start at
                // one end of the harvest instead of straddling it.
                offers.Clear();
                foreach(var c in red)
                foreach(var d in Directions)
                for(int offset=-2;offset<=2;offset++)
                {
                    int shift=offset;
                    Offer(c,q=>
                    {
                        int dx=q.X-c.X,dy=q.Y-c.Y;
                        int along=dx*d.x+dy*d.y;
                        int across=Math.Abs(dx*d.y-dy*d.x-shift);
                        return along>=0 && along<=6 && across<=2 && across+along<=7;
                    });
                }
                if(TryOffers()) return;

                // As a last resort shift one edge plant a few cells on
                // fresh grass. Restore its exact home on a failed fit.
                for(int radius=1;radius<=4;radius++)
                for(int i=0;i<red.Count;i++)
                {
                    var home=red[i];
                    if(!CanLift(home)) continue;
                    var plant=home.Objects[1];
                    for(int dx=-radius;dx<=radius;dx++)
                    for(int dy=-radius;dy<=radius;dy++)
                    {
                        if(Math.Abs(dx)+Math.Abs(dy)!=radius) continue;
                        var edge=z.GetCell(home.X+dx,home.Y+dy);
                        if(site!=null && site.Site.Current &&
                           (edge==null || edge.X>=site.FocalX-5 || !CompactPatch(edge,home))) continue;
                        if(!Clear(edge) || !CanLift(edge) || !Clear(z.GetCell(edge.X,edge.Y-1)) ||
                           !z.PlaceEntity(plant,edge)) continue;
                        red[i]=edge;
                        offers.Clear();
                        Follow(edge);
                        if(TryOffers()) return;
                        z.PlaceEntity(plant,home);
                        red[i]=home;
                    }
                }
            }

            bool CompactPatch(Cell next,Cell home)
            {
                int left=next.X,right=next.X,top=next.Y,bottom=next.Y;
                foreach(var c in red)
                {
                    if(c==home) continue;
                    left=Math.Min(left,c.X); right=Math.Max(right,c.X);
                    top=Math.Min(top,c.Y); bottom=Math.Max(bottom,c.Y);
                }
                return right-left+bottom-top<=6;
            }

            bool TryOffers()
            {
                offers.Sort((a,b)=>b.Score.CompareTo(a.Score));
                foreach(var a in offers)
                {
                    if(stock==null && !a.Talk && a.Fruit==0) continue;
                    if(stock==null)
                    {
                        foreach(var b in offers)
                        {
                            if(b==a || b.Turf.Count<9 || Distance(a.Anchor,b.Anchor)<14 ||
                               a.Fruit+b.Fruit>=red.Count || a.Talk && b.Talk ||
                               a.Store && b.Store && !b.Talk && b.Fruit==0) continue;
                            if(Open(a,b)) return true;
                        }
                    }
                    if(Open(a,null)) return true;
                }
                return false;
            }

            // The lair has no spring. Keep the arrival, stair and all
            // reserved corridors clear. Use a recess beside the chamber.
            void Entrance()
            {
                for(int y=8;y<=15;y++)
                for(int x=34;x<=45;x++)
                {
                    var c=z.GetCell(x,y);
                    if(!Clear(c) || z.GenReservedCells.Contains((x,y)) || Distance(c,start)<3) continue;
                    for(int side=-1;side<=1;side+=2)
                    {
                        int sign=side;
                        Offer(c,q=>q.X>=34 && q.X<=45 && q.Y>=8 && q.Y<=15 && Distance(q,start)>=2 &&
                            (q.Y!=13 || Math.Abs(q.X-start.X)>3) &&
                            !z.GenReservedCells.Contains((q.X,q.Y)) && Math.Abs(c.X-q.X)<=3 &&
                            (q.Y-y)*sign is >=0 and <=2 && Distance(c,q)<=4);
                    }
                }
            }

            // Follow the column aisles in the fringe. Bend round the
            // sanctuary, and let the thicket grow out along a sloping spur.
            void Follow(Cell c)
            {
                int roll=site.Roll(c.X,c.Y,211);
                int dir=c.X<seep.X ? 1 : -1;
                for(int pass=0;pass<3;pass++)
                for(int side=-1;side<=1;side+=2)
                {
                    int sign=side;
                    Offer(c,q=>
                    {
                        int u=(q.X-c.X)*dir,v=(q.Y-c.Y)*sign;
                        int w=Math.Abs(u);
                        if(pass==2) return w<=2 && v>=0 && v<=2 && w+v<=3;
                        if(pass==1) return w<=4 && v>=0 && v<=3 && w+v<=5;
                        if(site.Character=="young fringe")
                            return w<=6+roll%3 && v>=0 && v<=2+roll%2 && w+v<=8;
                        if(site.Character=="mature sanctuary")
                        {
                            int bend=(u+2)*(u+2)/11;
                            return u>=-6 && u<=5 && v>=bend-1 && v<=bend+3 && v+w<=8;
                        }
                        int shift=(v+1)/2;
                        return v>=-1 && v<=5 && Math.Abs(u-shift)<=4 && v+Math.Abs(u-shift)<=7;
                    });
                }
            }

            bool CanLift(Cell c)
            {
                if(c==null || c.X<3 || c.X>=Width-3 || c.Y<2 || c.Y>=Height-2 ||
                   c==start || (c.X==40 && c.Y==12)) return false;
                if(stock!=null) return Clear(c);
                if(depot!=null)
                {
                    if(depot.IsReserved(c.X,c.Y) || depot.IsApproach(c.X,c.Y) ||
                       z.GenReservedCells.Contains((c.X,c.Y)) || (c.X,c.Y)==(34,15)) return false;
                }
                else if(site==null)
                {
                    // Keep all four lanes, the stair approach, the native
                    // stone ring and a strip of low ground beside it.
                    int x=c.X-40,y=c.Y-12;
                    if(z.GenReservedCells.Contains((c.X,c.Y)) || Math.Abs(x)<=1 || Math.Abs(y)<=1 ||
                        Math.Abs(x-12)<=1 || x*x/196.0+y*y/49.0<=1) return false;
                }
                else if(site.IsApproach(c.X,c.Y) || Distance(c,seep)<3) return false;
                if(Clear(c)) return true;
                return !c.IsInterior && !Wet(c) && c.Occupants.Count==2 && c.Objects.Count==2 &&
                    c.Objects[0].BlueprintName=="Grass" && (red.Contains(c) || voices.Contains(c) || stores.Contains(c));
            }

            void Offer(Cell anchor,Func<Cell,bool> shape)
            {
                if(!CanLift(anchor) || !shape(anchor)) return;
                var bank=new Bank{Anchor=anchor};
                var cells=new HashSet<Cell>{anchor};
                bank.Turf.Add(anchor);
                // Leave an outermost red plant at ground height. Starting
                // at the selected plant lets the low shoulder change sides.
                for(int i=0;i<bank.Turf.Count;i++)
                {
                    var c=bank.Turf[i];
                    foreach(var d in Directions)
                    {
                        var n=z.GetCell(c.X+d.x,c.Y+d.y);
                        if(cells.Contains(n) || !shape(n) || !CanLift(n)) continue;
                        cells.Add(n);
                        bank.Turf.Add(n);
                    }
                }
                if(red.Count>0 && stock==null && red.TrueForAll(cells.Contains))
                {
                    // A whole patch on one shelf would remove the low
                    // harvest. Keep one edge plant and its way out.
                    Cell low=null, gap=null;
                    foreach(var r in red)
                    {
                        if(r==anchor) continue;
                        foreach(var d in Directions)
                        {
                            var n=z.GetCell(r.X+d.x,r.Y+d.y);
                            if(!cells.Contains(n) && dry.Contains(n)) { low=r; gap=null; break; }
                            var next=z.GetCell(n.X+d.x,n.Y+d.y);
                            if(n!=anchor && Clear(n) && cells.Contains(n) && !cells.Contains(next) && dry.Contains(next))
                            { low=r; gap=n; }
                        }
                        if(low!=null && gap==null) break;
                    }
                    if(low==null) return;
                    bank.Turf.Remove(low); cells.Remove(low);
                    if(gap!=null){bank.Turf.Remove(gap); cells.Remove(gap);}
                }
                // The raised surface projects one row north. Trim its
                // back edge wherever it would bury a ground object.
                bool trimmed;
                do
                {
                    trimmed=false;
                    for(int i=bank.Turf.Count-1;i>=0;i--)
                    {
                        var c=bank.Turf[i];
                        var behind=z.GetCell(c.X,c.Y-1);
                        if(cells.Contains(behind) || Clear(behind)) continue;
                        if(c==anchor) return;
                        bank.Turf.RemoveAt(i); cells.Remove(c);
                        trimmed=true;
                    }
                } while(trimmed);
                foreach(var c in bank.Turf)
                {
                    if(red.Contains(c)) bank.Fruit++;
                    if(voices.Contains(c)) bank.Talk=true;
                    if(stores.Contains(c)) bank.Store=true;
                    if(!Clear(c)) bank.Lift.Add(c.Objects[1]);
                }
                // Keep the silhouette full at the ends and avoid narrow
                // fingers of empty turf between the columns.
                for(int i=bank.Turf.Count-1;i>=1 && bank.Turf.Count>8;i--)
                {
                    var c=bank.Turf[i];
                    if(!Clear(c)) continue;
                    int joins=0;
                    foreach(var d in Directions) if(cells.Contains(z.GetCell(c.X+d.x,c.Y+d.y))) joins++;
                    if(joins>=2) continue;
                    bank.Turf.RemoveAt(i); cells.Remove(c);
                }
                if(cells.Count<6) return;
                var exits=new List<(Cell top,Cell foot)>();
                foreach(var c in bank.Turf)
                {
                    if(c==anchor || !Clear(c)) continue;
                    foreach(var d in Directions)
                    {
                        if(d.y<0) continue;
                        var inner=z.GetCell(c.X-d.x,c.Y-d.y);
                        var foot=z.GetCell(c.X+d.x,c.Y+d.y);
                        var approach=z.GetCell(c.X+2*d.x,c.Y+2*d.y);
                        if(depot!=null && (Wet(foot) || Wet(approach) ||
                            depot.IsReserved(foot.X,foot.Y) || depot.IsReserved(approach.X,approach.Y) ||
                            z.GenReservedCells.Contains((foot.X,foot.Y)) || z.GenReservedCells.Contains((approach.X,approach.Y)))) continue;
                        if(!cells.Contains(inner) || stock!=null && inner==anchor ||
                           !Clear(inner) && (!red.Contains(inner) || inner.BlocksMovement()) ||
                           !Clear(foot) || cells.Contains(foot) || !Clear(approach) || cells.Contains(approach)) continue;
                        exits.Add((c,foot));
                    }
                }
                int best=0;
                for(int i=0;i<exits.Count;i++)
                for(int j=0;j<i;j++)
                {
                    var a=exits[i]; var b=exits[j];
                    if(Distance(a.foot,b.foot)<2 || Distance(a.top,b.top)<2) continue;
                    int score=Distance(a.foot,b.foot)+Distance(a.top,b.top);
                    if(a.top.X-a.foot.X!=b.top.X-b.foot.X) score+=3;
                    if(site?.Character!="young fringe" && (a.top.X==a.foot.X || b.top.X==b.foot.X)) score+=3;
                    if(score<=best) continue;
                    best=score; bank.First=a; bank.Second=b;
                }
                if(best==0) return;
                bank.Score=(bank.Fruit>0 ? 120 : 0)+(bank.Talk ? 90 : 0)+(bank.Store ? 26 : 0)
                    +Math.Min(cells.Count,38)+best;
                offers.Add(bank);
            }

            bool Open(Bank a,Bank b)
            {
                var plan=new UpperLevelLayout();
                var lift=new List<Entity>();
                bool Add(Bank bank)
                {
                    foreach(var c in bank.Turf)
                        if(!plan.TryAddSurface(c.X,c.Y,UpperSupport.Solid)) return false;
                    lift.AddRange(bank.Lift);
                    bool Stair((Cell top,Cell foot) f)=>plan.TryAddStair(f.foot.X,f.foot.Y,f.top.X,f.top.Y);
                    return Stair(bank.First) && Stair(bank.Second);
                }
                if(!Add(a) || b!=null && !Add(b) || !z.InstallUpperLevel(plan,false,lift)) return false;
                bool keep=false;
                var original=stock==null ? null : z.GetEntityCell(stock);
                Cell Top(Cell c)=>z.GetCell(c.X,c.Y,WalkLevel.Upper);
                try
                {
                    var low=z.SurfaceReach(start,dry:true,groundOnly:true);
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    foreach(var c in required) if(!low.Contains(c)) return false;
                    if(stock!=null && !z.PlaceEntity(stock,Top(a.Anchor))) return false;
                    foreach(var e in lift)
                        if(!z.PlaceEntity(e,Top(z.GetEntityCell(e)))) return false;
                    bool Check(Bank bank)
                    {
                        var high=z.SurfaceReach(Top(bank.First.top),sameLevel:true);
                        int count=0;
                        foreach(var c in bank.Turf)
                        {
                            var u=Top(c);
                            if(!Beside(u,high)) return false;
                            if(u.BlocksMovement()) continue;
                            if(!high.Contains(u)) return false;
                            count++;
                        }
                        // No combined flight through a second proposed bank.
                        if(high.Count!=count) return false;
                        bool Stair((Cell top,Cell foot) f)
                        {
                            var c=Top(f.top);
                            var foot=f.foot;
                            return low.Contains(foot) && low.Contains(z.GetCell(2*foot.X-c.X,2*foot.Y-c.Y)) &&
                                high.Contains(c) && high.Contains(z.GetCell(2*c.X-foot.X,2*c.Y-foot.Y,WalkLevel.Upper)) &&
                                z.StepDestination(foot,c.X,c.Y)==c && z.StepDestination(c,foot.X,foot.Y)==foot;
                        }
                        return Stair(bank.First) && Stair(bank.Second);
                    }
                    if(!Check(a) || b!=null && !Check(b)) return false;
                    foreach(var e in places)
                    {
                        var c=z.GetEntityCell(e);
                        if(c.Level==WalkLevel.Ground && !Beside(c,low)) return false;
                    }
                    foreach(var p in plan.Supports)
                    {
                        var grass=z.GetCell(p.Key.x,p.Key.y).Objects[0];
                        grass.SetIntProperty(SpringMarker,1);
                        if(stock!=null) grass.SetIntProperty(LairRootMarker,1);
                    }
                    z.RegisterSurfaceAccess(plan,spring:true);
                    keep=true;
                    Diag.Record("worldgen",depot!=null?"DepotOpened":site==null?"CairnOpened":"SpringwellOpened",payload:new {zoneId=z.ZoneID,banks=b==null ? 1 : 2,
                        speaking=a.Talk || b?.Talk==true,fruit=a.Fruit+(b?.Fruit??0),store=stock!=null || a.Store || b?.Store==true,cells=plan.Count});
                    return true;
                }
                finally
                {
                    if(!keep)
                    {
                        z.RemoveUnoccupiedSurface(plan);
                        if(stock!=null && z.GetEntityCell(stock)!=original) z.PlaceEntity(stock,original);
                        foreach(var e in lift)
                        {
                            var c=z.GetEntityCell(e);
                            if(c.Level==WalkLevel.Upper) z.PlaceEntity(e,z.GetCell(c.X,c.Y));
                        }
                    }
                }
            }
        }
    }
}
