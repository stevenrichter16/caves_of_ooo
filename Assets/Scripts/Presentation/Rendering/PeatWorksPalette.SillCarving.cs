using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // The pair of carved boughs belongs to the *solid* shoulders of
        // the road. Two clear cells separate their tips. Nobody ever stands
        // under a dark bar across the road.
        internal const int TCarved=TPorch+8, TRush=TPorch+12,
            TReedCap=TPorch+16;

        private sealed partial class Painter
        {
            void SillBoughs()
            {
                for(int side=0;side<2;side++)
                for(int part=0;part<3;part++)
                {
                    Start(TPorch+side*3+part,8623+side);
                    if(part==0)LodgeStone(side==0?12:6,1);
                    int Axis(int u) => side==0?u-16*part:15-u+16*part;
                    for(int u=4;u<=46;u++)
                    {
                        int x=Axis(u);
                        if(x<0||x>15)continue;
                        int d=u-5;
                        int high=1+(d-38)*(d-38)/190;
                        int h=u<14?20-high:u<24?9+(24-u)/2:u<42?9:6;
                        Rect(x,high,1,h+1,wood[0]);
                        Rect(x,high+1,1,h-2,wood[3]);
                        Rect(x,high+2,1,3,wood[4]);
                        Dot(x,high+1,wood[6]);
                        Dot(x,high+5,wood[2]);
                        Dot(x,high+h-2,wood[1]);
                        if (u>14 && u%9<2)
                        {
                            Rect(x,high+2,1,h-4,wood[u%9+1]);
                            Dot(x,high+3,Brass);
                        }
                    }
                    if(part==0)
                    {
                        Rect(3,4,10,20,wood[0]);Rect(4,5,8,19,wood[2]);
                        Rect(5,5,2,19,wood[4]);Rect(8,8,2,16,wood[3]);
                        Span(2,5,12,wood[6]);Span(2,6,12,wood[3]);
                        Span(3,8,10,wood[0]);Span(2,17,12,wood[1]);
                        Span(2,18,12,wood[5]);Dot(7,19,Brass);
                        Stroke(6,16,10,10,wood[5]);Stroke(8,16,11,13,wood[5]);
                        Stroke(7,14,5,11,wood[5]);Dot(5,12,Brass);
                        for(int u=2;u<14;u+=3)
                        {
                            int v=2+N(2);
                            Span(u-1,v,4,WarmGrass(2));Span(u,v-1,2,WarmGrass(5));
                        }
                    }
                    if(part==1)
                    {
                        // A small relief set under the cap. Never extend
                        // reach or collision beyond the shoulders.
                        int u=side==0?1:2;
                        Rect(u,8,12,9,wood[0]);
                        Rect(u+1,8,10,7,side==0?CordDark:wood[2]);
                        Span(u,8,12,wood[5]);Span(u+1,15,10,wood[4]);
                        if(side==0)
                        {
                            Span(u+2,10,8,Granite(6));Span(u+4,11,5,Granite(4));
                            Rect(u+5,12,2,2,Granite(5));Span(u+3,14,6,Granite(5));
                        }
                        else
                        {
                            Rect(u+3,9,2,5,Brass);Rect(u+5,10,2,5,wood[5]);Rect(u+7,9,2,4,wood[6]);
                            Span(u+3,12,6,CordRed);
                        }
                    }
                    if(part==2)
                    {
                        Rect(Axis(44),7,1,6,wood[2]);
                        Rect(Axis(44)-1,11,3,4,side==0?CordDark:CordRed);
                        Span(Axis(44)-1,11,3,Brass);
                        Dot(Axis(44),15,wood[4]);
                    }
                }
                for(int i=0;i<4;i++)
                {
                    Start(TCarved+i,1328+i);
                    LodgeStone(i%2==0?9:3,1);
                    TreeLintel();
                    Start(TRush+i,6285+i);SheepMeadow(i);RiverBank(4);
                    int x=1+i*2;
                    int y=21;
                    Span(x,y-1,8,soil[1]);
                    for(int v=0;v<8;v++)
                    {
                        int h=6+N(9),bend=v<3?-2:v>5?2:0;
                        bladeRoot=y;
                        Stroke(x+v,y,x+v+bend,y-h,WarmGrass(1),2);
                        Stroke(x+v,y-1,x+v+bend,y-h-1,WarmGrass(4+v%2));
                        if(v==2 || v==6)
                        {
                            Rect(x+v+bend-1,y-h-5,3,6,wood[0]);
                            Rect(x+v+bend,y-h-5,2,5,wood[3]);
                            Rect(x+v+bend,y-h-5,1,4,wood[6]);
                        }
                        bladeRoot=-1;
                    }
                }
                for(int mask=0;mask<16;mask++)
                {
                    Start(TReedCap+mask,1131+mask);
                    int l=(mask&8)==0?1:0, w=(mask&2)==0?14:16;
                    Rect(0,8,16,16,wood[0]);Rect(l,12,w,10,wood[2]);
                    for(int k=0;k<14;k+=4)
                    {Rect(k,12,2,10,wood[3]);Dot(k,15,wood[4]);}
                    Span(l,21,w,wood[1]);Span(l,22,w,wood[4]);
                    for(int x=l;x<l+w;x++)
                    {
                        int height=9+N(3);
                        Rect(x,2,1,height,wood[1]);
                        Rect(x,3,1,height-2,wood[3+x%2]);
                        Dot(x,height,wood[5]);
                    }
                    Span(l,7,w,wood[2]);Span(l,8,w,wood[4]);
                    for(int j=0;j<15;j++)
                    {
                        int u=l+N(w),v=2+N(4);
                        Span(u-2,v+1,6,WarmGrass(1));Span(u-1,v,4,WarmGrass(3));
                        Span(u,v-1,2,WarmGrass(5));
                        if(j==3||j==11) { Dot(u, v, WarmGrass(6));Dot(u+1,v-1,wood[6]); }
                    }
                }
            }
        }
    }
}
