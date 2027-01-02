using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void Slipway(int mask,int variation,bool tar)
            {
                bool end=(mask&1)==0,foot=(mask&4)==0;
                int face=tar?wood[2]:wood[3];
                int top=tar?wood[3]:wood[4];
                // Nail lines run on two bearers. Don't outline each tile.
                Rect(0,0,16,24,wood[1]);
                for(int i=0;i<3;i++)
                {
                    int y=i*8,x=N(15);
                    Rect(0,y,16,7,face);
                    Span(0,y,16,top);Span(x-8,y+2,6,top);
                    Span(x-1,y+5,5+N(9),wood[2]);
                    if(i==variation)
                    {
                        Rect(x,y,1,7,wood[1]);
                        Dot(x+2,y+2,wood[4]);Dot(x-2,y+4,wood[1]);
                    }
                    if(i==2 && tar)Span(4,y+5,8,wood[3]);
                }
                if(end) {Span(0,0,16,wood[0]);Span(0,1,16,wood[5]);}
                if(foot){Span(0,21,16,wood[1]);Span(0,22,16,wood[0]);Span(0,23,16,wood[0]);}
                for(int n=0;n<=1;n++)
                {
                    if((mask&(n==0?8:2))!=0)continue;
                    int x=n==0?0:12;
                    Rect(x,0,4,24,wood[0]);Rect(x+1,0,2,24,wood[2]);Rect(x+1,0,1,24,wood[4]);
                    int b=n==0?5:10;
                    for(int v=3;v<=20;v+=8)
                    {
                        Span(b-1,v,2,wood[1]);Dot(b,v-1,wood[4]);
                    }
                    if(end)
                    {
                        int u=n==0?0:9;
                        Rect(u,0,7,9,wood[0]);Rect(u+1,0,5,7,wood[2]);Rect(u+1,0,1,7,wood[4]);
                        Stroke(u,2,u+6,1,wood[5]);Stroke(u,4,u+6,3,Granite(5));
                        Span(u+1,8,5,Fresh(0));
                    }
                    else if(foot || variation!=n)SlipBollard(n==0?0:9,foot?10:n==1?3:6);
                    else
                    {
                        Span(x,9,4,wood[4]);Span(x,10,4,wood[1]);Span(x,11,4,wood[4]);
                    }
                }
            }

            void PileReflection(int side,int phase)
            {
                // A broken dark reflection. Confine the ink to the water
                // cell touching the visible board. It has no separate owner.
                bool along=side==1 || side==3;
                for(int y=0;y<24;y++)
                {
                    int band=(phase+y/3+N(4))%4;
                    if(along)
                    {
                        int reach=(side==1?5:3)+band;
                        int start=side==1?0:16-reach;
                        Span(start,y,reach,Fresh(0),(byte)(89+N(64)));
                        if(band==1 || band==2)
                        {
                            int v=side==1?1:13;
                            Span(v,y,2,wood[1],144);
                            if(N(6)==0)Span(side==1?5:7,y,3,Fresh(5),144);
                        }
                        continue;
                    }
                    int d=side==0?23-y:y;
                    if(d<5+band)Span(N(2),y,16,Fresh(0),(byte)(160-d*12));
                    if(d<11 && band==0)Span(N(15),y,5,Fresh(4),115);
                }
            }

            void CrossPlanks(int mask,int variant,bool tar=false)
            {
                Rect(0,0,16,24,wood[1]);
                for(int i=0;i<2;i++)
                {
                    int x=8*i;
                    Rect(x,0,7,24,wood[tar?2:3]);Rect(x,0,1,24,wood[tar?3:4]);
                    Rect(x+3,3+N(12),1,7,wood[tar?1:2]);Rect(x+5,N(18),1,5,wood[tar?3:4]);
                    if((mask&1)==0 || (mask&4)==0)Span(x,7+N(14),7,wood[1]);
                }
                for(int n=0;n<2;n++)
                {
                    if((mask&(n==0?1:4))!=0)continue;
                    int y=n==0?0:19;
                    Rect(0,y,16,5,wood[0]);Rect(0,y+1,16,3,wood[2]);
                    Span(0,y+1,16,wood[4]);
                    if((mask&2)==0 || variant==n)
                        SlipBollard((mask&2)==0?8:2,n==0?0:11);
                    else
                    {
                        Rect(7,y,1,5,wood[5]);Rect(9,y,1,5,wood[4]);
                    }
                }
                if((mask&2)==0){Rect(14,0,2,24,wood[0]);Rect(14,1,1,22,wood[4]);}
            }

            void TieEnd(int n)
            {
                int postX=(n&1)==0?0:9;
                int postY=n==1?5:n==2?9:n==3?6:13;
                Rect(postX,postY+2,7,24-postY,wood[0]);
                Rect(postX+1,postY+2,5,24-postY,wood[2]);Rect(postX+1,postY+2,1,24-postY,wood[4]);
                SlipBollard(postX,postY);
                if(n!=3)return;
                // One net lifted out of the lake and drying against the second pair of posts.
                Stroke(12,9,1,2,wood[0],2);Stroke(12,8,1,1,wood[5]);
                Stroke(12,12,5,5,wood[3]);
                for(int u=0;u<3;u++)
                {
                    int x=2+3*u,y=3+2*u;
                    Stroke(x,y,x-1,18+u,Granite(3));
                    Stroke(x,y,x-1,10+u,Granite(5));
                    Dot(x-1,18+u,Granite(6));Dot(x,y,Granite(6));
                }
                for(int v=0;v<3;v++)
                {
                    Stroke(1,6+4*v,4,9+4*v,Granite(4));
                    Stroke(4,9+4*v,7,7+4*v,Granite(5));
                }
            }

            void SlipBollard(int x,int y)
            {
                Rect(x,y+1,7,11,wood[0]);Rect(x+1,y,5,13,wood[0]);
                Rect(x+1,y+2,5,8,wood[2]);Rect(x+1,y+2,1,9,wood[4]);
                Span(x+1,y+1,5,wood[5]);Span(x+2,y+2,3,wood[4]);Span(x+2,y+3,3,wood[1]);
                Stroke(x,y+6,x+6,y+5,wood[1]);Stroke(x,y+7,x+6,y+6,wood[5]);
                Span(x+1,y+8,5,wood[1]);Span(x+1,y+9,5,Granite(5));
            }

            void LakesideTackle()
            {
                for(int n=0;n<4;n++){Start(LTie+n,5501+n);TieEnd(n);}
                for(int n=0;n<8;n++)
                {
                    Start(LReed+n,5561+n);
                    Span(0,21,16,Strand(0));Span(2,22,13,Strand(1));
                    for(int j=0;j<10;j++)
                    {
                        int x=1+N(14),y=20+N(3),top=y-4-N(9),tip=x-2+N(6);
                        bool head=(j%4)==0;
                        if(head)top-=3;
                        bladeRoot=y;
                        Stroke(x,y,tip,top,WarmGrass(0),2);
                        Stroke(x,y,tip,top,head?WarmGrass(5):WarmGrass(3+N(2)));
                        if(head)
                        {
                            Rect(tip,top-2,2,5,DustRoad(1));
                            Rect(tip,top-2,1,4,wood[5]);Span(tip,top-2,2,Granite(6));
                            Dot(tip,top-3,Granite(5));
                        }
                        else Dot(tip,top,WarmGrass(5));
                        bladeRoot=-1;
                    }
                }
                for(int n=0;n<4;n++)
                {
                    Start(LBush+n,5573+n);
                    Shadow();
                    for(int j=0;j<5;j++)
                    {
                        int x=j<3?j*5:j*5-13,y=10+N(4)+(j<3?0:5);
                        RushCrown(x,y,2+j%2);
                    }
                    Start(LWillow+n,5584+n);
                    Shadow();
                    Stroke(4,21,9,16,wood[0],4);Stroke(10,21,7,15,wood[0],3);
                    Stroke(9,19,5,10,wood[0],3);Stroke(8,18,6,10,wood[3],2);
                    Stroke(8,16,12,9,wood[1],2);Stroke(8,15,12,9,wood[4]);
                    for(int x=0;x<16;x+=3)
                    {
                        bladeRoot=17;
                        Rect(x,7,1,6+N(6),WarmGrass(1));Rect(x+1,7,1,5+N(5),WarmGrass(4));
                        bladeRoot=-1;
                    }
                    for(int j=0;j<6;j++)RushCrown((j%3)*5,j<3?5+N(3):1+N(3),4);
                    RushCrown(5,0,5);
                }
                for(int n=0;n<2;n++)
                {
                    Start(LKeel+n,5730+n);
                    UprightFrame(n);
                    Start(LHull+n,5740+n);
                    TineHull(0,n);
                    for(int j=0;j<2;j++)
                    {
                        Start(LWing+2*n+j,5740+n);
                        TineHull(j==0?-1:1,n);
                        for(int end=0;end<2;end++)
                        {
                            Start(LFoot+4*end+2*n+j,5740+n);
                            TineHull(j==0?-1:1,n);
                            int y=end==0?0:19;
                            Rect(1,y,14,5,wood[1]);
                            Rect(1,y+1,14,3,wood[n==0?3:2]);
                            Span(2,y+1,12,wood[4]);Dot(4,y+2,wood[1]);Dot(12,y+2,wood[1]);
                            Span(j==0?2:5,end==0?5:18,9,wood[1]);
                        }
                    }
                    Start(LDraw+n,5770);Shadow();
                    StoneRing(2,false);
                    if(n==1)Rect(3,14,10,3,Ink);
                    for(int x=1;x<12;x+=10)
                    {
                        Rect(x,5,4,10,wood[0]);Rect(x+1,6,2,8,wood[3]);Rect(x+1,6,1,8,wood[5]);
                        Span(x,9,4,Granite(5));
                    }
                    Stroke(0,6,14,2,wood[0],3);Stroke(0,7,14,3,CordDark,2);Stroke(0,6,14,2,CordMint);
                    Rect(6,4,4,4,wood[1]);Rect(7,5,2,2,wood[5]);Dot(7,5,Granite(6));
                    Rect(7,8,2,6,wood[1]);Rect(7,8,1,6,wood[5]);Span(5,12,5,wood[1]);Span(6,13,4,wood[4]);
                }
                for(int n=0;n<3;n++) { Start(LTrap+n,5780); WeirTie(n); }
                Start(LCoin,5781);Span(4,21,9,Ink,136);
                Stroke(3,13,7,17,Ink,2);Stroke(7,17,11,12,Ink,2);
                Span(4,12,8,wood[1]);Span(5,13,5,wood[4]);Dot(6,15,wood[5]);
                Rect(4,16,8,5,Ink);Rect(5,15,6,7,Ink);
                Rect(5,17,6,3,wood[4]);Rect(6,16,4,5,wood[5]);
                Rect(7,17,2,3,wood[2]);Span(6,16,4,Brass);Dot(5,17,Granite(6));
                Start(LTablet,5789);
                Shadow();
                Rect(1,18,14,4,Granite(0));Span(2,18,12,Granite(5));Span(4,19,8,Granite(3));
                Rect(3,6,10,12,Granite(1));Rect(5,4,6,12,Granite(1));
                Rect(4,7,8,10,Granite(4));Rect(6,5,4,10,Granite(5));Span(5,7,6,Granite(6));
                Stroke(6,10,10,13,Fresh(2));Stroke(6,13,10,10,Fresh(3));
                Span(4,15,8,CordDark);Span(5,15,3,CordMint);
                Rect(9,14,4,3,wood[2]);Span(9,14,3,wood[5]);Dot(10,13,Brass);
            }

            void RushCrown(int x,int y,int tone)
            {
                bladeRoot=y+7;
                for(int i=0;i<7;i++)
                {
                    int d=i==0||i==6?2:i==1||i==5?1:0;
                    Span(x+d-1,y+i,8-d*2,WarmGrass(0));
                    if(i<5)Span(x+d,y+i,6-d, WarmGrass(i<3?tone:tone-1));
                    if(i is 1 or 2)Span(x+2,y+i,2,WarmGrass(tone+1));
                }
                bladeRoot=-1;
            }

            void WeirTie(int state)
            {
                Shadow();
                Stroke(0,11,15,15,wood[0],2);Stroke(0,14,15,18,wood[0],2);
                for(int i=0;i<5;i++)
                {
                    int x=3*i;
                    int cap=6+((i+1)%3)*2;
                    if(state<2 && i==2)cap=17;
                    Rect(x,cap,3,22-cap,wood[0]);Rect(x+1,cap+1,1,20-cap,wood[4]);
                    Dot(x+1,cap,Granite(6));
                    if(cap<17)
                    {
                        Span(x,12+i,3,wood[1]);Span(x,13+i,3,wood[5]);
                    }
                }
                if(state==1)
                {
                    Stroke(2,14,13,9,Ink,3);Stroke(2,15,13,10,Granite(5),2);
                    Dot(3,15,wood[1]);Dot(11,11,wood[1]);
                }
                if(state==2)
                {
                    Stroke(0,12,14,15,Fresh(2),2);Stroke(0,12,14,15,CordMint);
                    Span(6,15,4,Fresh(4));Dot(6,14,Granite(6));
                }
            }

            // The east cove has a pier on the immediate right of
            // each frame. Stand the open ribcage on end, all in one tile.
            void UprightFrame(int n)
            {
                Shadow();
                for(int i=0;i<2;i++)
                {
                    int x=i==0?1:14;
                    Stroke(x,22,7,12,wood[0],2);Stroke(x,21,7,12,wood[4]);
                }
                for(int y=2;y<=19;y++)
                {
                    int half=n==1 ? Math.Min(6,Math.Min((y+1)*3/5,21-y)) :
                        (int)Math.Sqrt(Math.Max(1,48-(11-y)*(11-y)/2));
                    int x=6+(y-2)/5;
                    Span(x-half,y,half*2+1,wood[0]);
                    Span(x+1-half,y,half*2-1,wood[1]);
                    Dot(x,y,wood[2]);
                    if(y is 7 or 14)
                    {
                        Span(x-half,y,2*half,wood[3]);Span(x-half+1,y,3,wood[4]);
                    }
                    Dot(x-half,y,wood[4]);Dot(x+1-half,y,wood[2]);Dot(x+half-1,y,wood[5]);
                }
                Span(7,19,6,wood[0]);Span(7,18,6,wood[5]);Dot(8,18,Granite(6));
                if(n==1)
                {
                    Stroke(8,0,1,6,Granite(5));
                    for(int j=0;j<3;j++)Rect(1+2*j,6-j,1,4-j,Granite(5));
                }
            }

            // Each bent-wood rib belongs to a real single-cell work frame.
            // Only the ends project into the air above empty adjacent soil.
            void TineHull(int panel,int shape)
            {
                int origin=8-panel*16;
                int span=shape==0?11:13;
                if(panel==0)
                {
                    Shadow();
                    for(int j=-1;j<=1;j+=2)
                    {
                        int end=8+6*j;
                        Stroke(8+3*j,11,end,22,wood[0],3);
                        Stroke(8+3*j,14,end,21,wood[3],2);
                        Stroke(8+3*j,15,end,20,wood[5]);
                    }
                    Rect(1,18,15,2,wood[0]);Span(2,18,12,wood[3]);
                }
                // Back rail, open centre, bent ribs, then the near rail.
                // The coracle is almost round. On the second frame every
                // thwart narrows as it reaches the high unfinished stem.
                int Lift(int u) => shape==0?(u<0?u*u/26:u*u/57):u>0?(u*u+8)/16:(u*u+20)/55;
                int Depth(int u) => (span*span-u*u)*(shape==0?8:7)/(span*span);
                for(int u=-span;u<=span;u++)
                {
                    int x=origin+u,low=12-Lift(u),d=Depth(u);
                    int back=low-d-1,rail=low+d/2;
                    for(int y=back-1;y<=rail+2;y++)
                    {
                        int tone=y==back-1||y==rail+2?0:y==back?4:y==back+1?2:1;
                        Dot(x,y,wood[tone]);
                    }
                    if((u+2)%(shape==0?7:5)==0)
                    {
                        Stroke(x,back+2,x+2,rail,wood[0],2);
                        Stroke(x,back+2,x+2,rail,wood[3]);
                        Dot(x,back+2,wood[5]);Dot(x+1,rail-2,wood[4]);
                    }
                    if((u+1)%7==0)Dot(x,back,Granite(6));
                }
                for(int u=-span;u<=span;u++)
                {
                    int x=origin+u,low=12-Lift(u),d=Depth(u),rail=low+d/2;
                    Dot(x,rail-2,wood[0]);Dot(x,rail-1,wood[5]);Dot(x,rail,wood[3]);
                    Dot(x,rail+1,wood[2]);Dot(x,rail+2,wood[0]);
                    if(u%5==0)
                    {
                        Dot(x,rail,wood[1]);Dot(x,rail+1,wood[4]);Dot(x,rail-1,Granite(6));
                    }
                }
                if(shape!=1)return;
                int tip=origin+13;
                Stroke(tip-4,8,tip,0,wood[1],2);Stroke(tip-4,8,tip,0,wood[5]);
                for(int i=0;i<3;i++)
                {
                    int x=tip+1+i;
                    Stroke(tip,1,x,10+i*2,Granite(3));
                    Stroke(tip,2,x,8+i*2,Granite(5));
                    Span(x-1,6+i*2,3,Granite(5));Dot(x,11+i*2,Granite(6));
                }
                Dot(tip,1,Granite(6));
            }
        }
    }
}
