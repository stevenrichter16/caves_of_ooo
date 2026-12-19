using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string SuncutMarker="Overwrit.Suncut";

        // Keep a low passage along the south boundary. Start from the actual
        // beds and grow along the last band of sediment, stopping at the old
        // approaches. A piece across a road is not part of this terrace.
        IEnumerable<Cell> DryShoulder(OverwritCompositionPlan p,List<Cell> beds,List<Cell> keep,int trim)
        {
            var (column,_,_)=WorldMap.FromZoneID(ZoneID);
            int start=Math.Min(beds[0].X,beds[1].X);
            int end=Math.Max(beds[0].X,beds[1].X);
            int left=column==0 ? 14 : column==1 ? 11 : 8;
            int right=column==0 ? 9 : column==1 ? 15 : 18;
            int lo=Math.Max(2,start-left+trim*3);
            int hi=Math.Min(Width-3,end+right-trim*3);
            var clay=new HashSet<Cell>();
            for(int x=lo;x<=hi;x++)
            {
                int side=Math.Min(x-lo,hi-x);
                int fromBeds=Math.Max(0,Math.Max(start-x,x-end));
                int back=Height-8,face=Height-3;
                switch(column)
                {
                    case 0:
                        // The western fan narrows in long dry steps to the west.
                        back+=Math.Min(3,Math.Max(0,start-x+1)/4);
                        face-=Math.Max(0,x-end)/3;
                        break;
                    case 1:
                        // A raised tongue leans toward the lower cave road.
                        back+=Math.Min(3,(fromBeds+2)/4);
                        face-=Math.Min(2,Math.Max(0,start-x)/4);
                        if(x>=end+3 && x<=end+7)face++;
                        break;
                    default:
                        // The return of the south rim wraps around an open
                        // recess. A wide tread connects its two shoulders.
                        int turn=x-end;
                        back+=turn>6 ? Math.Min(3,(turn-4)/4) : 0;
                        if(turn>=2 && turn<=10)face-=Math.Min(3,Math.Min(turn-1,11-turn));
                        if(turn>=12)face++;
                        break;
                }
                if(side<2)back++;
                if(side==0)face--;
                if(x>=start && x<=end)
                {
                    back=Math.Min(back,Math.Min(beds[0].Y,beds[1].Y));
                    face=Math.Max(face,Math.Max(beds[0].Y,beds[1].Y));
                }
                for(int y=back;y<=face;y++)
                {
                    if(p.IsApproach(x,y))continue;
                    var c=GetCell(x,y);
                    // Beside a diagonal exit, set the last broad course back
                    // with the one below it. This leaves a two-row face for a
                    // side stair without paving over the approach or a crop.
                    if(y==Height-5 && p.IsApproach(x,y+1) && !beds.Contains(c))continue;
                    if(!beds.Contains(c) && keep.Exists(k=>Math.Abs(k.X-x)+Math.Abs(k.Y-y)<=1))continue;
                    clay.Add(c);
                }
            }
            var pending=new Queue<Cell>();
            void Enqueue(int x,int y)
            {
                var cell=GetCell(x,y);
                if(clay.Remove(cell))pending.Enqueue(cell);
            }
            Enqueue(beds[0].X,beds[0].Y);
            while(pending.Count>0)
            {
                var cell=pending.Dequeue();
                yield return cell;
                Enqueue(cell.X-1,cell.Y);
                Enqueue(cell.X+1,cell.Y);
                Enqueue(cell.X,cell.Y-1);
                Enqueue(cell.X,cell.Y+1);
            }
        }
    }
}
