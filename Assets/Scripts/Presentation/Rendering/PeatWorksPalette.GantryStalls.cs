using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void CrossingTools()
            {
                for(int i=0;i<2;i++)
                {
                    Start(GFolio+i,8200+i);
                    YardFrame(10,1);
                    Rect(2,2,13,19,Seal(0));Rect(3,3,11,17,Seal(1));
                    Span(2,2,13,wood[5]);Rect(4,4,9,14,Granite(5));
                    Rect(5,4,7,13,Granite(6));
                    // Wax and a small folded corner
                    Rect(7,9,3,5,Seal(3));Rect(6,10,5,3,Seal(2));
                    Dot(7,10,CordLight);
                    Stroke(4+8*i,14,8,18,Granite(4));
                    Dot(6,19,Brass);Dot(10,19,Brass);
                    Start(GRoll+i,8300+i);
                    Shadow();
                    for(int y=2;y<22;y++)
                    {
                        int x=1+(i==0?21-y:y)/9;
                        int w=y<3||y>20?10:12;
                        if(w==10)x++;
                        Span(x,y,w,wood[0]);Span(x+1,y,w-2,wood[2]);
                        if(y is 2 or 21)continue;
                        Span(x+1,y,w-4,y<=6?Granite(5):wood[4]);
                        Span(x+2,y,w-6,y<=6?Granite(6):wood[5]);
                        if(y is 7 or 17 or 18)Span(x+1,y,10,Seal(2));
                        if(y is 8 or 16)Span(x+1,y,10,wood[6]);
                        if(y is 10 or 11 or 12)Dot(x+y-6,y,wood[4]);
                    }
                    Start(GFlint+i,8412+i);
                    Shadow();
                    for(int j=0;j<2;j++)
                    {
                        int x=j==0?1:8,y=j==0?12-i*2:16;
                        int width=j==0?10:8;
                        for(int v=y;v<22;v++)
                        {
                            int s=Math.Max(0,3+y-v);
                            Span(x+s,v,width-s*2,Granite(1));Span(x+s+1,v,width-s*2-3,Granite(2));
                            if(v<21)Span(x+s+1,v,width-s*2-5,Granite(4));
                            if(v<y+3)Span(x+s+2,v,width-s*2-5,Granite(5));
                        }
                    }
                }
                for(int i=0;i<4;i++)
                {
                    Start(GScrub+i,8673+i);Shadow();
                    for(int j=0;j<5;j++)
                    {
                        int x=(j%3)*4+(j<3?0:3),y=(j<3?7:12)+N(5);
                        for(int k=0;k<8;k++)
                        {
                            int d=k<2?2-k:k>=6?k-5:0;
                            bladeRoot=y+8;
                            Span(x+d,y+k,8-2*d,WarmGrass(0));
                            if(k>=1 && k<=6)Span(x+d+1,y+k,6-2*d,WarmGrass(k>=4?2:3));
                            if(k<4)Span(x+d+2,y+k,2,WarmGrass(k==1?5:4));
                            bladeRoot=-1;
                        }
                    }
                    Start(GPole+i,8522);
                    Shadow();
                    Rect(2,1,4,21,Ink);Rect(3,2,2,19,wood[2]);Rect(3,2,1,18,wood[5]);
                    Span(2,1,4,wood[5]);Span(3,0,2,Brass);
                    for(int u=5;u<16;u++)
                    {
                        int v=4+(u>9?(i==0?1:i==1?0:i==2?-1:0):0);
                        int h=u<13?10:8;
                        Rect(u,v,1,h,Seal(1));Rect(u,v+1,1,h-3,Seal(3));
                        Dot(u,v+1,CordLight);Dot(u,v+h-2,Brass);
                        if(u is 7 or 9 or 11)Dot(u,10,Granite(6));
                    }
                }
                for(int i=0;i<2;i++)
                {
                    Start(GWell+i,8731);
                    StoneRing(2,true);
                    if(i==1)Rect(3,14,10,3,Ink);
                    // Old green copper under a dark cap separates the gold hood
                    // directly north of the draw from the beam and rope.
                    Span(11,1,3,wood[0]);Span(10,2,4,CordDark);
                    Span(7,3,5,CordMint);Span(7,4,3,CordDark);
                    Span(0,4,5,CordDark);Span(1,5,4,CordMint);
                    Span(2,18,12,Granite(4));Span(2,19,12,Granite(2));
                    Span(5,20,5,Granite(5));Dot(8,21,Granite(4));
                    Rect(1,7,2,4,wood[3]);Rect(13,5,2,4,wood[3]);
                }
                // A broken tie leaves two uneven tails against the post.
                Start(GTear,8522);
                Shadow();
                Rect(2,1,4,21,Ink);Rect(3,2,2,19,wood[2]);Rect(3,2,1,18,wood[5]);
                Span(2,1,4,wood[5]);Span(3,0,2,Brass);
                for(int u=5;u<13;u++)
                {
                    int v=4+(u-5)/2,h=u<8?12-(u-5):u==8?3:u==9?5:10;
                    Rect(u,v,1,h,Seal(1));
                    Rect(u,v+1,1,h-3,Seal(2));
                    Dot(u,v+1,Seal(4));
                    if(u!=8 && u!=9)Dot(u,v+h-2,wood[4]);
                }
                Start(GBoard,8680);
                Shadow();
                Rect(5,0,6,22,wood[0]);Rect(6,1,3,20,wood[3]);Rect(6,2,1,17,wood[5]);
                Rect(1,3,14,7,wood[0]);Rect(2,4,12,4,wood[3]);Span(3,4,9,wood[5]);
                Rect(3,5,3,2,Seal(2));Span(8,6,4,wood[1]);Dot(8,11,Brass);
                Span(4,18,8,wood[0]);Span(3,19,10,Granite(4));Span(4,20,7,Granite(3));

                Start(GPoint,8681,3,2);
                Rect(21,4,6,20,wood[0]);Rect(22,4,3,20,wood[3]);Rect(22,4,1,20,wood[5]);
                Rect(20,3,8,3,wood[0]); Span(21,3,6,wood[5]);Span(22,2,4,Brass);
                for(int i=0;i<2;i++)
                {
                    for(int j=0;j<8;j++)
                    {
                        int v=7+i*9+j;
                        int left=i==0?15:5+Math.Abs(4-j);
                        int w=43-left-(i==0?Math.Abs(j-4):10);
                        Span(left,v,w,wood[0]);
                        if(j is >0 and <6)Span(left+1,v,w-2,j==1?wood[6]:j==5?wood[2]:wood[4]);
                        if(j==3)Span(left+5,v,6,wood[2]);
                    }
                    Dot(23,10+9*i,wood[1]);Dot(24,10+9*i,Brass);
                }

                Start(GBellows,8913);
                Shadow();
                Rect(3,14,10,7,wood[0]);Rect(4,15,8,4,wood[2]);
                Rect(5,15,2,4,wood[4]);Span(3,17,10,wood[1]);
                Span(2,15,12,Ink);Span(3,14,10,PostGlass(2));Span(4,13,8,PostGlass(4));
                Rect(5,10,6,4,Ink);Rect(6,10,3,3,PostGlass(2));
                for(int y=6;y<12;y++)
                {
                    int inset=Math.Max(0,y-7);
                    Span(inset,y,16-inset*2,Ink);
                    if(y<11) Span(inset+2,y,12-inset*2,y==7?PostGlass(5):PostGlass(2));
                }
                Span(1,7,14,PostGlass(5));Span(1,8,6,PostGlass(3));Dot(10,9,CordLight);
                for(int n=0;n<4;n++)
                {
                    Start(n==3?GDesk:GCounter+n,8900+n);Shadow();
                    for(int u=1;u<16;u+=11)
                    {
                        Rect(u,12,3,10,wood[0]);Rect(u+1,13,1,8,wood[3]);
                        Dot(u+1,19,wood[5]);
                    }
                    Rect(0,10,16,8,wood[0]);Rect(1,11,14,5,wood[3]);
                    Span(1,11,14,wood[5]);Span(1,14,14,wood[2]);
                    if(n==3)
                    {
                        Rect(1,9,11,6,Seal(1));Rect(2,7,9,6,Granite(5));
                        Rect(2,7,4,5,Granite(6));Rect(7,7,4,5,Granite(6));
                        Span(3,9,2,Granite(3));Span(7,10,3,Granite(3));Dot(9,11,Seal(2));
                        Rect(12,10,3,3,Ink);Stroke(13,10,14,5,Granite(6));Span(14,6,2,Granite(5));
                    }
                    else if(n==1)
                    {
                        Rect(7,3,2,10,wood[1]);Rect(7,3,1,10,Brass);Span(2,4,12,Brass);
                        for(int j=3;j<14;j+=9)
                        {
                            Stroke(j,5,j-2,9,wood[4]);Stroke(j,5,j+2,9,wood[4]);
                            Span(j-3,9,7,wood[1]);Span(j-2,10,5,Brass);
                        }
                        Span(4,12,7,wood[5]);
                    }
                    else for(int j=1;j<14;j+=8)
                    {
                        Rect(j,7,6,7,wood[0]);Rect(j+1,8,4,5,wood[3]);
                        Span(j,7,6,Granite(6));Span(j+1,10,3,Brass);Dot(j+2,11,wood[6]);
                        Span(j+1,6,4,wood[4]);Dot(j,12,wood[5]);
                    }
                }
            }
        }
    }
}
