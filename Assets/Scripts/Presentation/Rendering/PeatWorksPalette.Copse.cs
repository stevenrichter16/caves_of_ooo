using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Backwater=BankEnd, OpenWater=Backwater+4*16, Reflection=OpenWater+12;
        internal const int Sulfur=Reflection+6, Bole=Sulfur+3*16, BoleCount=12;
        internal const int Banded=Bole+BoleCount*6, Gin=Banded+1, Beam=Gin+1;
        private const int CopseEnd=Beam+1;

        private sealed partial class Painter
        {
            void DrawCopse()
            {
                for(int i=0;i<16;i++)
                {
                    for(int v=0;v<4;v++)
                    {
                        Start(Backwater+v*16+i,v+19);
                        StillWater(i,v,false);
                    }
                    for(int v=0;v<3;v++)
                    {
                        Start(Sulfur+v*16+i,v+133);
                        EtchedPool(i,v);
                    }
                }
                for(int v=0;v<12;v++)
                {
                    Start(OpenWater+v,v+7);
                    StillWater(0,v,false);
                    if (v>=6) continue;
                    Start(Reflection+v,v+7);
                    StillWater(0,v,true);
                }
                for(int i=0;i<BoleCount;i++)
                {
                    Start(PeatWorksPalette.Bole+i*6,i+11,3,2);
                    DrownedTree(i);
                }

                Field(Beam,
                    "...........#.#..",
                    ".........##c#c#.",
                    ".........#hdcb#.",
                    "........#ccbdb#.",
                    ".......#hbbbd#..",
                    ".......#bdbdd#..",
                    "......#gllgm#...",
                    "......#gswgg#...",
                    ".....#chbdss#...",
                    ".....#cbdhd#....",
                    "....#cbdbbd#....",
                    "....#chbbd#.....",
                    "...#hdcdbd#.....",
                    "...#mggsd#......",
                    "..#glwggg#......",
                    "..#cbsdss#......",
                    ".#hhbcdd#.......",
                    ".#cwhcbd#.......",
                    ".#hcbhcd#.......",
                    "..#hchd#........",
                    "...####.........");

                // High black saddle with two vermilion bands. The gin frog
                // instead carries a yellow eye stripe and a pale throat.
                Field(Banded,
                    "....###...###...",
                    "...#owr###owr#..",
                    "...#h#o#srh#o#..",
                    "..#rr#rgs#rrd#..",
                    "..#lssrrrssss#..",
                    "..#s########s#..",
                    ".#rrcwwwwwc#rr#.",
                    "#ogs#chhhcd#sro#",
                    "#rsrg#ddd##rrsr#",
                    "#sg#rs###s#l#sg#",
                    ".##shs#..#shg##.",
                    "..#oo#....#oo#..",
                    ".#hro#....#orh#.");
                Field(Gin,
                    "...###...###....",
                    "..#mhh###whh#...",
                    "..#w#hlmlw#h#...",
                    "..#h#olffh#o#...",
                    ".#omhgffgghho#..",
                    ".#gfohhlhhohg#..",
                    ".#g#########g#..",
                    ".#scwwwwwwhcs#..",
                    "#hl#hmwwmmh#lh#.",
                    "#ogs#hlmlh#sgo#.",
                    ".#ogl#sgs#lgo#..",
                    "..#hg#...#gh#...",
                    ".#hho#...#ohh#..");
            }

            // A quiet, cool horizontal weave. Long broken reflections belong
            // to a real trunk one cell north and disappear when it does.
            void StillWater(int banks,int v,bool reflect)
            {
                int deep=dusk?0x101e35:0x11343f, blue=dusk?0x142c46:0x164450;
                int mid=dusk?0x193852:0x1d5460, sheen=dusk?0x295065:0x2b686c;
                int gleam=dusk?0x528593:0x5d9791;
                Rect(0,0,16,24,blue);
                for(int k=0;k<6;k++)
                {
                    int y=N(24),x=N(20)-5;
                    Span(x,y,4+N(9),k<3?mid:deep);
                    if (k==0 || k==4) Span(x+2,y+1,4,k==0?mid:deep);
                }
                if (reflect)
                {
                    int length=10+N(10),lean=N(3)-1;
                    for(int y=0;y<length;y++)
                    {
                        int x=7+lean*y/5+N(3)-1;
                        if(y>3 && N(4)==0) { Span(x-1,y,5,sheen);continue; }
                        int w=y<5?5:y<10?3:2;
                        Span(x-w/2,y,w,y<6?(dusk?0x0a1629:0x0b2532):deep);
                        if(y<5) Dot(x-w/2,y,mid);
                    }
                    Span(1,1,5,sheen);Span(8,4,6,sheen);
                }
                if (banks!=0 || v%3==0)
                {
                    int y=5+N(15),x=2+N(7);
                    Span(x,y,3+N(4),sheen);Span(x-2,y+1,2,sheen);
                    if(v==0) Span(x+2,y,2,gleam);
                }
                // Peat overhang, dark undercut and a narrow meniscus. The
                // flat water mask is the only source of the dry shore.
                int moss=dusk?0x3c5145:0x647345, lip=dusk?0x25373b:0x3e5038;
                for(int y=0;y<24;y++)
                for(int x=0;x<16;x++)
                {
                    int d=Math.Min((banks&1)!=0?y:32,(banks&4)!=0?23-y:32);
                    d=Math.Min(d,Math.Min((banks&8)!=0?x:32,(banks&2)!=0?15-x:32));
                    if(d>6) continue;
                    bool cut=(banks&1)!=0 && y==d;
                    if (d==0) Dot(x,y,N(4)==0?moss:lip);
                    else if(d==1 || (cut && d==2)) Dot(x,y,cut?0x192a2b:deep);
                    else if(d==(cut?3:2)) Dot(x,y,N(5)==0?gleam:sheen);
                    else if(N(8)==0) Dot(x,y,mid);
                }
                if ((banks!=0 && v==2) || (banks==0 && !reflect && v==10))
                {
                    int x=(banks&8)!=0?4:(banks&2)!=0?10:6;
                    int y=(banks&1)!=0?6:(banks&4)!=0?19:8+N(8);
                    for(int i=0;i<5;i++)
                    {
                        int a=x+N(6)-2,b=y+N(6)-3;
                        Span(a,b+1,2,deep);Span(a,b,1+N(2),dusk?0x55807a:0x719359);
                    }
                }
            }

            void EtchedPool(int joins,int v)
            {
                // A pale, corroded rim and bubble rings instead of a second
                // water tint. Cut the rim only at an admitted acid neighbor.
                int darkest=dusk?0x172835:0x253024, murk=dusk?0x245247:0x36532b;
                int bath=dusk?0x39804e:0x638b21, green=dusk?0x71bb41:0xa7c43b;
                int rim=dusk?0xdaf673:0xffec64, light=0xfff8bc;
                Rect(0,0,16,24,bath);
                for(int i=0;i<9;i++)
                {
                    int x=N(18)-4,y=N(24);
                    Span(x,y,3+N(7),i%3==0?murk:green);
                    Span(x+2,y+1,2+N(3),i%3==0?murk:green);
                }
                for(int y=0;y<24;y++)
                for(int x=0;x<16;x++)
                {
                    int a=Math.Min((joins&8)==0?x:32,(joins&2)==0?15-x:32);
                    int b=Math.Min((joins&1)==0?y:32,(joins&4)==0?23-y:32);
                    int d=Math.Min(a,b);
                    if(a+b<4) continue; // expose grass at the corners of the hollow
                    if(a+b<6) d--;
                    if(d<=0) Dot(x,y,darkest);
                    else if(d==1) Dot(x,y,N(4)==0?0x8c773e:murk);
                    else if(d==2) Dot(x,y,N(4)==0?green:rim);
                    else if(d==3 || (d==4 && N(3)==0)) Dot(x,y,green);
                }
                int u=6+v*2,w=8+v*4;
                Span(u-2,w,5,murk);Span(u-1,w+1,3,murk);
                Span(u-2,w-1,5,murk);
                Span(u-1,w-2,3,rim);Span(u-1,w-1,2,bath);Dot(u-1,w-2,light);
                Dot(u-2,w-1,rim);Dot(u+2,w-1,rim);Dot(u+1,w,green);
                u=10-v*2;w=16-v*4;
                Span(u-1,w,3,murk);Span(u-1,w-1,2,rim);Dot(u-1,w-1,light);
            }

            // One 48 x 48 painting. The lower trunk and root flare never
            // leave the center square. Only fine boughs cross into open sky.
            void DrownedTree(int v)
            {
                int bark=dusk?0x493343:0x553637, core=dusk?0x6e4b4a:0x824d3b;
                int woodLight=dusk?0xbc8059:0xd28a55, bone=dusk?0xedc88c:0xffdb8b;
                int rind=dusk?0x30615c:0x59733e, tuft=dusk?0x75a373:0xa0ad52;
                int black=dusk?0x101726:0x11222a;
                // Bleached bark on the exposed spars, with deep hollows.
                if (v==2 || v==6 || v==9)
                {
                    bark=dusk?0x3d4552:0x455054; core=dusk?0x66707b:0x798174;
                    woodLight=dusk?0xb5b4a0:0xd4ce99;
                }
                int root=22+N(5);
                void Limb(int x,int y,int u,int w,int size)
                {
                    Stroke(x-1,y,u-1,w,black,size+2);
                    Stroke(x,y,u,w,size>1?bark:core,size);
                    Stroke(x,y,u,w,size>2?core:woodLight);
                    if(size>2) Stroke(x+1,y,u+1,w,core);
                }
                void Fringe(int x,int y,int n)
                {
                    for(int j=0;j<n;j++)
                    {
                        int l=1+N(3)+(j%3==0?3:0);
                        Rect(x+j,y,1,l,black);
                        Rect(x+j,y,1,l-1,rind);
                        Dot(x+j,y-1,tuft);
                    }
                }
                void Arm(int x,int y,int u,int w,int end,int top,bool drape)
                {
                    int side=end>u?1:-1;
                    Limb(x,y,u,w,2);
                    Limb(u,w,end,top,1);
                    Limb(u,w,u+side,w-5,1);
                    Dot(u+side,w-5,bone);
                    if(drape) Fringe(u+(side>0?-4:1),w+1,4);
                }

                Span(root-5,44,11,black,150);Span(17,45,14,black,95);
                int bend=root-2+N(5);
                int height=v==0?30:v==7?26:18+N(6);
                Limb(root-2,42,bend-2,31,5);
                Limb(bend-2,31,23,height,4);
                Limb(19,43,root-1,36,2);
                Limb(28,43,root+1,37,2);
                Stroke(root-2,41,bend-2,33,woodLight);
                Stroke(bend-2,32,23,height+1,woodLight);
                Span(root-4,44,5,black);Span(root+1,44,4,black);
                Span(17,44,3,dusk?0x4e7182:0x719593);Span(26,45,5,dusk?0x406987:0x4e827f);
                Dot(24,46,0x40787a);

                // Separate profiles, from low lightning scars to long
                // antler-like crowns and snapped lateral limbs.
                switch(v)
                {
                    case 0:
                        Limb(bend+1,35,29,27,1);Fringe(21,30,4);
                        break;
                    case 1:
                        Arm(24,23,15,14,7,11,true);
                        Limb(24,21,27,5,2);Limb(27,9,33,3,1);
                        break;
                    case 2:
                        Arm(24,22,34,19,39,10,true);
                        Arm(24,21,21,12,13,4,false);
                        break;
                    case 3:
                        Arm(24,21,32,13,41,13,true);
                        Limb(24,22,18,8,2);Limb(19,10,21,4,1);
                        break;
                    case 4:
                        Arm(24,23,15,20,10,15,false);
                        Arm(24,21,29,9,37,4,false);
                        Limb(24,19,23,3,1);
                        break;
                    case 5:
                        Arm(24,22,19,18,13,7,true);
                        Limb(23,22,30,17,2);
                        break;
                    case 6:
                        Limb(24,21,29,12,3);Arm(29,12,19,10,14,4,true);
                        break;
                    case 7:
                        Limb(25,31,29,22,2);Limb(29,22,34,18,1);
                        Fringe(24,24,5);
                        break;
                    case 8:
                        Arm(24,23,13,14,5,15,true);
                        Arm(25,21,33,17,36,9,false);
                        break;
                    case 9:
                        Limb(24,23,20,7,2);Arm(21,13,13,10,7,4,false);
                        break;
                    case 10:
                        Arm(24,23,36,16,39,7,true);Limb(24,22,25,13,2);
                        break;
                    default:
                        Arm(24,22,19,14,9,12,true);Limb(23,21,16,4,1);
                        Arm(24,21,35,13,38,3,true);
                        break;
                }
                if(v%3==0 || v==7)
                {
                    Span(23,height,4,woodLight);Span(23,height-1,2,bone);Dot(26,height-2,woodLight);
                }
                if(v%3==1)
                {
                    Rect(bend,30,2,4,black);Dot(bend,34,woodLight);Dot(bend+1,34,core);
                }
                else if(v%3==2)
                {
                    Span(bend-4,33,4,black);Span(bend-4,32,4,woodLight);Dot(bend-3,32,bone);
                    Span(bend-2,29,3,core);Span(bend-2,28,3,woodLight);
                }
                if(v%2==0) Fringe(bend-2,36,3);
            }
        }
    }
}
