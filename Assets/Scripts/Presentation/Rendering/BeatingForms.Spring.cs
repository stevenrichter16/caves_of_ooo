using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // A native shoreline through eight disclosed neighbours. The four
        // centre samples of even a single isolated square are always wet.
        // NW NE SE SW occupy the high nibble in reading order round the rim.
        internal void Spring(int mask,int style)
        {
            int wave=style*11+mask*7;
            for(int y=0;y<24;y++)
            for(int x=0;x<16;x++)
            {
                int u=Math.Abs(x*2-15), v=Math.Abs(y*2-23);
                bool horizontal=(mask & (x<8?8:2))!=0, vertical=(mask & (y<12?1:4))!=0;
                bool diagonal=(mask & (y<12 ? x<8?16:32 : x<8?128:64))!=0;
                int depth=0;
                if (!horizontal)depth+=u*(48-v);
                if (!vertical)depth+=(32-u)*v;
                if (!diagonal)depth+=u*v;
                // The first version brought the deep teal nearly to the
                // edge of every square. Float the contour in towards the
                // wet centre. Leave a wide tongue below the northern bank.
                depth=(768-depth)/8-14;
                if(depth<48)
                {
                    int arc=(x*(15-x)+13)/24+(y*(23-y)+29)/46;
                    depth+=arc-4;
                    if((mask&1)==0 && y<12)depth-=5;
                    if((mask&4)==0 && y>=18 && x>=4 && x<=11)depth+=6;
                }
                int w=(x+wave*5+y/4)%17;
                int eddy=(y+wave*13-x/6)%13;
                int grain=(x*37+y*101+wave*71+x*y*67)%79;
                int broken=(w>4 && w<13?2:0)-(w>10?1:0)+(eddy<3?2:0);
                if (depth<50) depth+=broken*2+(grain%3==0?-1:0);
                // Wet sand through green light, a steep pocket of ink,
                // and interrupted shallows rather than an outlined tile.
                int ink=depth switch
                {
                    <-5=>grain==4?0xd79869:0xd69368,
                    <-2=>0xd49167,
                    <0=>grain<7?0xe8b57d:0xce885d,
                    <4=>grain<19?0xb37352:0xd49964,
                    <7=>grain<18?0xefa866:0xb48f5f,
                    <11=>grain<14?0xbdab6b:0x91a16e,
                    <17=>grain<10?0x94b578:0x6ba685,
                    <24=>0x5fb69d,
                    <32=>0x41b8a5,
                    <42=>0x24aaa1,
                    <52=>0x179e99,
                    <62=>0x119092,
                    <74=>0x0d8289,
                    <85=>0x0c737b,
                    _=>0x0f596a
                };
                if(depth<18 && depth>0 && grain<4) ink=grain==0?0x91714b:0xa59455;
                if(depth>=6 && depth<10 && (w<9 || eddy==3))ink=0xffd08a;
                if(depth is >12 and <25 && (w==6 || w==7) && eddy<5)ink=0xa1d599;
                if(depth>=23)
                {
                    int k=y*4+x+(y+wave)/3+style*21;
                    if(depth>=70 && ((y+wave+x/5)%7<4))ink=0x10767c;
                    if(k%43<3 && w>4) ink=depth>=60 ? 0x107179:0x31978b;
                    if(k%35==4 && w<=6) ink=depth>=60 ? 0x206f79:0x5ba78a;
                    if((k%44 is 4 or 5 && w<13 || k%46==5 && eddy<4) && grain<46)
                        ink=depth>=60 ? 0x106f78:0x218c89;
                    if((y+wave)%13==1 && w>=5 && w<=9 && grain%3!=2)ink=depth>=60 ? 0x409e9a : 0x67c8a4;
                    if((y+wave)%17==6 && w>=12 && w<15 && (style+mask)%3==1)ink=w==12 ? 0xe5ecc0:0x92dab4;
                }
                P(x,y,ink);
            }
        }

        internal void SpentBank(int v)
        {
            for(int y=0;y<24;y++)
            for(int x=0;x<16;x++)
            {
                int n=(x-8)*(x-8)+(y-12)*(y-12)/2+(x*7+y*23+v*3)%9;
                P(x,y,n switch
                {
                    <16=>0x427579,<22=>0x679789,<29=>0x9b9b71,
                    <41=>0xa78156,<53=>0xb67749,<71=>0xc98e65,_=>0xdba17a
                });
            }
            Row(4+v,11,4,0xb1c692); Row(7,14,2,0x659782);Row(6,16,4,0xe1b46f);
            Row(8,19,3,0x9c6852);Row(8,18,2,0xdba45d);
            P(12,15,0x975f41);P(3,10+v,0xf7d58e);
        }

        internal void BootWake()
        {
            Clear();
            Row(1,20,3,0x8ccbb0); Row(12,20,2,0x66a186);
            Row(2,21,3,0xb6e7c3); Row(10,21,4,0x70c7b6);
            Row(4,22,9,0x176773); Row(5,22,3,0xc0eab0); Row(9,22,2,0x86d9cb);
            Row(6,23,4,0x2c8585);
        }

        internal void WaterRush(int v)
        {
            Clear();
            bool rear=v>=4;
            int a=rear?(v==4?5:10):v<2?4:11,b=rear?(v==4?12:9):v%2==0?20:16;
            int k=v is 2 or 3 ? -1:1;
            Row(a-4,b,8,0x4d6b56);Row(a-3,b+1,7,0x36635a);
            Row(a+(k==1?2:-6),b+2,5,0x8cb27a);
            Row(a+(k==1?1:-5),b+3,3,0x69af83);
            for(int i=0;i<(v%2==0?8:4);i++)
            {
                int x=a+(i+v)%5-2;
                int u=i<4 ? b-7-(i*5+v*3)%11 : b-4-(i+v)%3;
                if(rear)u=Math.Max(u+8,(i+v)%5);
                int tip=x+k*((i*5+v)%7-2), mid=(x+tip*2)/3;
                Line(x,b,mid,u+1,Rib);
                Line(mid,u+1,tip,u,Rib);
                Line(x+1,b-1,mid+1,u+2,i<4?Jade:Green);
                P(mid+1,u+1,i%2==0?Straw:Lime);
                if(i==1 || i==3)
                {
                    Row(tip-1,u-2,2,0x743e28);Row(tip-1,u-1,2,0xc27730);P(tip-1,u-3,Straw);
                }
            }
            P(a,b+1,0xdda348);P(a+2,b,Green);
            Row(a+(k==1?6:-9),b-1,3,0x386954);Row(a+(k==1?7:-8),b-2,2,Lime);
        }
    }
}
