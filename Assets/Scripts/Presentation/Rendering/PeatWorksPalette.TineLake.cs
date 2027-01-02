using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // A dry shore with a much older high-water mark. The visible
        // edge comes from the real pool. Never regenerate it from the plan.
        internal const int TineVials=TDraw;
        internal const int LSilt=0, LSurf=16, LTrack=32, LCurrent=64,
            LWall=160, LPlank=176, LReed=208, LRoom=216, LMat=232,
            LCatch=336, LPapers=347, LWeave=356, LLintel=363,
            LBush=369, LWillow=373, LHull=377, LWing=379, LDraw=383,
            LTrap=385, LCoin=388, LTablet=389, LPitch=390, LCross=422, LTie=454, LFoot=458, LKeel=466,
            LChestnut=468, LTow=484, LWash=496;

        internal static int TineSilt(int x,int y)
        {
            int n=TownGrain(x,y);
            // Long broken bars, left behind when the lake drew back.
            int bar=TownGrain((x+y/3)/4,(y+(x+7)/11)/3);
            if(bar<9 && n<14)return LSilt+8+(n&3);
            if(bar>=26 && n<17 || (bar==16 && n<6))return LSilt+12+(n&3);
            return LSilt+(n&7);
        }

        internal static int TineRoad(int x,int y,int mask)
            => mask==5 ? LTow+TownGrain(x,y)%12 : LTrack+16*(TownGrain(x,y)&1)+mask;

        internal static int TineWater(int x,int y,int mask)
        {
            int v=TownGrain(x,y);
            int reach=TownGrain((x+y/2+2)/5,y/3);
            int open=reach>=26?4+(v&3):(v+reach)&3;
            return LCurrent+4*(mask!=0?mask:16+open);
        }

        internal static int LakeRoomIndex(TineCompositionPlan.Room room) => room?.Role switch
        { "ScribeRetreat"=>0,"ShoreStore"=>1,"LakeHouse"=>2,_=>3 };

        internal static int TineRoom(int x,int y,TineCompositionPlan.Room room)
        {
            int role=LakeRoomIndex(room);
            if(role<3 && Math.Abs(room.DoorY-y)==1 && Math.Abs(room.DoorX-x)<2)
                return LMat+role*3+x-room.DoorX+1;
            return LRoom+4*role+(TownGrain(x,y)&3);
        }

        internal static int TineMemory(SeenTerrain surface,int x,int y,int mask) => surface switch
        {
            SeenTerrain.Yard=>TineSilt(x,y),
            SeenTerrain.QuayRoad=>TineRoad(x,y,mask),
            SeenTerrain.StoneFloor=>LRoom+12+(TownGrain(x,y)&3),
            SeenTerrain.Sandstone=>LWall+mask,
            SeenTerrain.Duckboard=>LPlank+mask,
            SeenTerrain.Canal=>TineWater(x,y,mask^15),_=>-1
        };

        private sealed partial class Painter
        {
            int Strand(int i)
            {
                if(dusk)return i switch
                {0=>0x101824,1=>0x192633,2=>0x222f3a,3=>0x263744,4=>0x31404b,5=>0x3e4c56,6=>0x576675,_=>0x82929e};
                return i switch
                {0=>0x282620,1=>0x373627,2=>0x474431,3=>0x524c38,4=>0x635640,5=>0x786547,6=>0x977e57,_=>0xc4ac7e};
            }

            int Fresh(int i)
            {
                if(dusk)return i switch
                {0=>0x081520,1=>0x0b212c,2=>0x0c2832,3=>0x102f3b,4=>0x173b4a,
                    5=>0x215061,6=>0x44717d,7=>0x699398,_=>0xc6d9d4};
                return i switch
                {0=>0x041c20,1=>0x052e2e,2=>0x083935,3=>0x0c433d,4=>0x185249,
                    5=>0x28675a,6=>0x498679,7=>0x86b3a0,_=>0xebebbc};
            }

            void DrawTine()
            {
                GlassRack(TineVials,31842,LeafBlue(6));
                for(int i=0;i<16;i++)
                {
                    Start(LSilt+i,4288+i); LakeEarth(i);
                    Start(LSurf+i,4388+i); LakeEarth(i&3);
                    LocalEdge(i,false);
                    for(int j=0;j<=1;j++)
                    {
                        Start(LTrack+i+16*j,4488+i+16*j); LakeEarth(i&7);
                        ShoreLane(i,j);
                        Start(LPlank+i+16*j,4508+i+16*j); Slipway(i,j,false);
                        Start(LPitch+i+16*j,4560+i+16*j); Slipway(i,j,true);
                        Start(LCross+i+16*j,4891+i+16*j); CrossPlanks(i,j);
                    }
                    Start(LChestnut+i,4911+i); CrossPlanks(i,i&1,true);
                    if(i<12){Start(LTow+i,4948+i); LakeEarth(i&7); ShoreTrace(i);}
                    Start(LWash+i,4985+i/4); PileReflection(i/4,i&3);
                    Start(LRoom+i,4588+i); StrandFlags(i/4,i%4);
                    Start(LWall+i,4622+i); ShoreBrick(i);
                    if(i<9)
                    {
                        Start(LMat+i,4688+i);
                        StrandFlags(i/3,1); ShoreMat(i/3,i%3);
                    }
                }
                for(int n=0;n<24;n++)
                for(int phase=0;phase<4;phase++)
                {
                    Start(LCurrent+4*n+phase,6180+n);
                    LakeSkin(n<=15?n:0,n,phase);
                }
                LakesideTackle();
                ShoreRooms();
            }

            void LakeEarth(int mode)
            {
                Rect(0,0,16,24,Strand(2));
                for(int i=0;i<11;i++)
                {
                    int x=N(19)-3,y=N(25),w=2+N(10);
                    int value=i%5==0?2:3;
                    Rect(x,y,w,2,Strand(value)); Span(x-2,y+2,w-1,Strand(value));
                    if(i%4==3)Span(x,y+2,w-3,Strand(4));
                }
                int u=4+N(9),v=10+N(12);
                if(mode<8)
                {
                    if(mode%4==0)
                    {
                        Span(u-1,v,4,Strand(1));Span(u-1,v-1,3,Strand(5));
                        Dot(u-3,v+1,Strand(5));Dot(u,v+1,Strand(3));
                    }
                    return;
                }
                if(mode<12)
                {
                    for(int j=0;j<3;j++)
                    {
                        int x=u+N(14)-7,y=v+N(5)-2;
                        Span(x-5,y,9,WarmGrass(1));Span(x-4,y-1,7,WarmGrass(2));
                        bladeRoot=y;
                        for(int i=0;i<5;i++)
                        {
                            int lift=1+N(6);
                            Stroke(x-2+i,y-1,x+2*i-4,y-lift,WarmGrass(3+N(2)));
                            Dot(x+2*i-4,y-lift,WarmGrass(5));
                        }
                        bladeRoot=-1;
                    }
                    return;
                }
                // Flat, low shells in a receding windrow. Never use the
                // round gold spot that belongs to the loose name-token.
                int count=4+(mode-12)*2;
                for(int j=0;j<count;j++)
                {
                    int x=N(16),y=v-x/3+N(4),w=1+N(3);
                    Span(x,y+1,w,Strand(1));Span(x,y,w,Strand(6));
                    if(w>1)Dot(x,y-1,Strand(7));
                    if(j==4)Span(x,y-1,2,Granite(6));
                }
            }

            void ShoreLane(int links,int v)
            {
                // Two passing lanes merge at a slip. A one-cell path only
                // wears through at the centre, where the loads are dragged.
                // Erode from the grass, keeping both sides of a broad
                // road connected. Never draw a row of rungs across traffic.
                for(int y=0;y<24;y++)
                for(int x=0;x<16;x++)
                {
                    int rim=20;
                    if((links&1)==0)rim=Math.Min(rim,y);
                    if((links&2)==0)rim=Math.Min(rim,(15-x)*3/2);
                    if((links&4)==0)rim=Math.Min(rim,23-y);
                    if((links&8)==0)rim=Math.Min(rim,x*3/2);
                    if(rim<1+N(3))continue;
                    int drift=N(4);
                    int value=rim<5+drift?3:rim<8+drift?4:5;
                    if((links&5)==5 && (links&10)==0 && rim>6)value=5;
                    Dot(x,y,Strand(value));
                }
                for(int j=0;j<6;j++)
                {
                    int u=N(16)-3,h=N(13)+5;
                    int tone=N(3)==0?6:4;
                    int worn=2+N(9);
                    if((links&10)==0 && (j&1)==0)continue;
                    if((links&10)==0)
                    {
                        int width=1+N(3);
                        int x=5+N(6);
                        Span(x,h,width,Strand(tone));Dot(x+1,h-1,Strand(5));
                        continue;
                    }
                    Span(u,h,worn,Strand(tone));Span(u+3,h-1,4,Strand(5));
                }
                if(v==1 && N(5)>1)
                {
                    int u=N(12)+1,h=9+N(7);
                    Span(u,h,3,Strand(7));Dot(u+3,h+1,Strand(6));
                    Dot(u-1,h+2,Strand(4));Dot(u+5,h+2,Strand(6));
                }
            }

            void ShoreTrace(int n)
            {
                // A hand-cart load gets dragged a little sideways. Return
                // to the track centre at the two joins without a hard seam.
                int bend=n%5-2;
                for(int v=0;v<24;v++)
                {
                    int u=8+bend*Math.Min(6,Math.Min(v,23-v))/6;
                    int w=3+N(3);
                    Span(u-w-1,v,w*2+2,Strand(3));
                    Span(u-w,v,w*2,Strand(4));
                    int cut=n%4==1 && v>=8 && v<16 ? 2:0;
                    Span(u-2+N(2),v,4+N(2)-cut,Strand(5));
                }
                for(int k=0;k<2+n%5;k++)
                {
                    int x=N(5)+5,y=2+N(20);
                    Span(x,y,2,Strand(4));
                    Dot(x,y-1,Strand(n>=9?7:6));
                }
            }

            void LakeSkin(int mask,int n,int phase)
            {
                int baseTone=2;
                Rect(0,0,16,24,Fresh(baseTone));
                for(int j=0;j<15;j++)
                {
                    int x=N(17)-6,y=N(25),w=5+N(12);
                    int step=j%(n>=20?3:6)==0?1:0;
                    Span(x,y,w,Fresh(baseTone+step));Span(x+1,y+1,w-2,Fresh(baseTone+step));
                }
                for(int j=0;j<3;j++)
                {
                    int v=(phase+n+2*j)%4;
                    int x=N(21)-3,y=3+N(18),count=N(5)+(v==2?5:2);
                    Span(x+v-2,y,count,Fresh(j<2 || n<=16 ? baseTone+1:baseTone+2));
                    if(j==1 && n%3==1) Span(x-4+v,y+1,3,Fresh(3));
                    if(j==2 && (n==21||n==23))
                    {
                        int t=v==2?7:v==0?5:6;
                        Span(x-4+v,y+3,count,Fresh(t));
                        Span(x+1+v,y+1,4,Fresh(5));
                        if(v==2)Span(x-2+v,y+3,2,Fresh(8));
                    }
                }
                if(mask!=0)LocalEdge(mask,true);
            }

            void LocalEdge(int mask,bool wet)
            {
                for(int i=1;i<16;i*=2)
                {
                    if((mask&i)==0)continue;
                    int depth=1;
                    for(int k=0;k<(i==1||i==4?16:24);k++)
                    {
                        if(k%3==0)depth=N(3);
                        for(int j=0;j<=depth+5;j++)
                        {
                            int x=i==2?15-j:i==8?j:k;
                            int y=i==1?j:i==4?23-j:k;
                            if(j>=depth+3 && N(3)==1)continue;
                            if(wet)
                            {
                                int value=j==0?0:j<=depth+1?1:j<=depth+3?2:3;
                                if(j==depth+2 && k%7<4)value=4;
                                if(j==depth+4 && (i==4||i==2) && k%14<5)value=5;
                                Dot(x,y,Fresh(value));
                            }
                            else
                            {
                                int c=j==0?Strand(0):j<=depth?Strand(1):j==depth+1?
                                    WarmGrass(3):j==depth+2?WarmGrass(2):Strand(3);
                                if(N(9)==2)c=j>depth+3?Strand(5):WarmGrass(4);
                                Dot(x,y,c);
                            }
                        }
                    }
                }
            }
        }
    }
}
