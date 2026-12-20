using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string WaysideMarker="Overwrit.Wayside";
        public bool HasWayside { get; private set; }

        // Keep the last two columns of the old road level, and keep the
        // full space between the benches open even where their aprons end.
        static bool ByPilgrimSeat(OverwritCompositionPlan p,int x,int y)
        {
            for(int j=y-1;j<=y+1;j++)
            for(int i=x-1;i<=x+1;i++)
                if(p.ObjectAt(i,j) is "OverwritPilgrimBench" or "OverwritWaymarker")return true;
            return p.ZoneID=="Overworld.4.12.0" && p.ObjectAt(76,y)=="OverwritWaymarker";
        }

        // Put the later turns further down the verge. Favor growth, but
        // keep the north end of the second walk open where the road forks.
        List<(int score,Cell first,Cell second)> WaysideBeds(OverwritCompositionPlan p,HashSet<Cell> dry)
        {
            var options=new List<(int score,Cell first,Cell second)>();
            bool Bare(Cell c)=>dry.Contains(c) && !p.IsApproach(c.X,c.Y) && !ByPilgrimSeat(p,c.X,c.Y)
                && !c.IsInterior && c.Occupants.Count==1 && c.Objects.Count==1
                && c.Objects[0].BlueprintName=="OverwritGround" && !c.Objects[0].HasTag("Plantable")
                && !c.Objects[0].HasPart<CultivatedSoilPart>();
            var (_,row,_)=WorldMap.FromZoneID(ZoneID);
            for(int y=3;y<=Height-6;y++)
            {
                int score=row switch
                {
                    11=>-5*Math.Abs(y-18),
                    13=>-4*Math.Abs(y-10),
                    _=>0
                };
                for(int j=y-3;j<=y+5;j++)
                for(int x=72;x<=77;x++)
                {
                    if(p.ObjectAt(x,j)=="OverwritNewGrowth")score+=2;
                    if(p.IsApproach(x,j) || !dry.Contains(GetCell(x,j)))score-=2;
                }
                for(int x=73;x<=75;x++)
                {
                    var first=GetCell(x,y);
                    var second=GetCell(x==75?74:x+1,y+2);
                    if(Bare(first) && Bare(second))options.Add((score-Math.Abs(x-74),first,second));
                }
            }
            options.Sort((a,b)=>a.score!=b.score ? b.score.CompareTo(a.score) :
                a.first.Y!=b.first.Y ? a.first.Y.CompareTo(b.first.Y) : a.first.X.CompareTo(b.first.X));
            return options;
        }

        // The five east-facing walks have different lengths and bends.
        // Clip each horizontal course at the real road, bench and cave.
        // A clipped end may shorten the walk, never leave a detached spur.
        IEnumerable<Cell> WaysideShoulder(OverwritCompositionPlan p,List<Cell> beds,List<Cell> keep,int trim)
        {
            var (_,row,_)=WorldMap.FromZoneID(ZoneID);
            int start=Math.Min(beds[0].Y,beds[1].Y);
            int end=Math.Max(beds[0].Y,beds[1].Y);
            int north=row switch {10=>3,11=>8,12=>4,13=>5,_=>3};
            int south=row switch {10=>7,11=>3,12=>4,13=>5,_=>7};
            int lo=Math.Max(1,start-Math.Max(1,north-trim));
            int hi=Math.Min(Height-2,end+Math.Max(1,south-trim));
            var clay=new HashSet<Cell>();
            for(int y=lo;y<=hi;y++)
            {
                int west=72,east=77;
                int t=y-lo,b=hi-y;
                if(trim<3)
                {
                    switch(row)
                    {
                        case 10: // turn out to meet the Spread
                            west+=Math.Max(0,4-b)/2;
                            if(t<2)west++;
                            east-=Math.Max(0,3-t);
                            break;
                        case 11: // a long roadside head above a south-west fold
                            if(t<2 || b>=6)west+=2;
                            if(b<=3)east-=b<=1 ? 2 : 1;
                            break;
                        case 12: // round the head above the gathering
                            if(t==0 || b==0){west++;east--;}
                            break;
                        case 13: // two shoulders facing the quiet
                            if(Math.Abs(y-(lo+hi)/2)<=1)west+=2;
                            if(t==0 || b==0)east--;
                            break;
                        default: // taper back towards the low bench
                            if(t<=2)west+=2;
                            if(b<=2)east-=2;
                            break;
                    }
                }
                foreach(var c in beds)
                    if(c.Y==y){west=Math.Min(west,c.X);east=Math.Max(east,c.X);}
                for(int x=west;x<=east;x++)
                {
                    var c=GetCell(x,y);
                    if(p.IsApproach(x,y) || ByPilgrimSeat(p,x,y) || keep.Contains(c))continue;
                    if(!beds.Contains(c) && keep.Exists(k=>Math.Abs(k.X-x)+Math.Abs(k.Y-y)<=1))continue;
                    clay.Add(c);
                }
                // Remove narrow teeth left by clipping against a slanted
                // approach. Never shave a wild bed from the end of a row.
                for(int x=west;x<=east;x++)
                {
                    var c=GetCell(x,y);
                    if(!beds.Contains(c) && !clay.Contains(GetCell(x-1,y)) &&
                        !clay.Contains(GetCell(x+1,y)))clay.Remove(c);
                }
            }
            var pending=new Queue<Cell>();
            void Enqueue(Cell c)
            {
                if(clay.Remove(c))pending.Enqueue(c);
            }
            Enqueue(beds[0]);
            while(pending.Count>0)
            {
                var c=pending.Dequeue();
                yield return c;
                Enqueue(GetCell(c.X-1,c.Y));
                Enqueue(GetCell(c.X+1,c.Y));
                Enqueue(GetCell(c.X,c.Y-1));
                Enqueue(GetCell(c.X,c.Y+1));
            }
        }

        static int WaysideScore(Cell left,Cell a,Cell right,Cell b)
        {
            if(a.Y!=left.Y || b.Y!=right.Y)return 3;
            if(a.X-left.X==b.X-right.X)return -8;
            return 10-Math.Abs(left.Y-right.Y);
        }
    }
}
