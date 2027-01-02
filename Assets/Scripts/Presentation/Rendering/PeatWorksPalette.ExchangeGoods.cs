using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private sealed partial class Painter
        {
            void TallyGoods()
            {
                for(int i=0;i<4;i++)
                {
                    Start(XCrate+i,24123+i);
                    BoundFreight(i);
                    Start(XCot+i,24132+i);
                    CartersBed(i);
                    Start(XPostLamp+i,24145);
                    TallLamp(i);
                }
                for(int i=0;i<3;i++)
                {
                    Start(XBlaze+i,24153);
                    FireStones(i+1);
                    Rect(4,12,8,4,Glaze(3,1));Span(4,15,7,Glaze(3,5));
                    Stroke(6,13,9-i,6,0xbb3c13,3);
                    Stroke(9,14,10+i,9,0xe45210,2);
                    Stroke(6,12,4+i,9,0xfd8e26,2);
                    Rect(6,10,4,5,0xffba32);Rect(7,12,2,3,0xffefa5);
                    Dot(7+i,5,0xffce6d);Dot(4,12,0xf98416);Span(8,10,2,0xffdb59);
                }
                for(int i=0;i<2;i++)
                {
                    Start(XWater+i,24162);
                    WellOfScales(i==0);
                    Start(XStall+i,24176+i);
                    ShopFront(i);
                    int pigment=i==0?1:0;
                    Rect(1,3,14,6,Ink);Span(2,3,12,wood[4]);
                    Rect(0,5,16,3,Glaze(pigment,4));
                    for(int x=1;x<=13;x+=4)
                    {
                        Span(x,4,3,Glaze(pigment,6));Span(x,6,3,Glaze(pigment,5));
                        Span(x,8,2,Glaze(0,6));Dot(x+2,8,Glaze(pigment,3));
                    }
                }
                Start(XDown,24196);Stairwell();
                Start(XBottle,24223);
                Shadow();
                Rect(1,4,14,17,Ink);
                for(int row=0;row<2;row++)
                {
                    int y=row*7+5;
                    Rect(2,y,12,6,wood[1]);
                    for(int i=0;i<3;i++)
                    {
                        int x=3+4*i;
                        int shade=i==1?LeafBlue(6):i==2?Glaze(3,5):Glaze(0,5);
                        Rect(x,y+2,2,3,shade);Span(x,y+4,3,shade);
                        Dot(x+1,y+1,Glaze(2,6));Dot(x,y+2,Glaze(2,7));
                    }
                    Span(2,y+5,12,wood[4]);Span(1,y+6,14,wood[2]);
                }
                Span(2,4,12,wood[6]);
                Start(XStone,24242);Shadow();
                Rect(1,15,15,6,Tread(1));Rect(2,14,12,5,Tread(2));Span(3,15,10,Tread(4));
                Rect(4,8,7,10,Ink);Rect(5,6,5,12,Ink);
                Rect(5,9,5,8,stone[2]);Rect(6,7,3,10,stone[4]);
                Span(6,7,3,stone[5]);Dot(5,9,stone[5]);Span(6,11,3,stone[1]);
                Span(6,13,2,stone[2]);Dot(9,13,stone[4]);Span(5,17,5,Tread(1));
                Stroke(10,18,14,15,Straw(4));Span(12,15,2,Glaze(3,6));
            }

            void CartersBed(int i)
            {
                Shadow();
                Rect(1,2,14,20,Ink);Rect(2,3,12,18,wood[3]);
                Span(3,4,10,wood[5]);Span(3,20,9,wood[1]);
                for(int n=0;n<24;n++)Span(3+N(8),5+N(13),3,Glaze(0,4+N(2)));
                Rect(3,6,10,5,Glaze(2,3));Rect(4,5,8,4,Glaze(2,5));
                Span(5,5,7,Glaze(2,7));Span(4,9,7,Glaze(2,4));
                Rect(2,11,12,8,Glaze(1,2));
                Rect(3,12,10,6,Glaze(1,4));Span(3,11,10,Glaze(1,6));
                for(int u=-4;u<=4;u++)
                {
                    int n=Math.Abs(u);
                    Dot(7+u,12+n/2,Glaze(i%2,6));Dot(7+u,17-n/2,Glaze(0,5));
                }
            }

            void BoundFreight(int i)
            {
                Shadow();
                Rect(0,9,16,10,Ink);Rect(1,6,14,15,Ink);Rect(3,5,10,16,Ink);
                Rect(2,7,12,13,Glaze(2,3));Rect(1,10,13,7,Glaze(2,4));
                Rect(2,8,12,6,Glaze(2,5));Rect(3,6,10,5,Glaze(2,5));
                Span(4,6,7,Glaze(2,6));Span(3,7,4,Glaze(2,7));Span(2,12,10,Glaze(2,6));
                Span(2,17,11,Glaze(2,2));Span(2,18,9,Glaze(2,4));Span(3,19,9,Glaze(2,3));
                for(int x=4;x<12;x+=6)
                {
                    Rect(x,6,1,14,Glaze(2,0));
                    Rect(x+1,7,1,11,Glaze(2,2));Span(x,11,2,Glaze(2,5));
                }
                Span(2,10,12,Glaze(2,2));Span(1,14,14,Glaze(2,1));
                Rect(7,12,3,4,Glaze(i%2==0?3:1,3));Dot(8,13,Glaze(2,6));
            }

            void TallLamp(int phase)
            {
                Shadow();
                Rect(5,15,7,7,Ink);Rect(6,8,5,13,wood[1]);Rect(7,8,1,11,wood[5]);
                Span(5,18,7,wood[3]);Span(4,20,9,wood[3]);
                Rect(3,4,10,10,Ink);
                Rect(4,5,8,8,Glaze(0,3));
                Span(3,5,10,Glaze(0,6));Span(4,12,8,Glaze(0,4));Span(6,3,4,Glaze(0,4));
                Rect(5,6,6,6,Glaze(2,1));
                if(phase==3)return;
                Rect(5,7,5,5,Glaze(0,4));
                Rect(6,7,3,4,Glaze(0,6));Rect(6,8,3,3,0xffeca3);
                Dot(7,6+phase,0xffee9a);Dot(9,8+phase,0xffde54);Span(6,11,3,0xffc859);
            }

            void WellOfScales(bool full)
            {
                Shadow();
                Rect(0,10,16,9,Ink);Rect(2,7,12,14,Ink);Rect(4,6,8,16,Ink);
                Rect(1,10,14,8,Tread(1));Rect(3,8,10,12,Tread(3));
                for(int x=4;x<=12;x+=4)
                {
                    Rect(x-1,14,1,5,Tread(1));Rect(x,15,1,4,Tread(5));
                }
                Span(3,19,10,Tread(2));Span(4,20,8,Tread(4));
                Rect(1,10,14,4,Glaze(2,5));Rect(2,9,12,6,Glaze(2,5));
                Rect(3,8,10,8,Glaze(2,6));
                Rect(3,10,10,4,Ink);Rect(5,9,6,6,Ink);
                Span(4,7,8,Glaze(2,7));Span(4,15,8,Glaze(2,4));
                if(full)
                {
                    Span(4,12,8,LeafBlue(4));Span(5,13,6,LeafBlue(6));
                    Span(6,12,3,LeafBlue(8));Dot(11,11,LeafBlue(7));
                }
                Rect(11,2,4,12,Ink);Rect(12,3,2,10,wood[3]);
                Rect(12,3,1,8,wood[6]);
                Rect(3,2,11,4,Ink);Span(4,4,10,wood[3]);Span(4,3,9,wood[6]);
                Dot(7,5,Glaze(0,5));Rect(6,5,1,6,Glaze(2,6));
                if(full)
                {
                    Span(7,12,5,dusk?0x469da1:0x47bcad);
                    Span(8,12,2,dusk?0x70cec5:0x91fbde);
                }
            }
        }
    }
}
