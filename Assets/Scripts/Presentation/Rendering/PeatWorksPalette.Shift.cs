using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // A second, local sheet for the work town. Keep the common
        // hauling surfaces and settlement tools on the original page.
        internal const int ICount=0, IForge=9, IPegs=22, IRest=31, IPier=38,
            IScreen=46, INorthRuts=49, ISouthRuts=57, ISkid=80, IDrag=144,
            IBoard=194, ITray=195, ITool=196, IWater=197, IDressing=199, IBough=200,
            IHood=208, ISpark=212,
            IHearth=336, IThreshold=354, IYoke=366, IMat=367;

        private sealed partial class Painter
        {
            int Fired(int n) => dusk ? n switch
            {
                0=>0x10131d,1=>0x211e2b,2=>0x302937,3=>0x493141,4=>0x6a4244,
                5=>0x92584a,6=>0xc4825a,_=>0xffcf84
            } : n switch
            {
                0=>0x19181d,1=>0x2c2421,2=>0x3e312c,3=>0x5c3930,4=>0x875036,
                5=>0xb86b42,6=>0xd99058,_=>0xf6c46f
            };

            int ScaleIron(int n) => dusk ? n switch
            {
                0=>0x10141e,1=>0x161c28,2=>0x202a35,3=>0x303e49,4=>0x455361,
                5=>0x66757d,6=>0x8e9f9b,_=>0xc8d6c5
            } : n switch
            {
                0=>0x151824,1=>0x23252b,2=>0x323337,3=>0x3e4746,4=>0x535e59,
                5=>0x778578,6=>0xacb69e,_=>0xe0d8b5
            };

            private void DrawShift()
            {
                for(int k=0;k<4;k++)
                {
                    int first=k==0?ICount:k==1?IForge:k==2?IPegs:IRest;
                    int width=k==1?13:k==3?7:9;
                    Start(first,7501+k,width);
                    FoundryBack(width*16,k);
                    if(k==0)CountingHouse();
                    else if(k==1)BlastHouse();
                    else BenchPegs(width*16,k==3);
                    for(int side=0;side<=1;side++)
                    {
                        Start(IPier+k*2+side,7511+k);
                        ShiftGate(k,side==0);
                    }
                }
                Start(IScreen,7520,3);
                FoundryBack(48,1);
                for(int x=2;x<47;x+=6)
                {
                    int end=7+N(6);
                    Span(x,19,6,ScaleIron(0));
                    Stroke(x,19,x+3,end,Fired(0),5);
                    Stroke(x,18,x+3,end,Fired(4),2);
                    Dot(x+3,end,Fired(6));
                }
                Rect(0,13,48,3,ScaleIron(1));Span(0,13,48,ScaleIron(4));
                for(int x=3;x<46;x+=9)Dot(x,14,Brass);
                DrawFurnaceGoods();
                DrawHaulage();
            }

            // Masonry receives a common strip of sky. The office has a
            // lime cap. Furnace rooms have a soot-darkened band below.
            void FoundryBack(int wide,int type)
            {
                Rect(0,0,wide,24,Fired(0));
                for(int x=0;x<wide;x+=16)
                {
                    int split=x+3+N(10);
                    Rect(x,1,16,5,Sandstone[type==1?2:3]);
                    Span(x,1,16,Sandstone[5]);Span(x,2,10+N(6),Sandstone[4]);
                    Rect(split,1,1,5,Fired(1)); Rect(split+1,2,1,3,Sandstone[4]);
                    Span(x,6,16,ScaleIron(2));Span(x,7,16,ScaleIron(1));
                    for(int y=8;y<22;y+=5)
                    {
                        int v=x+N(16),stone=type==1?Fired(2):type==0?ScaleIron(2):Fired(3);
                        Rect(x,y,16,4,stone);
                        Span(x+N(7),y,6+N(4),type==1?Fired(3):ScaleIron(3));
                        Rect(v,y,1,4,Fired(1));
                    }
                }
                Rect(0,21,wide,3,ScaleIron(0));Span(0,21,wide,Fired(3));
            }

            void CountingHouse()
            {
                for(int k=0;k<2;k++)
                {
                    int x=k==0?3:105;
                    Rect(x,5,36,17,ScaleIron(0));Rect(x+1,6,34,15,wood[1]);
                    for(int i=0;i<3;i++)
                    {
                        int u=x+2+i*11;
                        Rect(u,7,10,6,wood[2]);Span(u,7,10,wood[4]);
                        Span(u+4,9,3,wood[0]);Span(u+4,10,2,i==k?Brass:Bronze);
                        Span(u,14,10,wood[4]);
                        for(int j=0;j<3;j++)
                        {
                            int v=15+N(4);
                            Rect(u+j*3,v,2,21-v,N(3)==1?wood[3]:Sandstone[4]);
                            Dot(u+j*3,v,Granite(6));
                        }
                    }
                    Span(x+1,5,34,wood[4]); Rect(x+35,6,2,16,Fired(1));
                }
                // Two pans, visibly empty. The brass is on the rear wall.
                int c=71;
                Rect(c-27,4,55,18,ScaleIron(0));Rect(c-25,6,51,14,ScaleIron(1));
                Span(c-26,4,53,Fired(4));
                for(int side=-1;side<=1;side+=2)
                {
                    int x=c+14*side;
                    Rect(c+side*26-1,5,3,17,Fired(1));
                    Rect(c+side*26-1,5,1,15,Fired(5));
                    for(int d=-1;d<=1;d+=2)
                    {
                        Stroke(x,9,x+5*d,16,Fired(5));Dot(x+2*d,12,Brass);
                        Dot(x+4*d,15,Fired(7));
                    }
                    Span(x-6,16,13,Fired(7));Span(x-5,17,11,Fired(4));
                    Span(x-4,18,9,Fired(5));Span(x-3,19,7,Fired(7));
                    Span(x-4,17,3,Brass);
                }
                Rect(c-1,1,3,15,Fired(2));Rect(c,1,1,13,Fired(6));
                Span(c-16,8,33,Fired(6));Span(c-16,9,33,Fired(4));
                Span(c-15,8,10,Brass);Dot(c+13,8,Brass);
                Rect(c-2,6,5,5,Fired(5));Rect(c-1,7,3,3,Fired(1));Dot(c,7,Brass);
                Rect(c-4,18,9,2,Fired(3));Span(c-3,18,7,Bronze);
                Span(c-1,2,3,Brass);
            }

            void BlastHouse()
            {
                // Louvres, cold tool hooks and a riveted stack. This wall
                // never claims that an unseen or removed hearth is burning.
                for(int i=0;i<3;i++)
                {
                    int x=i==0?1:i==1?76:164;
                    Rect(x,7,40,14,ScaleIron(0));Rect(x+2,8,36,13,Fired(1));
                    for(int y=8;y<=19;y+=4)
                    {
                        Rect(x+2,y,36,2,ScaleIron(3));
                        Span(x+3,y,33,ScaleIron(4));Span(x+5,y+2,29,Fired(3));
                        Dot(x+2,y,ScaleIron(6)); Dot(x+35,y,ScaleIron(6));
                    }
                }
                int c=40;
                for(int y=0;y<22;y++)
                {
                    int w=8+Math.Clamp(y-4,0,10);
                    Span(c-w-2,y,2*w+4,ScaleIron(0));
                    Span(c-w,y,2*w,ScaleIron(2));Span(c-w,y,w,ScaleIron(3));
                    Span(c-w,y,3,ScaleIron(4));
                    if(y>13)Span(c-w+2,y,2*w-4,Fired(y==14?3:1));
                    for(int j=-1;j<=1;j++)
                    {
                        int u=c+w*j;
                        if(y<15)Dot(u,y,ScaleIron(j==1?1:4));
                        if(y==4 || y==13)Dot(u,y,Bronze);
                    }
                }
                Rect(c-10,2,21,3,ScaleIron(1));Span(c-9,2,19,Bronze);
                Rect(c-21,14,42,3,ScaleIron(0));Span(c-20,14,40,ScaleIron(5));
                for(int j=-18;j<19;j+=6)Dot(c+j,15,Fired(7));
                Rect(133,7,29,3,Fired(1));Span(133,7,29,Fired(5));
                for(int j=0;j<4;j++)
                {
                    int x=136+7*j;
                    Stroke(x,9,x+3,18,ScaleIron(0),2);Stroke(x,9,x+3,17,ScaleIron(5));
                    Stroke(x+3,9,x,18,ScaleIron(5));
                    Span(x,9,4,Bronze);Dot(x,10,Brass);
                }
            }

            void BenchPegs(int w,bool rest)
            {
                // The guest house dries a folded blanket. Off-shift
                // miners leave shoulder capes and helmets on their pegs.
                Rect(0,7,w,4,wood[1]);Span(0,7,w,wood[4]);
                Rect(0,10,w,2,wood[2]);
                for(int u=4;u<w;u+=11)Dot(u,8,Bronze);
                int x=w/2;
                for(int j=-1;j<=1;j++)
                {
                    int a=x+19*j;
                    if(!rest && j>=0)
                    {
                        Rect(a-6,12,13,6,Fired(0)); Rect(a-3,10,7,7,Fired(1));
                        Rect(a-5,13,11,4,ScaleIron(3)); Rect(a-3,11,7,5,ScaleIron(4));
                        Span(a-2,11,4,ScaleIron(6)); Rect(a+1,11,2,5,Bronze);
                        Span(a-7,16,15,ScaleIron(0));Span(a-6,16,13,ScaleIron(6));
                        Span(a-5,17,11,ScaleIron(2)); Dot(a-4,13,ScaleIron(7));
                        continue;
                    }
                    int hue=rest?j==0?CordMint:CordRed:wood[4];
                    Rect(a-1,7,3,5,Fired(1));Dot(a,8,Brass);
                    for(int y=10;y<=20;y++)
                    {
                        int d=Math.Min(y-8,7);
                        Span(a-d,y,2*d+1,Ink);Span(a-d+1,y,2*d-1,rest?CordDark:wood[2]);
                        Span(a-d+1,y,3,hue);Dot(a+2,y,hue);
                        if(y==18)Span(a-d+1,y,2*d-1,Granite(5));
                    }
                }
            }

            void ShiftGate(int k,bool left)
            {
                FurnaceWall(left?8:2,0);
                int x=left?7:0;
                Rect(x,2,9,21,Fired(0));Rect(x+1,2,7,19,wood[1]);
                Rect(x+1,3,3,18,wood[3]);Rect(x+1,3,1,17,wood[4]);
                for(int j=1;j<=16;j+=12)
                {
                    Rect(x,j,9,4,ScaleIron(0));Rect(x+1,j+1,7,2,ScaleIron(4));
                    Span(x+1,j+1,6,ScaleIron(5));Dot(x+2,j+2,ScaleIron(7));
                }
                int e=k==0?Brass:k==1?Fired(6):k==2?ScaleIron(6):CordMint;
                Rect(x+3,5,4,7,Ink); Rect(x+4,5,2,5,e);
                Span(x+2,9,5,e);Span(x+3,10,3,e);
            }
        }
    }
}
