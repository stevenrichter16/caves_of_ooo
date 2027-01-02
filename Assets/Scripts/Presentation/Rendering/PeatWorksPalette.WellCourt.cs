using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // The one shared turning apron is part of the paving, so
            // drawing it never queries the state of an undisclosed well.
            void IntakeWellCourt()
            {
                Start(MApron,17508,7,3);
                IntakeSilt(10,true,112,72);
                const int x=56,y=36;
                for(int v=-31;v<=31;v++)
                for(int u=-52;u<=52;u++)
                {
                    double l=Math.Sqrt(u*u+2.41*v*v);
                    if(l>=44)continue;
                    int k=u+x,t=v+y;
                    int bias=(v<0?-1:1);
                    if(l>42 && N(4)==0)continue;
                    if(l>39)
                    {
                        Dot(k,t,Chert(l>=42?3:l>=41?5:6));
                        continue;
                    }
                    if(l>37.6){Dot(k,t,Chert(4+bias));continue;}
                    double angle=8*Math.Atan2(v*1.55,u)/Math.PI;
                    double seam=Math.Abs(Math.Round(angle)-angle)*l;
                    if(l>=29.5)
                    {
                        int c=seam<2.4?2:seam<4.5 || l>=36?6:(u+v>26?3:4);
                        if(c==4 && N(22)==0)c++;
                        Dot(k,t,Brack(c));
                    }
                    else if(l>27.5)Dot(k,t,Chert(l>28.5?3:6));
                    else if(l>=25.8)Dot(k,t,Brack(2));
                    else
                    {
                        int c=t%8==0 || (k+(t/8%2)*6)%12==0?2:3;
                        if(c==3 && t%8==1)c=4;
                        Dot(k,t,l>13?Brack(c):CopperOxide(c-1));
                    }
                }
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<21;i++)
                    {
                        if(N(9)!=1)Rut(s>0?111-i:i,33,true);
                        if(N(9)!=1)Rut(s>0?111-i:i,39,true);
                    }
                    for(int i=0;i<12;i++)
                        Rut(56+s*3,60+i,true);
                    for(int i=0;i<8;i++)
                    {
                        int u=56+s*(18+N(10)),v=42+N(8);
                        Span(u,v,2+N(3),Brack(5));Dot(u,v-1,Brack(7));
                    }
                }
                for(int i=0;i<10;i++)
                {
                    int u=8+N(92),v=57+N(10);
                    Span(u,v,2+N(5),Chert(5));
                }
            }

            // A band of sleeved hands passes a folded linen through
            // opposing palms. Only continuous masonry carries the relief.
            void SaltFrieze(int side)
            {
                Start(MFrieze+side*6,17540+side,6,1);
                int U(int u)=>side==0?u:95-u;
                Rect(0,2,96,20,Chert(1));
                for(int u=0;u<96;u++)
                {
                    int x=U(u);
                    Rect(x,2,1,2,Chert(u%13==0?4:6));
                    Rect(x,5,1,14,Brack(1));
                    Rect(x,6,1,12,dusk?0x1a2530:0x263535);
                    Dot(x,20,Chert(4));Dot(x,21,Chert(3));
                    if(N(5)!=1)Dot(x,2,Brack(7));
                    if(u<11 || u>86)continue;
                    if(u<44)
                    {
                        int h=(u-11)/8;
                        Rect(x,8-h/2,1,9+h/3,Chert(2));
                        Rect(x,9-h/2,1,6+h/3,CopperOxide(u%8==0?2:3));
                        Dot(x,9-h/2,CopperOxide(5));
                        if(u>=36)
                        {
                            Rect(x,7,1,9,Chert(u%3==0?4:6));
                            Dot(x,8,Chert(8));
                        }
                    }
                    else
                    {
                        if(u<=64)
                        {
                            int h=(u-44)/6;
                            Rect(x,9+h,1,6-h/2,Brack(6));
                            Dot(x,9+h,Brack(8));Dot(x,14+h/2,Brack(5));
                            if(u>=51)Dot(x,13+h,Brack(4));
                            if(u<57)Dot(x,8,Brack(u>=54?5:7));
                        }
                        if(u>=57 && u<83)
                        {
                            int h=(u-57)/5;
                            Rect(x,11-h,1,4,CopperOxide(3));
                            Dot(x,11-h,Brack(u%6==0?6:8));
                            if(u%8==0)Dot(x,15-h,Chert(6));
                        }
                    }
                }
                for(int u=3;u<=92;u+=87)
                {
                    int x=U(u);
                    Stroke(x-3,11,x,6,Chert(6));Stroke(x,6,x+3,11,Brack(7));
                    Stroke(x-3,11,x,16,Chert(4));Stroke(x,16,x+3,11,Chert(6));
                    Rect(x-1,10,2,3,Brack(7));
                }
                for(int i=0;i<24;i++)
                {
                    int x=U(2+N(92)),y=N(2)+2;
                    Span(x,y,1+N(4),Brack(7));Dot(x,y-1,Brack(8));
                    if(i%3==0)Rect(x,y,1,2+N(3),Brack(6));
                }
            }

            void SaltFooting()
            {
                for(int n=0;n<7;n++)
                {
                    Start(MInlay+n,17574+n);IntakeFlagsBed(n>=3?2:0);
                    Rect(0,13,16,9,Brack(2));Span(0,13,16,Chert(5));Span(0,21,16,Brack(5));
                    Span(0,18,16,Brack(1));Span(0,17,16,Chert(6));Span(0,16,16,Brack(4));
                    for(int i=0;i<6;i++)
                    {
                        int h=i<3?i:5-i;
                        Rect(i+5,16-h,1,h*2+3,Brack(2));
                        Rect(i+5,17-h,1,h*2+1,h==2?Chert(6):Brack(6));
                        if(h==2)Dot(i+5,17,Brack(2));
                    }
                    for(int i=0;i<(n>=3?6:2);i++)
                    {
                        int x=N(15),y=14+N(9);
                        Rect(x,y,1+N(3),1+N(3),Brack(3));
                        if(i%2==0)Dot(x,y,Brack(5));
                    }
                }
            }
        }
    }
}
