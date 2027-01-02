using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            // Table bindings, the dossier niches and the loan desk are
            // three different constructions at a single cell apiece.
            void ArchiveProps()
            {
                for(int i=0;i<8;i++)
                {
                    Start(QStack+i,19011+i);
                    int a=(i&1)==0?1:0,b=(i&2)==0?15:16;
                    Rect(a,2,b-a,20,Docket(0));Span(a,22,b-a,Docket(1));
                    Rect(a,3,b-a,3,Docket(4));Span(a,3,b-a,Docket(6));
                    Span(a,5,b-a,Docket(2));
                    for(int k=0;k<2;k++)
                    {
                        int y=k*7+6;
                        int u=a+1;
                        for(int j=0;j<5 && u<b-2;j++)
                        {
                            int w=1+N(3),h=3+N(3);
                            int color=j switch
                            {
                                0=>Varnish(3),1=>MarbleInk(7),2=>Docket(4),3=>LeafBlue(4),
                                _=>Docket(6)
                            };
                            Rect(u,y+5-h,Math.Min(b-1-u,w),h,color);
                            if(w>1)Dot(u,y+5-h,Docket(7));
                            if(w==3 && j%2==0)Span(u,y+4-h/2,2,Docket(1));
                            u+=w+1;
                        }
                        Span(a,y+5,b-a,Docket(6));Span(a,y+6,b-a,Docket(3));
                    }
                    Span(a,20,b-a,Docket(3));
                    if((i&1)==0)
                    {
                        Rect(1,2,2,20,Docket(2));Rect(2,3,1,18,Docket(5));
                        Span(1,3,2,Docket(7));Dot(2,18,Docket(7));
                    }
                    if((i&2)==0)
                    {
                        Rect(13,2,2,20,Docket(2));Rect(13,3,1,17,Docket(4));Dot(13,4,Docket(7));
                    }
                    // A folio identifying the bay. The hidden contents
                    // never determine what a closed shelf looks like.
                    int tab=i<4?4:9;
                    Rect(tab,11,4,5,Varnish(1));Rect(tab+1,11,2,4,Varnish(3));
                    Span(tab,11,4,MarbleInk(8));Dot(tab+2,14,Docket(6));
                }
                for(int i=0;i<4;i++)
                {
                    Start(QLunch+i,19028+i);Shadow();
                    int a=(i&1)==0?1:0,b=(i&2)==0?15:16;
                    Rect(a,8,b-a,12,Docket(0));Rect(a,9,b-a,7,Docket(4));
                    Span(a,9,b-a,Docket(6));Span(a,15,b-a,Docket(5));
                    Span(a,16,b-a,Docket(2));Span(a,18,b-a,Docket(4));
                    for(int j=0;j<6;j++)Span(2+N(10),10+N(5),2+N(3),Docket(3+N(3)));
                    if(a==1)Rect(2,18,3,4,Docket(2));
                    if(b==15)Rect(11,18,3,4,Docket(2));
                    bool start=(i&1)==0;
                    int x=start?4:9;
                    Rect(x-1,10,5,4,MarbleInk(1));Span(x-2,10,7,MarbleInk(6));
                    Span(x-1,9,5,MarbleInk(8));Span(x,10,3,Docket(4));Span(x,12,3,MarbleInk(5));
                    int cup=start?10:3;
                    Rect(cup,8,3,4,LeafBlue(1));Span(cup,8,3,LeafBlue(6));Dot(cup,10,LeafBlue(5));
                    if(start){Rect(13,10,2,5,Docket(2));Span(13,10,2,MarbleInk(6));}
                }
                for(int n=0;n<3;n++)
                {
                    Start(QLoan+n,19050+n);Shadow();
                    // The open, cream double fan stays readable against
                    // the oxblood corner binding immediately above it.
                    Rect(0,7,16,14,Docket(0));
                    Rect(1,5,14,3,LeafBlue(1));
                    Span(2,5,12,LeafBlue(5));Span(3,6,10,LeafBlue(3));
                    Rect(1,8,14,12,Docket(4));Rect(2,8,12,10,Docket(1));
                    for(int i=0;i<2;i++)
                    {
                        int x=3+6*i;
                        Rect(x,9,4,8,Docket(0));
                        if(i>=n)continue;
                        Rect(x,8,4,8,LeafBlue(4));
                        Span(x,8,4,MarbleInk(9));Span(x,10,4,LeafBlue(6));Span(x,14,4,Docket(6));
                        Rect(x+1,11,2,2,MarbleInk(9));
                    }
                    Span(1,17,14,Docket(7));Span(2,18,12,Docket(4));
                    for(int j=0;j<5;j++)
                    {
                        int y=4+j/3;
                        Span(3+j,y,1,MarbleInk(9));Span(12-j,y,1,MarbleInk(9));
                        Span(3+j,y+1,1,MarbleInk(7));Span(12-j,y+1,1,MarbleInk(7));
                    }
                    Span(6,7,4,Docket(5));Dot(8,7,Varnish(4));
                }
                for(int k=0;k<2;k++)
                {
                    Start(QDesk+k,19070+k);Shadow();
                    Rect(1,9,14,11,Docket(1));Rect(2,12,12,6,Docket(3));
                    Rect(2,18,3,4,Docket(2));Rect(11,18,3,4,Docket(2));
                    Span(3,18,10,Docket(5));
                    Rect(0,7,16,10,Docket(2));Rect(1,7,14,8,Docket(4));
                    Span(1,7,14,Docket(6));Span(1,15,14,Docket(6));
                    Rect(3,8,10,7,Docket(2));Rect(3,8,9,6,MarbleInk(8));
                    Span(3,8,9,MarbleInk(9));Rect(7,8,1,6,Docket(5));
                    Span(4,10,2,Docket(3));Span(4,12,2,Docket(5));
                    Span(8,10,3,Docket(4));Span(8,12,2,Varnish(3));
                    Rect(1,10,3,3,LeafBlue(0));Span(1,10,3,LeafBlue(5));
                    Stroke(1,11,6,3,LeafBlue(1),2);
                    Stroke(2,10,7,2,Docket(8));Stroke(4,6,4,3,MarbleInk(8));
                    Span(4,3,3,MarbleInk(9));
                    Rect(12,5,3,4,Docket(1));Span(12,7,3,Docket(6));Dot(13,4,Docket(0));
                    if(k==1)
                    {
                        Rect(12,3,3,3,Docket(6));Rect(13,1,1,4,Docket(8));
                        Span(13,4,2,MarbleInk(9));Dot(11,8,Docket(9));
                    }
                }
                DrawArchiveYard();
            }

            void DrawArchiveYard()
            {
                for(int i=0;i<2;i++)
                {
                    Start(QWell+i,19111+i);Shadow();
                    Rect(0,10,16,8,Ink);Rect(1,7,14,13,Ink);Rect(3,6,10,16,Ink);
                    Rect(2,8,12,11,MarbleInk(4));Rect(4,7,8,13,LeafBlue(3));
                    Span(3,18,10,LeafBlue(2));Span(4,19,8,MarbleInk(6));
                    Rect(1,8,14,7,MarbleInk(6));Rect(3,7,10,8,MarbleInk(7));
                    Span(3,7,10,MarbleInk(9));Rect(3,9,10,4,LeafBlue(0));
                    Span(1,14,14,MarbleInk(5));Span(3,15,10,MarbleInk(3));
                    if(i==0){Span(4,11,8,LeafBlue(4));Span(4,11,4,LeafBlue(6));Dot(10,10,LeafBlue(7));}
                    // Green bronze pump, curved like a bent nib.
                    Rect(9,3,4,9,Ink);Rect(10,4,2,7,Docket(4));
                    Span(6,3,7,Docket(3));Span(6,4,6,Docket(6));Rect(5,4,2,3,Docket(4));
                    Span(10,2,2,Docket(7));Dot(10,5,Docket(8));Dot(5,6,Docket(6));
                    Start(QBox+i,19131+i);Shadow();
                    Rect(0,6,16,16,Docket(0));Rect(1,7,14,13,Docket(4));
                    for(int x=2;x<15;x+=4)Rect(x,7,2,12,Docket(3));
                    Span(1,7,14,Docket(6));Span(1,11,14,Docket(2));Span(1,12,14,Docket(5));
                    Stroke(2,18,12,13,Docket(5));Dot(3,18,Docket(6));Span(2,19,12,Docket(3));
                    if(i==0){Rect(5,8,6,6,MarbleInk(7));Span(6,10,3,Docket(4));Rect(8,12,3,3,Varnish(3));}
                }
                Start(QMark,19144);
                // Retain the visible purple cross of the quest owner.
                Span(3,17,10,Ink);Span(5,18,6,MarbleInk(4));
                Rect(6,8,4,10,LeafBlue(1));Rect(3,11,10,4,LeafBlue(1));
                Rect(7,9,2,8,dusk?0x8b739a:0x8c4d79);
                Rect(4,12,8,2,dusk?0x9c85aa:0xa4618a);
                Span(7,10,2,MarbleInk(8));Dot(7,12,MarbleInk(9));
                Start(QDoor,19146);Shadow();
                Rect(1,5,14,17,MarbleInk(1));
                for(int i=0;i<5;i++)
                {
                    int a=i<3?5-i:2;
                    Span(a,7+3*i,16-2*a,MarbleInk(3+i/2));
                    Span(a,8+3*i,16-2*a,MarbleInk(5+i/2));
                }
                Rect(1,6,2,15,MarbleInk(5));Rect(13,6,2,15,MarbleInk(5));
                Span(2,6,1,MarbleInk(8));Span(13,6,1,MarbleInk(8));
                for(int i=0;i<4;i++)
                {
                    Start(QLamp+i,19166+i);Shadow();
                    Rect(6,7,4,14,Docket(1));Rect(7,10,2,10,Docket(4));
                    Rect(3,5,10,10,LeafBlue(1));Rect(4,4,8,3,LeafBlue(3));
                    Span(4,6,8,LeafBlue(6));Span(3,14,10,Docket(5));Dot(7,3,Docket(7));
                    if(i<3)
                    {
                        Rect(5,7,6,6,Docket(5));Rect(6,8,4,5,Docket(8));
                        Rect(7,8+(i==2?1:0),2,5-(i==2?1:0),MarbleInk(9));
                    }
                    else{Rect(5,7,6,6,LeafBlue(2));Span(6,8,2,LeafBlue(4));}
                }
            }
        }
    }
}
