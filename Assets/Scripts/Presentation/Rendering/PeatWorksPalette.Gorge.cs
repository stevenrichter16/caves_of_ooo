using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        const int Silt=ChoirLog+1, Cliff=Silt+32;
        internal const int WetCliff=Cliff+48, Spray=WetCliff+16, QuietSpray=Spray+16*3*4, SprayFern=QuietSpray+16,
            SprayLedge=SprayFern+4, GorgeEnd=SprayLedge+4;
        internal static int GorgeBed(int x,int y)=>Silt+PeatWorksRelief.Pattern(x,y);
        internal static int GorgeFace(int x,int y,int mask)=>Cliff+16*(PeatWorksRelief.Pattern(x,y)%3)+mask;

        private sealed partial class Painter
        {
            void DrawGorge()
            {
                // Pink quartzite, weathered bark, and wet iron in the seams.
                int[] rock=dusk ? new[]{0x0d1122,0x211e35,0x352941,0x42354f,0x53425b,0x66516a,0x836476,0x988387,0xb8afb1}
                                : new[]{0x301c24,0x492a30,0x694039,0x88594d,0x9f6f5e,0xb08069,0xc38f70,0xe3aa7b,0xf3ca93};
                int[] tarn=dusk ? new[]{0x061823,0x082436,0x093546,0x0f4657,0x18556c,0x21687b,0x568f9d,0x8bbbc1}
                                : new[]{0x0d2427,0x113938,0x154140,0x164f4b,0x1f6257,0x327669,0x63a88f,0xafd4b5};
                int[] frond=dusk ? new[]{0x162332,0x2b4144,0x405751,0x627461,0x87a281}
                                 : new[]{0x354229,0x565e2d,0x798036,0x9eaa46,0xcfc963};
                for(int i=0;i<32;i++)
                {
                    Start(Silt+i,14600+i);
                    Rect(0,0,W,H,rock[5]);
                    // Keep the middle values close enough for small creatures
                    // to stand out. A few larger scree patches break the grain.
                    int shadow=dusk?0x604c65:0xa87863,lit=dusk?0x6d566d:0xb8866c;
                    for(int b=0;b<4;b++)
                    {
                        int x=N(15),y=N(H);
                        Span(x,y,2+N(7),shadow);
                        Span(x+N(3),y+1,2+N(4),lit);
                    }
                    for(int j=0;j<14;j++) Dot(N(W),N(H),N(2)==0?shadow:lit);
                    if(i%5==0)
                    {
                        int x=3+N(8),y=5+N(14);
                        for(int j=0;j<6;j++)
                        {
                            int a=x+N(9)-4,b=y+N(9)-4;
                            Span(a,b,1+j%3,rock[4]);Span(a,b-1,1+j%2,rock[6]);
                        }
                        if(i%10==0)
                        {
                            Span(x-1,y+2,7,rock[4]);Span(x,y+1,5,rock[2]);
                            Span(x,y,5,rock[3]);Span(x,y-1,4,rock[6]);Span(x+1,y-2,3,rock[7]);
                            Dot(x,y-1,rock[8]);Dot(x+4,y,rock[4]);
                        }
                    }
                    if(i is 3 or 9 or 21)
                    {
                        GorgeFern(5+N(7),10+N(11),frond,4+N(3));
                        if(i==9)GorgeFern(4,16,frond,4);
                    }
                    if(i==19)
                    {
                        for(int k=0;k<3;k++)
                        {
                            int x=4+k*3,y=13+N(3);
                            int h=k==1?7:4;
                            Span(x-1,y,5,rock[3]);
                            Rect(x,y-h,3,h,dusk?0x7884ac:0xcaaca0);
                            Rect(x,y-h,1,h,dusk?0xc2c4cf:0xf8dfbe);
                            Dot(x+1,y-h-1,0xffebc5);
                        }
                    }
                }
                for(int i=0;i<64;i++)
                {
                    Start(Cliff+i,14800+i);
                    int mask=i&15;
                    bool cap=(mask&1)!=0,south=(mask&4)!=0;
                    int cut=3+N(8),split=1+N(5);
                    for(int x=0;x<16;x++)
                    {
                        int l=(mask&8)!=0?x:24,r=(mask&2)!=0?15-x:24;
                        int edge=Math.Min(l,r);
                        int top=cap?1+(edge<2?2:0)+N(2):0;
                        int lip=south?8+(x<cut?2:0)+(edge<2?-1:0)+N(2):25;
                        for(int y=0;y<24;y++)
                        {
                            int line=y-lip,layer=(line+(x<cut?1:0))%6;
                            bool fault=(x+(y/4)%2+split)%8==0;
                            int color=y<top ? 3 : y==top && cap ? 8 :
                                line<0 ? (N(5)==0?5:6) : line==0 ? 7 :
                                y>=22 ? (y==23?0:1) : layer==1 ? 1 : layer==2 ? 4 :
                                fault ? 1 : N(4)==0?3:2;
                            if(edge==0) color=l==0 && line<1 ? 5 : 1;
                            else if(edge==1 && line<0) color=l==1?7:4;
                            Dot(x,y,rock[color]);
                        }
                        if(south && N(4)==0) Span(x,lip+1,1+N(3),rock[5]);
                    }
                    if(i>=48)
                        for(int x=0;x<W;x++)
                        {
                            Span(x,1,1,tarn[2]);
                            Span(x,2+N(2),1,tarn[N(2)+4]);
                        }
                    if(south && i%3!=0)
                        for(int j=0;j<13;j++) Span((cut+N(7))%16,8+N(j<10?3:7),1+N(3),frond[N(4)]);
                }
                for(int j=0;j<4;j++)
                {
                    Start(SprayFern+j,15120+j);
                    GorgeFern(6+N(4),23,frond,7+j);
                    Start(SprayLedge+j,15200+j);
                    for(int x=0;x<W;x++)
                    {
                        int y=13+N(2);
                        for(int k=0;k<6;k++)Dot(x,y+k,rock[k==0?7:k==1?5:k==4?2:3]);
                    }
                }
                for(int i=0;i<48;i++)
                for(int t=0;t<4;t++)
                {
                    Start(Spray+4*i+t,15300+i);
                    GorgePool(i&15,i/16,t,rock,tarn);
                }
                for(int i=0;i<16;i++)
                {
                    Start(QuietSpray+i,15400+i);
                    GorgePool(i,0,-1,rock,tarn);
                }
            }

            void GorgeFern(int x,int y,int[] leaf,int height)
            {
                Span(x-3,y,7,leaf[0]);
                for(int i=-3;i<=3;i++)
                {
                    int h=height-Math.Abs(i)+N(2);
                    for(int dy=0;dy<h;dy++)
                    {
                        int a=x+i*(dy+1)*2/height;
                        Dot(a+1,y-dy,leaf[0]);
                        Dot(a,y-dy,leaf[Math.Min(4,1+3*dy/h+N(2))]);
                    }
                }
            }

            void GorgePool(int mask,int variant,int t,int[] rock,int[] sea)
            {
                int shift=variant*3;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int wash=(x+shift)/5+(y+variant)/4;
                    int a=(mask&1)!=0 ? y : 40,b=(mask&2)!=0 ? 15-x : 40;
                    int c=(mask&4)!=0 ? 23-y : 40,d=(mask&8)!=0 ? x : 40;
                    int distance=Math.Min(Math.Min(a,c),Math.Min(b,d));
                    int offset=Math.Min(a,c)+Math.Min(b,d);
                    if(offset<7) distance-=1+(6-offset)/2;
                    int rough=(wash+variant)%3;
                    if(distance<7 && rough==1) distance--;
                    int rgb=distance<0 ? rock[4+N(2)] : distance==0 ? rock[2+N(2)] :
                        distance==1 ? (a<4 ? sea[0] : sea[3]) :
                        distance==2 ? sea[N(6)==0?6:4] :
                        distance<5 ? sea[3] : sea[1];
                    Dot(x,y,rgb);
                }
                if(t<0) return;
                for(int i=0;i<6;i++)
                {
                    int x=N(13),y=N(22)+1;
                    if((y<5 && (mask&1)!=0) || (y>18 && (mask&4)!=0))continue;
                    Span(x,y,1+N(5),sea[2]);
                }
                int q=(t+variant+mask)%4;
                int cx=5+N(6),cy=6+N(12);
                Span(cx-3+q,cy,4-q/2,sea[q==3?2:3]);
                Span(cx-1,cy+1,2,sea[2]);
                if(q==1 && variant!=1) Dot(cx,cy,sea[5]);
                if(mask!=0 && variant==0)
                {
                    int x=(mask&8)!=0?4:(mask&2)!=0?11:8;
                    int y=(mask&1)!=0?4:(mask&4)!=0?19:cy;
                    Span(x-2,y,3,sea[1]);
                    Span(x-2,y-1,2,rock[5]);
                    Dot(x-2,y-2,rock[7]);
                }
            }
        }
    }
}
