using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Fixed-size material strips. The 16 joins are NESW, with bits set
        // for neighboring boards or walls, but for DRY neighbors at water.
        private const int Packing = Residents + PeatWorksFigures.ResidentCount;
        private const int Setts = Packing + MeadowCount, CutStone = Setts + 4*16;
        private const int Channel = CutStone + 4*16;
        internal const int Hull = Channel + 8*16, Rolls = Hull+1, WindingWell = Rolls+1,
            Descent = WindingWell+1, DryWell = Descent+1, Marquetry = DryWell+1;

        internal static int YardFrame(int x,int y) => Packing+(x+South*y)%MeadowCount;
        internal static int RoadFrame(int x,int y,int mask)
            => Setts+(PeatWorksRelief.Pattern(x,y)&3)*16+mask;
        internal static int SandFrame(int x,int y,int mask)
            => CutStone+((x+3*y)&3)*16+mask;
        internal static int CanalFrame(int x,int y,int dry)
            => Channel+(PeatWorksRelief.Pattern(x,y)&7)*16+dry;

        private sealed partial class Painter
        {
            private readonly int[] earthDay={0x47512f,0x585c34,0x6b613b,0x77643f,0x816942,0x876f45,0x967848,0xb19864};
            private readonly int[] earthNight={0x173338,0x213637,0x2b353c,0x30353e,0x39383d,0x3c3e44,0x51474a,0x705952};
            private readonly int[] blockDay={0x352732,0x593f39,0x7a5840,0x95724d,0xac875a,0xc8a671,0xe6ce90};
            private readonly int[] blockNight={0x19192a,0x2a2431,0x3e3842,0x50434a,0x635457,0x876e64,0xab8c76};
            private int[] Ground => dusk ? earthNight : earthDay;
            private int[] Sandstone => dusk ? blockNight : blockDay;
            private int Patina => dusk ? 0x25897f : 0x409b83;

            private void DrawQuay()
            {
                for (int i=0;i<MeadowCount;i++)
                {
                    Start(Packing+i,i+97); PackedEarth(i,true);
                }
                for (int mask=0;mask<16;mask++)
                {
                    for (int k=0;k<4;k++)
                    {
                        Start(Setts+k*16+mask,k); PackedEarth(55+k,false); Pavers(mask);
                        Start(CutStone+k*16+mask,k); SandstoneCourse(mask,k);
                    }
                    for (int k=0;k<8;k++)
                    {
                        Start(Channel+k*16+mask,k); Sluice(mask,k);
                    }
                }
                Start(Hull,0); Trestle();
                Start(Rolls,0); TollBook();
                Start(WindingWell,0); Windlass(true);
                Start(DryWell,0); Windlass(false);
                Start(Descent,0); Stairwell();
                Start(Marquetry,0,5,3); RopeInlay();
                DrawRooms();
            }

            // A braided border and paired lozenges cut into the service floor.
            private void RopeInlay()
            {
                for (int y=0;y<H*3;y++)
                for (int x=0;x<W*5;x++)
                {
                    int edge=Math.Min(Math.Min(x,79-x),Math.Min(y,71-y));
                    int knot=Math.Abs(Math.Abs(x-40)-18)+Math.Abs(y-36);
                    int course=(x+y)/4;
                    int dark=dusk?0x142835:0x234143, mid=dusk?0x1e3741:0x32514e;
                    int c=course%2==0 ? mid : (dusk?0x213b45:0x375550);
                    if (edge<7) c=edge switch
                    {
                        0 or 6 => Ink, 2 or 5 => Sandstone[4],
                        3 when course%2==0 => Sandstone[5], _ => dark
                    };
                    else if (knot==17 || knot==13) c=Patina;
                    else if (knot==15 || knot==5) c=Sandstone[5];
                    else if (knot<5) c=wood[2];
                    if (edge>7 && (x%16==0 || y%12==0)) c=dark;
                    Dot(x,y,c);
                }
            }

            // Blended runs of earth and salt-tolerant grass. The light chips
            // lie flat on the soil, shorter than the reeds at the waterline.
            private void PackedEarth(int key,bool clumps)
            {
                for (int y=0;y<H;y++)
                for (int x=0;x<W;x++)
                {
                    int p=Patch(key,x,y,1)+Patch(key,x,y,3)/2+N(19)-9;
                    Dot(x,y,Ground[Math.Clamp((p+168)/42,0,6)]);
                }
                for (int i=0;i<7;i++)
                {
                    int x=N(16),y=N(23);
                    Span(x,y,1+N(3),Ground[2+N(3)]);
                    if (N(3)==0) Span(x,y+1,1+N(2),Ground[6]);
                }
                if (!clumps) return;
                int grass=Patch(key,8,12,1);
                if (grass < -19 || N(10)==0)
                {
                    int count=grass<-19 ? 5 : 1;
                    for (int i=0;i<count;i++)
                    {
                        int x=N(16),y=5+N(18);
                        Span(x-3,y,6,Ground[1]);
                        for (int j=0;j<5;j++)
                        {
                            int dx=x-2+N(5),h=N(5)+1;
                            Stroke(dx,y,dx+1,y-h,g[1+N(3)]);
                            Dot(dx+1,y-h,g[4+N(3)]);
                        }
                        if (N(7)==0) Span(x,y-4,2,wood[6]);
                    }
                }
                else if (N(4)==0)
                {
                    int x=3+N(9), y=5+N(15);
                    for (int i=0;i<3;i++)
                    {
                        int dx=x+N(7)-3,dy=y+N(7)-3;
                        Span(dx-1,dy+1,3,Ground[2]);
                        Span(dx-1,dy,2,Ground[7]);
                        Dot(dx+1,dy-1,wood[5]);
                    }
                }
            }

            private void Pavers(int mask)
            {
                // Rubbed edges and inset lengths of stone on a continuous clay bed.
                for (int y=0;y<H;y++)
                for (int x=0;x<W;x++)
                {
                    int jitter=N(3);
                    bool inRow = y>=5+jitter && y<19-jitter && (x<8 ? (mask&8)!=0 : (mask&2)!=0);
                    bool inCol = x>=1+jitter && x<15-jitter && (y<12 ? (mask&1)!=0 : (mask&4)!=0);
                    if (inRow || inCol || x>=3 && x<13 && y>=7 && y<17)
                        Dot(x,y,Ground[5+N(2)]);
                }
                bool along = (mask&10)!=0;
                for (int i=0;i<(along?2:4);i++)
                {
                    int y=(along?7:1)+i*6;
                    if (!along && (i==0 && (mask&1)==0 || i==3 && (mask&4)==0)) continue;
                    int a=along && (mask&8)!=0 ? 0 : 2+N(3);
                    int b=along && (mask&2)!=0 ? 16 : 12+N(3);
                    if ((along || i==1) && N(2)==0)
                    {
                        int split=7+N(3);
                        Flagstone(a,y,split-a); Flagstone(split+1,y,b-split-1);
                    }
                    else Flagstone(a,y,b-a);
                }
                if (!along) return;
                if ((mask&1)!=0) Flagstone(3,1,10);
                if ((mask&4)!=0) Flagstone(3,19,10);
            }

            private void Flagstone(int x,int y,int w)
            {
                if (w<3) return;
                Span(x+1,y+4,w-1,Ground[2]);
                Rect(x,y+1,w,3,Sandstone[3+N(2)]);
                Span(x+1,y,w-2,Sandstone[4+N(2)]);
                Dot(x+1,y+1,Sandstone[5]);
                Dot(x+w-1,y+3,Ground[4]);
                if (w>6) Span(x+N(3),y+2,3,Sandstone[4]);
            }

            private void SandstoneCourse(int mask,int k)
            {
                bool east=(mask&2)!=0, west=(mask&8)!=0, returns=(mask&4)!=0;
                Rect(0,0,W,H,Ink);
                int lip=returns?H:8;
                for(int y=0;y<lip;y+=8)
                {
                    Rect(0,y,16,7,Sandstone[2]);Rect(1,y,15,6,Sandstone[4]);
                    Span(1,y,14,Sandstone[6]);Span(2,y+1,5+N(7),Sandstone[5]);
                    Span(2+N(7),y+4,3,Sandstone[3]);
                    if (!east) Rect(14,y,2,8,Sandstone[1]);
                    if (!west) Rect(0,y,2,8,Sandstone[5]);
                }
                if (!returns)
                {
                    for(int y=9;y<21;y+=4)
                    for(int x=y%8==1?-4:0;x<16;x+=8)
                    {
                        Rect(x,y,7,3,Sandstone[1+N(2)]);
                        Span(x,y,6,Sandstone[3]);
                    }
                    Span(0,21,16,Sandstone[2]);
                }
                // Copper flashings wrap the exposed ends of a run.
                if ((!east || !west) && (mask&5)!=5)
                {
                    int x=!east ? 10 : 1;
                    Rect(x,0,5,23,Ink);Rect(x+1,0,3,21,0x195355);
                    Rect(x+1,0,1,21,Patina);
                    for(int y=2;y<=18;y+=8)
                    {
                        Span(x,y,5,wood[4]); Span(x+1,y,3,wood[6]); Dot(x+2,y+1,wood[3]);
                    }
                }
                if (k==1 && east && west)
                {
                    for(int x=5;x<13;x++)
                    {
                        int y=5+N(3);
                        Rect(x,y,1,1+N(6),g[1]); Dot(x,y,g[5]);Dot(x,y+1,g[3]);
                    }
                }
                Bond(mask,k,true);
            }

            private void Sluice(int dry,int variant)
            {
                // Cool clear water with reflections of the cut along dry edges.
                int deep=dusk?0x09293e:0x104b59, mid=dusk?0x0c394b:0x155f6d;
                int shine=dusk?0x3b868a:0x69c6ae;
                Rect(0,0,16,24,deep);
                for (int y=0;y<24;y++)
                for (int x=0;x<16;x++)
                {
                    int d=24;
                    if ((dry&1)!=0) d=y;
                    if ((dry&4)!=0) d=Math.Min(d,23-y);
                    if ((dry&2)!=0) d=Math.Min(d,15-x);
                    if ((dry&8)!=0) d=Math.Min(d,x);
                    if (d==0) Dot(x,y,stone[1]);
                    else if (d==1) Dot(x,y,water[2]);
                    else if (d<5+N(3)) Dot(x,y,mid);
                }
                for (int i=0;i<5;i++)
                {
                    int x=N(15)-1,y=3+N(18);
                    Span(x,y,1+N(5),mid);
                    if (i==1 && variant%3==0) Span(x+1,y-1,2,water[5]);
                }
                for (int i=0;i<16;i+=3+N(4))
                {
                    if ((dry&1)!=0) Span(i,3+N(2),1+N(4),shine);
                    if ((dry&4)!=0) Span(i,19+N(2),1+N(4),shine);
                    if ((dry&2)!=0) Span(11+N(2),3+i,2,water[5]);
                    if ((dry&8)!=0) Span(2+N(2),3+i,2,water[5]);
                }
            }

            private void Trestle()
            {
                Shadow();
                for (int y=8;y<=16;y+=8)
                {
                    Rect(0,y,16,4,Ink); Span(1,y+1,14,wood[4]);
                    for (int x=1;x<=13;x+=12) Rect(x,y+2,2,4,wood[1]);
                }
                // Taper both ends. Cross ribs run across the open keel.
                for (int y=2;y<=21;y++)
                {
                    int w=Math.Min(6,Math.Min(y-1,22-y));
                    Span(7-w,y,2*w+2,Ink);Span(8-w,y,2*w,wood[1]);
                    Dot(7-w,y,wood[5]); Dot(7+w,y,wood[4]);
                    if (y%3==0 && w>2)
                    {
                        Span(8-w,y,2*w,wood[3]);Span(9-w,y+1,2*w-2,wood[5]);
                        Dot(7-w,y,wood[6]); Dot(7+w,y,wood[6]);
                    }
                }
                Rect(7,1,2,21,wood[3]);Rect(7,1,1,20,wood[6]);
                Span(6,3,4,Patina);Span(6,19,4,Patina);
            }

            private void TollBook()
            {
                Shadow();
                for(int x=2;x<14;x+=9)
                {
                    Rect(x,10,3,12,Ink);Rect(x+1,12,1,9,wood[4]);
                }
                Rect(0,6,16,11,Ink);Rect(1,7,14,8,wood[3]);Span(1,15,14,wood[1]);
                Rect(3,4,10,10,wood[6]);Rect(3,5,9,8,0xffebb3);
                Rect(7,4,1,10,wood[4]);
                for(int y=6;y<13;y+=2)
                {
                    Span(4,y,2,wood[3]); Span(9,y,y==10?1:3,wood[3]);
                }
                Rect(10,10,3,4,0xb33a2d);Dot(11,10,0xff7544);Rect(11,14,1,3,0x782431);
            }

            private void Windlass(bool wet)
            {
                Shadow();
                Rect(1,13,14,9,Ink);Rect(2,15,12,6,Sandstone[2]);
                for (int x=2;x<14;x+=4)
                {
                    Rect(x,16,3,3,Sandstone[4]);
                    Span(x,16,3,Sandstone[5]); Span(x-1,20,3,Sandstone[3]);
                }
                Rect(1,11,14,5,Sandstone[5]);Rect(3,10,10,5,Ink);
                if (wet) { Span(4,13,8,water[4]);Span(5,14,3,water[6]); }
                for (int x=1;x<15;x+=12)
                {
                    Rect(x,4,2,11,wood[1]);Rect(x,4,1,10,wood[5]);
                }
                Rect(0,7,16,2,wood[2]);Rect(6,6,4,4,wood[4]);
                Rect(7,6,1,7,wood[6]);Dot(9,7,wood[6]);
                for(int y=0;y<5;y++)
                {
                    int x=5-y;
                    Span(x,y,16-2*x,Ink);
                    Span(x+1,y,14-2*x,y%2==0?Patina:0x1d625c);
                }
                Span(0,5,16,Ink);Span(2,4,12,Patina);
            }

            private void Stairwell()
            {
                // The sign is part of the stair lip. It has no footprint on the next tile.
                Rect(0,6,16,17,Ink);
                Rect(1,7,14,15,Sandstone[2]);Rect(2,8,12,13,0x0a101e);
                for(int i=0;i<4;i++)
                {
                    int y=20-3*i;
                    Span(2+i,y,12-2*i,stone[5-i]);
                    Span(2+i,y+1,12-2*i,stone[3-i]);
                }
                Rect(3,1,10,8,Ink);
                for(int i=0;i<4;i++)
                {
                    Rect(4+i,i+2,1,3,0xffcd4c);
                    Rect(11-i,i+2,1,3,0xffcd4c);
                }
                Span(7,6,2,0xfff3ab);
            }
        }
    }
}
