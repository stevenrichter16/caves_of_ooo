using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // A page stores one town. Indices are local, independent of the common
        // atlas. The two lighting endpoints share layout and alpha.
        internal const int TGrass=0, TStep=32, TFlag=48, TShore=64, TStream=80,
            TRun=96, TRiverGrass=112, TWall=128, TThatch=160, THedge=192,
            TDoor=208, TGate=212, TWood=216, TRoof=232, TGoods=256;

        internal static int TownMotion(TownStyle style,int i,out float speed)
        {
            speed=2.3f;
            if(style is TownStyle.Sill or TownStyle.Posy or TownStyle.Slip && i==WaterBrazier+1)
            { speed=6;return 3; }
            if(style==TownStyle.Slip)
            {
                if(i==THob+1){speed=6;return 3;}
                if(i==EastRoad.Wick || i==EastRoad.Beacon){speed=4;return 3;}
                if(i>=EastRoad.Glint && i<EastRoad.Glint+32 && (i&3)==0){speed=2.3f;return 4;}
                return 1;
            }
            if(style==TownStyle.DrownedLedger)
            {
                if(i==THob+1 || i==Archive.Fire+1){speed=6;return 3;}
                if(i==Archive.Signal){speed=4;return 3;}
                if(i==Archive.End || i==Archive.End+4){speed=1.85f;return 4;}
                if(i<Archive.Street && (i&3)==0)return 4;
                return 1;
            }
            if(style==TownStyle.Sumphold)
            {
                if(i==THob+1){speed=6;return 3;}
                if(i==Shipyard.Watch){speed=4;return 3;}
                if(i>=Shipyard.Rush && i<Shipyard.Plank && (i-Shipyard.Rush)%4==0)return 4;
                return 1;
            }
            if(style==TownStyle.Tally)
            {
                if(i==THob+1){speed=6;return 3;}
                if(i==XPostLamp){speed=4;return 3;}
                if(i==XBlaze){speed=6;return 3;}
                if(i>=XFold && i<XSide && (i-XFold)%3==0)return 3;
                return 1;
            }
            if(style==TownStyle.Quillhold)
            {
                if(i==THob+1){speed=6;return 3;}
                if(i==QLamp){speed=4;return 3;}
                return 1;
            }
            if(style==TownStyle.Marrowstye)
            {
                if(i==THob+1){speed=6;return 3;}
                if(i==MFlame){speed=4;return 3;}
                return 1;
            }
            if(style==TownStyle.Posy)
            {
                if(i==THob+1){speed=6;return 3;}
                if(i>=PFlow && i<PSort && (i-PFlow)%4==0){speed=2.4f;return 4;}
                if(i==PWick){speed=4;return 3;}
                return 1;
            }
            if(style==TownStyle.Cinderhold)
            {
                if(i==THob+1){speed=6;return 3;}
                if(i==ISpark || i==IHood){speed=5;return 4;}
                return 1;
            }
            if(style==TownStyle.Tine)
            {
                if((i>=LCurrent && i<LCurrent+96 || i>=LWash && i<LWash+16) && i%4==0){speed=2.8f;return 4;}
                if(i==THob+1){speed=6;return 3;}
                return 1;
            }
            if(style==TownStyle.Gantry)
            {
                if(i>=GSail && i<GSail+24 && (i-GSail)%4==0){speed=3f;return 4;}
                if(i==GPole){speed=3.6f;return 4;}
                if(i==THob+1){speed=6;return 3;}
                return 1;
            }
            if(i>=TShoal && i<TShoal+108 && (i-TShoal)%4==0) { speed=4;return i==TShoal+44?1:4; }
            if(i>=TGleam && i<TGleam+24 && (i-TGleam)%4==0) { speed=2.1f;return 4; }
            if(i>=TRun && i<TRiverGrass && (i-TRun)%4==0)return 4;
            if(i>=TDraw && i<TDraw+16 && (i-TDraw)%4==0) { speed=2;return 4; }
            return 1;
        }

        internal static int TownGrain(int x,int y)
        {
            unchecked
            {
                uint n=(uint)x*0x6a5d39e9u ^ (uint)y*0x098ecbafu;
                n^=n>>16;
                n*=0x582be731u;
                return (int)((n^(n>>16))&31u);
            }
        }

        internal static int SillTurf(int x,int y)
        {
            int n=TownGrain(x,y), strip=TownGrain((x+(n&1))/5,(y+1)/4);
            int a=x-40,b=y-12;
            int d=3*a*a+6*b*b;
            if(d<27 || x>=38 && x<=40 && y>=7 && y<=9)return TStep+(n&3);
            if(d<59+n || y>=5 && y<11 && Math.Abs(x-40+(y>7?1:0))<=1)
                return TStep+4+(n&3);
            bool reach=x>=30 && x<39 && y==10 || x>40 && x<49 && (y==11||y==12) ||
                x>=36 && x<=40 && y==15 || y>13 && y<=18 && x==41 ||
                y==7 && (x==37||x==42);
            if(reach && (n&7)!=0 || d<82+n && (n&1)==0)return TStep+8+(n&7);
            if((strip&3)==0 && n<20)return TGrass+8+(n&7);
            if((strip&3)==2 && n>5)return TGrass+16+(n&7);
            if(n==4 || n==11 || n==26 || n>27 && (strip&1)==1)return TGrass+24+(strip&7);
            return TGrass+(n&7);
        }

        internal static int TownCurrent(int x,int y,int dryEdges)
        {
            if(dryEdges!=0)return TStream+dryEdges;
            // Catch broken ribbons of sky in shallow vertical runs.
            int u=(x+4+(y-20)/3+(y==21?0:1))%19;
            int n=TownGrain(x,y);
            if((u<=1 || u==2 && n<14) && y>=20)
                return TGleam+4*(2*(y%3)+(u==0?0:1));
            return n>=16?TStream:TRun+(n%4)*4;
        }

        private sealed partial class Painter
        {
            private int WarmGrass(int light)
            {
                if(dusk)return light switch
                {
                    0=>0x10212a,1=>0x162e32,2=>0x1b3739,3=>0x23433f,
                    4=>0x38504b,5=>0x576955,_=>0x92a86e
                };
                return light switch
                {
                    0=>0x25331b,1=>0x32472b,2=>0x41552d,3=>0x4c602e,
                    4=>0x60702c,5=>0x8a9033,_=>0xc2b746
                };
            }

            int DustRoad(int v)
            {
                if(dusk)return v switch
                {
                    0=>0x212331,1=>0x322f3a,2=>0x403843,3=>0x534649,
                    4=>0x605959,_=>0x856f5b
                };
                return v switch
                {
                    0=>0x473729,1=>0x604836,2=>0x765638,3=>0x856643,
                    4=>0xb28b54,_=>0xd6ac69
                };
            }

            void DrawTownGround(TownStyle style)
            {
                for(int i=0;i<32;i++)
                {
                    Start(TGrass+i,1211+i);
                    SheepMeadow(i);
                    if(i>=16) continue;
                    Start(TStep+i,1501+i);
                    SheepMeadow(i%6);
                    Stoop(i);
                    Start(TFlag+i,1215+i);
                    HearthFloor(i);
                    Start(TShore+i,7232+i);
                    SheepMeadow(i%6);
                    RiverBank(i);
                    Start(TStream+i,5123+i);
                    River(i,-1,0);
                    Start(TRun+i,8132+i/4);
                    River(0,i/4,i%4);
                    Start(TRiverGrass+i,7514+i);
                    SheepMeadow(i%6);
                    RiverBank(4);
                    int u=5+N(7), v=18+N(4);
                    for(int k=0;k<9;k++)
                    {
                        int x=u-5+N(11);
                        int h=4+N(8);
                        bladeRoot=v;
                        Stroke(x,v,x-1,v-h,WarmGrass(1));
                        Stroke(x+1,v-1,x,v-h,WarmGrass(k%2+4));
                        if(k==2 || k==6)
                        {
                            Rect(x-1,v-h-2,2,3,DustRoad(2));
                            Dot(x,v-h-2,wood[5]);
                        }
                        bladeRoot=-1;
                    }
                }
            }

            void SheepMeadow(int kind)
            {
                int value=kind<8?2:kind<16?1:kind<24?3:2;
                Rect(0,0,16,24,WarmGrass(2));
                int u=3+N(10),v=6+N(15);
                for(int n=0;n<23;n++)
                {
                    int x=u-10+N(17),y=v-12+N(25),w=2+N(8);
                    int c=WarmGrass(n%4==0 ? 1 : n%5==0 ? 3 : value);
                    Span(x,y,w,c);Span(x+2,y-1,w-2,c);
                }
                if(kind%4!=0 && kind<24)return;
                int bright=kind>=24?5:4;
                Span(u-2,v,6,WarmGrass(1));Span(u-4,v+1,5,WarmGrass(1));
                bladeRoot=v+1;
                for(int n=-2;n<=2;n+=2)
                {
                    int h=1+N(3);
                    int x=u+n;
                    Stroke(x,v,x+n/2,v-h,WarmGrass(bright));
                    Dot(x+1,v-h,WarmGrass(3));
                    if(kind>=24 && kind%3!=0)
                    {
                        Span(x-1,v-h-1,2,WarmGrass(6));
                        Dot(x,v-h-2,dusk?0x8ea684:0xffdb62);
                    }
                }
                bladeRoot=-1;
            }

            void Stoop(int i)
            {
                // Dirt gathers between broad heel-polished patches in the
                // centre. Further out it survives only as separate steps.
                if(i<4)Rect(0,0,16,24,DustRoad(2));
                int spots=i<4?6:i<8?13:3;
                for(int n=0;n<spots;n++)
                {
                    int x=N(19)-4,y=N(25)-1,w=5+N(10);
                    int c=DustRoad(i<4?3:2+N(2));
                    Span(x,y,w,c);Span(x+1,y+1,w,c);
                    Span(x-1,y+2,w-2,c);Span(x+3,y+3,w-5,c);
                }
                if(i>=10)return;
                for(int k=0;k<(i<4?2:1);k++)
                {
                    int w=6+N(6), x=N(16-w), y=2+N(6)+k*10;
                    int face=DustRoad(3);
                    Span(x+1,y-1,w-2,i==0?DustRoad(3):DustRoad(4));
                    Rect(x,y,w,3,face);
                    Span(x+1,y+3,w-2,DustRoad(1));
                    Span(x+1,y+2,w-2,face);
                    Dot(x+w-1,y+2,DustRoad(2));
                }
            }

            void HearthFloor(int i)
            {
                int dark=dusk?0x201e2b:0x4b392d;
                int low=dusk?0x302d38:0x624e37;
                int mid=dusk?0x393643:0x806547;
                int hi=dusk?0x45434e:0xa6875a;
                Rect(0,0,16,24,dark);
                for(int y=0;y<24;y+=8)
                {
                    int seam=y==8?5+(i&3):0;
                    Span(0,y,16,hi);
                    Rect(0,y+1,16,6,N(6)==0?low:mid);
                    Span(3+N(6),y+4,4+N(5),low);
                    Span(1+N(7),y+1,2,hi);
                    Rect(seam,y,1,7,dark);
                    Dot(seam+1,y,mid);
                }
            }

            private void RiverBank(int mask)
            {
                // Mirror the real water boundary. The exposed grass rim stays
                // flush. Cattails occur in separate sprays one row inland.
                for(int side=1;side<=8;side*=2)
                {
                    if((mask&side)==0)continue;
                    for(int t=0;t<(side==1||side==4?16:24);t++)
                    {
                        int h=2+N(2);
                        for(int j=0;j<=h;j++)
                        {
                            int x=side==2?15-j:side==8?j:t;
                            int y=side==1?j:side==4?23-j:t;
                            Dot(x,y,j==0?soil[1]:j==1?DustRoad(2):j==h?WarmGrass(4):WarmGrass(1));
                        }
                    }
                }
            }

            void River(int mask,int kind,int phase)
            {
                int deep=dusk?0x0b1a2c:0x082f38;
                int bed=dusk?0x102535:0x093947;
                int sky=dusk?0x113343:0x0f494f;
                int ray=dusk?0x357989:0x458885;
                Rect(0,0,16,24,bed);
                for(int n=0;n<(mask==0?6:4);n++)
                {
                    int x=N(21)-5,y=N(24);
                    int length=2+N(10);
                    Span(x,y,length,n%2==0?sky:deep);
                    if(n%3==1) Span(x-3,y+1,length-4,deep);
                }
                for(int t=0;t<24;t++)
                {
                    if((mask&2)!=0)Span(12+N(2),t,4,deep);
                    if((mask&8)!=0)Span(0,t,2+N(3),deep);
                }
                if((mask&1)!=0)
                {
                    Rect(0,0,16,6,deep);
                    Span(2,5,9,bed); Span(10,6,6,bed);
                    Span(0,8,4,sky);
                }
                if((mask&4)!=0){Span(0,23,16,deep);Span(0,22,9,sky);}
                if(mask!=0 || kind<0)return;
                int y0=kind==0?12:kind==1?7:kind==2?15:4;
                int x0=kind==1?7:2;
                Span(x0+phase,y0,6,sky);
                if(kind!=2)Span(x0+2-phase/2,y0+1,kind==1?2:3,kind==0?ray:sky);
            }
        }
    }
}
