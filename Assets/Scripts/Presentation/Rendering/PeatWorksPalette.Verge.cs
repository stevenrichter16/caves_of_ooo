using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Scrape=SummitEnd, VergeSoil=Scrape+16, PilgrimDust=VergeSoil+36,
            VergeCut=PilgrimDust+8, VergeSprig=VergeCut+60, PilgrimSeat=VergeSprig+24,
            PilgrimPost=PilgrimSeat+6, VergeEnd=PilgrimPost+6;

        private sealed partial class Painter
        {
            void DrawVerge()
            {
                var paper=dusk?new[]{0x414053,0x464457,0x4c495c,0x504e61}
                    :new[]{0xa1988e,0xa99f94,0xb0a69a,0xb6ada1};
                var leaf=dusk?new[]{0x0e1828,0x172d34,0x24423d,0x3d5b4d,0x628067}
                    :new[]{0x2d3320,0x425225,0x60742c,0x909b3f,0xc2c55d};
                var sand=dusk?new[]{0x332535,0x483342,0x644654,0x855e5b,0xaa8063}
                    :new[]{0x82533b,0xad7042,0xc48a52,0xd69c60,0xefbe79};
                var heath=dusk?new[]{0x192033,0x303442,0x414b46,0x58654d,0x838161}
                    :new[]{0x473c26,0x695935,0x81743e,0xa39052,0xc3b271};
                var oak=dusk?new[]{0x140f23,0x382232,0x633a40,0x85514d,0xb38064}
                    :new[]{0x291a1d,0x582e24,0x93522e,0xc57b3e,0xf0b765};
                var rock=dusk?new[]{0x161826,0x282636,0x484656,0x66647b,0x9492a0}
                    :new[]{0x382937,0x564846,0x86725e,0xb19e81,0xe1c7a0};
                for(int i=0;i<16;i++)
                {
                    Start(Scrape+i,38001+i);
                    Rect(0,0,W,H,paper[2]);
                    if(i<7)continue;
                    int y=2+N(18),x=2+N(7);
                    Span(x,y,2+N(4),paper[1]);
                    Span(x+2,y+1,2+N(5),paper[3]);
                    if(i==9 || i==15)Span(x-1,y+3,3,paper[1]);
                }
                for(int land=0;land<3;land++)
                {
                    int[] soil=land==0?leaf:land==1?sand:heath;
                    for(int i=0;i<12;i++)
                    {
                        Start(VergeSoil+land*12+i,38102+i);
                        VergeSurface(land,soil,i);
                    }
                    for(int edge=0;edge<4;edge++)
                    for(int shape=0;shape<5;shape++)
                    {
                        Start(VergeCut+land*20+edge*5+shape,38303+shape+edge*17);
                        VergeSurface(land,soil,shape);
                        int a=shape==0?0:shape==4?2:1;
                        int b=shape==0 || shape==4?1:shape-1;
                        bool row=(edge&1)==0;
                        int wide=row?W:H,deep=row?H:W;
                        for(int s=0;s<wide;s++)
                        {
                            // Match the adjacent sample at either end of the
                            // joint. A narrow layer of silt connects the soils.
                            int line=deep*(a*(wide-1-s)+b*s)/(2*(wide-1));
                            if(s>1 && s<wide-2)line+=N(3)-1;
                            for(int t=0;t<deep;t++)
                            {
                                int x=row?s:edge==1?t:W-1-t;
                                int y=row?(edge==2?t:H-1-t):s;
                                int d=t-line;
                                if(d< -2)continue;
                                int n=N(16);
                                if(d>=0)Dot(x,y,d==0 && n<11?paper[0]:d<=2 && n<9?paper[1]:n==15?paper[3]:paper[2]);
                                else if(n<(d== -1?11:4))Dot(x,y,soil[n%3==0?4:1]);
                            }
                        }
                    }
                    for(int i=0;i<8;i++)
                    {
                        Start(VergeSprig+land*8+i,38404+i);
                        VergeGrowth(land,i,leaf,oak,rock);
                    }
                }
                for(int i=0;i<8;i++)
                {
                    Start(PilgrimDust+i,38505+i);
                    VergeSurface(1,sand,i);
                    // Dust thins into the older turf on the inhabited edge.
                    if(i<4)
                    for(int y=0;y<H;y++)
                    {
                        int margin=1+i+N(4);
                        for(int x=0;x<margin;x++)Dot(x,y,N(5)==0?heath[3]:heath[2]);
                    }
                    for(int j=0;j<4;j++)
                    {
                        int x=N(15),y=N(21);
                        Span(x,y,2+N(3),sand[1]);Span(x+1,y+1,3,sand[3]);
                    }
                }
                for(int wear=0;wear<6;wear++)
                {
                    Start(PilgrimSeat+wear,38606);
                    Shadow();
                    foreach(int x in new[]{1,12})
                    {
                        Rect(x,6,3,16,oak[0]);Rect(x+1,7,1,14,oak[2]);
                        Span(x+1,6,1,oak[4]);
                    }
                    for(int j=0;j<2;j++)
                    {
                        int y=7+j*4;
                        Rect(2,y,12,4,oak[0]);Span(2,y,12,oak[4]);Span(2,y+1,12,oak[2]);
                        Span(6,y+2,7,oak[1]);Dot(3,y+1,rock[4]);Dot(12,y+1,rock[4]);
                    }
                    Rect(0,14,16,5,oak[0]);Span(1,14,14,oak[4]);Span(1,15,14,oak[3]);
                    Span(2,17,12,oak[2]);Span(4,15,6,oak[2]);
                    for(int j=0;j<wear;j++)
                    {
                        int x=8+(j%2==0?j/2:-j/2-1);
                        for(int y=6;y<9+j;y++)Dot(x,y,0,0);
                        Dot(x,14,oak[0]);Dot(x-1,15,oak[1]);
                        if(j>2)for(int y=17;y<20;y++)Dot(x,y,0,0);
                    }
                    Start(PilgrimPost+wear,38707);
                    Shadow();
                    for(int y=3;y<21;y++)
                    {
                        int l=y==3?6:y<6?4:y<18?3:2;
                        int r=15-l;
                        Span(l,y,r-l+1,rock[0]);
                        if(y==3)continue;
                        Span(l+1,y,r-l-1,y==4?rock[4]:rock[2]);
                        Span(l+1,y,2,rock[3]);Span(r-2,y,2,rock[1]);
                    }
                    Span(3,7,10,rock[1]);Span(4,8,7,rock[4]);Span(2,18,12,rock[1]);Span(3,19,8,rock[3]);
                    Rect(3,12,10,2,oak[1]);Span(4,12,7,dusk?0xb55858:0xc44429);
                    Rect(9,13,2,4,oak[0]);Rect(9,13,1,3,dusk?0xb55858:0xd25935);
                    for(int j=0;j<wear;j++)
                    {
                        int x=8-j%2-j/3;
                        Dot(x,4+2*j,rock[0]);Dot(x,5+2*j,rock[1]);
                        if(j>1)Span(11,3+j,3,0,0);
                    }
                }
            }

            void VergeSurface(int land,int[] colors,int variant)
            {
                Rect(0,0,W,H,colors[2]);
                for(int j=0;j<13;j++)
                {
                    int x=N(W),y=N(H),tone=N(3)==0?1:3;
                    Span(x,y,land==1?1+N(4):1+N(2),colors[tone]);
                    if(j%4==0)Dot(x-1,y+1,colors[1]);
                }
                if(land==1 && variant%4==2)
                {
                    int x=N(9)+2,y=N(17)+3;
                    Span(x,y,4,colors[0]);Span(x+1,y-1,2,colors[4]);Dot(x+5,y+1,colors[1]);
                }
                if(land!=1 && variant%3==1)
                {
                    int x=N(10)+2,y=N(19)+3;
                    Span(x,y,4,colors[1]);Dot(x-1,y-1,colors[3]);
                    Dot(x+1,y-2,colors[4]);Dot(x+2,y-1,colors[0]);Dot(x+3,y-2,colors[3]);
                }
            }

            void VergeGrowth(int land,int variant,int[] leaf,int[] wood,int[] stone)
            {
                Span(1,20,13,stone[0],125);Span(4,21,8,stone[0],151);
                bool dry=land==1;
                int height=8+N(6);
                // A twiggy fan against the sand. Young shoots and small
                // spreading rosettes on the other two inhabited sides.
                for(int j=-2;j<=2;j++)
                {
                    int reach=height-Math.Abs(j)*2+N(4);
                    int root=7+j,tip=root+j*2+N(3)-1;
                    for(int k=0;k<=reach;k++)
                    {
                        int x=root+(tip-root)*k/reach,y=20-k;
                        Dot(x+1,y,dry?wood[0]:leaf[0]);Dot(x,y,dry?wood[2]:leaf[1]);
                        if(k<3 || k%3!=1)continue;
                        int dx=(k+j)%2==0?1:-1;
                        if(dry)
                        {
                            Dot(x+dx,y-1,wood[1]);Dot(x+2*dx,y-2,wood[3]);
                            if(k>7)Dot(x+2*dx,y-3,wood[4]);
                        }
                        else
                        {
                            int width=land==0?4:3;
                            int a=dx>0?x:x-width;
                            Span(a,y,width,leaf[0]);Span(a,y-1,width,leaf[2]);
                            Span(a+1,y-2,width-2,leaf[3]);Dot(x+dx,y-1,leaf[4]);
                        }
                    }
                    if(!dry && (land==2 || variant%3==0) && (j+variant)%2==0)
                    {
                        int y=20-reach;
                        Span(tip-1,y,3,dusk?0xb87194:0xe67873);
                        Dot(tip,y+1,wood[1]);Dot(tip,y-1,dusk?0xf2b781:0xffdda4);
                    }
                }
                Span(4,20,7,dry?wood[1]:leaf[0]);
            }
        }
    }
}
