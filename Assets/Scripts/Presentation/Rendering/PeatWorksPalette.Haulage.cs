using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            int QuarryGrass(int v) => dusk ? v switch
            {
                0=>0x111e26,1=>0x15252a,2=>0x192c32,3=>0x203437,4=>0x384141,5=>0x686052,_=>0x9d8559
            }:v switch
            {
                0=>0x27291f,1=>0x333721,2=>0x39432a,3=>0x464e2a,4=>0x6e7135,5=>0xb39740,_=>0xe6c966
            };

            int RustBed(int v) => dusk ? v switch
            {
                0=>0x1a1b25,1=>0x22202a,2=>0x2f2933,3=>0x352e36,4=>0x3e363c,5=>0x584041,6=>0x754e47,_=>0xaf6656
            }:v switch
            {
                0=>0x3d2c28,1=>0x4b332b,2=>0x5b4030,3=>0x694b35,4=>0x7b573e,5=>0x995942,6=>0xb76947,_=>0xe57f4a
            };

            void FurnaceLawn(int n)
            {
                Rect(0,0,16,24,QuarryGrass(2));
                for(int i=0;i<26;i++)
                {
                    int x=N(19)-3,y=N(24),w=2+N(7);
                    int c=i%3==0?1:3;
                    Span(x,y,w,QuarryGrass(c));Span(x+2,y+1,w-1,QuarryGrass(c));
                    if(i<=4)Dot(x,y,QuarryGrass(n==1?4:1));
                }
                if(n<12)
                {
                    if(n is 2 or 7 or 10)
                    {
                        int v=6+N(14);
                        Span(5,v+1,6,QuarryGrass(0)); Span(6,v,4,Fired(2));
                        Span(6,v-1,3,ScaleIron(4));
                        if(n==2)Dot(7,v-1,Fired(5));
                    }
                    return;
                }
                for(int i=0;i<2;i++)
                {
                    int x=3+N(11),end=9+N(14);
                    Span(x-5,end,10,QuarryGrass(1));Span(x-2,end+1,5,QuarryGrass(0));
                    for(int j=-2;j<=2;j++)
                    {
                        int top=end-N(5)-2;
                        Stroke(x+j,end,x+j*2,top,QuarryGrass(1),2);
                        Stroke(x+j,end-1,x+j*2,top,QuarryGrass(4));
                        if((j&1)==0 && n!=14)
                        {
                            Span(x+2*j-1,top,2,QuarryGrass(5));Dot(x+2*j,top-1,QuarryGrass(6));
                        }
                    }
                }
            }

            void OreDust(int n,bool main)
            {
                Rect(0,0,16,24,RustBed(3));
                for(int i=0;i<19;i++)
                {
                    int x=N(19)-3,y=N(24),w=3+N(8);
                    int c=RustBed(i%3==0?2:4);
                    Span(x,y,w,c);Span(x+2,y+1,w-2,c);
                    if(i%3==0)Span(x,y,3,RustBed(3));
                }
                if(n%3==0)OreChips(4+N(9),6+N(14),3);
                if(!main)return;
                for(int j=0;j<2;j++)
                {
                    int v=6+13*j;
                    int c=N(12);
                    for(int x=0;x<16;x++)
                    {
                        int y=v+(x>=4 && x<12 && n%3==1?1:0);
                        Dot(x,y+1,RustBed(4));Dot(x,y-2,RustBed(2));
                        Dot(x,y,RustBed(Math.Abs(x-c)<n/2?2:1));
                        if(N(4)==0)Dot(x,y-1,RustBed(1));
                    }
                    if(n<4 || j==1 && n==6)OreChips(c,v-1,8);
                }
            }

            void OreChips(int x,int y,int count)
            {
                for(int i=0;i<count;i++)
                {
                    int u=x-5+N(11),v=y-1+N(4);
                    Span(u,v+1,2,RustBed(1));Span(u,v,2,RustBed(5));
                    Dot(u,v,RustBed(5+N(3)));
                    if(i==0)Span(u+2,v-1,2,ScaleIron(2));
                }
            }

            void DrawHaulage()
            {
                for(int i=0;i<64;i++)
                {
                    Start(ISkid+i,9000+i);
                    int mask=i&15;
                    for(int j=1;j<16;j*=2)
                    {
                        if((mask&j)!=0)continue;
                        int extent=j==1 || j==4?16:24;
                        for(int u=0;u<extent;u++)
                        {
                            int depth=1+N(4);
                            for(int v=0;v<depth;v++)
                            {
                                int x=j==2?15-v:j==8?v:u;
                                int y=j==1?v:j==4?23-v:u;
                                Dot(x,y,v<2?QuarryGrass(1+N(3)):RustBed(2));
                                if(v==depth-1 && N(4)==0)Dot(x,y,QuarryGrass(4));
                            }
                        }
                    }
                    if((i>>4)==0)OreChips(4+N(9),7+N(11),3);
                }
                // Two tangential turns. The two carts leave the crossroads
                // on opposite hands. Clips on each stone that still exists.
                for(int i=0;i<48;i++)
                {
                    Start(IDrag+i,9251+i);
                    int dx=i%6,dy=i/6%4;
                    for(int y=0;y<24;y++)
                    for(int x=0;x<16;x++)
                    {
                        int u=16*dx+x,v=24*dy+y;
                        if(i>=24){ u=95-u;v=95-v; }
                        double d=Math.Sqrt(Math.Pow(Math.Max(0,u-5),2)+Math.Pow(Math.Max(0,73-v),2));
                        double dist=Math.Min(Math.Abs(d-54),Math.Abs(d-67));
                        if(dist>4.5)continue;
                        int use=dist<.8?1:dist<1.6?2:4;
                        if(N(4)>0)Dot(x,y,RustBed(use));
                        if(dist<3.2 && N(9)==0)
                        {
                            Span(x,y+1,2,RustBed(1));Dot(x,y,RustBed(5+N(3)));
                        }
                    }
                }
                for(int j=0;j<8;j++)
                for(int side=0;side<=1;side++)
                {
                    Start((side==0?INorthRuts:ISouthRuts)+j,9392+2*j+side);
                    int mid=side==0?6:8;
                    for(int v=0;v<24;v++)
                    {
                        int drift=(v<9?N(2):v>16?-N(2):0);
                        int x=mid+drift;
                        if((j==1 && v>=6 && v<14) || (j==7 && v>10) || N(9)==0)continue;
                        Span(x-2,v,3,RustBed(2));Dot(x,v,RustBed(1+N(2)));
                        if(N(5)>0)Dot(x+2,v,RustBed(4));
                    }
                    if(j%3==0)OreChips(mid,4+N(16),5);
                }
                for(int i=0;i<4;i++)
                for(int j=0;j<3;j++)
                {
                    Start(IThreshold+i*3+j,9612+i);
                    int tone=i==0?Fired(3):i==1?ScaleIron(2):i==2?wood[2]:(dusk?0x1f2934:0x344844);
                    int edge=i==0?Bronze:i==1?ScaleIron(4):i==2?wood[4]:(dusk?0x5e6663:0x978864);
                    int v=i<2?9:0;
                    Rect(0,v,16,15,tone);Span(0,v,16,Ink);Span(0,v+14,16,Ink);
                    Span(0,v+2,16,edge);Span(0,v+12,16,edge);
                    if(j!=1)Rect(j==0?1:14,v,1,15,edge);
                    for(int u=3;u<15;u+=8)
                    {
                        int y=v+6;
                        if(i==3)
                        {
                            Span(u-1,y,3,edge);Span(u-1,y+2,3,edge);
                            Dot(u-2,y+1,edge); Dot(u+2,y+1,edge);
                        }
                        else { Stroke(u-3,y,u,y+2,edge);Stroke(u,y+2,u+3,y,edge); }
                    }
                }
            }
        }
    }
}
