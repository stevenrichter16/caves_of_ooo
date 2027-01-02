using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // The lid is a paving design, not a giant second corpse or
            // another receiving station. Both work pieces can leave the bay.
            // Draw the complete inlay once, slicing only as pixels land.
            void CarvedLid(int side)
            {
                const int cx=72,cy=49;
                Start(MEye+side*45,16400+side,9,5);
                IntakeFlagsBed(0,144,120);
                int Signature(int i)=>side==1?CopperOxide(i):Chert(i);
                // Block joints and two concentric rings echo an aperture
                // in perspective. The outside falls into the cracked floor.
                for(int v=-43;v<66;v++)
                for(int u=-68;u<=68;u++)
                {
                    double a=Math.Sqrt((u*u)+v*v*2.55);
                    int x=cx+u,y=cy+v;
                    if(a>=65)continue;
                    if(a>61.8)
                    {
                        if(N(20)==1)continue;
                        Dot(x,y,Brack(a>=64?2:a<63?3:5));
                    }
                    if(a>54 && a<=60)
                    {
                        double portion=Math.Atan2(v*1.6,u)*12/Math.PI;
                        if(Math.Abs(portion-Math.Round(portion))<.05)Dot(x,y,Brack(2));
                        else if(a<55.8)Dot(x,y,Chert(5));
                        else if(a>=59.2)Dot(x,y,Brack(5));
                    }
                }
                for(int j=-2;j<=2;j++)
                {
                    int x=cx+23*j,y=cy-29+3*j*j;
                    Stroke(x-2,y,x,y-2,Chert(6));
                    Stroke(x,y-2,x+2,y,Chert(5));
                    Stroke(x-2,y,x,y+2,Chert(6));
                    Stroke(x,y+2,x+2,y,Chert(4));
                }
                // Upper lid, crease and interrupted lashes. A narrow dark
                // band turns over to a thin warm edge on the underside.
                for(int u=-52;u<=52;u++)
                {
                    int x=cx+u,k=Math.Abs(u);
                    double f=k/52.0,t=1-f;
                    int lip=cy+(int)Math.Round(14*(1-f*f));
                    int arch=cy-(int)Math.Round(29*t*(2.1-1.1*t));
                    Span(x,arch,1,Brack(2));
                    if(k<49)Dot(x,arch-2,Brack(5));
                    for(int y=arch+1;y<lip+5;y++)
                    {
                        int c=(y==lip+4?4:y>lip?3:y==lip?1:y==lip-1?2:
                            y==lip-2?5:y==lip-3?6:y>=lip-6?4:y<arch+4?3:4);
                        if(c is 3 or 4 && N(18)==0)c++;
                        if(y>lip+2 && (u+52)%7<3)c=3;
                        Dot(x,y,Brack(c));
                    }
                    if(k<48 && k>9 && k%7!=2)Dot(x,lip-3,Chert(k%13<4?7:6));
                    if(k<46 && k%9<4)Dot(x,arch+3,Chert(5));
                    if(k>10 && k<43 && k%6==1)
                    {
                        int s=Math.Sign(u);
                        Stroke(x,lip+2,x+2*s,lip+7-k/11,Brack(1));
                        Dot(x+1+2*s,lip+6-k/11,Brack(5));
                    }
                }
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int x=cx+sign*51;
                    Stroke(x,cy,x+sign*8,cy-8,Brack(1),2);
                    Stroke(x,cy+4,x+sign*7,cy+1,Brack(2));
                    Stroke(x,cy-3,x+sign*5,cy-8,Chert(5));
                    for(int j=1;j<=3;j++)
                    {
                        int t=cx+sign*9*j;
                        Stroke(t,cy-8,t+sign*6,cy-1-j,Brack(5));
                        Stroke(t+sign*6,cy-1-j,t+sign*12,cy-10,Brack(2));
                    }
                }
                // The same staggered paving joints continue across
                // the metal. Leave slivers of salt along their lower edges.
                for(int y=12;y<90;y++)
                for(int x=12;x<=132;x++)
                {
                    if((x-cx)*(x-cx)+(y-cy)*(y-cy)*2.55>3430)continue;
                    if(y%12!=0 && (x+(y/12%2)*8)%16!=0)continue;
                    Dot(x,y,Brack(2));
                    if(y%12==0 && N(10)==0)Span(x,y+1,1+N(3),Brack(5));
                }
                for(int i=0;i<34;i++)
                {
                    int x=cx-13+N(25),y=cy+15+N(9);
                    Span(x,y,1+N(4),Brack(5));Dot(x,y-1,Brack(i%3==0?7:6));
                }
                // Copper tear, ending at the real slot. The tow marks
                // resume past the two distinct pieces of handled cargo.
                Rect(cx-3,cy+15,7,27,Brack(1));Rect(cx-2,cy+15,5,26,Chert(4));
                Rect(cx,cy+15,2,22,Chert(6));Rect(cx-1,cy+17,1,18,Chert(8));
                for(int j=0;j<10;j++)
                {
                    int w=j<6?1+j:11-j;
                    Span(cx-w,cy+30+j,w*2+1,Chert(1));
                    Span(cx-w+1,cy+30+j,w*2-1,Signature(j<5?6:4));
                }
                Dot(cx-2,cy+35,Brack(9));Dot(cx-1,cy+34,Brack(8));
                for(int y=94;y<120;y++)
                {
                    if(N(7)>0)Rut(cx-3,y,false);
                    if(N(7)>0)Rut(cx+3,y,false);
                }
                for(int n=0;n<13;n++)
                {
                    int x=cx+(n%2==0?-1:1)*(10+N(47)),y=72+N(39);
                    if((x-cx)*(x-cx)+(y-cy)*(y-cy)<2300)continue;
                    Fissure(x,y,n%2==0?-1:1,3+N(10),0);
                }
            }

            void Fissure(int x,int y,int sign,int span,int level)
            {
                for(int i=0;i<span;i++)
                {
                    if(N(4)!=1)x+=sign;
                    y+=N(4)==1?0:1;
                    Dot(x+1,y,Brack(4));
                    if(level>0)Dot(x-1,y,Brack(1));
                    Dot(x,y,Brack(level==0?2:0));
                    if(i%6==2 && level>0)
                        Fissure(x,y,-sign,3+N(13),level-1);
                    if(N(12)==1)sign=-sign;
                }
            }

            void MortarBreak(int east)
            {
                int w=east==0?80:96;
                Start(east==0?MBreak:MBloom,16740+east,w/16,5);
                IntakeFlagsBed(2,w,120);
                for(int n=0;n<7;n++)
                {
                    int x=N(w);
                    Fissure(x,1+N(8),x<w/2?1:-1,28+N(78),n%3);
                }
                // Accumulation is largest against the back course. Reserve
                // the cleanest salt whites for actual handled bodies.
                for(int n=0;n<47;n++)
                {
                    int x=east==0?N(w*2/3):w-N(w*3/4);
                    int h=Math.Abs((east==0?x:w-x)-15);
                    int y=Math.Max(1,N(54)-h+1);
                    for(int j=0;j<15;j++)
                    {
                        int u=x+N(14)-8,v=y+N(12)-6;
                        int size=N(3)+1;
                        Span(u,v+1,size,Brack(2));Span(u,v,size,Brack(5));
                        if(j%4==0)Dot(u,v-1,Brack(7));
                    }
                }
            }
        }
    }
}
