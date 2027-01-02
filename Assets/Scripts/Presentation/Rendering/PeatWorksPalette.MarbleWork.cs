using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            int Varnish(int k)=> dusk?k switch
            {
                0=>0x160f20,1=>0x2b1329,2=>0x452034,3=>0x783945,
                4=>0x99504e,_=>0xc57e63
            }:k switch
            {
                0=>0x200f17,1=>0x381122,2=>0x6b1f29,3=>0x952d25,
                4=>0xc2562c,_=>0xef9657
            };

            void MarbleBed(bool soft,int wide=16,int high=24)
            {
                int Tone(int c)=>soft?c switch
                {
                    2=>Docket(2),3=>Docket(3),4=>Docket(4),_=>Docket(5)
                }:MarbleInk(c);
                Rect(0,0,wide,high,Tone(2));
                for(int y=0;y<high;y+=12)
                for(int u=y%24==0?0:-8;u<wide;u+=16)
                {
                    Rect(u+1,y+1,15,11,Tone(3));
                    Span(u+1,y+1,12,Tone(4));
                    Span(u+1,y+2,4,Tone(4));
                    Rect(u+1,y+2,1,5,Tone(4));
                    if(soft)
                    {
                        for(int n=0;n<6;n++)
                            Span(u+1+N(11),y+3+N(8),1+N(4),Tone(N(2)+3));
                    }
                    else
                    {
                        int t=u+2+N(7);
                        int grain=N(8);
                        if(grain<2)
                        {
                            Stroke(t,y+10,t+4,y+4,Tone(4));
                            Stroke(t+4,y+4,t+8,y+2,Tone(4));
                        }
                        else if(grain==4)
                        {
                            Span(t,y+6,5,Tone(4));Span(t-1,y+7,2,Tone(4));
                            Dot(t+5,y+5,Tone(4));
                        }
                        for(int n=0;n<5;n++)
                            Span(u+1+N(13),y+2+N(9),2,Tone(3));
                    }
                    if(N(4)==0)Dot(u+2,y+1,Tone(5));
                }
            }

            // Two writing cloths and the broad brick hearth of the
            // refectory. A broken/incomplete desk leaves the flat mat.
            void CopyFloor()
            {
                for(int i=0;i<3;i++)
                {
                    Start(QBound+16*i,18733+i,4,4);
                    MarbleBed(false,64,96);
                    bool feast=i==2;
                    int t=feast?6:2,b=feast?90:89,x0=2+i%2*3;
                    int Loom(int k)=>feast?k switch
                    {
                        1=>Docket(2),2=>Varnish(2),3=>Varnish(3),4=>Docket(6),_=>Docket(8)
                    }:k switch
                    {
                        1=>LeafBlue(1),2=>LeafBlue(2),3=>LeafBlue(3),4=>LeafBlue(5),_=>LeafBlue(7)
                    };
                    for(int u=x0;u<=60;u++)
                    {
                        int low=b-1+N(3);
                        if(u%4!=0)Rect(u,low,1,2+N(2),Loom(3));
                        for(int y=t;y<=b;y++)
                        {
                            int d=Math.Min(Math.Min(u-x0,60-u),Math.Min(y-t,b-y));
                            int c=d==0?1:d==1||d==6?4:d==2||d==4?3:2;
                            if(d>8 && N(20)<2)c=3;
                            if(d>12 && (u+y)%11==0 && (y/7)%2!=0)c=3;
                            if(d>7 && d%20==3 && N(4)==0)c=1;
                            if(d==3 && (u+y)%3==0)c=5;
                            Dot(u,y,Loom(c));
                        }
                    }
                    for(int j=0;j<4;j++)
                    {
                        int x=j%2==0?x0+6:54,y=j>1?b-6:t+6;
                        Rect(x-2,y-2,5,5,Loom(1));
                        Span(x-2,y,5,Docket(6));Rect(x,y-2,1,5,Docket(6));Dot(x,y,Loom(5));
                    }
                    for(int j=0;j<7;j++)
                    {
                        int x=8+N(44),y=t+N(b-t);
                        Span(x,y,3,Loom(2));Dot(x+1,y,Loom(3));
                    }
                }
            }

            void ArchiveFaces()
            {
                for(int i=0;i<64;i++)
                {
                    Start(QBlocks+i,18800+i);
                    int mask=i&15,style=i/16;
                    bool north=(mask&1)!=0,east=(mask&2)!=0,south=(mask&4)!=0,west=(mask&8)!=0;
                    int left=west?0:1,wide=(east?16:15)-left;
                    if(east||west||(!north&&!south))
                    {
                        Rect(left,1,wide,22,MarbleInk(0));
                        Rect(left,2,wide,8,MarbleInk(5));
                        Span(left,2,wide,MarbleInk(8));Span(left,3,wide,MarbleInk(6));
                        int u=2+N(8),v=3+N(3);
                        Stroke(u-2,8,u+2,v,MarbleInk(4));
                        Span(u+1,v,4,MarbleInk(6));
                        Span(u+2,v-1,3,MarbleInk(7));
                        if(west)Rect(0,2,1,8,MarbleInk(3));
                        for(int j=0;j<2;j++)
                        {
                            int start=13+j*5;
                            Rect(left,start,wide,4,MarbleInk(3-j));
                            Span(left,start,wide,MarbleInk(4-j));
                            int mid=4+j*6;
                            Rect(mid,start,1,4,MarbleInk(1));
                            Span(mid+1,start,4,MarbleInk(5-j));
                        }
                        Span(left,10,wide,LeafBlue(1));Span(left,11,wide,LeafBlue(3));
                        if(style==0){Span(0,9,7,MarbleInk(6));Dot(7,8,MarbleInk(6));}
                        if(style==1)Span(4,5,6,MarbleInk(6));
                    }
                    if(north||south)
                    {
                        int start=north?0:5,end=south?24:18;
                        Rect(1,start,14,end-start,MarbleInk(0));
                        Rect(2,start,12,end-start,MarbleInk(4));
                        Rect(2,start,2,end-start,MarbleInk(7));
                        Rect(12,start,2,end-start,MarbleInk(2));
                        for(int j=0;j<24;j+=12)
                        {
                            if(j<start)continue;
                            Span(2,j,12,MarbleInk(2));Span(2,j+1,10,MarbleInk(6));
                            Stroke(10,j+2,5,j+6,MarbleInk(5));
                            Span(5,j+6,3,MarbleInk(6));
                            Dot(8,j+9,MarbleInk(3));
                        }
                    }
                    if(style!=3)continue;
                    // Corner reinforcements pick out door jambs only.
                    Rect(1,1,14,21,Docket(1));Rect(2,1,12,20,Varnish(2));
                    Rect(3,2,10,7,Varnish(3));Rect(4,3,7,4,Varnish(4));
                    Rect(5,9,6,12,Varnish(1));Rect(6,10,2,8,Varnish(3));
                    Span(2,1,12,Docket(7));Span(1,8,14,Docket(2));
                    Span(3,9,10,Docket(6));Span(3,18,10,Docket(5));
                    Span(5,3,6,MarbleInk(8));Span(6,4,4,MarbleInk(7));
                    Dot(4,11,Docket(7));Dot(11,11,Docket(7));
                    Dot(7,15,Docket(5));
                }
                // A single gilded cut above a real copying desk.
                Start(QScroll,18940,3,1);
                Rect(0,1,48,22,MarbleInk(0));
                Rect(0,2,48,3,MarbleInk(5));Span(0,2,48,MarbleInk(8));
                Rect(0,17,48,5,MarbleInk(3));
                Rect(1,4,46,17,Docket(3));Rect(2,5,44,15,Docket(6));
                Rect(3,6,42,13,LeafBlue(1));Span(4,6,40,LeafBlue(3));
                for(int j=1;j<18;j++)
                {
                    int x=12+j,y=16-j/3,w=Math.Min(6,Math.Min(j,18-j));
                    Stroke(x,y,x+w/2,y-w*2/3,Docket(j%3==0?4:6));
                    Stroke(x,y+1,x+w,y+1-w/5,Docket(5));
                }
                Stroke(9,17,33,9,Docket(8));

                // The west jamb has just enough room for a bright nib.
                // Cut it into a post, never across the open walk.
                Start(QNib,18945);
                Rect(0,2,14,20,Docket(1));Rect(0,3,13,17,LeafBlue(2));
                Rect(1,1,14,21,MarbleInk(0));
                Rect(2,1,12,20,Docket(5));Rect(3,4,10,15,LeafBlue(1));
                Span(2,1,12,MarbleInk(9));Span(4,2,8,MarbleInk(7));
                Span(1,20,14,Varnish(2));Span(3,19,10,Docket(6));
                Stroke(6,13,10,6,Docket(5),2);Stroke(8,14,11,8,Docket(7));
                Stroke(4,17,11,6,Docket(9));Dot(5,11,MarbleInk(8));
                Span(8,7,3,Docket(7));Span(7,10,2,Docket(8));
            }
        }
    }
}
