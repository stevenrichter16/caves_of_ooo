namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Reach=CroftEnd, CurrentStride=16*4, RushBed=Reach+3*CurrentStride,
            RushStride=10, Shingle=RushBed+3*RushStride, DrawStone=Shingle+32, WetMagpie=DrawStone+3, RiverEnd=WetMagpie+3;

        private sealed partial class Painter
        {
            void DrawRiverMeadow()
            {
                for(int t=0;t<3;t++)
                {
                    for(int i=0;i<CurrentStride;i++)
                    {
                        Start(Reach+CurrentStride*t+i,3100+i);
                        RiverCurrent(i&15,i/16,t);
                    }
                    for(int i=0;i<RushStride;i++)
                    {
                        Start(RushBed+RushStride*t+i,3170+i);
                        ReedHead(i,t);
                    }
                }
                for(int i=0;i<32;i++)
                {
                    Start(Shingle+i,3200+i);
                    Grassland(i%12);
                    Towpath(i&15);
                }
                for(int i=0;i<3;i++)
                {
                    Start(WetMagpie+i,3300);
                    TuckedWing(i);
                    Start(DrawStone+i,3260);
                    Grassland(2);
                    DrawBasin(i==0);
                    if(i==2)
                    {
                        // A damp ring outside the dry, cracked bottom.
                        int wet=dusk?0x235861:0x328683;
                        Span(0,16,2,wet);Span(2,18,3,wet);Span(6,19,6,wet);
                        Span(11,18,3,wet);Span(14,16,2,wet);
                        Dot(3,18,0x7cb9b0);Dot(10,19,0x7cb9b0);
                    }
                }
            }

            void TuckedWing(int pose)
            {
                int ink=0x10172c,blue=dusk?0x304460:0x344c77;
                int crest=dusk?0x628ba9:0x81b7d0,feather=dusk?0xb2c4d5:0xe3f4fd;
                int glint=0xfaffff,tip=pose==1?1:0;
                Span(2,21,12,ink,98);
                for(int x=7;x<12;x+=4)
                {
                    for(int y=17;y<=20;y++)Dot(x,y,ink);
                    Span(x,21,3,ink);
                }
                // Long paired tail and folded primaries.
                for(int k=0;k<6;k++)
                {
                    Span(k,18-k/2-tip,4,ink);
                    Span(k,17-k/2-tip,3,blue);
                    Dot(k,16-k/2-tip,crest);
                }
                for(int y=10;y<19;y++)
                {
                    int d=System.Math.Abs(y-14)/2;
                    Span(4+d,y,10-d*2,ink);
                    Span(6+d,y,7-2*d,y<13?blue:feather);
                }
                Span(4,14-tip,6,blue);Span(3,15-tip,6,ink);
                Span(5,13-tip,4,crest);Span(7,12-tip,3,feather);
                int top=pose==2?7:6;
                Span(9,top,4,ink);
                for(int y=top+1;y<top+6;y++)Span(8,y,6,ink);
                Span(9,top+1,3,blue);Span(12,top+3,4,ink);
                Span(14,top+2,2,crest);
                // Close the visible eye with the head dip. Both move one pixel.
                Dot(12,top+2,pose==2 ? blue : glint);
                Dot(10,top+1,crest);Dot(9,top+4,blue);
                if(pose!=0)Dot(4,16+pose*2,glint);
            }

            // One damp seam all the way round. The shelf fades into green
            // shallows on the water side, with no raised southern face.
            void RiverCurrent(int mask,int phase,int t)
            {
                int moss=dusk?0x30473b:0x587632, silt=dusk?0x635e49:0xa5995d;
                int wet=dusk?0x38554c:0x638969, edge=dusk?0x397472:0x76bca0;
                int shelf=dusk?0x226064:0x49a18f, reed=dusk?0x194b56:0x338c83;
                int run=dusk?0x12394c:0x257b7c, deep=dusk?0x123247:0x206e74;
                int shine=dusk?0x88baba:0x9bdcbd, light=dusk?0x37727a:0x55a898;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int d=30;
                    if((mask&1)==0)d=System.Math.Min(d,y-WaveOffset(x,phase));
                    if((mask&4)==0)d=System.Math.Min(d,H-1-y-WaveOffset(x,phase));
                    if((mask&2)==0)d=System.Math.Min(d,W-1-x-WaveOffset(y,phase));
                    if((mask&8)==0)d=System.Math.Min(d,x-WaveOffset(y,phase));
                    int r=N(15);
                    int color=d<0?moss:d==0?(r<6?silt:wet):d==1?(r<4?shelf:edge)
                        :d<4?(r<3?edge:shelf):d<6?(r<6?shelf:reed)
                        :d<8?(r<3?run:reed):r==0?deep:run;
                    Dot(x,y,color);
                }
                // Glints drift across a fixed bottom. No turn or upload
                // is needed for the water or for a reed to catch the wind.
                for(int i=0;i<4;i++)
                {
                    int x=N(10)+2,y=4+N(15);
                    int width=N(4)+2;
                    Span(x,y,width,reed);
                    if((i+phase)%4==0)
                    {
                        Span(x+t-1,y-1,width+t,light);
                        if((i+phase+t)%2==0)Span(x+t,y-1,2,shine);
                    }
                }
            }

            static int WaveOffset(int u,int phase)
            {
                int p=phase*16+u;
                return p>=7&&p<=28||p>=38&&p<=43?1:0;
            }

            void ReedHead(int style,int t)
            {
                int mud=dusk?0x0a2024:0x28411e, shade=dusk?0x123232:0x365721;
                int leaf=dusk?0x396037:0x68982f, blade=dusk?0x73864c:0xaec54d;
                int shaft=dusk?0x969765:0xd9d573, husk=dusk?0x9e5938:0xb56626;
                int tip=dusk?0xf1b865:0xffdb76;
                int size=style%5, bend=t-1;
                Span(3,21,11,mud,122);Span(1,20,12,mud,134);
                for(int n=0;n<12;n++)
                {
                    int x=3+N(10),h=3+N(7),v=19+N(3),d=N(3)-1;
                    for(int j=0;j<h;j++)
                    {
                        int u=x+(j*d)/3;
                        Span(u-1,v-j,2,shade);
                        Dot(u,v-j,j>h/2?blade:leaf);
                    }
                }
                for(int i=0;i<3;i++)
                {
                    int baseX=4+i*4+N(2),height=5+N(5)+size*2,lean=N(3)-1;
                    for(int j=0;j<=height;j++)
                    {
                        int x=baseX+(lean+bend)*j/height;
                        Dot(x,19-j,j<4?leaf:shaft);
                        Dot(x-1,19-j,shade);
                        if(j!=height||(size==0||i==2&&size<3))continue;
                        for(int k=0;k<4;k++)
                        {
                            Span(x-1,19-j-k,3,mud);
                            Span(x,19-j-k,2,k<3?husk:tip);
                        }
                        Dot(x,15-j,shaft);
                    }
                }
            }

            void Towpath(int mask)
            {
                int loam=dusk?0x57523a:0x847736, straw=dusk?0x77704c:0x9b8e48;
                int stone=dusk?0xa39b79:0xd5c582, grass=dusk?0x414d30:0x758637;
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    int u=System.Math.Abs(x-8),v=System.Math.Abs(y-12);
                    int d=System.Math.Max(u,v);
                    if((mask&(y<12?1:4))!=0)d=System.Math.Min(d,u);
                    if((mask&(x<8?8:2))!=0)d=System.Math.Min(d,v);
                    int pick=N(18);
                    if(d>4||d>=3&&pick<7*(d-2)||d<3&&pick==0)continue;
                    Dot(x,y,d>=4?grass:pick<6?loam:pick==7?stone:straw);
                }
                Span(5+N(5),10+N(5),2,stone);
            }

            // A ring of flat stones on the bank. An emptied basin keeps the
            // stones, with the wet glints replaced by cracked exposed silt.
            void DrawBasin(bool full)
            {
                int shade=dusk?0x13232e:0x382f27, rock=dusk?0x5a6260:0x91865f;
                int rim=dusk?0xaaa17d:0xe3d399, white=dusk?0xc3e8db:0xffffff;
                for(int y=0;y<11;y++)
                {
                    int w=y==0||y==10?3:y==1||y==9?5:7;
                    Span(8-w,9+y,2*w,shade);
                    Span(9-w,8+y,2*w-2,full?(dusk?0x267ea3:0x219ed1):rock);
                }
                for(int i=0;i<8;i++)
                {
                    int x=i switch {0=>4,1=>8,2=>12,3=>13,4=>10,5=>6,6=>2,_=>1};
                    int y=i switch {0=>8,1=>7,2=>9,3=>13,4=>16,5=>17,6=>16,_=>12};
                    Span(x-1,y+1,4,shade);Span(x-1,y,4,rock);Span(x,y-1,2,rim);
                }
                if(full)
                {
                    Span(4,12,6,white);Span(8,14,4,0x97f6ff);
                    Span(6,11,2,0xa7ecff);Dot(11,12,0xa7ecff);
                }
                else
                {
                    Span(5,13,5,shade);Span(8,12,3,shade);Span(6,14,1,shade);
                }
            }
        }
    }
}
