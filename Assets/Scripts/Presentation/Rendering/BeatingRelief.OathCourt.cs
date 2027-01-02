using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // The two settlements share a loom. Their walls, shade, water
        // and inhabitants remain separate. Slots 352–429 carry the common
        // equipment. Leave room at the end for the people actually present.
        const int Council=0, Sluice=99, Cedar=124, RedSide=140, SpanFelt=156,
            Pledge=196, GuestPennon=212, ThresholdMat=224, SaltMat=432;

        // One address plan per visited court. It records the bounds of the
        // cloth, never the presence of a person, wall or pole.
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Zone,FirstTentCompositionPlan> Gatherings =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Zone,FirstTentCompositionPlan>();
        static FirstTentCompositionPlan NewCourt(Zone z) =>
            FirstTentCompositionPlan.Create(z.ZoneID,WorldLocationContext.For(z).WorldSeed);
        static FirstTentCompositionPlan CourtFor(Zone z) =>
            Gatherings.TryGetValue(z,out var plan)?plan:Gatherings.GetValue(z,NewCourt);
        internal static bool OnOathMat(Zone zone,Entity owner)
        {
            var plan=CourtFor(zone);
            var cell=zone.GetEntityCell(owner);
            return cell!=null && Math.Abs(cell.X-plan.OathX)<=5 && Math.Abs(cell.Y-plan.OathY)<=4;
        }

        void SetOath(FirstTentCompositionPlan plan)
        {
            shelters=new Shelter[plan.Rooms.Count];
            for(int i=0;i<shelters.Length;i++)
            {
                var t=plan.Rooms[i];
                shelters[i]=new Shelter(t.X,t.Y,t.Width,t.Height,t.DoorX,t.DoorY,i);
            }
        }

        static int InsideTent(int job,int i,int j) =>
            (job<2?ThresholdMat+job*64:SaltMat+(job-2)*64)+16*j+i;

        int OathGround(SeenTerrain kind,int x,int y,int mask)
        {
            if(kind==SeenTerrain.OathWall)return GreatWall(x,y,mask);
            if(kind==SeenTerrain.GuestRoom)
            {
                int slot=WorkAt(x,y);
                if(slot<0)return -1;
                var room=shelters[slot];
                int i=x-room.X-1, j=y-room.Y-1;
                return i<0 || i>=room.W-2 || j<0 || j>=room.H-2?-1:InsideTent(slot,i,j);
            }
            if(kind is not (SeenTerrain.Sand or SeenTerrain.GuestLane))return -1;
            int u=x-courtX,v=y-courtY;
            if(Math.Abs(u)<=5 && Math.Abs(v)<=4)return Council+(v+4)*11+u+5;
            if(x>=38 && x<=42 && y>=11 && y<=13 &&
                (kind==SeenTerrain.GuestLane || x==40 && y==12))
                return Sluice+(y-11)*5+x-38;
            return -1;
        }

        int GreatWall(int x,int y,int mask)
        {
            int i=WorkAt(x,y);
            if(i<0 || mask is not (5 or 10))return Cedar+mask;
            var t=shelters[i];
            if(mask==5)
                return RedSide+(x==t.X?0:8)+(y-t.Y)%8;
            int left=t.X,right=t.X+t.W-1;
            if(y==t.EntryY)
            {
                int width=t.Job==0?3:2;
                if(x<t.EntryX)right=t.EntryX-width;
                else left=t.EntryX+width;
            }
            int run=right-left;
            if(x<=left || x>=right || run<2)return Cedar+mask;
            int lengths=Math.Max(1,(run+2)/4);
            for(int k=0;k<lengths;k++)
            {
                int a=left+run*k/lengths,b=left+run*(k+1)/lengths;
                if(x==a || x==b)return Cedar+mask;
                if(x<a || x>b)continue;
                // Each cord goes from post to post. The frill belongs to
                // the inside edge, with a shorter one at the guest door.
                int style=y==t.Y?(t.Job==0 || t.Job==1 && k==0?3:2):
                    (t.Job*3+left+k)%4==0?1:0;
                return SpanFelt+10*style+(b-a-2)*(b-a-1)/2+x-a-1;
            }
            return Cedar+mask;
        }

        int OathFlag(int x,int y)
        {
            if(Math.Abs(x-courtX)!=6 || Math.Abs(y-courtY)!=5)return GuestPennon;
            int number=(x>courtX?1:0)+(y>courtY?2:0);
            return Pledge+4*number;
        }

        void DrawOath()
        {
            for(int v=-4;v<=4;v++)
            for(int u=-5;u<=5;u++)
            {
                AtLoom(Council+(v+4)*11+u+5);
                ThreeLengths(u,v);
            }
            for(int k=0;k<15;k++)
            {
                AtLoom(Sluice+k);
                WellClay(k%5-2,k/5-1);
            }
            for(int i=0;i<16;i++)
            {
                AtLoom(Cedar+i);TentStake(i);
                AtLoom(RedSide+i);CrossWoven(i);
            }
            for(int style=0;style<4;style++)
            for(int span=2;span<=5;span++)
            for(int i=1;i<span;i++)
            {
                AtLoom(SpanFelt+style*10+(span-2)*(span-1)/2+i-1);
                OathSwag(i,span,style);
            }
            for(int i=0;i<5;i++)
            for(int k=0;k<4;k++)
            {
                AtLoom(Pledge+i*4+k);
                TornPennant(i,(k+i)%4);
            }
            foreach(var room in shelters)
            for(int j=0;j<room.H-2;j++)
            for(int i=0;i<room.W-2;i++)
            {
                AtLoom(InsideTent(room.Job,i,j));
                TentFloor(room,i,j);
            }
            OutfitWellmeet();
            for(int i=0;i<4;i++)
            {
                AtLoom(Lift+i);RopeWell(i<2,i%2==1);
            }
        }

        // Three lengths joined and repaired at different times. Only the
        // outer ends fray. The west threshold crosses all three without
        // meeting a post, a step or a different gameplay surface.
        void ThreeLengths(int dx,int dy)
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int u=dx*W+x-8,v=dy*H+y-12;
                int band=u<-33?-1:u>33?1:0;
                int a=Math.Abs(u),b=Math.Abs(v),d=78-a,h=94-b;
                int baseWool=band<0?0x9e512d:band==0?0xd19b61:0x984b30;
                int tone=0xbe8253;
                // Sand rolls over the south-west corner. The pads in the
                // thread are worn perpendicular to the route between wells.
                int drift=Math.Min((u+76)*2+94-v+(u+81)%7,(u+78)*3+(102-v)/2+2);
                int line=Math.Abs(v+6-(u+77)/14);
                if(d<0 || h<0)
                {
                    bool side=d<0;
                    int t=side?v+110:u+90;
                    int r=side?-d:-h;
                    int run=(t*5+t/9*31)%13;
                    int style=(t/6+t/39*3)%6;
                    int tufts=style==0?1:style==1?2:style<4?3:4;
                    if((side?h:d)>0)
                    {
                        // Half of the short threads are pressed into the
                        // sand. No stakes across the two open sides.
                        int n=tufts+run%3-(side?2:0);
                        if(side && line<20)n-=3;
                        if(r<=2 && (u>0 || v>0))tone=0x99532e;
                        if(r==1)tone=0xae7041;
                        if(r<=n && (t+run/2)%7>1 && drift>18)
                            tone=t%3==0 || run<5?0xeac389:0xb07843;
                    }
                    if(N(12)<4)tone=Tone(tone,N(11)-5);
                }
                else
                {
                    int edge=Math.Min(h,d), warp=94+v, seam=Math.Abs(a-33);
                    if(edge>12)
                    {
                        tone=baseWool;
                        if((warp+band)%4==0)tone=Tone(tone,-7);
                        if((u+81)%7==0 && N(4)==0)tone=Tone(tone,7);
                        if(band!=0)
                        {
                            int j=(warp+14)%36,z=a-44;
                            if(z==0 || z==18)tone=0x692731;
                            if(z==1 || z==17)tone=0xd68149;
                            if(j is 3 or 29 && z>2 && z<16)tone=0x743134;
                            int dot=Math.Abs(z-9)+Math.Abs(j-16)/2;
                            if(dot<=6)
                                tone=dot>=5?0xc47542:dot>=3?0x6d2831:dot==2?0xd48855:0x3a243a;
                        }
                        else if(a>26 && h>17)
                            tone=a==30?0xe2a85e:a==29?0x9e533e:tone;
                        if(seam<=1)
                            tone=seam==0?0x732d2c:warp%5<2?0xe69c58:0x945236;
                        // Darned over the original design. Preserve enough of
                        // the buried motif to avoid a bright square of paving.
                        int i=u<0?u+59:56-u, jx=u<0?v-32:v+59;
                        if(i>=0 && i<14 && jx>=0 && jx<11 && i+jx>1 && i+jx<22)
                        {
                            bool hem=jx==0 || jx==10 || i==0 || i==13;
                            if(hem)tone=(i+jx)%3==0?0xe2a560:0x6e3629;
                            else tone=Mix(tone,(i+jx)%4==0?0xae5a31:0x81342a,72);
                        }
                    }
                    else
                    {
                        int t=h<d?u+82:warp;
                        tone=edge switch
                        {
                            0 or 2=>0x5c2632,1=>0xdf9c60,3 or 11=>0x9e3e2b,
                            12=>0x662538,_=>0x83202b
                        };
                        int rung=(t+2)%24;
                        if(edge>4 && edge<10 && Math.Max(d,h)>14)
                        {
                            if(rung is 2 or 5 or 8)tone=rung==5?0xeebe81:0xd78a4e;
                            if(rung>13 && rung<20 && edge is >5 and <9)
                                tone=rung==14 || rung==19?0xd58a44:0x32223a;
                        }
                    }
                    int wear= Math.Max(0,17-line);
                    if(wear>0)tone=Mix(tone,0xe2aa6b,N(9)+wear*(a>57?3:1));
                    if(drift<36)
                    {
                        if(drift<24 || N(24)>drift-17)tone=drift<23?0xc58855:0xa45334;
                        if(drift is >=17 and <22)tone=0xedb875;
                    }
                }
                Dot(x,y,Tone(tone,N(11)-5));
            }
        }
    }
}
