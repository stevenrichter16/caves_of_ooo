using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Backwater=BankEnd, OpenWater=Backwater+4*16, Reflection=OpenWater+12;
        internal const int Sulfur=Reflection+6, Bole=Sulfur+3*16, BoleCount=12;
        internal const int Banded=Bole+BoleCount*6, Gin=Banded+1, Beam=Gin+1;
        internal const int LandingPost=Beam+1, FerrySlate=LandingPost+1, Oilcloth=FerrySlate+1,
            WoodFire=Oilcloth+1, WoodSteps=WoodFire+1;
        internal const int FrogRemains=WoodSteps+1, AshRing=FrogRemains+1, Mooring=AshRing+6;
        private const int CopseEnd=Mooring+6;

        private sealed partial class Painter
        {
            void DrawCopse()
            {
                DrawLanding();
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
                var deadwood=UnityEngine.Resources.Load<UnityEngine.Texture2D>("SoddenSnags").GetPixels32();
                for(int i=0;i<BoleCount;i++)
                {
                    Start(PeatWorksPalette.Bole+i*6,i+11,3,2);
                    DrownedTree(i,deadwood);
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

            void DrawLanding()
            {
                WornBank(AshRing,true);
                WornBank(Mooring,false);
                Field(FrogRemains,
                    "....##.....##...",
                    ".###gl#...#gl#..",
                    "#llgs#####gs#...",
                    ".##shcccccbg###.",
                    ".#gmwhwwwhcgglg#",
                    "#slggchhhcgs###.",
                    ".##########dr#..",
                    "..#gg#..#rrr#...",
                    "...##....#r#..r.");

                // The post bears a hooked iron and the pale, twice-knocked
                // patch described on the slate. The line hangs slack.
                Field(LandingPost,
                    "...#######......",
                    "..#chhhcbc#.....",
                    "..#hcbdbcc#.....",
                    "..#cddbbbd#.....",
                    "...#hcbbd#####..",
                    "...#cbdcd#wwwm#.",
                    "...#hbbbd##sm#..",
                    "..#chhhccbc#m#..",
                    "..#bccccbhd#m#..",
                    "...#dbdbd#.#l#..",
                    "...#chcbd#.#l#..",
                    "...#cwhbd#.#l#..",
                    "...#hchbd##ml#..",
                    "...#chbbd##ls#..",
                    "...#cbbbd#.#l#..",
                    "..#hchcccb##l#..",
                    ".#cbdccbhc##w#..",
                    ".#h#bcbbd#.#hl#.",
                    ".#c#bdbbd#.##m#.",
                    ".#h#ggbds##w#m#.",
                    ".#ccbgdgss#mwml#",
                    "..###ggsss####..",
                    "....######......");

                // Loose writing slate with its own chalk. Both texts have
                // the same cover, including after they have been read.
                Field(FerrySlate,
                    "....#########...",
                    "...#chhhcccbb#..",
                    "...#h#######b#..",
                    "...#c#sssss#b#..",
                    "...#c#wmwwl#d#..",
                    "..#h#sssss#b#...",
                    "..#c#wwmls#b#...",
                    "..#c#sssss#d#...",
                    "..#c#mwsss#d#...",
                    ".#h#sssss#b#....",
                    ".#c#######c###..",
                    ".#bcbbdcwwwwmc#.",
                    "..######ddd###..",
                    "........###.....");

                // A roll of canvas at the head, stitched warmer stripes along
                // the folded blanket and dark oilcloth showing underneath.
                Field(Oilcloth,
                    "...##########...",
                    "..#hwwwwwhhhc#..",
                    ".#chhhhhhccbhc#.",
                    ".#bcccccbbb#bc#.",
                    "..#ddddddddbd#..",
                    "..#mllllllllg#..",
                    "..#llglglllgg#..",
                    "..#llggggllgs#..",
                    "..#lggllgglgs#..",
                    ".#mlgllggglggs#.",
                    ".#llggggglggss#.",
                    ".#hccchcchccbd#.",
                    ".#bbbdbbbdbbdd#.",
                    ".#lggggggggsss#.",
                    ".#mlggglgggsgs#.",
                    "#shhhhhhhcccbb#.",
                    "#sllglgggggsss#.",
                    "#ssgggssssss#s#.",
                    ".###########.#..");

                // Only a permanently lit campfire gets this flame. Finite
                // cooking fires keep their own cold and burning states.
                Field(WoodFire,
                    "........o.......",
                    "................",
                    ".....o.....h....",
                    "........o.......",
                    ".......oo.......",
                    "....o..hoo......",
                    "....o.ohho.o....",
                    "...ooohwhooo....",
                    "..#rohwwhhoor#..",
                    ".#chhhwwwwhocb#.",
                    "#hbdbhhwhocbdcc#",
                    "#cddrorhoorbdbb#",
                    ".##chbbbdchcb##.",
                    ".#hcbd##bdchbb#.",
                    ".#bbd#llb##dbd#.",
                    "..###gss###.##..",
                    ".....###........");

                // Keep a narrow water margin. The tread faces become cooler
                // and progressively narrower in the shaft. Retain the yellow
                // down sign on the lintel used at the boatyard.
                Start(WoodSteps,0);
                Rect(2,7,12,14,Ink);
                for(int i=0;i<4;i++)
                {
                    int y=18-3*i;
                    Span(3+i,y,10-2*i,i==0 ? 0xffd189 : i==1 ? 0xc78d56 : i==2 ? 0x668581 : 0x39565d);
                    Span(3+i,y+1,10-2*i,i==0 ? 0x94502e : i==1 ? 0x6a453b : i==2 ? 0x304852 : 0x232d3c);
                    Dot(4+i,y,Ink);Dot(11-i,y,Ink);
                }
                for(int side=0;side<2;side++)
                {
                    int x=side==0 ? 1 : 13;
                    Rect(x,9,2,12,Ink);
                    Rect(x,8,2,2,0xffdb8e);
                    Rect(x,10,1,10,side==0 ? 0xc58149 : 0x875039);
                    Span(x,14,2,0xf2bf78);
                    Span(x,20,2,0x42878a);
                }
                Rect(2,3,12,5,Ink);
                Span(2,3,12,0x936043);
                for(int i=0;i<4;i++)
                {
                    Rect(4+i,3+i,1,2,0xffcd4c);
                    Rect(11-i,3+i,1,2,0xffcd4c);
                }
                Span(7,7,2,0xfff3ab);
                Span(1,21,14,0x112334,210);
            }

            // Break up the edge where the grass gives way to trodden peat.
            void WornBank(int slot,bool fire)
            {
                for(int j=0;j<6;j++)
                {
                    Start(slot+j,j+73);
                    Grass(58+j%3+j/3*South);
                }
                Start(slot,4,3,2);
                int earth=dusk ? 0x42443d : 0x866636;
                int light=dusk ? 0x68604a : 0xa7834e;
                int dark=dusk ? 0x2b3034 : 0x5c4c32;
                for(int y=8;y<34;y++)
                for(int x=1;x<46;x++)
                {
                    int dx=x-23+(y-21)/3, dy=y-20;
                    int d=dx*dx+dy*dy*3+N(94);
                    if (d>428 || (d>220 && N(225)<d-210)) continue;
                    int shade=N(12);
                    int color=shade<2 ? dark : shade<9 ? earth : light;
                    if (fire && d<162) color=shade<3 ? Ink : shade<9 ? soil[1] : stone[3];
                    Span(x,y,N(3)==0 ? 2 : 1,color);
                }
                if (fire)
                {
                    // Ash, stones around the ember bed and two charred sticks.
                    for (int j=0;j<12;j++)
                    {
                        int x=23+(int)Math.Round(Math.Cos(j*Math.PI/6)*11);
                        int y=19+(int)Math.Round(Math.Sin(j*Math.PI/6)*6);
                        Span(x-1,y+1,4,soil[1]);
                        Span(x-1,y,3,stone[2]);Span(x-1,y-1,2,stone[4+N(2)]);
                    }
                    Stroke(9,26,15,23,soil[1],2);
                    Stroke(9,25,15,22,wood[4],2);
                    Stroke(7,22,13,24,soil[2],2);
                    Dot(13,23,wood[5]);
                    return;
                }
                // Two loops of old line run into the actual mooring.
                for(int pass=0;pass<2;pass++)
                {
                    for(int j=0;j<2;j++)
                    for(int i=0;i<36;i++)
                    {
                        int x=14+(int)Math.Round(Math.Cos(i*Math.PI/18)*(6-2*j));
                        int y=24+(int)Math.Round(Math.Sin(i*Math.PI/18)*(4-2*j));
                        Span(x,y+1-pass,2,pass==0 ? soil[1] : wood[i%4==0 ? 3 : 5]);
                    }
                    Stroke(12,23-pass,20,20-pass,pass==0 ? soil[1] : wood[5],2);
                }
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
                // Grass touches the shallows directly on every bank.
                // Preserve the water mask and the open-water reflections.
                int moss=dusk?0x3c5145:0x71824b, lip=dusk?0x253f3b:0x46663c;
                int shoal=dusk?0x235059:0x337569, wash=dusk?0x234653:0x235f5d;
                for(int y=0;y<24;y++)
                for(int x=0;x<16;x++)
                {
                    int d=Math.Min((banks&1)!=0?y:32,(banks&4)!=0?23-y:32);
                    d=Math.Min(d,Math.Min((banks&8)!=0?x:32,(banks&2)!=0?15-x:32));
                    if(d>6) continue;
                    // The same damp lip on all four sides. Break the water
                    // into short shoals instead of outlining every cell.
                    int k=(x/4+y/3+v)%4;
                    if (d==0) Dot(x,y,N(4)==0?moss:lip);
                    else if(d==1) Dot(x,y,N(6)==0?gleam:shoal);
                    else if(d==2) Dot(x,y,N(5)==0?sheen:k==0?shoal:wash);
                    else if(d<=4 && k<2) Dot(x,y,N(6)==0?sheen:wash);
                    else if(N(6)==0) Dot(x,y,mid);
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
            // Tools/Sodden/spars.py paints the editable crown and buttress.
            // The water reads this same image, without a second set of poses.
            void DrownedTree(int v, UnityEngine.Color32[] deadwood)
            {
                for(int y=0;y<48;++y)
                for(int x=0;x<48;++x)
                {
                    var c=deadwood[((47-y)*BoleCount+v)*48+x];
                    if (c.a==0) continue;
                    int r=c.r,g=c.g,b=c.b;
                    if (dusk)
                    {
                        r=r*68/100;
                        g=g*79/100+6;
                        b=b*93/100+19;
                    }
                    Dot(x,y,r<<16|g<<8|b);
                }
            }
        }
    }
}
