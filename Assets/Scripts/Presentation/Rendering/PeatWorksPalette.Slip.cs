using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // A well, an anvil and a pair of narrow lamps. The ground changes
        // from seed heads to ash over the width of the old well court.
        internal static class EastRoad
        {
            internal const int Flow=0, Glint=64, Wattle=96, Slats=160, Boards=192,
                // Furniture starts at 256. Leave the four sunk braziers at 342.
                Windlass=352, EmptyWell=353, Forge=354, Chalk=355, Wick=356, Empty=359,
                Beacon=360, Exit=364, Stair=368, Glass=369, Strip=384,
                Run=18, Rise=10, Patch=Run*Rise, Grey=Strip+Patch, Court=Grey+Patch,
                Street=25, Rows=21, Verge=Court+Street*Rows, Reach=13,
                Size=(Verge+Reach*2+Columns-1)/Columns*Columns;

            internal static int Ground(int x,int y)
            {
                if(x>=28 && x<28+Street && y>=0 && y<Rows)
                    return Court+(x-28)+y*Street;
                return (x<41?Strip:Grey)+(x+7*(y/Rise))%Run+Run*(y%Rise);
            }

            internal static int Bank(int x)
                => Verge+(x<42?x%Reach:Reach+(x+5)%Reach);

            internal static int Screen(int x,int y,int mask)
            {
                if(mask==10)return Slats+(x>40?16:0)+(x+5*y)%16;
                return Wattle+mask+(x>40?32:0)+16*(TownGrain(x,y)&1);
            }
            internal static int Inside(int x,int y)
                => Boards+(x>40?32:0)+(x%8)+(y%4)*8;
            internal static int Channel(int x,int y,int edge)
            {
                int n=TownGrain(x,y);
                if(edge==0 && (n&3)==1)return Glint+(n>>2)*4;
                return Flow+(edge&15)+16*(n&3);
            }

            internal static int Recall(SeenTerrain type,int x,int y,int mask) => type switch
            {
                SeenTerrain.GuestWall=>Screen(x,y,mask),
                SeenTerrain.StoneFloor=>Inside(x,y),
                SeenTerrain.Yard=>Ground(x,y),
                SeenTerrain.Canal=>Channel(x,y,15^mask),
                _=>-1
            };
        }

        private sealed partial class Painter
        {
            void DrawSlip()
            {
                SlipMeadow(EastRoad.Strip,0);
                SlipMeadow(EastRoad.Grey,1);
                SlipMeadow(EastRoad.Court,2);
                SlipBank(false);
                SlipBank(true);
                for(int i=0;i<64;i++)
                {
                    Start(EastRoad.Flow+i,19314+i);
                    SlipRiver(i&15,-1);
                    Start(EastRoad.Wattle+i,19378+i);
                    WickerBay(i&15,i>=32,(i/16)&1);
                }
                for(int i=0;i<32;i++)
                {
                    Start(EastRoad.Glint+i,19500+i/4);
                    SlipRiver(0,i&3);
                    Start(EastRoad.Slats+i,19570+i);
                    WickerBay(10,i>=16,i&3);
                }
                SlipInterior(false);
                SlipInterior(true);
                for(int i=0;i<4;i++)
                {
                    Start(EastRoad.Exit+i,19600+i); SlipLatch(i);
                    Start(EastRoad.Wick+i,19615); OilGuard(i,false);
                    Start(EastRoad.Beacon+i,19616); OilGuard(i,true);
                }
                Start(EastRoad.Stair,19624); SunkenSteps();
                Start(EastRoad.Forge,19625); RoadSmith();
                Start(EastRoad.Windlass,19626); SlipWell(false);
                Start(EastRoad.EmptyWell,19626); SlipWell(true);
                Start(EastRoad.Chalk,19627); ChalkWall();
                GlassRack(EastRoad.Glass,19628,0x9d785e);
            }
        }
    }
}
