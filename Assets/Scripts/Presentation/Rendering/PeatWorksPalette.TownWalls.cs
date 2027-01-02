using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            private int Granite(int index) => dusk ? index switch
            {
                0=>0x101625,1=>0x182333,2=>0x283044,3=>0x384354,
                4=>0x4e5b67,5=>0x6c7d83,_=>0x9aa899
            } : index switch
            {
                0=>0x262326,1=>0x44362f,2=>0x605047,3=>0x806c55,
                4=>0x9a8767,5=>0xc4ab7f,_=>0xf4d69c
            };

            private void DrawTownWalls(TownStyle style)
            {
                for(int i=0;i<16;i++)
                {
                    for(int variant=0;variant<2;variant++)
                    {
                        Start(TWall+variant*16+i,3031+variant);
                        LodgeStone(i,variant);
                        Start(TThatch+variant*16+i,3151+variant);
                        ReedLodge(i,variant);
                    }
                    Start(TWood+i,3169+i);
                    LodgeStone(i,1);
                    TreeLintel();
                    Start(THedge+i,3220+i);
                    PenEdge(i);
                    Start(TRoof+i,3252+i);
                    ReedLodge(i,0);
                    TreeLintel();
                }
                for(int i=0;i<4;i++)
                {
                    Start(TDoor+i,3300+i);
                    DwellingDoor(i);
                    Start(TGate+i,3310+i);
                    SheepGate(i);
                }
            }

            private void MasonryBlock(int x,int y,int w,int h,int light)
            {
                Rect(x,y,w-1,h-1,Granite(light));Span(x+1,y,w-3,Granite(light+1));
                Span(x,y+1,1+N(3),Granite(light+1));Span(x+1,y+h-2,w-2,Granite(light-1));
                Rect(x+w-2,y+2,1,h-3,Granite(light-1));
                Dot(x,y,Granite(1)); Dot(x+w-2,y,Granite(1));
                if(N(3)==2)
                {
                    int p=x+N(w-4);
                    Dot(p,y+h-3,Granite(light-1));
                    Span(p+1,y+h-4,2,Granite(light-1));
                }
            }

            private void LodgeStone(int mask,int variant)
            {
                bool up=(mask&1)!=0, right=(mask&2)!=0, down=(mask&4)!=0, left=(mask&8)!=0;
                Rect(0,0,16,24,Granite(0));
                int a=left?0:1, b=right?16:15;
                if(down)
                {
                    int first=variant==0?8:11;
                    int y=up?0:1;
                    MasonryBlock(a,y,b-a,first-y,4);
                    MasonryBlock(a,first,b-a,7,variant==0?3:4);
                    MasonryBlock(a,first+7,b-a,17-first,4);
                }
                else
                {
                    int split=variant==0?6:10;
                    int y=up?0:1;
                    MasonryBlock(a,13,b-a,6,2);
                    MasonryBlock(a,19,split-a,5,3);
                    MasonryBlock(split,19,b-split,5,2);
                    MasonryBlock(a,y,split-a,11-y,variant==1?5:4);
                    MasonryBlock(split,y,b-split,11-y,variant==1?4:5);
                    Span(a+1,10,b-a-2,Granite(2));
                    for(int i=0;i<5;i++)
                    {
                        int x=N(15), h=1+N(4);
                        Rect(x,23-h,3,h,WarmGrass(1));
                        Span(x,23-h,2,WarmGrass(3));
                        Dot(x,22-h,WarmGrass(5));
                    }
                }
                if(!left)Rect(1,2,1,down?21:8,Granite(5));
                if(!right)Rect(14,1,1,down?22:10,Granite(2));
            }

            // The children cut small branching trees above doors. A closed
            // grain panel behind the mark keeps a blind pier visibly solid.
            private void TreeLintel()
            {
                Rect(1,2,14,18,wood[0]);
                Rect(2,3,12,14,wood[3]);Span(2,3,12,wood[6]);
                Rect(3,4,10,12,wood[4]);
                for(int i=0;i<2;i++)
                {
                    int c=wood[i==0?5:1], y=14-i;
                    Rect(7,y-7,2,8,c);
                    Stroke(7,y-2,4,y-5,c);Stroke(8,y-3,11,y-6,c);
                    Stroke(7,y-5,5,y-7,c);Stroke(8,y-5,10,y-8,c);
                    Span(5,y,6,c);
                }
                Dot(4,7,Brass);Dot(11,6,Brass);Span(2,17,12,wood[1]);
                Span(2,18,12,wood[4]);
            }

            private void ReedLodge(int mask,int variant)
            {
                bool up=(mask&1)!=0, right=(mask&2)!=0, down=(mask&4)!=0, left=(mask&8)!=0;
                int dark=dusk?0x2e2931:0x593718;
                int reed=dusk?0x645054:0xb67529;
                int tip=dusk?0x998467:0xe7b446;
                Rect(0,0,16,24,wood[0]);Rect(1,1,14,21,wood[2]);
                if(down || up && !left && !right)
                {
                    // Individual sheaves lean out at the foot, pinned beneath
                    // the knotted reed mat. Continue the course up the return.
                    for(int x=2;x<=13;x+=2)
                    {
                        int end=x+(!right?1:-1);
                        Stroke(x,1,end,20,reed,2);Stroke(x,2,end,17,tip);
                        Dot(end,19,wood[4]);
                    }
                    Span(1,7,14,dark);Span(1,8,14,wood[4]);Span(1,9,14,wood[1]);
                    int l=!right?0:13;
                    Rect(l,0,3,24,wood[0]); Rect(l+1,0,1,24,wood[3]);
                    for(int y=1;y<24;y+=4)
                    {
                        int x=!right?11:0;
                        Span(x,y,5,WarmGrass(1));Span(x,y+1,4,WarmGrass(4));
                        Span(x+2,y,2,WarmGrass(5));
                    }
                }
                else
                {
                    for(int x=0;x<16;x++)
                    {
                        int h=9+N(3);
                        Rect(x,1,1,h,x%3==0?tip:reed);
                        if(x%5==1)Dot(x,2,wood[6]);
                        Rect(x,10+h/2,1,7,x%4==0?dark:wood[2]);
                    }
                    Span(0,11,16,wood[0]);Span(0,12,16,wood[4]);Span(0,13,16,wood[1]);
                    Span(0,19,16,wood[1]);Span(0,20,16,wood[4]);Span(0,21,16,wood[2]);
                    if(!left || !right || variant==1)
                    {
                        int u=!left?0:!right?12:8;
                        Rect(u,8,4,16,wood[0]);Rect(u+1,9,2,13,wood[3]);
                        Span(u,10,4,wood[5]);Span(u,14,4,wood[1]);Dot(u+1,15,Brass);
                    }
                }
                // Green runner along the crest.
                for(int x=0;x<16;x+=2)
                {
                    int y=N(3);
                    Span(x,y,4,WarmGrass(4));Span(x+1,y+1,3,WarmGrass(3));
                    Span(x,y+3,3,WarmGrass(1));Span(x,y-1,2,WarmGrass(5));
                    if((variant+x)%5==2)Dot(x,y,dusk?0x8d8c70:0xf6d75d);
                }
            }

            private void PenEdge(int mask)
            {
                bool up=(mask&1)!=0, right=(mask&2)!=0, down=(mask&4)!=0, left=(mask&8)!=0;
                if(up||down)
                {
                    Rect(4,up?0:6,9,up&&down?24:18,wood[0]);
                    Rect(5,up?0:5,6,up&&down?24:18,WarmGrass(2));
                    for(int i=0;i<12;i++)
                    {
                        int x=3+N(7), y=up?N(down?24:13):6+N(17);
                        Span(x,y,5,WarmGrass(3));Span(x+1,y-1,3,WarmGrass(5));
                        Dot(x+2,y-2,WarmGrass(6));
                    }
                }
                if(right||left||mask==0)
                {
                    int x=left?0:3, w=16-x-(right?0:3);
                    Rect(x,7,w,10,wood[0]);Rect(x,10,w,5,wood[2]);
                    Span(x,11,w,wood[4]);Span(x,13,w,wood[1]);Span(x,14,w,wood[4]);
                    Rect(x,4,w,6,WarmGrass(1));Span(x,6,w,WarmGrass(4));
                    for(int i=0;i<9;i++)
                    {
                        int u=x+N(w-1),h=4+N(3);
                        Span(u,h,3,WarmGrass(4));Span(u,h-1,2,WarmGrass(5));
                        Dot(u,h-2,WarmGrass(6));
                    }
                }
                if((!right || !left) && (!up || !down))
                {
                    Rect(5,8,5,13,wood[0]);Rect(6,9,3,10,wood[3]);Rect(6,10,1,9,wood[4]);
                    Span(6,9,3,wood[6]);Span(5,12,5,wood[1]);Span(5,13,5,wood[5]);
                }
            }

            void DwellingDoor(int i)
            {
                bool closed=(i&1)==0, side=(i&2)!=0;
                for(int u=0;u<16;u+=13)
                {
                    Rect(u,3,3,19,Ink);Rect(u+1,3,1,18,wood[4]);
                    Span(u,5,3,wood[5]);Span(u,19,3,wood[1]);
                }
                if(closed)
                {
                    Rect(2,3,12,18,wood[0]);
                    for(int x=3;x<13;x+=3)Rect(x,4,2,15,wood[3]);
                    for(int h=7;h<=16;h+=9)
                    {
                        Span(2,h,12,wood[5]);Span(2,h+1,12,wood[1]);
                    }
                    Rect(side?4:10,11,2,2,Brass);
                }
                else
                {
                    int u=side?2:10;
                    Rect(u,4,4,16,wood[0]);Rect(u+1,5,2,13,wood[3]);
                    Dot(u+1,12,Brass);
                }
                Rect(0,1,16,3,wood[1]);Span(1,1,14,wood[5]);Span(2,2,12,wood[3]);
                Span(6,1,4,Brass);Dot(7,2,wood[1]);
            }

            void SheepGate(int i)
            {
                bool open=(i&1)!=0;
                if(i>=2)
                {
                    for(int v=0;v<24;v+=17)
                    {
                        Rect(5,v,6,7,wood[0]);Rect(6,v,4,6,wood[4]);
                        Span(6,v+1,4,wood[5]);Span(5,v+3,6,wood[1]);
                    }
                    if(open){Span(10,5,6,wood[3]);Span(11,6,5,wood[5]);return;}
                    Rect(5,5,6,14,wood[0]);Rect(6,5,2,13,wood[4]);
                    Rect(9,6,1,12,wood[3]);Span(5,11,6,wood[5]);Dot(7,10,Brass);
                    return;
                }
                for(int x=0;x<=13;x+=13)
                {
                    Rect(x,3,3,16,wood[0]);Rect(x+1,4,1,13,wood[4]);
                    Span(x,5,3,wood[6]);
                }
                if(open) {Rect(3,4,2,10,wood[3]);return;}
                for(int x=3;x<=10;x+=3)
                {
                    Rect(x,5,3,12,wood[0]);Rect(x,6,2,10,wood[4]);
                    Span(x,6,2,wood[5]);
                }
                Span(1,10,14,wood[1]);Span(1,11,14,wood[5]);
                Span(7,10,2,CordDark);
            }
        }
    }
}
