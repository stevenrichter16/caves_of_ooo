using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // The planted north bed is seven by eleven *floor* cells.
            // A low, branching edge and an open seam distinguish it
            // from the tall, colliding stands in the rest of the Spread.
            void PlumeBed()
            {
                Start(QFrond,18550,7,11);
                InkGrass(112,264,true);
                int Spine(int v)
                {
                    double t=(v-12)/234.0;
                    return 94-(int)Math.Round(53*Math.Sin(Math.PI*(t*.93))+10*t);
                }
                int Breadth(int v)=>Math.Max(0,(int)Math.Round(35*Math.Sin(Math.PI*(v-12)/220)));
                void Wisp(int x,int y,int u,int v,int color)
                {
                    int dx=u-x,dy=v-y;
                    for(int k=0;k<3;k++)
                    {
                        int a=x+dx*k/3,b=y+dy*k/3;
                        int c=x+dx*(k+1)/3,d=y+dy*(k+1)/3;
                        Stroke(a,b+(k==0?0:1),c,d+(k==2?0:1),color);
                    }
                }
                for(int y=8;y<=246;y++)
                {
                    int w=Breadth(y),x=Spine(y);
                    if(w<=0)continue;
                    int start=x-w*3/4,stop=x+w*5/4;
                    Span(start+1,y+4,stop-start+N(5),Gall(1));
                    Span(start+N(5),y,stop-start-4,LeafBlue(1));
                    Span(x-w/3,y,w,LeafBlue(2));
                    if(y%4==1)Span(x-w/2,y,5,LeafBlue(3));
                }
                for(int y=24;y<229;y++)
                {
                    int x=Spine(y),w=Breadth(y);
                    for(int s=-1;s<=1;s+=2)
                    {
                        int l=w*(s>0?5:3)/4;
                        int tip=x+s*(l-4+N(9)),h=y-4-N(7)-l/3;
                        if(s<0)h-=w/3;
                        if(y%26<3 || y%43<5){tip=x+(tip-x)*2/3;h+=4;}
                        int d=(s>0?0:1)+(y%7==0?1:0);
                        Wisp(x,y,tip,h,LeafBlue(1+d));
                        Wisp(x+s*3,y,tip,h-1,LeafBlue(2+N(2)+d));
                        if(y%4==0)Wisp(x+s*(3+N(7)),y-3,tip+s*2,h-2,LeafBlue(4+N(2)));
                        if(y%6!=0)continue;
                        bladeRoot=h+3;
                        Wisp(tip,h+1,tip+s*(3+N(5)),h-4,LeafBlue(5));
                        if(N(3)!=0)
                        {
                            int v=tip+s*(4+N(4));
                            Stroke(v,h-3,v+s,h-6,Gall(s<0?7:5));
                            Dot(v+s,h-6,Gall(8));
                        }
                        bladeRoot=-1;
                    }
                }
                // An opening halfway along the spine. Rightward curling
                // strokes release in groups, like a nib lifting off paper.
                for(int k=0;k<4;k++)
                for(int v=0;v<39;v++)
                {
                    int y=74+37*k-(int)Math.Round(11*Math.Sin(v*.043))-v/4;
                    int x=Spine(74+37*k)+v;
                    if(k==0 && v>28 || k==3 && v>31)continue;
                    Span(x,y,1,LeafBlue(2));
                    Dot(x,y+1,LeafBlue(1));
                    if(v>7 && N(6)!=0)Dot(x,y+2,LeafBlue(4));
                }
                for(int v=10;v<256;v++)
                {
                    int x=Spine(v),b=1+Math.Min(3,(v-10)/60);
                    Stroke(x+2,v,Spine(v+1)+1,v+1,LeafBlue(0),b+1);
                    Stroke(x,v,Spine(v+1),v+1,Docket(5),b);
                    if(v%12!=0)Dot(x,v,Docket(v<80?6:7));
                    if(v>68 && N(6)==0)Dot(x-1,v,Docket(8));
                    if(v>85 && v<228 && v%9==1)
                        Stroke(x,v,x+3+N(4),v-4,Docket(N(2)==0?6:7));
                }
                for(int k=0;k<31;k++)
                {
                    int y=26+N(208),x=Spine(y)-Breadth(y)*3/4-4-N(10);
                    bladeRoot=y+2;
                    Stroke(x,y,x-3,y-5,Gall(5));
                    Rect(x-4,y-6,2,2,Gall(7));Dot(x-4,y-7,Gall(8));bladeRoot=-1;
                }
                Start(QDot,18601,5,8);
                InkGrass(80,192,true);
                for(int n=0;n<3;n++)
                for(int j=0;j<37-n*6;j++)
                {
                    int x=19+j+n*6,y=38+42*n-j*2/3;
                    if(N(6)==0)continue;
                    bladeRoot=y+1;
                    Stroke(x,y,x+5,y-6,Gall(3+N(2)));
                    if(j%4==0)
                    {
                        Stroke(x+1,y,x+4,y-7,Gall(5));
                        Dot(x+4,y-7,Gall(j%8==0?7:6));
                    }
                    bladeRoot=-1;
                }
            }
        }
    }
}
