using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            int Straw(int i)=>dusk?i switch
            {
                0=>0x131824,1=>0x18212a,2=>0x202933,3=>0x263037,4=>0x303941,
                5=>0x41464b,6=>0x5a5856,7=>0x7c7064,_=>0x998567
            }:i switch
            {
                0=>0x292925,1=>0x393022,2=>0x464322,3=>0x515124,4=>0x676329,
                5=>0x837533,6=>0xa08f40,7=>0xc7a847,_=>0xd9bc61
            };

            int Tread(int i)=>dusk?i switch
            {
                0=>0x151521,1=>0x212031,2=>0x2a2937,3=>0x353342,4=>0x403d4c,
                5=>0x504654,6=>0x605367,_=>0x806675
            }:i switch
            {
                0=>0x382522,1=>0x533227,2=>0x694532,3=>0x835939,4=>0x966a45,
                5=>0xa97a50,6=>0xc39159,_=>0xdaac76
            };

            void DrawTally()
            {
                for(int i=0;i<32;i++)
                {
                    Start(XPasture+i,21000+i);
                    TallyGrass(i);
                }
                for(int i=0;i<16;i++)
                {
                    Start(XTrack+i,21100+i);
                    ExchangeRoad(false,i);
                    Start(XCross+i,21180+i);
                    ExchangeRoad(true,i);
                    Start(XCourt+i,21220+i);
                    ExchangeFloor(i/4);
                }
                for(int k=0;k<64;k++)
                {
                    Start(XRut+k,23520+k);
                    int edge=k<32?15:k<40?7:k<48?13:k<56?14:11;
                    ExchangeRoad(k is >=16 and <=31 or >=48,edge);
                }
                TallyDial();
                CanvasQuarter();
                RugsOfExchange();
                TallyGoods();
            }

            void TallyGrass(int n)
            {
                Rect(0,0,W,H,Straw(2));
                for(int i=0;i<26;i++)
                {
                    int u=N(18)-3,v=N(H),l=N(4)+1;
                    int tone=i%5==0?1:3;
                    Span(u,v,l,Straw(tone));
                    Span(u+1,v-1,l,Straw(tone));
                    if(i%3==0)Dot(u+2,v-1,Straw(4));
                }
                if(n>13)return;
                int x=N(7)+3,y=N(13)+9;
                Span(x-3,y+1,9,Straw(1));Span(x-2,y,4,Straw(0));
                bladeRoot=y;
                for(int i=-2;i<=3;i++)
                {
                    int h=2+N(n<5?6:3);
                    int t=x+i+(i<0?-1:2);
                    Stroke(x+i/2,y,t,y-h,Straw(1),2);
                    Stroke(x+i/2,y-1,t,y-h,Straw(i<1?5:4));
                    Dot(t,y-h,Straw(n<4?7:6));
                    if(n<4 && i%2==0)Dot(t,y-h-1,n==0?Tread(7):Straw(8));
                }
                bladeRoot=-1;
            }

            // Compacting the whole road makes the actual track clear.
            // The darker strips belong to the surviving sides of the road.
            void ExchangeRoad(bool acrossRoad,int joins)
            {
                Rect(0,0,W,H,Tread(4));
                for(int i=0;i<12;i++)
                {
                    int u=N(19)-4,v=N(25)-1;
                    int w=acrossRoad?3+N(4):1+N(2);
                    int tint=Tread(i%5==0?3:i%4==2?5:4);
                    Span(u,v,w,tint);Span(u+1,v+1,w-2,tint);
                    if(!acrossRoad)Rect(u+1,v-3,1,6,tint);
                }
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int bank=16;
                    if((joins&1)==0)bank=y;
                    if((joins&2)==0)bank=Math.Min(bank,W-1-x);
                    if((joins&4)==0)bank=Math.Min(bank,H-1-y);
                    if((joins&8)==0)bank=Math.Min(bank,x);
                    if(bank<3)
                    {
                        int t=N(10);
                        if(t<7)Dot(x,y,Tread(bank+(t<2?3:2)));
                        if(bank==0 && t<2)Dot(x,y,Straw(3));
                    }
                    else if(bank==4 && N(4)==0)Dot(x,y,Tread(3));
                    else if(bank==6 && N(4)==0)Dot(x,y,Tread(5));
                }
            }

            // Loading carts leave two grooves across the older inlay.
            // Keep the inset scale flush. Losing a road cell reveals
            // the intact tile below instead of a light rectangular hole.
            void TallyDial()
            {
                const int width=27*W,height=15*H;
                var print=UnityEngine.Resources.Load<UnityEngine.Texture2D>("Sprites/Live16x24/tally-dial");
                bool ready=print && print.isReadable && print.width==width &&
                    print.height==height && print.format==UnityEngine.TextureFormat.RGBA32;
                var source=ready?print.GetPixelData<UnityEngine.Color32>(0):default;
                for(int j=0;j<XCount;j++)
                {
                    int col=j%27,row=j/27;
                    int grain=TownGrain(col+27,row+5);
                    for(int path=0;path<=1;path++)
                    {
                        bool road=path==1;
                        bool along=row is >=6 and <=12;
                        Start(XRing+path*XCount+j,21000+grain);
                        if(road)ExchangeRoad(along,15);
                        else TallyGrass(grain);
                        if(!ready)continue;
                        for(int v=0;v<H;v++)
                        for(int u=0;u<W;u++)
                        {
                            int x=col*W+u,y=row*H+v;
                            var c=source[(height-1-y)*width+x];
                            if(c.a==0)continue;
                            int r=c.r,g=c.g,b=c.b;
                            int a=Math.Abs(y-height/2),q=Math.Abs(x-width/2);
                            int d=Math.Max(q,a);
                            // The stone is rubbed smooth where people stand.
                            // Stop the upright well above the gold hood.
                            int value=93;
                            int socket=q*q*4+a*a*7;
                            if(socket<4400 || q<21 && a<53 && y<height/2)
                            {
                                int mix=socket<3200?95:socket<4400?76:
                                    Math.Min(91,Math.Min(53-a,21-q)*11);
                                r+=((46-r)*mix)/100;
                                g+=((43-g)*mix)/100;
                                b+=((57-b)*mix)/100;
                                if(socket is >=3180 and <3540){r=94;g=79;b=60;}
                            }
                            if(road)
                            {
                                int groove=Math.Min(Math.Abs(Math.Abs(x-222)-9),Math.Abs(Math.Abs(y-219)-12));
                                int wear=Math.Min(Math.Abs(x-222),Math.Abs(y-219));
                                int abrasion=groove<2?56:groove<5?31:9;
                                if(wear<20)abrasion+=18;
                                if(y>265 && y<279)abrasion+=24;
                                if(d>147)abrasion+=(d-147)/2;
                                if(d<64)abrasion/=3;
                                int dirt=abrasion+N(6);
                                if(dirt>=67 || N(100)<dirt/9)continue;
                                r+=((162-r)*dirt)/100;
                                g+=((118-g)*dirt)/100;
                                b+=((76-b)*dirt)/100;
                            }
                            if(dusk)
                            {
                                r=r*47/100; g=g*53/100; b=Math.Min(196,b*78/100+20);
                            }
                            Dot(u,v,(r*value/100<<16)|(g*value/100<<8)|b*value/100);
                        }
                    }
                }
            }

            void ExchangeFloor(int dye)
            {
                Rect(0,0,16,24,Tread(dye==3?3:2));
                for(int i=0;i<10;i++)
                {
                    int u=N(21)-4,v=N(24),w=N(5)+2;
                    int tone=Tread(i%4==2?2:dye==3?3:i%3==0?3:2);
                    Span(u,v,w,tone);
                    if(i<5)Span(u+2,v-1,w-1,tone);
                }
            }
        }
    }
}
