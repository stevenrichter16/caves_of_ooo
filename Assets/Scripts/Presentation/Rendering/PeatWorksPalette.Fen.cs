using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int VoiceFrames=8;
        private const int Inlet=FormationEnd;
        internal const int Voice=Inlet+4*16, FenVent=Voice+2*VoiceFrames, Outcrop=FenVent+2,
            Braid=Outcrop+1, CutShelf=Braid+4*16, StrandEnd=CutShelf+16;

        // The low four bits always describe the catalog's visible banks.
        internal static int FenWater(int dryEdges,int x,int y)
            => Inlet+16*(PeatWorksRelief.Pattern(x,y)&3)+dryEdges;

        private sealed partial class Painter
        {
            private void DrawStrand()
            {
                for(int mask=0;mask<16;mask++)
                {
                    for(int v=0;v<4;v++)
                    {
                        Start(Inlet+16*v+mask,319+v);
                        Shallows(mask,v);
                        Start(Braid+16*v+mask,376+v);
                        Brackets(mask,v,false);
                    }
                    Start(CutShelf+mask,388);
                    Brackets(mask,1,true);
                }
                for(int wet=0;wet<2;wet++)
                {
                    for(int pose=0;pose<VoiceFrames;pose++)
                    {
                        Start(Voice+VoiceFrames*wet+pose,396);
                        ListeningFan(pose,wet==1);
                    }
                    Start(FenVent+wet,407+wet);
                    MineralLip(wet);
                }
                Start(Outcrop,418);
                ChoirOre();
            }

            // One line of moss above a thin, translucent-looking green shelf.
            // Four equal margins, never an exposed cliff face on the north.
            private void Shallows(int mask,int v)
            {
                int deep=dusk?0x0b3340:0x0b403e, mid=dusk?0x0e4452:0x12524a;
                int pale=dusk?0x195660:0x236553, silk=dusk?0x387479:0x417d68;
                int mud=dusk?0x1a3138:0x1a392f, root=dusk?0x324838:0x43522d;
                int fleck=dusk?0x819157:0x9dad53;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int d=32;
                    if((mask&1)!=0)d=y;
                    if((mask&2)!=0)d=Mathf.Min(d,W-1-x);
                    if((mask&4)!=0)d=Mathf.Min(d,H-1-y);
                    if((mask&8)!=0)d=Mathf.Min(d,x);
                    int phase=(x*2+y+v*5)%9;
                    int c=d==0?mud:d==1?pale:d==2 && phase<4?pale:
                        d<4 || (d==4 && phase<5) ? mid:deep;
                    if(d==0 && phase<3)c=root;
                    if(d==1 && phase==6)c=silk;
                    Dot(x,y,c);
                }
                // Short ripples interrupt the broad color field without a grid.
                for(int j=0;j<=v;j++)
                {
                    int x=4+N(6),y=5+N(13);
                    Span(x,y,2+N(4),mid);
                    if(j==2)Span(x+2,y,2,pale);
                }
                for(int side=0;side<4;side++)
                {
                    if((mask&(1<<side))==0)continue;
                    bool along=(side&1)==0;
                    int length=along?W:H;
                    void Edge(int u,int d,int color)
                    {
                        int x=along?u:side==1?W-1-d:d;
                        int y=along?(side==0?d:H-1-d):u;
                        Dot(x,y,color);
                    }
                    int p=4+N(length-9);
                    for(int i=p-2;i<=p+3;i++) Edge(i,0,i==p?fleck:root);
                    Edge(p,1,mud); Edge(p-1,1,root);
                    if((v+side)%3==0)
                    {
                        // A little mat of duckweed. No separate forage icon.
                        Edge(p+1,1,root); Edge(p,2,root); Edge(p+2,3,root);
                        Edge(p-2,2,fleck); Edge(p+1,2,fleck); Edge(p+3,4,silk);
                        Edge(p+1,3,mud); Edge(p+2,2,fleck);
                        Edge(p-2,4,root); Edge(p-3,4,fleck);
                        if(v!=0) { Edge(p,5,root); Edge(p-1,5,fleck); }
                    }
                    else if(!along)
                    {
                        Edge(p-1,2,silk); Edge(p-1,3,silk); Edge(p+2,2,silk);
                    }
                    else
                    {
                        Edge(p+2,2,silk); Edge(p+3,2,silk);
                    }
                }

                // The grass-tip mask is unused on water cells. Store depth
                // there, using the actual dry joins. Exclude the rim and the
                // whole of each floating mat from the reflected canopy.
                if (dusk) return;
                for (int y = 0; y < H; ++y)
                for (int x = 0; x < W; ++x)
                {
                    int index = (frame / Columns * H + H - 1 - y) * Width + frame % Columns * W + x;
                    var pixel = pixels[index];
                    int color = pixel.r << 16 | pixel.g << 8 | pixel.b;
                    if (color != deep && color != mid && color != pale && color != silk) continue;
                    int d = 12;
                    if ((mask & 1) != 0) d = Mathf.Min(d, y);
                    if ((mask & 2) != 0) d = Mathf.Min(d, W-1-x);
                    if ((mask & 4) != 0) d = Mathf.Min(d, H-1-y);
                    if ((mask & 8) != 0) d = Mathf.Min(d, x);
                    heights[index] = (byte)Mathf.Min(255, d * 36);
                }
            }

            // The exposed gill of each shelf runs into the same mycelial
            // cord. The band is continuous at the cell boundary even when
            // one piece has lost its large cap.
            private void Brackets(int mask,int v,bool split)
            {
                int rim=dusk?0x1a1424:0x221725, shadow=dusk?0x392439:0x502b3b;
                int plum=dusk?0x613963:0x814569, rose=dusk?0x945677:0xbe6983;
                int lip=dusk?0xba8056:0xda954c, light=dusk?0xe3bc82:0xffdc93;
                int fiber=dusk?0x744044:0x934f36;
                bool top=(mask&1)!=0, right=(mask&2)!=0, bottom=(mask&4)!=0, left=(mask&8)!=0;
                if(!bottom)Shadow();
                void Bundle(int x,int y,int dx,int dy,int bend)
                {
                    for(int i=-4;i<=4;i++)
                    {
                        int t=i+bend;
                        int c=i==-4 || i==4?rim:i==-3 || i==3?shadow:i==-2?lip:i==1?fiber:plum;
                        Dot(x+dx*t,y+dy*t,c);
                    }
                }
                bool low=v==1 && !split && (right || left || top && bottom);
                for(int y=top?0:low?10:6;y<=(bottom?23:low?17:20);y++)
                {
                    int drift=y<3||y>20?0:(y+v*3)/7%3-1;
                    Bundle(8,y,1,0,drift);
                }
                if(left || right)
                    for(int x=left?0:8;x<=(right?15:8);x++)
                        Bundle(x,13,0,1,x<2 || x>13?0:(x+v)/5%3-1);
                void Lip(int cx,int y,int width,int h,int bias)
                {
                    int foot=cx-bias;
                    for(int i=-width;i<=width;i++)
                    {
                        int x=cx+i;
                        if(x<1||x>14)continue;
                        int d=Mathf.Abs(i);
                        int crown=y-1-(width*width-i*i)*h/(width*width);
                        int edge=y+(i*bias)/width-(d>=width-1?1:0);
                        Stroke(x,edge,foot,y+4,rim);
                        if(d<width)
                            Stroke(x,edge,foot,y+3,((x+y)&1)==0?lip:shadow);
                        Stroke(x,crown,x,edge,rim);
                        if(d==width)continue;
                        Stroke(x,crown+1,x,edge-1,plum);
                        Dot(x,crown+1,i<0?rose:plum);
                        if(d>width-3)Dot(x,edge-1,shadow);
                        Dot(x,edge,i<0?light:lip);
                    }
                    Dot(cx-1,y-2,rose);
                }
                if(split)
                {
                    Lip(8,6,5,3,1);
                    Lip(11,18,3,2,-1);
                    // Exposed pale core and a jagged dark cleft spanning the stem.
                    Stroke(3,10,9,14,rim,3);
                    Stroke(4,9,8,12,light,2);
                    Stroke(9,12,12,9,lip);
                    Stroke(4,14,7,16,lip);
                    Stroke(7,16,10,13,light);
                    Dot(4,18,light);Dot(6,19,lip);
                }
                else
                {
                    int hand=(v&1)==0?-1:1;
                    if (v==3)
                    {
                        // Overlapping lobes above a single fluted throat.
                        // Keep all four edges available for the living cord.
                        Lip(6,6,5,4,-1);
                        Lip(11,7,4,4,1);
                        Lip(8,12,7,7,0);
                        Span(5,6,6,rose);
                        Span(5,7,4,dusk?0xc5809b:0xde95a0);
                        Span(4,8,8,plum);
                        Span(6,9,7,shadow);
                        Span(3,10,11,rose);
                        Span(2,11,12,lip);
                        Span(3,12,10,light);
                        for(int x=3;x<14;x+=2)
                            Stroke(x,13,8,19,x<8 ? light : lip);
                        Lip(left ? 4 : 12,17,4,2,left ? -1 : 1);
                    }
                    else if (low)
                    {
                        // An older cord covered in buds instead of another
                        // full-height canopy. Sink its base into the ground.
                        if (top && bottom)
                        {
                            Lip(5,5,4,2,-1);
                            Lip(9,11,6,4,1);
                            Lip(5,17,5,3,-1);
                            Span(5,12,6,fiber);
                        }
                        else if (top || bottom)
                        {
                            int side=left ? -1 : 1;
                            Lip(8-side,9,5,3,-side);
                            Lip(8+3*side,13,5,3,side);
                            Lip(8-side,17,4,3,-side);
                        }
                        else
                        {
                            int side=left && !right ? -1 : 1;
                            Lip(8-3*side,11,4,2,-side);
                            Lip(8+2*side,13,5,4,side);
                            Lip(8-2*side,16,5,2,-side);
                            Span(4,16,7,fiber);
                            Stroke(8,17,4,19,shadow,2);
                            Stroke(8,17,4,19,fiber);
                            Stroke(9,17,12,19,shadow);
                            Dot(10,14,lip);
                        }
                    }
                    else if(mask is 1 or 2 or 4 or 8)
                    {
                        // Single-ended stems taper towards the flankable gap.
                        Lip(8,9+(v%3),4,3,hand);
                        Lip(8-hand,15,5,3,-hand);
                    }
                    else if (v==2)
                    {
                        // One broad fan and the little fist still unfolding
                        // under its right lip. Ochre gills converge at the root.
                        Lip(7,9,7,6,-1);
                        for(int x=2;x<=12;x+=2)
                            Stroke(x,10,8,16,x<7?lip:fiber);
                        Span(3,9,7,light);
                        Lip(11,15,4,3,1);
                        Lip(5,17,4,2,-1);
                    }
                    else
                    {
                        Lip(8-hand,6+(v%3),v==0?6:5,4,-hand);
                        if(v!=3)Lip(8+3*hand,10+(v%2),5,3,hand);
                        Lip(8-hand,15+(v/2),v==2?5:7,4,-hand);
                        if(v==0||v==3)Lip(8+3*hand,18,4,2,hand);
                    }
                }
                if(!bottom)
                {
                    Span(6,20,4,fiber);Span(7,20,2,lip);
                    Span(5,21,7,shadow);Dot(4,20,g[2]);Dot(11,21,g[3]);
                }
            }

            // A tendril holds up a folded, speaking fan. The throat expands,
            // the tip arcs, and the feeler follows a little later. Water
            // hides the tips of the roots but leaves the same body above it.
            private void ListeningFan(int pose,bool wet)
            {
                int ink=dusk?0x111628:0x161c25, dark=dusk?0x22334a:0x24333b;
                int moss=dusk?0x30605d:0x31715f, green=dusk?0x53987c:0x5ca571;
                int mint=dusk?0x92d4a3:0xb3df93, bone=dusk?0xffd996:0xffe79e;
                int violet=dusk?0x693e64:0x833e5e, coral=dusk?0xd47870:0xe38358;
                int tilt=pose is 1 or 2 or 3 ? 1 : pose is 5 or 6 or 7 ? -1 : 0;
                int rise=pose is 2 or 3 or 4 ? 1 : 0;
                int breath=pose<4?pose:7-pose;
                int nose=7+tilt, lip=9-rise;
                if(!wet) Shadow();
                // Crooked stem with an S bend under the moving bell.
                for(int y=lip;y<21;y++)
                {
                    int x=y<13?nose+(y-lip)/2:y<17?10-(y-13):7-(y-17)/2;
                    Span(x-3,y,7,ink);
                    Span(x-2,y,5,dark);Span(x-2,y,3,moss);
                    Dot(x-2,y,green);
                    if((y+pose)%8<2)Dot(x,y,mint);
                }
                // One raised coil on the right, a shorter one at the base.
                int tip=pose is 3 or 4 or 5?11:12;
                for(int pass=0;pass<2;pass++)
                {
                    int c=pass==0?ink:green, w=pass==0?3:1;
                    Stroke(6+pass,19,12+pass,16,c,w);
                    Stroke(12+pass,16,12+pass,tip,c,w);
                    Stroke(12+pass,tip,10+pass,tip+1,c,w);
                    Stroke(5+pass,18,1+pass,16,c,w);
                    Stroke(1+pass,16,1+pass,14,c,w);
                    Stroke(1+pass,14,2+pass,13,c,w);
                }
                Dot(13,tip,mint);Dot(2,14,mint);
                // A side-opening trumpet. A sloping rim and one bright
                // filament distinguish the fan from a face at play scale.
                for(int i=-5;i<=5;i++)
                {
                    int x=nose+i, a=Mathf.Abs(i);
                    int rim=lip-1-i/3-a*a/10;
                    int crown=lip-6+(a*a)/8-i/3;
                    int end=lip+3-a*3/5+(i<0?1:0);
                    Stroke(x,crown,x,end,ink);
                    if(a==5)continue;
                    Stroke(x,crown+1,x,rim-1,moss);
                    Dot(x,crown+1,i<=1?mint:green);
                    if(a<=2)Dot(x,crown+2,green);
                    Stroke(x,rim,x,end-1,(i&1)==0?violet:coral);
                    Dot(x,rim,i<0?green:mint);
                    if(i>0 && i<=breath+1)Dot(x,rim+1,bone);
                }
                Stroke(nose-4,lip-3,nose-6,lip-6,green);
                Dot(nose-6,lip-7,bone);
                Stroke(nose+3,lip-4,nose+5,lip-7,mint);
                Span(nose+5,lip-7,2,bone);
                Dot(nose+2,lip-7,coral);
                Span(3,19,9,ink);Span(4,19,6,moss);Span(5,19,3,green);
                if(wet)
                {
                    Span(2,20,12,dark);Span(4,21,7,water[4]);
                    Span(1+(pose%3),20,3,water[5]);Span(10,20,3,water[5]);
                    Span(4+breath,21,3,water[6]);
                }
                else
                {
                    Stroke(5,19,2,21,ink,3);Stroke(5,19,2,21,green);
                    Stroke(9,19,11,21,ink,3);Stroke(9,19,11,21,moss);
                    Span(5,20,5,dark);Span(6,20,2,green);
                }
            }

            // Mineral crust around an open fissure. Steam, if actually
            // emitted, remains under the normal tile-state renderer.
            private void MineralLip(int v)
            {
                int clay=dusk?0x715045:0x8b5439, chalk=dusk?0xb5b89a:0xe3cd90;
                int calcite=dusk?0x677e80:0x879788, mouth=dusk?0x171326:0x251720;
                int rust=dusk?0xad7040:0xd97938;
                Shadow();
                for(int i=-7;i<=7;i++)
                {
                    int x=8+i, a=Mathf.Abs(i);
                    int y=13+i*(v==0?1:-1)/3+(i>=1?1:0);
                    int r=3-a*a/16;
                    Stroke(x,y-r-2,x,y+r+3,Ink);
                    if(a==7)continue;
                    Stroke(x,y-r-1,x,y+r+1,clay);
                    Stroke(x,y-r,x,y+r,calcite);
                    if(a<5 && r>1)
                    {
                        Stroke(x,y-r+1,x,y+r-2,mouth);
                        Dot(x,y+r-1,rust);
                    }
                    if(a<=4) Dot(x,y-r,chalk);
                    if(a<4)Dot(x,y+r,chalk);
                }
                int side=v==0?3:10;
                Span(side-1,8,5,mouth);Span(side,7,4,calcite);
                Span(side+1,6,2,chalk); Span(side,8,3,clay);
                Span(4,17,4,clay); Span(5,16,2,chalk);
                Span(8,18,5,mouth); Span(9,17,3,calcite);
                Span(9,16,2,chalk); Dot(12,18,clay);
                Dot(1,17,calcite);Span(10,20,3,clay);Dot(11,20,chalk);
                Dot(3,19,stone[4]);Dot(13,8,clay);
            }

            private void ChoirOre()
            {
                int rim=dusk?0x121626:0x1c1928, face=dusk?0x39354d:0x514258;
                int cut=dusk?0x6c7691:0x888597, silver=dusk?0xc6d6c7:0xd8e2d2;
                int rust=dusk?0xa25842:0xb95a32, bloom=dusk?0x784c71:0x8f5370;
                Shadow();
                void Plate(int x,int y,int size,int lean)
                {
                    for(int j=0;j<size;j++)
                    {
                        int left=x+lean*(size-j)/5;
                        int w=j==0?1:j<=2?2:3;
                        Span(left-w,y+j,2*w+1,rim);
                        if(j==size-1)continue;
                        Span(left-w+1,y+j,2*w-1,face);
                        Dot(left-w+1,y+j,j<4?silver:cut);
                        if(j>1)Dot(left+1,y+j,j<6?cut:rim);
                        if(j==4 || j==5)Span(left-1,y+j,2,rust);
                    }
                }
                Plate(6,4,16,1);Plate(10,9,12,1);Plate(4,11,10,-1);
                Stroke(3,16,7,18,bloom);Stroke(7,18,11,15,bloom);
                Dot(9,16,silver);Span(5,20,4,rust);Span(10,21,4,rim);
                Dot(6,14,silver);Dot(12,12,silver);Dot(2,20,cut);
            }
        }
    }
}
