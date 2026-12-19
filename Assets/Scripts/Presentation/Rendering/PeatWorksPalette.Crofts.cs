namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int CroftTread=BellEnd,CroftSoil=CroftTread+32,CroftTree=CroftSoil+24,
            CroftBrush=CroftTree+5,CutHedge=CroftBrush+4,CroftEnd=CutHedge+160;

        private sealed partial class Painter
        {
            void DrawCrofts()
            {
                for(int i=0;i<32;i++)
                {
                    Start(CroftTread+i,2817+i);
                    Grassland(i%12);
                    CroftWear(i&15,i>=16);
                }
                for(int i=0;i<24;i++)
                {
                    Start(CroftSoil+i,2850+i);
                    Grassland(i%12);
                    Stalks(i/8);
                }
                for(int i=0;i<9;i++)
                {
                    Start(CroftTree+i,2880+i);
                    Thorn(i);
                }
                // Use the same underlying wood and leaves for all five cuts.
                // The mask comes from the native visible-neighbor selector.
                for(int i=0;i<160;i++)
                {
                    bool tall=i>=80;
                    int mask=i&15,stage=1+(i/16)%5;
                    Start(CutHedge+i,(tall?2012:1311)+mask);
                    if(tall)WovenThorn(mask,0);else FieldShelter(mask,false);
                    SplitThorn(mask,tall,stage);
                }
            }

            void SplitThorn(int mask,bool tall,int stage)
            {
                int bark=dusk?0x5b4240:0x784631,heart=dusk?0xce9059:0xf4b865;
                int split=dusk?0xffd391:0xffedaa,shadow=dusk?0x091c23:0x2e261a;
                int width=stage==2?4:1+stage,top=(mask&1)==0?0:3;
                // Bite down through the crown. Only the interior can fall
                // away. Never remove a disclosed join on the four edges.
                for(int x=8-width;x<=8+width;x++)
                {
                    int d=System.Math.Abs(x-8);
                    int depth=7+stage*2-d+(x%3==0?1:0);
                    for(int y=top;y<depth;y++)Dot(x,y,0,0);
                    Dot(x,depth,shadow);
                    if(stage<=2)Dot(x,depth-1,bark);
                }
                void Stub(int x,int y,int lean,int length)
                {
                    for(int n=0;n<length;n++)
                    {
                        int u=x+lean*n/2;
                        Span(u-1,y-n,3,shadow);
                        Dot(u,y-n,bark);
                        if(n>1)Dot(u-1,y-n,heart);
                    }
                    int end=x+lean*(length-1)/2;
                    Span(end-1,y-length,3,shadow);Span(end-1,y-length,2,split);
                    Dot(end,y-length+1,heart);
                }
                // Exposed sapwood at the edge of the first nick.
                if(stage<=2)
                {
                    if(stage==1)Stub(7,11,1,5);
                    else
                    {
                        // A fork tears sideways. Expose a longer strip of
                        // sapwood on one side and drop leaves on the other.
                        Stub(6,12,-1,7);Stub(10,12,1,4);
                        Span(10,18,4,shadow);Span(11,17,3,g[3]);Dot(10,16,g[4]);
                    }
                    return;
                }
                // Torn canes still form a barrier. Retain the tall uprights
                // even on the last hit point so cover remains recognizable.
                int bed=tall?16:14;
                for(int x=2;x<=13;x++)
                {
                    int y=bed-(x-2)/3;
                    Span(x,y+1,1,shadow);Dot(x,y,bark);
                    if(x%3!=0)Dot(x,y-1,heart);
                }
                Stub(5,bed,-1,tall?12:8);
                Stub(11,bed-1,1,stage==5?3:tall?10:6);
                if(stage<5)Stub(8,bed,1,stage==3?8:4);
                if(stage==3)
                {
                    // The far bough still carries a single tuft. Anchor it
                    // inside the tile so a free end cannot imply a join.
                    int y=tall?6:8;
                    for(int j=-3;j<=3;j++)
                    {
                        int w=3-System.Math.Abs(j)/2;
                        Span(11-w,y+j,2*w+1,shadow);
                        Span(12-w,y+j-1,2*w-1,j<0?g[3]:g[2]);
                    }
                    Span(10,y-4,3,g[4]);Span(12,y-2,2,g[4]);
                    Dot(9,y,g[3]);Dot(12,y+2,g[3]);
                }
                if(stage>=4)
                {
                    // Loose chips at the player's feet, clear of the join.
                    Span(2,20,3,bark);Span(3,19,2,heart);
                    Dot(11,21,split);Dot(12,20,heart);
                }
                if(stage==5)
                {
                    // One splintered post and a fallen length across the gap.
                    for(int i=0;i<8;i++)
                    {
                        int y=bed-7+i;
                        Span(4+i,y,2,shadow);Dot(5+i,y-1,heart);
                    }
                    Span(6,19,4,shadow);Span(7,18,3,heart);
                    Dot(10,17,split);
                }
            }

            // A soft edge of trampled grass flanks two shallow wheel cuts.
            // At junctions the wheels cross a worn patch of ochre soil.
            void CroftWear(int mask,bool broken)
            {
                int edge=dusk?0x375241:0x767b40,clay=dusk?0x665b45:0xa28043;
                int pale=dusk?0x8a8059:0xc6a562,rut=dusk?0x504839:0x88693a;
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    int u=x-8,v=y-12,r=u*u+v*v;
                    if((mask&(u<0?8:2))!=0)r=System.Math.Min(r,v*v);
                    if((mask&(v<0?1:4))!=0)r=System.Math.Min(r,u*u);
                    int noise=N(23);
                    if(r>noise*3+2)continue;
                    int color=r>21?edge:r>=6&&r<16&&noise>10?rut:clay;
                    if(broken&&noise<11)color=edge;
                    Span(x,y,1+N(3),noise==21&&r<=12?pale:color);
                }
                for(int i=0;i<(broken?9:4);i++)
                {
                    int x=N(16),y=N(24);
                    Span(x-2,y,4,g[2]);Span(x-1,y-1,2,g[3]);
                    Dot(x+1,y-2,g[3]);Dot(x,y-1,pale);
                }
            }

            void Stalks(int stage)
            {
                int dirt=dusk?0x4d4539:0x795737,lip=dusk?0x85744c:0xb2904e;
                int amber=dusk?0x9f9666:0xdbc16a,dry=dusk?0x696548:0x908142;
                int green=dusk?0x2a543e:0x708236,baseLeaf=dusk?0x122e2e:0x354e26;
                if(stage==0)
                {
                    for(int y=0;y<H;y++)
                    {
                        int x=3+N(3);
                        if(N(9)==0)continue;
                        Span(x-2,y,8+N(4),dry);
                        Span(x+1,y,3+N(3),dirt);
                        Span(x,y,1+N(2),N(4)==0?amber:lip);
                        if(N(3)==0)Span(x+7,y,1+N(3),lip);
                    }
                }
                // Paired cut stalks become a ragged drift, then disappear
                // beneath broad low leaves around the bases of real trees.
                for(int n=0;n<(stage==0?5:stage==1?6:13);n++)
                {
                    int x=stage==0?2+(n%2)*9+N(3):N(16),y=2+N(22),h=2+N(4);
                    int side=N(2)==0?1:-1;
                    Span(x-2,y,4,stage==2?baseLeaf:dry);
                    for(int j=1;j<=h;j++)
                    {
                        int at=x+side*j/3;
                        Span(at-1,y-j,2,stage==2?baseLeaf:dirt);
                        Dot(at,y-j,stage==2?green:j==h?amber:lip);
                    }
                    if(stage==2)Span(x+side-1,y-h,3,N(4)==0?lip:g[3]);
                    else Dot(x-side,y-2,amber);
                }
            }

            // Forked hawthorns with a split trunk and small corymbs of haws.
            // Shrubs spread at ankle height. All crowns stay on their tile.
            void Thorn(int variant)
            {
                bool bush=variant>=5;
                int ink=dusk?0x081e25:0x233321,deep=dusk?0x10373a:0x344e29;
                int mid=dusk?0x29513e:0x657928,top=dusk?0x65724b:0xb2a233;
                int sun=dusk?0xbe9055:0xe7c558,berry=dusk?0xce6251:0xff622f;
                int lean=variant%2==0?1:-1,root=8-lean;
                Span(1,22,14,ink,115);Span(3,21,10,ink,170);
                if(!bush)
                {
                    for(int i=0;i<13;i++)
                    {
                        int x=root+lean*(i/4);
                        Span(x-2,21-i,4,ink);Span(x-1,21-i,2,wood[2]);
                        if(i%4!=1)Dot(x-1,21-i,wood[4]);
                        if(i>4)
                        {
                            int arm=root-lean*(i-5);
                            Span(arm-1,21-i,3,ink);Dot(arm,20-i,wood[3]);
                        }
                    }
                    Span(root-4,21,7,ink);Span(root,20,5,wood[2]);
                }
                void Spray(int x,int y,int radius)
                {
                    for(int j=radius;j>=-radius;j--)
                    {
                        int w=radius-(j*j)/(radius+1)+N(2);
                        Span(x-w,y+j,2*w+1,ink);
                        Span(x-w+1,y+j-1,2*w-1,j>0?deep:mid);
                        if(j<0)Span(x-w+1,y+j-1,1+N(w),top);
                    }
                    for(int i=0;i<8;i++)
                    {
                        int a=x+N(2*radius)-radius,b=y+N(2*radius)-radius;
                        Span(a,b,2,b<y?top:deep);
                        if(i%3==1)Dot(a-1,b-1,b<y?sun:mid);
                    }
                    if(variant==3||N(3)==0)return;
                    Span(x-2,y+2,4,ink);Span(x-2,y+1,2,berry);
                    Dot(x+1,y+2,berry);Dot(x-2,y,sun);
                }
                int baseY=bush?17:10,lift=variant%3;
                Spray(4,baseY+lift,bush?3:4);
                Spray(11,baseY+2-lift,4);
                Spray(8+lean*lift,baseY-(bush?3:4),variant==3?5:4);
            }
        }
    }
}
