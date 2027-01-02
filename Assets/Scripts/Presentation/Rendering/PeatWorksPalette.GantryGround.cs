using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // A second page replaces Sill's seasonal river only when the old
        // trade crossing is actually active. The first two rows stay useful
        // for lawns, shoulder wear, and quiet service floors.
        internal const int GStreet=64, GHome=128, GRegistry=144, GHoney=160, GCloth=176;
        internal const int GGrass=216, GDoorstep=232,
            GPress=344, GPaper=355, GFolio=364, GSail=368, GPole=392,
            GDesk=396, GBoard=397, GPoint=398, GCounter=404, GWell=407, GEmpty=408,
            GBellows=409, GRoll=410, GFlint=412, GScrub=414, GRunner=418,
            GBlue=436, GEntries=444, GThreshold=460, GTear=466;

        internal static int CrossTurf(int x,int y)
        {
            int n=TownGrain(x,y);
            int dx=x-40,dy=y-12;
            int court=dx*dx+dy*dy*2;
            if(court<7 || y<12 && y>8 && x==40)return TStep+(n&3);
            if(court<17 || x==34 && y==10 || x==35 && y==11)return TStep+4+(n&3);
            // Tufts collect in windrows where the road flexes away.
            int swale=TownGrain((x+y/2)/5,(y+1)/4);
            bool edge=y is 9 or 10 or 15 or 16;
            int weave=TownGrain((x+2)/3,(y+x/4)/3);
            if(((swale&7)<2 || weave<5 || edge && (weave&3)==1) && n<(edge?21:14))
                return GGrass+(n&15);
            return TGrass+(n&7)+(swale<10?0:swale<24?8:16);
        }

        internal static int CrossRoad(int x,int y,int mask)
            => GStreet+16*(TownGrain(x,y)&3)+mask;

        internal static int CrossFloor(int x,int y,GantryCompositionPlan.Room room)
        {
            if(room==null) return TFlag+(TownGrain(x,y)&3);
            int u=x-room.X,v=y-room.Y;
            int at=Math.Abs(room.DoorY-y);
            int dx=x-room.DoorX;
            if(room.Role=="CaravanRest" && u>=1 && u<=9 && v is 2 or 3)
                return GBlue+4*(v-2)+(u-1)%4;
            if(at==1 && room.Role=="ExchangeFloor" && u>=1 && u<=16)
                return GRunner+u-1;
            if(at==1 && Math.Abs(dx)<=1 && room.Role!="ExchangeFloor")
                return GDoorstep+3*(room.Role=="RegistryOffice"?1:room.Role=="CaravanRest"?2:0)+dx+1;
            int kind=room.Role switch {"ExchangeFloor"=>1,"RegistryOffice"=>2,"CaravanRest"=>3,_=>0};
            return TFlag+kind*4+(TownGrain(x,y)&3);
        }

        internal static int GantryMemory(SeenTerrain surface,int x,int y,int mask) => surface switch
        {
            SeenTerrain.Grass=>CrossTurf(x,y),
            SeenTerrain.StoneFloor=>TFlag+(TownGrain(x,y)&3),
            SeenTerrain.StoneWall=>GHome+mask,SeenTerrain.GuestWall=>GCloth+mask,
            SeenTerrain.QuayRoad=>CrossRoad(x,y,mask),_=>-1
        };

        private sealed partial class Painter
        {
            void DrawGantry()
            {
                for(int i=0;i<16;i++)
                {
                    for(int run=0;run<4;run++)
                    {
                        // Keep the loose paving flush with its earthen bed.
                        Start(GStreet+16*run+i,2460+run*14+i);
                        CrossingStones(i,run);
                    }
                    Start(GGrass+i,2293+i); CrossFlowers(i);
                    Start(GDoorstep+i,2252+i);
                    WarehouseBoards(i/3,0);
                    RedRunner(i%3,(i/3)%3);
                    Start(TFlag+i,2281+i); WarehouseBoards(i/4,i%4);
                    Start(GHome+i,6400+i); YardFrame(i,0);
                    Start(GRegistry+i,6560+i); YardFrame(i,1);
                    Start(GHoney+i,6742+i); YardFrame(i,2);
                    Start(GCloth+i,6892+i); YardFrame(i,3);
                }
                for(int i=0;i<8;i++)
                {
                    Start(GBlue+i,2247+i);
                    WarehouseBoards(3,i%4);
                    int v=i<4?2:0;
                    Rect(0,v,16,22,PostGlass(0));
                    Rect(0,v+1,16,20,PostGlass(1));
                    if(i<4)Rect(0,20,16,4,PostGlass(1));
                    int edge=i<4?4:19;
                    Span(0,edge,16,PostGlass(3));
                    Span(0,edge+1,16,PostGlass(2));
                    for(int x=0;x<16;x+=8)
                    {
                        Span(x+1,edge,4,Granite(4));
                        Span(x+2,edge+(i<4?2:-1),2,PostGlass(3));
                    }
                }
                for(int n=0;n<16;n++)
                {
                    Start(GRunner+n,5230+n);
                    WarehouseBoards(1,n%4);
                    for(int x=0;x<16;x++)
                    {
                        int run=16*n+x;
                        int band=Math.Abs(run-135);
                        if(band>26)
                        {
                            // Cross each board seam with short marks of wear.
                            if(run%25<18 && run%27>6)Dot(x,20-(run%7)/5,wood[3]);
                            if(run%9<3)Dot(x,23,DustRoad(2));
                            continue;
                        }
                        WovenCrossing(x,band,0);
                    }
                    Start(GEntries+n,5310+n);
                    CrossApron(n);
                }
                for(int n=0;n<6;n++)
                {
                    Start(GThreshold+n,5460+n);
                    CrossingStones(n%3==0?7:n%3==1?15:13,n%4);
                    for(int x=0;x<16;x++)
                    {
                        int i=n%3*16+x;
                        if(i<4||i>43)continue;
                        int start=n<3?0:6;
                        Rect(x,start,1,18,n<3?PostGlass(2):Seal(2));
                        for(int j=0;j<2;j++)
                            Dot(x,start+2+12*j,Granite(4));
                        if(i%3==0)Dot(x,n<3?18:5,Granite(5));
                    }
                }
                for(int piece=0;piece<11;piece++)
                {
                    Start(GPress+piece,6273+piece); AmberBeam(piece);
                    if(piece<9){Start(GPaper+piece,6821+piece); WaxLeaf(piece);}
                }
                for(int hem=0;hem<6;hem++)
                for(int frame=0;frame<4;frame++)
                {
                    Start(GSail+4*hem+frame,6895+hem);
                    TradeSail(hem,frame);
                }
                CrossingTools();
            }

            int PostGlass(int n)
            {
                if(dusk) return n switch {0=>0x121629,1=>0x1b2235,2=>0x29324e,3=>0x415576,4=>0x537499,_=>0x90a1ba};
                return n switch {0=>0x19172a,1=>0x2a2944,2=>0x3b4666,3=>0x566187,4=>0x8190ad,_=>0xc2d0cc};
            }


            void CrossApron(int n)
            {
                // The whole width is open to trade, even by the end posts.
                // A short rug continues out from the last row of boards.
                CrossingStones(n==0?3:n==15?9:11,n%4);
                for(int x=0;x<16;x++)
                {
                    int u=n*16+x;
                    int band=Math.Abs(u-135);
                    if(band>26)
                    {
                        for(int j=0;j<4+N(3);j++) Dot(x,j,j<1?wood[2]:Cobble(1+N(3)));
                        if(n<2 || n>13)Dot(x,8+N(6),Cobble(4));
                        continue;
                    }
                    WovenCrossing(x,band,1);
                }
            }

            // The path enters on the axis of the stripes. Expose the
            // stones through worn fringes and leave the end unframed.
            void WovenCrossing(int x,int band,int side)
            {
                if(band>21)return;
                int low=dusk?0x483044:0x784036;
                int mid=dusk?0x65394c:0xa7583b;
                int high=dusk?0x884955:0xbb6c47;
                int begin=side==0?1+N(3):0;
                int end=side==0?24:20+N(3);
                for(int y=begin;y<end;y++)
                {
                    int k=y+side*24;
                    int stripe=band>=18?low:band>=16?high:band>12?low:band>=11?high:mid;
                    if(band<=9 && (k/5+band/2)%4==0)stripe=high;
                    if(band==20 || band==14 && (k+3)%6!=0)stripe=Granite(5);
                    if(band==18 && k%7<2)stripe=wood[5];
                    if(k<5||k>=42)stripe=x%2==0?Granite(5):low;
                    if((band<7 && k>33) && N(5)==0)stripe=Cobble(3);
                    Dot(x,y,stripe);
                }
            }

            int Cobble(int n)
            {
                if(dusk)return n switch
                {0=>0x263040,1=>0x2c3647,2=>0x333d4e,3=>0x3b495a,4=>0x435267,_=>0x54657a};
                return n switch
                {0=>0x604a38,1=>0x735b40,2=>0x826949,3=>0x917852,4=>0xa18a63,_=>0xb19a76};
            }

            void CrossingStones(int edges,int variant)
            {
                // Long raked courses on the walls. Distinct, turned stones
                // in packed loam underfoot. Never draw an unbroken sill.
                Rect(0,0,16,24,Cobble(1));
                for(int j=0;j<5;j++)
                {
                    int x=N(12),y=N(23);
                    Span(x,y,5+N(5),Cobble(2));
                    Span(x-3,y+1,3,Cobble(0));
                }
                for(int j=0;j<3;j++)
                {
                    int u=N(6),v=j*8+N(4)-1;
                    int d=5+N(6);
                    if(N(5)>0)WornStone(u-3,v+1,d,4+N(3));
                    if(N(5)>0)WornStone(u+d-2,v+N(2),5+N(5),5+N(2));
                    if(N(5)>2)Span(N(14),v+6,2,Cobble(4));
                }
                for(int side=1;side<=8;side*=2)
                {
                    if((edges&side)!=0) continue;
                    int depth=1;
                    for(int i=0;i<(side==1||side==4?16:24);i++)
                    {
                        if(N(3)==0)depth=N(4);
                        for(int j=0;j<depth+3;j++)
                        {
                            int x=side==2?15-j:side==8?j:i,y=side==1?j:side==4?23-j:i;
                            if(j>=depth+1 && N(2)!=0)continue;
                            Dot(x,y,j<depth ? WarmGrass(N(3)+1) : j==depth?DustRoad(1):Cobble(N(3)));
                        }
                    }
                }
            }

            void WornStone(int x,int y,int w,int h)
            {
                int stone=2+N(2);
                int corner=N(2);
                for(int j=0;j<h;j++)
                {
                    int left=j<=1?1+corner-j:j>=h-1?1:0;
                    int right=j==0?1:j>=h-2?j+3-h:0;
                    Span(x+left,y+j,w-left-right,Cobble(stone));
                }
                Span(x+2+corner,y+1,2+N(3),Cobble(stone+1));
                if(N(3)==0)Span(x+3,y+3,3,Cobble(2));
            }

            void CrossFlowers(int n)
            {
                SheepMeadow(n);
                int x=3+N(8),y=11+N(12);
                int group=n%4;
                Span(x-1,y,6,WarmGrass(1));
                for(int i=0;i<4+group;i++)
                {
                    int u=x-4+N(10),v=y-N(6),h=2+N(4);
                    int colour=group==0?Granite(6):group==1?WarmGrass(6):group==2?(dusk?0x7d7394:0xc4889d):WarmGrass(4);
                    bladeRoot=v;
                    Stroke(u,v,u-1,v-h,WarmGrass(4));
                    Span(u-2,v-h,2,colour);
                    Dot(u+1,v-1,WarmGrass(5));
                    if(group!=3)
                    {
                        Dot(u-1,v-h-1,group==1?wood[6]:Granite(6));
                        Dot(u,v-h,colour);
                        if(i%2==0)Span(u+1,v-h+2,2,WarmGrass(5));
                    }
                    bladeRoot=-1;
                }
            }

            void WarehouseBoards(int yard,int cut)
            {
                int dark=yard==3?PostGlass(0):Granite(1);
                int mid=yard==1?DustRoad(2):yard==2?Granite(3):yard==3?PostGlass(1):Granite(3);
                int face=yard==1?DustRoad(3):yard==3?PostGlass(2):Granite(4);
                Rect(0,0,16,24,dark);
                for(int v=0;v<24;v+=6)
                {
                    int p=N(15);
                    Rect(0,v,16,5,mid);
                    Span(p-4,v+1,4+N(10),face);
                    if((v/6+cut)%3==0)
                    {
                        Rect(p,v,1,5,dark);
                        Dot(p+1,v+3,face);Dot(p-1,v+3,dark);
                    }
                    if(yard==1)Span(N(8),v+3,7,wood[2]);
                }
            }

            void RedRunner(int side,int yard)
            {
                int x=side==0?4:0,w=side==1?16:12,low=yard==0?wood[1]:yard==1?PostGlass(1):CordDark;
                int high=yard==0?wood[3]:yard==1?PostGlass(3):CordRed;
                Rect(x,3,w,18,low); Rect(x,5,w,14,high);
                Span(x,6,w,Granite(4)); Span(x,17,w,Granite(4));
                for(int u=x+1;u<x+w;u+=3)
                {Span(u,2,1,Granite(4)); Span(u,20,1,Granite(4));}
                if(side==0||side==2)
                {
                    int u=side==0?x+1:w-2;
                    Rect(u,4,1,15,Granite(5));Rect(u,8,1,6,low);
                }
            }
        }
    }
}
