using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using static System.Math;

// Standalone observation only. Call after all builders, population and upper
// routes. Never move the actor or grant sight and never mark a real landmark.
sealed class BeatingScout
{
    const int W=Zone.Width, H=Zone.Height, Size=W*H;
    readonly Zone zone;
    readonly BeatingCompositionPlan plan;
    readonly Entity traveler;
    readonly FieldOfView.Survey survey;
    readonly bool[] bare=new bool[2*Size], held=new bool[2*Size];
    readonly Cell[] sites=new Cell[2*Size];
    readonly Dictionary<int,Cue> cues=new();
    readonly int[] headings={-1,1,-W,W};
    readonly List<(int i,string gate)> gates=new();
    readonly string folder;
    int target;

    [Flags]
    enum Cue { None=0, Landmark=1, Pool=2, Rock=4, Rise=8, Wall=16, Road=32, Column=64, Plate=128 }

    internal BeatingScout(Zone z,Entity player,int seed,string output)
    {
        zone=z;
        plan=BeatingCompositionPlan.Create(z.ZoneID,seed);
        traveler=player;
        folder=output;
        survey=new FieldOfView.Survey(z);
        var here=WorldMap.FromZoneID(z.ZoneID);
        void Gate(int wx,int wy,int column,int row,string edge)
        {
            if (WorldMapAuthoring.InBounds(wx,wy)) gates.Add((column+W*row,edge));
        }
        Gate(here.x-1,here.y,0,plan.WestY,"W");
        Gate(here.x+1,here.y,W-1,plan.EastY,"E");
        Gate(here.x,here.y-1,plan.NorthX,0,"N");
        Gate(here.x,here.y+1,plan.SouthX,H-1,"S");
    }

    static int At(Cell c) => c.X+W*c.Y+(c.Level==WalkLevel.Upper ? Size : 0);
    static string Point(int i) => i<0 ? "-" : $"{i%W},{i%Size/W}";

    void Inventory(Cell c)
    {
        int i=At(c);
        sites[i]=c;
        bare[i]=!c.IsFoundation && zone.CanPlanFootprint(traveler,c.X,c.Y,c.Level,true)
            && !c.Objects.Any(e=>e.HasPart<LiquidPoolPart>() || e.BlueprintName=="OilSlick");
        held[i]=bare[i] && !zone.CanPlaceOnLevel(traveler,c.X,c.Y,c.Level);
        Cue cue=Cue.None;
        if(c.Level==WalkLevel.Upper || c.IsFoundation) cue|=Cue.Rise;
        foreach(var e in c.Objects)
        {
            if(e.GetPart<RenderPart>() is not { Visible:true } || e.HasTag("Creature"))continue;
            cue|=e.BlueprintName switch
            {
                "Well" or "Cistern" or "CampAwning" or "GuestClothPole" or "PaleSaltVein"
                    or "Signpost" or "StairsDown" or "TentWallDoor" => Cue.Landmark,
                "BrinePool" when e.GetPart<LiquidPoolPart>() is { Volume:>0 } => Cue.Pool,
                "Rock"=>Cue.Rock, "DuneCrest"=>Cue.Rise,
                "StoneWall" or "SandstoneWall" or "TentWall"=>Cue.Wall,
                "SaltCrust"=>Cue.Plate,
                "Pillar" or "BrokenColumn"=>Cue.Column,
                "RoadStone"=>Cue.Road,
                _=>Cue.None
            };
        }
        int key=i%Size;
        if(cue!=Cue.None) cues[key]=cue | (cues.TryGetValue(key,out var prior)?prior:Cue.None);
    }

    bool Step(int i,int direction,bool low,out int j)
    {
        j=-1;
        var c=sites[i];
        int x=c.X+direction%W, y=c.Y+direction/W;
        if((uint)x>=W || (uint)y>=H)return false;
        var next=zone.StepDestination(c,x,y);
        if(next==null || low && next.Level!=WalkLevel.Ground || zone.StepDestination(next,c.X,c.Y)!=c)
            return false;
        j=At(next);
        return bare[j];
    }

    // Route to the focus from every connected cell. Independent tie orders.
    // The intended route pays a penalty for leaving the actual approach.
    // The alternative counts only steps. Ignore temporary creature occupancy
    // for both and separately record the number of such cells encountered.
    int[] Routes(bool intended,bool low)
    {
        int[] price=new int[sites.Length], parent=new int[sites.Length];
        Array.Fill(price,int.MaxValue); Array.Fill(parent,-1);
        var todo=new SortedSet<(int cost,int order,int i)>();
        price[target]=0; parent[target]=target;
        int serial=0;
        todo.Add((0,serial,target));
        while(todo.Count>0)
        {
            var node=todo.Min; todo.Remove(node);
            if(price[node.i]!=node.cost)continue;
            for(int k=0;k<4;k++)
            {
                if(!Step(node.i,headings[intended ? k : 3-k],low,out int j)) continue;
                int cost=node.cost+(intended && !plan.IsApproach(sites[j].X,sites[j].Y) ? 6 : 1);
                if(cost>=price[j])continue;
                price[j]=cost;
                parent[j]=node.i;
                todo.Add((cost,++serial,j));
            }
        }
        return parent;
    }

    struct Group
    {
        public int find,water,rocks,rise,wall,road,column,salt;
        public void Add(Cue cue)
        {
            if((cue&Cue.Landmark)!=0) find++;
            if((cue&Cue.Pool)!=0) water++;
            if((cue&Cue.Rock)!=0) rocks++;
            if((cue&Cue.Rise)!=0) rise++;
            if((cue&Cue.Wall)!=0) wall++;
            if((cue&Cue.Road)!=0) road++;
            if((cue&Cue.Column)!=0) column++;
            if((cue&Cue.Plate)!=0) salt++;
        }
        public bool Bearing => find>0 || water>=7 || rocks>=5 || rise>=6 || wall>=5 || road>=12 || column>=3 || salt>=9;
        public bool Framed => water>=18 || rocks>=10 || rise>=14 || wall>=9 || road>=24 || column>=5 || salt>=20 || find>=2;
    }

    struct Gap
    {
        public int start,longest;
        int run;
        public void Test(int k,bool seen)
        {
            run=seen ? 0 : run+1;
            if (run<=longest) return;
            longest=run;
            start=k+1-run;
        }
    }

    void View(string gate,int origin,int[] route,string style,StreamWriter report)
    {
        string id=$"{plan.Seed}\t{zone.ZoneID}\t{plan.Formation}\t{gate}\t{style}\t{Point(origin)}\t{Point(target)}";
        if (route[origin]<0)
        {
            report.WriteLine(id+"\t-1");
            return;
        }
        var path=new List<int>();
        var keys=new System.Text.StringBuilder();
        for(int at=origin;;at=route[at])
        {
            path.Add(at);
            if (at==target)break;
            keys.Append((route[at]-at) switch {1=>'R',-1=>'L',W=>'D',-W=>'U',_=>throw new InvalidOperationException()});
        }

        var normal=new Gap();
        var wide=new Gap();
        var clamped=new Gap();
        var framing=new bool[path.Count];
        for(int k=0;k<path.Count;k++)
        {
            var c=sites[path[k]];
            var seen=survey.From(c.X,c.Y,48);
            var from=sites[path[Max(0,k-1)]];
            var to=sites[path[Min(path.Count-1,k+5)]];
            int hx=to.X-from.X, hy=to.Y-from.Y;
            double back=-Sqrt(hx*hx+2.25*hy*hy);
            // The regular 1920 player shows 45.6 by 19.1 cells. Count
            // whole cells only and clamp the world at the four boundaries.
            double cx=Clamp((double)c.X,22.3,W-1-22.3),cy=Clamp(c.Y,9,H-10);
            Group near=default,far=default,screen=default;
            foreach(var item in cues)
            {
                int p=item.Key;
                if(!seen[p])continue;
                int u=p%W,v=p/W,dx=u-c.X,dy=v-c.Y;
                if(Abs(u-cx)<=22 && Abs(v-cy)<=9)screen.Add(item.Value);
                if(hx*dx+2.25*hy*dy<back || Abs(dx)>20 || Abs(dy)>8)continue;
                far.Add(item.Value);
                if (Abs(dx)<=15 && Abs(dy)<=6) near.Add(item.Value);
            }
            normal.Test(k,near.Bearing);
            wide.Test(k,far.Bearing);
            clamped.Test(k,screen.Bearing);
            framing[k]=screen.Framed;
        }
        int frameCount=0;
        for(int j=normal.start;j<normal.start+normal.longest;j++) if(framing[j])++frameCount;
        report.WriteLine($"{id}\t{path.Count-1}\t{path.Count(i=>held[i])}\t{path.Count(i=>!plan.IsApproach(i%W,i/W))}\t{normal.longest}\t{wide.longest}\t{clamped.longest}\t{frameCount}\t{Point(path[normal.start])}\t{keys}");
    }

    static StreamWriter Output(string file,string header)
    {
        bool fresh=!File.Exists(file);
        var log=new StreamWriter(file,true);
        if(fresh)log.WriteLine(header);
        return log;
    }

    internal void Inspect()
    {
        var mask=new byte[Size];
        foreach(var c in zone.Cells)
        {
            mask[At(c)]=(byte)((c.Explored?1:0)+(c.IsVisible?2:0));
            Inventory(c);
        }
        if(zone.UpperLayout!=null)
            foreach(var c in zone.UpperCells)Inventory(c);
        target=Enumerable.Range(0,Size).Where(i=>bare[i])
            .OrderBy(i=>Abs(i%W-plan.FocalX)+Abs(i/W-plan.FocalY)).First();
        var intended=Routes(true,true);
        var direct=Routes(false,true);
        var all=Routes(false,false);
        using var report=Output(Path.Combine(folder,"bearings.tsv"),
            "seed\tzone\tformation\tedge\tmethod\tstart\ttarget\tlength\toccupied\toutOfApproach\tnearGap\twideGap\tscreenGap\tframedInGap\tgapStart\tpath");
        foreach(var entrance in gates)
        {
            View(entrance.gate,entrance.i,intended,"planned",report);
            View(entrance.gate,entrance.i,direct,"direct",report);
        }

        using var access=Output(Path.Combine(folder,"access.tsv"),
            "seed\tzone\tformation\trole\tpoint\tlevel\tground\tboth\toccupied\twork\tcheck");
        void Record(Cell c,string role,bool adjacent)
        {
            int i=At(c);
            bool upper=i>=Size;
            int work=i;
            if(adjacent)
            {
                work=-1;
                foreach(int direction in headings)
                {
                    var n=zone.GetCell(c.X+direction%W,c.Y+direction/W,c.Level);
                    if(n==null || all[At(n)]<0)continue;
                    work=At(n);
                    if(!held[work])break;
                }
            }
            bool ground=work>=0 && direct[work]>=0, both=work>=0 && all[work]>=0;
            bool ok=upper?both:ground;
            access.WriteLine($"{plan.Seed}\t{zone.ZoneID}\t{plan.Formation}\t{role}\t{Point(i)}\t{(int)c.Level}\t{ground}\t{both}\t{(work>=0 && held[work])}\t{Point(work)}\t{ok}");
        }
        Record(sites[target],"focus",false);
        foreach(var gate in gates) Record(sites[gate.i],"gate"+gate.gate,false);
        foreach(var c in sites)
        {
            if(c==null)continue;
            if(c.Level==WalkLevel.Ground && mask[At(c)]!=((c.Explored?1:0)+(c.IsVisible?2:0)))
                throw new InvalidOperationException("Sight mutation at "+zone.ZoneID);
            if(c.Level==WalkLevel.Upper && zone.UpperLayout.TryStair(c.X,c.Y,out var foot))
            {
                var g=zone.GetCell(foot.x,foot.y);
                if(zone.StepDestination(g,c.X,c.Y)!=c || zone.StepDestination(c,foot.x,foot.y)!=g)
                    throw new InvalidOperationException("One-way flight at "+zone.ZoneID);
                Record(g,"foot",false); Record(c,"head",false);
            }
            if(c.Level==WalkLevel.Upper && zone.UpperLayout.TrySupport(c.X,c.Y,out var sup) && sup==UpperSupport.Span)
            {
                Record(c,"span",false); Record(zone.GetCell(c.X,c.Y),"under",false);
            }
            foreach(var owner in c.Objects)
            {
                if(owner.HasPart<StairsDownPart>()) Record(c,"cave",false);
                if(owner.BlueprintName is "PaleSaltVein" or "Well" or "Cistern" or "CampAwning" or "Signpost")
                    Record(c,owner.BlueprintName,!bare[At(c)]);
            }
        }
    }
}
