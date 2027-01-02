using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void DrawSaltHall()
            {
                for(int style=0;style<4;style++)
                for(int mask=0;mask<16;mask++)
                {
                    Start(MCut+style*16+mask,17000+style*115+mask);
                    bool north=(mask&1)!=0,south=(mask&4)!=0;
                    bool left=(mask&8)!=0,right=(mask&2)!=0;
                    int a=left?0:1,b=right?16:15;
                    const int rib=4;
                    Rect(a,2,b-a,21,Chert(0));
                    if(north)Rect(1,0,14,10,Chert(2));
                    if(south)Rect(1,10,14,14,Chert(2));
                    for(int y=0;y<3;y++)
                    {
                        int top=11+4*y;
                        int join=y==1?11:4;
                        Span(a,top,b-a,Chert(2));
                        Span(a,top+1,b-a,Chert(y==0?5:y==1?4:3));
                        Span(a,top+2,b-a,Chert(y==2?2:4));
                        Dot(join,top,Chert(2));
                        Rect(join,top+1,1,2,Chert(2));
                        Span(join+1,top+1,3,Chert(y==2?4:6));
                        Dot(join-2,top+1,Chert(5));
                    }
                    if(north || south)
                    {
                        Rect(2,0,12,24,Chert(1));
                        Rect(3,0,10,24,Chert(4));
                        Rect(3,0,2,24,Chert(6));
                        for(int y=0;y<24;y+=12)
                        {
                            Span(3,y,10,Chert(2));Span(3,y+1,9,Chert(6));
                            Span(5,y+2,5,Chert(5));Dot(4,y+1,Chert(8));
                        }
                    }
                    if(left || right || mask==0)
                    {
                        Rect(a,2,b-a,10,Chert(2));
                        Rect(a,3,b-a,7,Chert(5));Span(a,3,b-a,Chert(7));
                        Span(a,4,b-a,Chert(6));Span(a,8,b-a,Chert(4));
                        Span(a,9,b-a,Chert(6));Span(a,10,b-a,Chert(3));
                        if(style!=3)
                        {
                            int j=4+style*4;
                            Rect(j,3,1,7,Chert(3));Rect(j+1,3,1,6,Chert(6));
                            Dot(j,8,Chert(4));Span(j-4,3,4,Chert(8));
                        }
                        for(int i=0;i<7;i++)Dot(a+N(b-a),4+N(4),Chert(4+N(3)));
                    }
                    // Salt grows below the cap in an irregular lip,
                    // collecting heavily where the mortar flares.
                    if(!south)for(int x=a;x<b;x++)
                    {
                        int depth=style==2?3-Math.Abs(x-10)/2:style==1 && x<5?1:0;
                        int ht=Math.Max(0,depth)+N(2);
                        if(x<3 || x>=13)ht=N(2);
                        if(style==0 && x>4 && x<13 && N(3)!=0)continue;
                        Dot(x,9,Brack(7));Dot(x,10,Brack(6));
                        if(N(6)!=0)Dot(x,9,Brack(8));
                        if(ht>0)Dot(x,10,Brack(7));
                        if(ht>=2)Rect(x,11,1,ht-1,Brack(6));
                        if(ht>3)Dot(x,12,Brack(8));
                    }
                    if(!left || !right)
                    {
                        for(int j=0;j<4;j++)
                        {
                            int u=left?11+N(2):3+N(2);
                            int v=3+N(17);Span(u,v,2,Brack(7));Dot(u,v-1,Brack(6));
                        }
                    }
                    if(style!=3)continue;
                    int topBar=north?0:1,endBar=south?24:22;
                    Rect(8-rib-1,topBar,2*rib+1,endBar-topBar,Chert(1));
                    Rect(8-rib,topBar,2*rib-1,endBar-topBar,CopperOxide(1));
                    Rect(6,topBar+1,3,endBar-topBar-1,CopperOxide(3));
                    Rect(9,topBar+1,1,endBar-topBar-1,CopperOxide(2));
                    Rect(5,topBar+1,1,endBar-topBar-1,CopperOxide(4));
                    for(int v=topBar+3;v<endBar-2;v++)
                        if(N(2)==0)Dot(5+N(5),v,CopperOxide(4+N(2)));
                    for(int i=0;i<2;i++)
                    {
                        int v=i==0?topBar+1:endBar-5;
                        Span(4,v,7,CopperOxide(1));Span(4,v+1,7,CopperOxide(4));
                        Span(5,v+1,3,CopperOxide(6));Dot(7,v+2,Chert(8));Dot(7,v+3,Chert(4));
                    }
                    if(!north)
                    {
                        Span(4,1,7,Brack(7));Span(5,0,5,Brack(8));Dot(8,2,Brack(8));
                    }
                }
            }
        }
    }
}
