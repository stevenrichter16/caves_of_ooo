using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private const int FloorStride = 23;
        internal static int FloorFrame(int x,int y) => Paving + (x+y*FloorStride) % FloorCount;
        internal static int WallFrame(int x,int y,int mask)
            => Wall + PeatWorksRelief.Pattern(x,y)%WallPatterns*16 + mask;

        private sealed partial class Painter
        {
            private readonly int[] flagsDay = { 0x4e5047,0x626459,0x757669,0x807e6c,0x898571,0x969179,0xada085 };
            private readonly int[] flagsNight = { 0x212638,0x31384a,0x3d4654,0x484e5b,0x4f5862,0x5c636c,0x747775 };

            private void Flagstones(int key)
            {
                var palette = dusk ? flagsNight : flagsDay;
                Rect(0,0,W,H,palette[1]);
                // Offset each joint independently. A stone split across two
                // cells must use the same mortar, chips and seed in both.
                for (int course=0;course<2;course++)
                for (int step=-1;step<=1;step++)
                {
                    int id = (key+step+FloorCount)%FloorCount + course*FloorCount;
                    int next = (id+1)%FloorCount + course*FloorCount;
                    int x = step*W + course*8 + Sample(id)/31;
                    int width = W + Sample(next)/31 - Sample(id)/31;
                    if (x>=W || x+width<=0) continue;
                    int y = course*12;
                    Start(Paving+key,Sample(id)*89+id);
                    int shade=N(5)==0?2:3+N(2);
                    Rect(x+1,y+1,width-1,11,palette[shade]);
                    Span(x+2,y+1,width-3,palette[shade+1]);
                    Span(x+1,y,2,palette[2]);
                    Span(x+2,y+11,width-3,palette[shade-1]);
                    Dot(x+1,y+11,palette[1]); Dot(x+width-1,y+1,palette[1]);
                    Dot(x+width-1,y+11,palette[1]);
                    for(int k=0;k<5;k++)
                    {
                        int a=x+2+N(width-4),b=y+2+N(9);
                        Span(a,b,1+N(3),palette[shade+(N(2)==0?-1:1)]);
                    }
                    if (N(8)==0)
                    {
                        int a=x+2+N(width-5);
                        Stroke(a,y+1,a+2,y+3,palette[1]);
                        Stroke(a+2,y+3,a+1,y+5,palette[1]);
                        Dot(a+2,y+5,palette[shade+1]);
                        Dot(a+2,y+6,palette[shade-1]);
                    }
                    if (N(10)==0)
                    {
                        int a=x+N(5);
                        Span(a,y,4,g[1]); Span(a+1,y+1,3,g[2]); Dot(a+3,y+2,g[3]);
                    }
                }
            }

            private void Workshop(bool repaired)
            {
                Shadow();
                // Masonry uprights, timber trestle, vise and a clay work bed.
                Rect(2,5,3,17,Ink); Rect(11,6,3,16,Ink);
                Rect(3,6,1,14,wood[4]); Rect(12,7,1,13,wood[3]);
                Rect(2,7,12,3,Ink); Span(3,7,10,wood[4]); Span(3,8,10,wood[2]);
                Rect(1,15,5,7,Ink); Rect(10,15,5,7,Ink);
                for (int x=2;x<=11;x+=9)
                {
                    Rect(x,16,3,5,stone[2]); Span(x,18,3,stone[4]);
                    Span(x,20,3,stone[3]); Dot(x,17,stone[4]);
                }
                Rect(0,12,16,5,Ink); Rect(1,13,14,2,soil[4]); Span(1,13,14,soil[6]);
                Rect(4,10,3,4,Ink); Span(3,10,5,stone[5]); Span(4,11,3,stone[3]);
                if (repaired) Span(2,15,12,wood[5]);
                else
                {
                    Stroke(10,13,8,15,Ink,2); Dot(8,16,soil[3]);
                    Span(6,21,3,soil[4]); Dot(7,20,soil[6]); Dot(8,21,soil[2]);
                }
            }

            private void Cabinet(bool iron,bool repaired)
            {
                Shadow();
                var metal = dusk ? 0x5e9798 : 0x80bcb0;
                int lit = iron ? metal : wood[5];
                int front = iron ? 0x295359 : wood[3];
                int edge = iron ? 0x18333d : wood[1];
                int top = iron ? 11 : 5;
                Rect(1,top,14,22-top,Ink);
                Rect(2,top+1,12,3,lit);
                Rect(2,top+2,12,2,front);
                Rect(2,top+5,12,16-top,front);
                for (int x=3;x<=12;x+=9)
                {
                    Rect(x,top+1,1,20-top,edge);
                    Dot(x,top+1,stone[5]); Dot(x,top+6,lit); Dot(x,20,lit);
                }
                if (!iron)
                {
                    Rect(7,top+5,2,16-top,edge);
                    Rect(4,top+5,1,10,wood[4]);
                    Rect(9,top+5,1,10,wood[4]);
                    Span(5,15,2,wood[6]); Span(9,15,2,wood[6]);
                }
                else
                {
                    Span(2,top+4,12,Ink);
                    Rect(6,top+3,4,4,Ink); Span(7,top+4,2,wood[5]);
                    if (repaired) Span(7,top+5,2,wood[4]);
                    else { Dot(8,top+6,soil[5]); Dot(9,top+7,soil[6]); }
                }
            }

            private void StrainingBench()
            {
                Shadow();
                for (int x=2;x<14;x+=9)
                {
                    Rect(x,15,3,7,Ink); Rect(x+1,16,1,5,wood[3]);
                }
                Rect(0,12,16,5,Ink); Rect(1,13,14,2,wood[3]); Span(1,13,14,wood[5]);
                Rect(3,9,9,5,Ink); Rect(4,10,7,3,soil[4]);
                Span(2,9,11,soil[6]); Span(4,10,7,soil[1]); Span(5,11,4,wood[6]);
                Stroke(9,10,13,6,Ink,2); Stroke(9,10,13,6,stone[5]);
            }

            private void CastShade(int mask)
            {
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int a = 0;
                    if ((mask&1)!=0 && y<8) a = y==0 ? 172 : y<6 ? 102-y*5 : 36-(y-6)*20;
                    if ((mask&8)!=0) a=Math.Max(a,138-x*28);
                    if ((mask&2)!=0) a=Math.Max(a,104-(W-1-x)*45);
                    if ((mask&4)!=0) a=Math.Max(a,81-(H-1-y)*44);
                    if (a>0) Dot(x,y,0x0b1524,(byte)a);
                }
            }

            private void Masonry(int mask,int variant)
            {
                bool north=(mask&1)!=0, east=(mask&2)!=0, south=(mask&4)!=0, west=(mask&8)!=0;
                bool post = !east || !west;
                int lip = south ? H : 8;
                Rect(0,0,W,H,Ink);
                // Broad sandstone caps continue into a return. Cut ends expose
                // the darker vertical courses and a projecting foundation.
                for (int y=0;y<lip;y+=8)
                {
                    int grey=4-N(2);
                    Rect(1,y,15,8,stone[grey]);
                    Span(2,y,13,stone[2]);
                    Span(1,y+1,14,stone[5]);
                    Span(2,y+6,12,stone[grey+1]);
                    for(int i=0;i<7;i++)
                        Span(1+N(13),y+2+N(4),1+N(3),stone[grey-1+N(3)]);
                    if (N(3)==0)
                    {
                        Stroke(9,y,7,y+2,stone[2]);
                        Stroke(7,y+2,8,y+4,stone[2]);
                    }
                }
                if (!north)
                {
                    Span(0,0,W,stone[0]); Span(1,1,14,stone[5]);
                }
                if (!west)
                {
                    Rect(0,0,1,lip,stone[0]); Rect(1,1,1,lip-1,stone[5]);
                    Rect(2,1,1,lip-1,stone[4]);
                }
                if (!east)
                {
                    Rect(13,1,1,lip-1,stone[3]); Rect(14,0,1,lip,stone[1]); Rect(15,0,1,lip,stone[0]);
                }

                if (!south)
                {
                    Span(0,lip-1,W,stone[5]);
                    Rect(0,lip,W,H-lip,Ink);
                    Span(1,lip,15,stone[2]);
                    Span(1,lip+1,14,stone[1]);
                    for (int y=lip+3;y<=19;y+=5)
                    {
                        int height=Math.Min(4,21-y);
                        for (int x=y==lip+3?-4:0;x<W;x+=8)
                        {
                            int grey=1+N(2);
                            Rect(x+1,y,7,height,stone[grey]);
                            Span(x+1,y,7,stone[grey+1]);
                            Span(x+1,y+1,2,stone[grey+1]);
                            Dot(x+5,y+height-1,stone[1]);
                        }
                    }
                    Span(0,21,W,stone[0]); Span(1,21,14,stone[2]);
                    Span(0,22,W,stone[1]);
                    if (post)
                    {
                        // Squared jambs make the gap between two end blocks readable.
                        int at=west ? 10 : 1;
                        Rect(at-1,lip+1,6,12,Ink);
                        for (int y=lip+2;y<22;y+=5)
                        {
                            Rect(at,y,4,4,stone[2]);
                            Rect(at,y,1,4,stone[4]);
                            Span(at,y,4,stone[3]);
                        }
                        Span(at-1,21,6,stone[4]); Span(at-1,22,6,stone[2]);
                    }
                }
                if (variant==1 || variant==4 || variant==7)
                {
                    int x=5+N(6), y=south ? 5+N(12) : lip-3;
                    int width=1+N(4);
                    for (int j=-width;j<=width;j++)
                    {
                        int height=1+N(3), fall=1+N(3);
                        if (N(5)==0) fall+=4;
                        Rect(x+j,y-height,1,height+fall,g[0]);
                        Rect(x+j,y-height,1,height+fall-1,g[1]);
                        Rect(x+j,y-height,1,height+N(2),g[3]);
                        Dot(x+j,y-height,g[5+N(2)]);
                        if (fall>4) Dot(x+j,y+fall-2,g[4]);
                    }
                }
                Bond(mask,variant,false);
            }

            // Let some capstones straddle the grid. Put the joint partway
            // along the cap instead of carrying it through every course.
            void Bond(int mask,int variant,bool quay)
            {
                int[] rock=quay?Sandstone:stone;
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int high=rock[quay?6:5], top=rock[4], shade=rock[2];
                if(e || w)
                {
                    int join=4+(variant*3)%9;
                    if(!s && w && e && (variant&1)==0)
                    {
                        Span(join,1,1,shade);
                        Rect(join,2,1,5,shade);
                        Rect(join+1,2,1,4,top);
                    }
                    if(w) Edge(0);
                    if(e) Edge(15);
                }
                if(n) Cap(0);
                if(s) Cap(23);

                void Edge(int x)
                {
                    Dot(x,0,n?top:rock[0]); Dot(x,1,n?top:high);
                    Rect(x,2,1,5,top);
                    Dot(x,7,high);
                    if(s)
                    {
                        for(int y=8;y<H;y++) Dot(x,y,y%8==0?shade:top);
                        return;
                    }
                    if(quay)
                    {
                        Dot(x,8,Ink);
                        for(int y=9;y<21;y++) Dot(x,y,((y-9)%4) switch
                        {
                            0=>rock[3],3=>Ink,_=>rock[2]
                        });
                        Dot(x,21,shade);
                    }
                    else
                    {
                        Dot(x,8,shade);Dot(x,9,rock[1]);Dot(x,10,Ink);
                        for(int y=11;y<21;y++) Dot(x,y,((y-11)%5) switch
                        {
                            0=>rock[3],4=>Ink,_=>rock[2]
                        });
                        Dot(x,21,shade);Dot(x,22,rock[1]);
                    }
                }
                void Cap(int y)
                {
                    Span(0,y,W,top);
                    if(!w) { Dot(0,y,rock[0]);Dot(1,y,high); }
                    if(!e) { Dot(14,y,shade);Dot(15,y,rock[0]); }
                }
            }
        }
    }
}
