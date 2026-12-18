namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Bells=RoadEnd,BellStride=24,BellTrail=Bells+BellStride+16,
            BellTree=BellTrail+32,BellEnd=BellTree+1;

        private sealed partial class Painter
        {
            void DrawBells()
            {
                for(int i=0;i<BellStride;i++)for(int pose=0;pose<3;pose++)
                {
                    // The same seed keeps the roots and depth order fixed.
                    if(pose!=0&&i%3!=0)continue;
                    Start(Bells+(pose==0?i:BellStride+2*(i/3)+pose-1),2690+i);
                    BellStand(i,pose==0?0:pose==1?1:-1);
                }
                for(int i=0;i<32;i++)
                {
                    Start(BellTrail+i,2717+i);
                    Grassland(i%12);
                    MeadowTread(i&15);
                }
                Start(BellTree,2750);
                FieldTree(1);
                // A white-flowering tree marks the split above a darker stem.
                int shade=dusk?0x714363:0xab524f,bud=dusk?0xb6768d:0xffaa77;
                int edge=dusk?0xffd4a8:0xfff3c2;
                for(int i=0;i<13;i++)
                {
                    int x=2+N(12),y=4+N(8);
                    Span(x-1,y+1,3,shade);Span(x-1,y,3,bud);
                    Dot(x,y-1,edge);Dot(x-1,y,edge);
                }
                Span(1,21,2,bud);Dot(13,19,edge);Dot(10,22,bud);
            }

            // Long dark sepals, folded petals and a pale turned lip.
            // Each head hangs from a curved stem with a fixed pair of leaves.
            void BellStand(int i,int lean)
            {
                bool mauve=i>=12;
                int deep=dusk?0x082226:0x224529,leaf=dusk?0x32715b:0x9bad42;
                int tip=dusk?0x94b47c:0xe0ce62;
                int shadow=mauve?(dusk?0x4b3358:0x53274d):(dusk?0x5c3547:0x7a2449);
                int petal=mauve?(dusk?0x9c69ab:0xd164d6):(dusk?0xbb6773:0xff5478);
                int rim=mauve?(dusk?0xe7a4dd:0xffcae4):(dusk?0xeea297:0xff9e94);
                int cream=dusk?0xffe2be:0xfff1ca;
                int roots=15+N(8);
                // Each tuft has its own ground line and an irregular skirt of leaves.
                for(int j=0;j<16;j++)
                {
                    int x=N(16),y=roots+1-N(7),d=N(2)==0?1:-1;
                    Span(x-2,y+1,5,deep,92);Span(x-1,y,3,g[1],167);
                    Span(x,y-1,2,g[2]);Dot(x+d,y-2,leaf);Dot(x+2*d,y-3,g[4]);
                }
                void Stem(int x,int baseY,int h,int dir,bool white)
                {
                    int top=baseY-h;
                    for(int t=0;t<=h;t++)
                    {
                        int bend=lean*t/h+dir*t*t/(h*h);
                        int u=x+bend;
                        Dot(u,baseY-t,deep);
                        if(t%4!=0)Dot(u-1,baseY-t,leaf);
                        if(t==h/3||t==h/2)
                        {
                            int side=t==h/3?-dir:dir;
                            Span(u+side-1,baseY-t-1,3,g[2]);
                            Dot(u+2*side,baseY-t-2,leaf);Dot(u+3*side,baseY-t-3,tip);
                        }
                    }
                    int cx=x+lean+2*dir;
                    Span(cx-1,top,3,deep);Dot(cx,top-1,leaf);
                    Span(cx-2,top+1,5,shadow);Span(cx-2,top+2,5,shadow);
                    Span(cx-1,top+1,3,petal);Span(cx-1,top+2,3,white?rim:petal);
                    Span(cx-3,top+4,7,shadow);Span(cx-2,top+3,5,white?cream:rim);
                    Span(cx-2,top+4,5,white?rim:petal);
                    Dot(cx-1,top+2,cream);Dot(cx-2,top+3,cream);
                    Dot(cx+1,top+3,petal);Dot(cx,top+4,cream);
                    Dot(cx-3,top+5,rim);Dot(cx+2,top+5,rim);Dot(cx,top+6,tip);
                }
                // Use the whole height of the cell. Some sprays are upright
                // and sparse, others have a low front tier below the main head.
                if(i%4!=2)Stem(6+N(5),roots-1,roots-3-N(5),i%2==0?1:-1,true);
                if(i%4!=1)Stem(4+N(3),roots,7+N(6),-1,i%3==0);
                Stem(9+N(2),roots+1,7+N(4),1,i%4==2);
                if(i%4==3)Stem(6,22,7,-1,false);
                int chip=1+N(12);
                Dot(chip,roots+1,rim);Dot(chip+1,roots+2,petal);
            }

            // Wear on grass. Keep both ends open through a change of direction.
            void MeadowTread(int mask)
            {
                int light=dusk?0x3d6051:0x91914d;
                int straw=dusk?0x76715b:0xd0ad61;
                int baseHue=dusk?0x2b5140:0x74843f;
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    int u=x-8,v=y-12,d=u*u+v*v;
                    if((mask&(u<0?8:2))!=0)d=System.Math.Min(d,v*v);
                    if((mask&(v<0?1:4))!=0)d=System.Math.Min(d,u*u);
                    if(d>10+N(42))continue;
                    int center=N(10);
                    Dot(x,y,d<center?light:baseHue);
                    if(N(14)==0)Span(x-1,y,1+N(3),d<9?straw:g[3]);
                    if(d>13&&N(10)==0)
                    {Dot(x,y-1,g[2]);Dot(x+1,y-2,g[5]);}
                }
                int b=3+N(10),a=5+N(13);
                Dot(b,a,dusk?0xa06073:0xe79580);Dot(b+1,a-1,dusk?0xe0b197:0xf9d192);
            }
        }
    }
}
