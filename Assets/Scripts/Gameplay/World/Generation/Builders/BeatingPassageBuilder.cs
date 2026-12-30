using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    // Observed wear belongs to the physical floor. These values are stored on
    // existing entities, so a changed or removed floor never grows it back.
    public enum BeatingSurface { Sand=0, Track=1, Clay=2, Shingle=3, Chalk=4 }
    public enum BeatingTrace { None=0, Cairn=1, Hearth=2, Peg=3, SortingBed=4, Jar=5, Footing=6, WindScreen=7 }

    /// <summary>Last pass on freshly composed wilderness only. The same
    /// approach network already reserved for travel gives the paths their
    /// shape. Nothing added here is solid, wet, a light or a source of shade.</summary>
    public sealed class BeatingPassageBuilder : IZoneBuilder
    {
        public const string Surface="BeatingSurface", Trace="BeatingTrace";
        public string Name=>"BeatingPassages";
        public int Priority=>4900;
        readonly OverworldZoneManager manager;
        readonly BeatingCompositionBuilder terrain;
        readonly string address;
        BeatingCompositionPlan applied;

        public BeatingPassageBuilder(OverworldZoneManager manager,BeatingCompositionBuilder terrain,string address)
        { this.manager=manager; this.terrain=terrain; this.address=address; }

        public bool BuildZone(Zone zone,EntityFactory factory,Random rng)
        {
            var plan=terrain?.Plan;
            if (zone==null || plan==null || plan==applied || plan.ZoneID!=address || zone.ZoneID!=address
                || !BeatingCompositionPlan.IsWildernessZone(address) || manager?.WorldMap==null
                || terrain.SourceZone!=zone || factory==null || terrain.SourceFactory!=factory
                || manager.Factory!=factory || manager.WorldSeed!=plan.Seed || manager.ActiveZone==zone
                || manager.CachedZones.ContainsKey(address) || LairStacks.HasSavedColumn(manager,address)
                || terrain.FormationOverride!=Formation.None) return true;
            var at=WorldMap.FromZoneID(address);
            if (manager.WorldMap.GetBiome(at.x,at.y)!=BiomeType.Beating || manager.WorldMap.GetPOI(at.x,at.y)!=null) return true;
            applied=plan;
            new Passage(zone,plan,factory).Place();
            if(plan.Formation==Formation.SaltPan) zone.PendingSaltPan=plan;
            if(plan.NaturalLens) zone.PendingLens=plan;
            if(plan.Formation==Formation.DuneBelt) zone.PendingDunes=plan;
            if(plan.Formation==Formation.CaravanRoad) zone.PendingWaystation=plan;
            if(plan.Spurs is { Count:>0 }) zone.PendingBarrens=plan;
            if(plan.Formation==Formation.WindBarrens && BeatingOasis.Site(address)!=0)
                zone.PendingOasis=plan;
            if(plan.Formation==Formation.RuinField) zone.PendingPortico=plan;
            return true;
        }

        sealed class Passage
        {
            readonly Zone zone;
            readonly BeatingCompositionPlan plan;
            readonly EntityFactory factory;
            readonly Random dice;
            readonly List<(int x,int y)> signs=new();
            readonly List<(int x,int y)> workings=new();
            readonly List<(int x,int y)> water=new();
            readonly List<(int x,int y)> camps=new();
            const int W=Zone.Width,H=Zone.Height;
            readonly BeatingSurface[,] bed=new BeatingSurface[W,H];

            public Passage(Zone z,BeatingCompositionPlan p,EntityFactory f)
            {
                zone=z;plan=p;factory=f;
                dice=new Random(unchecked(p.Seed^FormationSelector.StableIndex(p.ZoneID,104729)^0x7a6321));
            }

            // Irregular sweeps overlap one another, broken by real occupied
            // ground. No raster planning or world sampling in the frame loop.
            void Sweep(int cx,int cy,int rx,int ry,BeatingSurface kind)
            {
                double slope=(dice.NextDouble()-.5)*.55;
                for(int x=Math.Max(0,cx-rx);x<=Math.Min(W-1,cx+rx);x++)
                {
                    double u=(x-cx)/(double)rx;
                    double mid=cy+(x-cx)*slope+.65*Math.Sin(x*.52+cy);
                    double width=ry*Math.Sqrt(1-u*u);
                    for(int y=Math.Max(0,(int)(mid-width));y<=Math.Min(H-1,(int)(mid+width));y++)
                        if(Math.Abs(y-mid)<width+.35*dice.NextDouble()) bed[x,y]=kind;
                }
            }

            void Spur(int x,int y)
            {
                // Local wear ends at a visible object. It is not a guarantee
                // of safety, passability or a working water supply.
                int bx=x,by=y,best=225;
                for(int j=0;j<H;j++)for(int i=0;i<W;i++)
                {
                    int cost=(i-x)*(i-x)+2*(j-y)*(j-y);
                    if(cost<best && plan.IsApproach(i,j)){best=cost;bx=i;by=j;}
                }
                int steps=Math.Max(Math.Abs(x-bx),Math.Abs(y-by));
                for(int i=1;i<=steps;i++)
                {
                    int u=x+(int)Math.Round((bx-x)*i/(double)steps);
                    int v=y+(int)Math.Round((by-y)*i/(double)steps);
                    if (plan.IsWater(u,v) || zone.GetCell(u,v).BlocksMovement()) break;
                    bed[u,v]=BeatingSurface.Track;
                }
            }

            bool Vacant(int x,int y)
            {
                if(x<2||x>=W-2||y<2||y>=H-2||plan.IsApproach(x,y)||plan.IsWater(x,y)
                    ||zone.GenReservedCells.Contains((x,y))||bed[x,y]==BeatingSurface.Track)return false;
                var cell=zone.GetCell(x,y);
                if(cell.Objects.Count!=1 || cell.Objects[0].BlueprintName!="Sand" || cell.BlocksMovement())return false;
                return zone.TileState.Get(x,y) is not { IsEmpty:false };
            }

            Entity PlaceOnSand(string name,int x,int y)
            {
                if(!Vacant(x,y)||factory.Blueprints==null||!factory.Blueprints.ContainsKey(name))return null;
                var e=factory.CreateEntity(name);
                if(e?.GetPart<PhysicsPart>() is not { Solid:false,Takeable:false } || e.HasTag("Solid")
                    || !e.HasPart<RenderPart>() || (name=="Rubble" && !e.HasPart<ExaminablePart>()))return null;
                return zone.AddEntity(e,x,y)?e:null;
            }

            void TraceAt(int x,int y,BeatingTrace kind)
            {
                var e=PlaceOnSand("Rubble",x,y);
                if(e==null)return;
                e.SetIntProperty(Trace,(int)kind);
                var r=e.GetPart<RenderPart>();
                r.RenderLayer=1;
                var (name,text)=kind switch
                {
                    BeatingTrace.Cairn=>("way cairn","A scrap of cloth is wedged under the top stone. The worn way passes beside it."),
                    BeatingTrace.Hearth=>("cold fire ring","Blackened stones surround a handful of cold ash. Whoever camped here took the wood."),
                    BeatingTrace.Peg=>("old tent peg","A torn loop still hangs from the stone anchor. The cloth is gone."),
                    BeatingTrace.SortingBed=>("salt sorting bed","The shallow stone tray has been scraped clean. Look for pale crystals nearby."),
                    BeatingTrace.WindScreen=>("torn windbreak","Strips of sun-faded cloth hang from a low cord. They cast no shade."),
                    BeatingTrace.Jar=>("broken water jar","Only the bottom and a few blue-glazed pieces remain."),
                    _=>("buried footing","A line of dressed stone disappears under the drift.")
                };
                r.DisplayName=name;
                e.GetPart<ExaminablePart>().Description=text;
            }

            void Pitch(int from,int to,bool first)
            {
                // An exposed camp leaves a partial screen, whereas old
                // masonry already broke the wind and salt crews travel light.
                int span=!first?0:plan.Formation switch
                {
                    Formation.CaravanRoad=>5,
                    Formation.WindBarrens=>3+dice.Next(3),
                    Formation.DuneBelt=>3,
                    Formation.BrineLens=>water.Count>0 && dice.Next(2)==0?4:0,
                    _=>0
                };
                int cx=-1,cy=0,best=int.MinValue;
                for(int y=3;y<H-3;y++)for(int x=from;x<to;x++)
                {
                    if(!Vacant(x,y))continue;
                    int room=0;bool edge=false;
                    for(int i=-3;i<=3;i++)for(int j=-2;j<=2;j++)
                    {
                        if(plan.IsApproach(x+i,y+j))edge=true;
                        if(Vacant(x+i,y+j))room++;
                    }
                    if(!edge||room<14)continue;
                    int score=dice.Next(80)+room;
                    if(span>0 && Vacant(x-1,y-1)&&Vacant(x,y-1)&&Vacant(x+1,y-1))score+=75;
                    if(plan.Formation==Formation.RuinField && (plan.ObjectAt(x-3,y)=="SandstoneWall"
                        ||plan.ObjectAt(x+3,y)=="SandstoneWall"))score+=60;
                    if(score>best){cx=x;cy=y;best=score;}
                }
                if(cx<0)return;
                camps.Add((cx,cy));
                int dir=dice.Next(2)==0?1:-1;
                TraceAt(cx,cy,first?BeatingTrace.Hearth:BeatingTrace.Cairn);
                if(first)
                {
                    int row=Vacant(cx,cy-1)?cy-1:cy+1;
                    int lo=cx-1,hi=cx+1;
                    if(span>3 && Vacant(cx-2,row))lo--;
                    if(span>4 && Vacant(cx+2,row))hi++;
                    if(span>=3 && Vacant(cx-1,row)&&Vacant(cx,row)&&Vacant(cx+1,row))
                        for(int x=lo;x<=hi;x++)TraceAt(x,row,BeatingTrace.WindScreen);
                    else if(plan.Formation!=Formation.RuinField) TraceAt(cx-2*dir,row,BeatingTrace.Peg);
                    if(span>0 || plan.Formation==Formation.BrineLens)TraceAt(cx-2*dir,2*cy-row,BeatingTrace.Peg);
                    TraceAt(cx+dir,2*cy-row,BeatingTrace.Jar);
                }
                else
                {
                    TraceAt(cx-2*dir,cy-1,BeatingTrace.Peg);
                    TraceAt(cx+dir,cy+1,BeatingTrace.Jar);
                }
                if(plan.Formation!=Formation.SaltPan)
                    for(int i=0;i<5;i++) PlaceOnSand("DryBrush",cx+dir*(2+dice.Next(3)),cy-2+dice.Next(4));
            }

            void Scatter(int cx,int cy,int n,bool briar)
            {
                for(int i=0;i<n;i++)
                {
                    int x=cx+dice.Next(-4,5),y=cy+dice.Next(-2,3);
                    if(Vacant(x,y))PlaceOnSand(briar && i%4==0?"Saltbriar":"DryBrush",x,y);
                }
            }

            // These are still sand for movement, digging and planting.
            // Give Look the same information the new surface art conveys.
            static void Mark(Entity floor,BeatingSurface kind)
            {
                if(floor.GetPart<RenderPart>() is not { } r || floor.GetPart<ExaminablePart>() is not { } description)return;
                var (name,text)=kind switch
                {
                    BeatingSurface.Track=>("worn sand","Many feet have packed the sand smooth."),
                    BeatingSurface.Clay=>("clay-crusted sand","A thin skin of clay has baked hard and split over the sand."),
                    BeatingSurface.Shingle=>("gravelly sand","The wind has cleared the fine grains from around the pebbles."),
                    _=>("salt-stained sand","A pale film coats the sand. Solid salt grows in much larger crystals.")
                };
                floor.SetIntProperty(Surface,(int)kind);
                r.DisplayName=name;
                description.Description=text;
            }

            public void Place()
            {
                var form=plan.Formation;
                // Wind scours wide islands of gravel out of the clay. The
                // pan gets the reverse treatment, pale sheets and red gaps.
                for(int i=0;i<12;i++)
                    Sweep(i%4*20+dice.Next(3,16),i/4*9+dice.Next(1,8),dice.Next(6,14),dice.Next(2,5),
                        form==Formation.SaltPan && i%3!=0?BeatingSurface.Chalk:
                        i%3==0 || form==Formation.WindBarrens?BeatingSurface.Shingle:BeatingSurface.Clay);
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    var cell=zone.GetCell(x,y);
                    foreach(var e in cell.Objects)
                        switch(e.BlueprintName)
                        {
                            case "Well":case "Cistern": water.Add((x,y));break;
                            case "Signpost": signs.Add((x,y));break;
                            case "PaleSaltVein": workings.Add((x,y));break;
                            case "BrinePool":
                                for(int i=Math.Max(0,x-2);i<=Math.Min(W-1,x+2);i++)
                                for(int j=Math.Max(0,y-1);j<=Math.Min(H-1,y+1);j++)
                                    bed[i,j]=BeatingSurface.Chalk;
                                break;
                        }
                }
                foreach(var p in workings)Sweep(p.x,p.y,6,3,BeatingSurface.Chalk);
                foreach(var p in water)Sweep(p.x,p.y,6,3,BeatingSurface.Shingle);
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                    if(plan.IsApproach(x,y))bed[x,y]=BeatingSurface.Track;
                foreach(var p in water)Spur(p.x,p.y);
                foreach(var p in workings)
                {
                    Spur(p.x,p.y);
                    TraceAt(p.x-2,p.y+1,BeatingTrace.SortingBed);
                    TraceAt(p.x+1,p.y-1,BeatingTrace.Jar);
                }
                bool west=plan.RoadEastWest;
                if(plan.Formation!=Formation.SaltPan || dice.Next(3)==0)
                    Pitch(west?9:46,west?34:71,true);
                if(plan.Formation==Formation.CaravanRoad || dice.Next(3)==0)
                    Pitch(west?46:9,west?71:34,false);
                foreach(var c in camps) Spur(c.x,c.y);
                // Scattered cairns stand beside routes, never on them.
                foreach(var p in signs)TraceAt(p.x+1,p.y,BeatingTrace.Cairn);
                for(int i=0;i<5;i++)
                {
                    int ax=5+i*15+dice.Next(6);
                    for(int j=0;j<20;j++)
                    {
                        int y=2+dice.Next(21);
                        if(!Vacant(ax,y) || !(plan.IsApproach(ax,y+1)||plan.IsApproach(ax,y-1)))continue;
                        TraceAt(ax,y,BeatingTrace.Cairn);break;
                    }
                }
                if(form==Formation.RuinField || form==Formation.DuneBelt)
                    for(int i=0;i<4;i++)
                    {
                        int ax=7+18*i+dice.Next(6),ay=dice.Next(3,21);
                        int span=3+(i%3);
                        for(int x=0;x<span;x++)TraceAt(ax+x,ay,BeatingTrace.Footing);
                        if(i!=2)TraceAt(i%2==0?ax:ax+span-1,ay+(i==1?-1:1),BeatingTrace.Footing);
                    }
                if(form!=Formation.SaltPan && form!=Formation.WindBarrens)
                {
                    foreach(var p in water)Scatter(p.x,p.y,9,true);
                    for(int i=0;i<6;i++)
                    {
                        int x=8+i*12+dice.Next(6),y=dice.Next(4,H-4),best=-1;
                        for(int j=3;j<H-3;j++)
                        {
                            if(!Vacant(x,j))continue;
                            int score=dice.Next(8);
                            if(plan.ObjectAt(x-2,j) is "DuneCrest" or "Rock" or "SandstoneWall")score+=16;
                            if(bed[x,j]==BeatingSurface.Shingle)score+=4;
                            if(score>best){best=score;y=j;}
                        }
                        Scatter(x,y,9,form==Formation.BrineLens);
                    }
                }
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    var kind=bed[x,y];
                    if(kind==BeatingSurface.Sand||plan.IsWater(x,y))continue;
                    foreach(var e in zone.GetCell(x,y).Objects)
                        if(e.BlueprintName=="Sand") { Mark(e,kind);break; }
                }
            }
        }
    }
}
