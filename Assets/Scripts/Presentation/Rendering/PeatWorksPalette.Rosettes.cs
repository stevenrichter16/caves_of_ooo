using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // Six columns from the Sorters' jurisdiction. Reserve the last
            // highlight for the paid piece, never for its stained backing.
            static readonly int[] Chroma={
                0x411824,0x81232e,0xc1393c,0xec6948,0xffbf72,
                0x39201b,0x885126,0xc98928,0xf8c342,0xffed95,
                0x142720,0x274a35,0x5a8e41,0x9bca57,0xe4fa89,
                0x10202b,0x145152,0x288777,0x50c8ae,0xbbffe1,
                0x151932,0x2a3862,0x465e9d,0x7495e1,0xb8ddff,
                0x2c1831,0x6a2151,0xaa3f75,0xe678a2,0xffcfc7
            };
            int Jewel(int h,int j)
            {
                int c=Chroma[h*5+j];
                if(!dusk || j==4)return c;
                return ((c>>16)*67/100<<16)|((c>>8&255)*76/100<<8)|((c&255)*86/100+13);
            }

            void Rosette(int u,int v,int h)
            {
                for(int q=0;q<5;q++)
                {
                    double a=q*1.2566-1.44;
                    int x=u+(int)Math.Round(Math.Cos(a)*4),y=v+(int)Math.Round(Math.Sin(a)*3);
                    Span(x-1,y-2,3,Ink);Rect(x-2,y-1,5,5,Ink);
                    Rect(x-2,y-1,5,4,Jewel(h,0));Rect(x-1,y-2,3,5,Jewel(h,1));
                    Span(x-1,y-1,3,Jewel(h,2));Span(x-1,y,2,Jewel(h,2));
                    Dot(x-1,y-1,Jewel(h,3));
                }
                Rect(u-1,v-2,3,5,Amber(1));Rect(u-2,v-1,5,3,Amber(1));
                Span(u-1,v-1,3,Amber(6));Span(u-1,v,3,Amber(4));Dot(u-1,v-1,Amber(7));
            }

            void DrawEnclosures()
            {
                for(int i=0;i<16;i++)
                {
                    Start(PSlate+i,13121+i);
                    // Offset glazed tiles, lit edges only in short clusters.
                    for(int y=0;y<24;y++)
                    for(int x=0;x<16;x++)
                    {
                        int u=(x+y)%8,v=(x+24-y)%8;
                        int c=(u==0 || v==0)?2:(v==1 && u>3)?4:3;
                        if(c==3 && N(34)==0)c=4;
                        int tone=c==2?(dusk?0x1f2330:0x443c39):c==3?
                            (dusk?0x292f39:0x5a5144):(dusk?0x323945:0x6b614e);
                        Dot(x,y,tone);
                    }
                }
                for(int style=0;style<4;style++)
                for(int n=0;n<16;n++)
                {
                    Start(PTwist+16*style+n,13144+style);
                    int hue=style switch { 0=>0,1=>1,2=>4,_=>3 };
                    bool north=(n&1)!=0,east=(n&2)!=0,south=(n&4)!=0,west=(n&8)!=0;
                    bool corner=(north || south) && (east || west);
                    int top=north?0:4,low=south?24:17,left=west?0:1,right=east?16:15;
                    if(!south)
                    {
                        Span(left,21,right-left,Ink,134);Span(left,22,right-left,Ink,83);
                        Rect(left,13,right-left,8,Thyme(0));Span(left,18,right-left,Amber(1));
                    }
                    if(north || south)Rect(0,top,16,low-top,Thyme(0));
                    if(east || west)Rect(left,2,right-left,15,Thyme(0));
                    if(n==0)Rect(3,5,10,15,Thyme(0));
                    for(int pass=0;pass<2;pass++)
                    {
                        bool up=pass==1;
                        if(up?!(north || south):!(east || west))continue;
                        int start=up?top:left,end=up?low:right;
                        for(int j=start;j<end;j++)
                        {
                            int phase=j%(up?24:16);
                            int x=up?8:j,y=up?j:9;
                            void Cord(int k,int c) => Dot(up?x+k:x,up?y:y+k,c);
                            int baseHue=N(3)==1?2:3;
                            for(int k=-6;k<=6;k++)Cord(k,Thyme(k<0?baseHue:k>3?1:2));
                            // Two hand-plaited runners. The dyed one
                            // crosses the leaf and turns over at the seam.
                            int a=up?phase*2/3:phase;
                            int drift=4-Math.Abs(a-8);
                            Cord(-6,Thyme(a<3 || a>13?4:5));
                            Cord(-5,Thyme(a>3 && a<9?6:4));
                            Cord(-drift+1,Amber(1));Cord(-drift,Amber(3));
                            Cord(-drift-1,Amber(a>4 && a<10?6:4));
                            Cord(drift+2,Thyme(0));Cord(drift+1,Thyme(2));Cord(drift,Thyme(5));
                            Cord(drift-1,Thyme(a>8?6:4));
                            if(a is 0 or 1 or 11 or 12)Cord(drift-1,Amber(6));
                            if(a is 4 or 5 or 6 or 7 or 8)
                            {
                                Cord(4,Jewel(hue,0));Cord(3,Jewel(hue,2));
                                Cord(2,Jewel(hue,a<6?3:1));
                            }
                            if(!up && !south)
                            {
                                Cord(6,Thyme(1));Cord(7,Thyme(3));Cord(8,Thyme(2));
                                if(a<5 || a>12)Cord(9,Thyme(3));
                                if(a<4)Cord(10,Thyme(4));
                                if(a==1)Cord(11,Thyme(5));
                            }
                        }
                    }
                    if(corner || n==0)Rosette(7,10,hue);
                    else if(n!=10 && n!=5)
                    {
                        int x=west?10:east?5:8,y=north?15:south?6:11;
                        Rect(x-2,y-2,5,5,Amber(1));Span(x-2,y-2,5,Amber(6));
                        Rect(x-1,y-1,3,3,Jewel(hue,1));Dot(x-1,y-1,Jewel(hue,3));
                    }
                }
                for(int i=0;i<4;i++)
                {
                    Start(PExit+i,13222+i);
                    DwellingDoor(i);
                    if((i&1)==0)
                    {
                        Stroke(5,11,7,8,Amber(5));Stroke(7,8,10,11,Amber(6));
                        Stroke(5,11,7,14,Amber(4));Stroke(7,14,10,11,Amber(4));
                        Dot(7,11,Jewel(5,3));
                    }
                }
            }
        }
    }
}
