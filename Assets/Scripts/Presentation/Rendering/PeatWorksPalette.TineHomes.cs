using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void StrandFlags(int role,int tile)
            {
                int bed=role==2?wood[1]:Granite(2);
                int face=role==2?wood[2]:role==1?Strand(4):Granite(3);
                int chip=role==2?wood[3]:role==1?Strand(5):Granite(4);
                Rect(0,0,16,24,bed);
                for(int j=0;j<4;j++)
                {
                    int y=j*6;
                    int cut=(j+tile)%2==0?N(5):8+N(6);
                    Rect(0,y,16,5,face);Span(cut+1,y,7,chip);Span(cut-7,y+1,6,chip);
                    if(role!=2 || (j+tile)%3==1)
                    {
                        Rect(cut,y,1,5,bed);Dot(cut-1,y,bed);Dot(cut+1,y+4,bed);
                    }
                    if(N(3)==0)Span(1+N(9),y+3,3,bed);
                }
                if(role==1 && tile==1)
                {
                    Span(4,6,4,Granite(5));Dot(3,7,Granite(4));Span(8,10,2,Granite(4));
                }
            }

            int PostTrim(int role,int v)=>role==0?PostGlass(v):role==1?
                (v==1?Fresh(1):v==2?Fresh(3):v==3?Fresh(4):Fresh(6)):wood[v];

            void ShoreMat(int role,int n)
            {
                int u=n==0?6:0,w=n==1?16:10;
                Rect(u,3,w,19,PostTrim(role,1));Rect(u,4,w,16,PostTrim(role,2));
                for(int i=u;i<u+w;i++)
                {
                    int x=16*n+i;
                    if(x is 7 or 40)Rect(i,4,1,16,Granite(5));
                    if(x%4==0)
                    {
                        Rect(i,4,1,16,PostTrim(role,3));
                        Span(i,2,2,Granite(4));Span(i,21,2,Granite(4));
                    }
                    if(x%10==0)Rect(i,9,1,6,PostTrim(role,4));
                }
                Span(u,6,w,Granite(5));Span(u,17,w,Granite(5));
            }

            void ShoreBrick(int mask)
            {
                int x=(mask&8)==0?1:0,w=16-x-((mask&2)==0?1:0);
                Rect(0,0,16,24,Granite(0));
                for(int j=0;j<4;j++)
                {
                    int h=j==0?6:5,v=j==0?1:2+j*5;
                    int seam=(j&1)==1?N(10)+3:N(3)+1;
                    int tone=j==0?5:j==3?2:3;
                    Rect(x,v,w,h-1,Granite(tone));
                    Span(x+1,v,w-2,Granite(tone+1));Span(N(8),v+2,3,Granite(tone-1));
                    Rect(seam,v,1,h-1,Granite(1));Dot(seam+1,v,Granite(tone));
                    if(j==3 && N(2)==0)
                    {
                        Span(3,20,8,WarmGrass(2));Span(6,21,5,WarmGrass(1));Dot(7,19,WarmGrass(3));
                    }
                }
                if((mask&5)!=0)
                {
                    int u=mask==5?11:(mask&2)!=0?1:10;
                    Rect(u,0,5,23,wood[0]);Rect(u+1,0,3,23,wood[2]);
                    Rect(u+1,0,1,22,wood[4]);
                    Span(u,5,5,Strand(7));Span(u,6,5,wood[1]);
                    Span(u,18,5,Strand(6));Dot(u+1,18,Granite(6));
                    Span(u,21,5,WarmGrass(2));
                }
            }

            void ShoreRooms()
            {
                for(int i=0;i<11;i++)
                {
                    Start(LCatch+i,5320+i);ShoreBrick(10);
                    if(i<2||i>8)FishRack(i);else MeshPanel(i-2,7,false);
                    if(i<9)
                    {
                        Start(LPapers+i,5419+i);ShoreBrick(10);
                        if(i>=3 && i<=5)Transom(i-3);
                        else Folios(i);
                    }
                    if(i<7)
                    {
                        Start(LWeave+i,5183+i);ShoreBrick(10);
                        if(i==0||i==6)FishRack(i);
                        else MeshPanel(i-1,5,true);
                    }
                    if(i>=6)continue;
                    Start(LLintel+i,5712+i);ShoreBrick((i&1)==0?8:2);
                    int x=(i&1)==0?7:0;
                    Rect(x,1,9,22,wood[0]);Rect(x+1,2,7,19,wood[2]);Rect(x+2,3,4,19,wood[3]);
                    Span(x,2,9,Strand(7));Span(x+1,3,7,Granite(4));
                    Rect(x+1,6,7,11,PostTrim(i/2,1));Rect(x+2,6,5,10,PostTrim(i/2,2));
                    Span(x+1,6,7,PostTrim(i/2,4));Span(x+2,14,5,Granite(5));
                    Stroke(x+3,9,x+5,11,Granite(6));
                    Stroke(x+5,9,x+3,11,Granite(6));
                    Dot(x+4,13,Strand(7));Span(x+2,19,5,wood[4]);
                }
            }

            void MeshPanel(int part,int panels,bool reed)
            {
                // Dark wood between the slits, blunt pegs, then a light
                // fishing net. Knots become closer together near either end.
                Rect(0,6,16,16,Granite(0));
                Rect(0,7,16,12,Fresh(1));Span(0,7,16,wood[1]);
                Rect(0,7,2,12,wood[1]);Rect(14,7,2,12,wood[1]);
                Span(0,19,16,wood[3]);Span(0,20,16,wood[1]);
                int length=panels*16;
                for(int i=0;i<16;i++)
                {
                    int u=i+16*part;
                    int span=4*u*(length-1-u)*100/((length-1)*(length-1));
                    int top=3+span*7/100,baseY=4+span*16/100;
                    for(int j=top;j<=baseY;j++)
                    {
                        int d=j-top;
                        bool left=(d*2+u)%10<=1,right=(2*d+length-u)%10<=1;
                        int line=left||right?Granite(reed?3:4):0;
                        if(left&&right)line=Strand(7);
                        if(j==baseY||j==top)line=reed?wood[4]:Granite(5);
                        if(line!=0)Dot(i,j,line);
                    }
                    if(u%10==2)
                    {
                        Dot(i,baseY+1,wood[4]);Dot(i,baseY+2,reed?wood[6]:Granite(6));
                    }
                    if(u%8==0)Dot(i,top,Granite(6));
                }
                if(part==0||part==panels-1)
                {
                    int x=part==0?0:12;
                    Rect(x,1,4,21,wood[0]);Rect(x+1,2,2,18,wood[3]);Span(x,2,4,Granite(6));
                    Span(x,5,4,Strand(7));Span(x,6,4,wood[1]);Span(x,18,4,Granite(5));
                }
            }

            void FishRack(int index)
            {
                Rect(1,4,14,17,wood[0]);Rect(2,6,12,12,wood[1]);Span(0,4,16,wood[4]);
                Span(0,5,16,wood[2]);Span(2,19,12,wood[3]);
                for(int i=0;i<3;i++)
                {
                    int x=3+4*i,v=8+(i+index)%3;
                    Rect(x+1,6,1,v-4,Strand(6));
                    Span(x,v,3,Granite(5));Dot(x+1,v+1,Strand(7));
                    Rect(x,v+2,3,5,Fresh(4));Rect(x,2+v,1,4,Granite(5));
                    Dot(x+1,v+5,Fresh(0));Dot(x+1,v+7,Fresh(6));
                    Span(x,v+6,2,Granite(4));
                }
            }

            void Transom(int panel)
            {
                Rect(0,4,16,17,wood[0]);Rect(0,7,16,9,PostGlass(1));
                for(int k=1;k<16;k+=5)
                {
                    Rect(k,7,2,9,PostGlass(panel==1?4:3));
                    Rect(k,7,1,6,PostGlass(5));Span(k,12,3,PostGlass(2));
                    Rect(k+2,8,1,8,wood[3]);
                }
                Span(0,4,16,Strand(7));Span(0,17,16,wood[4]);
                if(panel==1)
                {
                    Rect(4,15,8,4,wood[2]);Span(4,15,8,Granite(6));
                    Rect(11,15,3,4,Ink);Stroke(12,14,14,8,Granite(6));
                }
            }

            void Folios(int n)
            {
                Rect(1,5,14,16,wood[0]);
                for(int j=0;j<2;j++)
                {
                    int v=7+6*j;
                    Span(1,v+5,14,wood[4]);
                    if((j+n)%2==0)
                    {
                        for(int k=0;k<2;k++)
                        {
                            Span(k+2,v+k*2+1,10,Granite(5));Span(k+2,v+k*2+2,10,Granite(3));
                            Dot(k+8,v+k*2+1,CordRed);
                        }
                    }
                    else for(int k=0;k<4;k++)
                    {
                        int u=2+3*k;
                        Rect(u,v+1,2,4,Granite(k==0?3:5));Span(u,v+2,2,wood[2]);Dot(u,v,Granite(6));
                    }
                }
            }
        }
    }
}
