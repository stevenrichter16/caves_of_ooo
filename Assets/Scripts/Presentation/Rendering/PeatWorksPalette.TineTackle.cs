using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void Slipway(int mask,int variation)
            {
                bool right=(mask&2)==0,left=(mask&8)==0;
                bool end=(mask&1)==0,foot=(mask&4)==0;
                Rect(0,0,16,24,wood[0]);
                for(int i=0;i<4;i++)
                {
                    int v=i*6;
                    Rect(0,v,16,5,wood[2]);
                    Rect(0,v,16,4,wood[3]);
                    Span(0,v,16,wood[4]);
                    int at=N(12);
                    Span(at-3,v+2,6+N(5),wood[2]);
                    Span(at+1,v+3,4,wood[4]);
                    if((i&1)==variation)
                    {
                        Rect(at,v,1,5,wood[1]);
                        Dot(at+1,v+1,wood[5]);Dot(at+2,v+3,wood[1]);
                    }
                }
                if(end) {Span(0,0,16,wood[0]);Span(0,1,16,wood[5]);}
                if(foot){Span(0,21,16,wood[1]);Span(0,22,16,wood[0]);}
                for(int n=0;n<=1;n++)
                {
                    if(!(n==0?left:right))continue;
                    int x=n==0?0:12;
                    Rect(x,0,4,24,wood[0]);Rect(x+1,0,2,24,wood[2]);Rect(x+1,0,1,22,wood[4]);
                    int b=3+n*9;
                    for(int j=2;j<=20;j+=6)
                    {
                        Span(b-1,j,2,wood[1]);Dot(b,j,wood[5]);
                    }
                    if(!end&&!foot && variation!=0)
                    {
                        Span(x,9,4,wood[5]);Span(x,10,4,wood[1]);
                        Span(x,11,4,wood[5]);
                        continue;
                    }
                    int v=end?1:foot?10:6;
                    SlipBollard(n==0?0:9,v);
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
                    Start(LHull+n,5740+n);
                    TineHull(0,n);
                    for(int j=0;j<2;j++)
                    {
                        Start(LWing+2*n+j,5740+n);
                        TineHull(j==0?-1:1,n);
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

            // Each bent-wood rib belongs to a real single-cell work frame.
            // Only the ends project into the air above empty adjacent soil.
            void TineHull(int panel,int shape)
            {
                int offset=8-panel*16;
                if(panel==0)
                {
                    Shadow();
                    for(int i=-1;i<=1;i+=2)
                    {
                        int a=offset+6*i;
                        Stroke(a,21,a-2*i,11,wood[0],3);Stroke(a,20,a-2*i,12,wood[3],2);
                        Stroke(a,20,a-2*i,14,wood[5]);Span(a-1,18,4,wood[1]);
                    }
                }
                int span=shape==0?13:17;
                int Bend(int u)=>shape==0 ? 6*u*u/169 : 6*u*u/289+(u+17)/6;
                for(int u=-span;u<=span;u++)
                {
                    int x=u+offset;
                    int b=Bend(u),v=17-b;
                    int high=shape==0?7+u*u/50:9-(u+16)/6;
                    for(int j=high;j<=v;j++)
                    {
                        int tone=j==high||j>=v-1?0:j==high+1?4:j==v-2?3:1;
                        Dot(x,j,wood[tone]);
                    }
                    if(u%4==0)
                    {
                        Stroke(x,high+2,x-u/7,v-3,wood[3]);
                        Dot(x,high+2,wood[5]);
                    }
                }
                for(int u=-span;u<=span;u++)
                {
                    int x=u+offset,v=17-Bend(u);
                    Dot(x,v+1,wood[0]);Dot(x,v,wood[2]);Dot(x,v-1,wood[4]);
                    Dot(x,v-2,wood[5]);Dot(x,v-3,wood[0]);
                    if(u%5==0){Dot(x,v,wood[5]);Dot(x,v-2,Granite(6));}
                }
                if(shape==1)
                {
                    Stroke(offset+15,9,offset+17,1,wood[1],2);
                    Stroke(offset+15,9,offset+17,1,wood[5]);
                    for(int j=0;j<3;j++)
                    {
                        int x=offset+18+j*2;
                        Stroke(offset+17,3,x,12+j,Strand(5));
                        Span(x-1,8+j,3,Strand(7));Dot(x,12+j,Granite(6));
                    }
                }
            }
        }
    }
}
