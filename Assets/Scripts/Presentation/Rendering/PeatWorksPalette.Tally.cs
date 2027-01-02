using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // One loaded page per visited site. The two possible substrates
        // of the medallion are packed road and turf, even where a player
        // changes the ground after generation. No collision is inferred.
        internal const int XPasture=0, XTrack=32, XCross=48, XCourt=64,
            XFold=80, XSide=176, XPost=208,
            XStall=240, XBlaze=244, XDown=252,
            XCrate=TDraw+3, XPostLamp=296, XWater=300,
            XBottle=302, XStone=303, XCot=304,
            XRunner=320, XRut=448,
            XRing=512, XCount=27*15, XRoad=XRing+XCount,
            XTallySize=((XRoad+XCount+Columns-1)/Columns)*Columns;

        internal static int TallySoil(int x,int y)
        {
            if(x is >=27 and <=53 && y is >=5 and <=19)return XRing+x-27+(y-5)*27;
            return XPasture+TownGrain(x,y);
        }

        internal sealed partial class TownPage
        {
            private TallyCompositionPlan exchange;
            private int exchangeSeed;

            internal void SetExchange(int seed)
            {
                if(exchange!=null && seed==exchangeSeed)return;
                exchange=TallyCompositionPlan.Create(TallyCompositionPlan.ZoneID,seed);
                exchangeSeed=seed;
            }

            // A panel is always clipped to the visible owner and joins.
            // The plan assigns dye, lengths and wear, never opening state.
            public int TallyMaterial(SeenTerrain terrain,int x,int y,int joins)
            {
                if(terrain==SeenTerrain.Yard)return TallySoil(x,y);
                if(terrain==SeenTerrain.QuayRoad)
                {
                    int local=TallySoil(x,y);
                    if(local>=XRing)return local+XCount;
                    bool eastWest=y is >=11 and <=16;
                    int n=TownGrain(x,y);
                    return joins switch
                    {
                        15=>XRut+(eastWest?16:0)+(n&15),
                        7=>XRut+32+(n&7),
                        13=>XRut+40+(n&7),
                        14=>XRut+48+(n&7),
                        11=>XRut+56+(n&7),
                        _=>(eastWest?XCross:XTrack)+joins
                    };
                }
                bool cloth=terrain==SeenTerrain.GuestWall;
                if(!cloth && terrain!=SeenTerrain.StoneFloor)return -1;

                if(exchange!=null)
                for(int i=0;i<exchange.Rooms.Count;i++)
                {
                    var room=exchange.Rooms[i];
                    int u=x-room.X,v=y-room.Y;
                    if(u<0 || u>=room.Width || v<0 || v>=room.Height)continue;
                    int dye=room.Role switch {"ExchangeHall"=>0,"RestCourt"=>1,"RentalFrontage"=>2,_=>3};
                    if(!cloth)
                    {
                        int a=u-2,b=v-2;
                        if(dye==0)
                        {
                            if(a is >=2 and <18 && b is >=1 and <=3)return XRunner+(b-1)*16+a-2;
                        }
                        if(dye==1 && a is >=3 and <11 && b is >=0 and <4)
                            return XRunner+48+b*8+a-3;
                        if(dye==2 && a is >=2 and <12 && b is >=0 and <3)
                            return XRunner+80+b*10+a-2;
                        if(dye==3 && a is >=0 and <8 && b is >=0 and <2)
                            return XRunner+110+b*8+a;
                        return XCourt+4*dye+(TownGrain(x,y)&3);
                    }
                    if(joins==5) return XSide+dye*8+(v%4)+(u==0?0:4);
                    int post=XPost+dye*8;
                    if(joins==10)
                    {
                        int left=0,right=room.Width-1;
                        if(y==room.DoorY)
                        {
                            if(x<room.DoorX)right=room.DoorX-room.X-2;
                            else left=room.DoorX-room.X+2;
                        }
                        // Keep the sag between actual supports. A damaged
                        // run terminates in a tied upright at its new end.
                        int length=Math.Max(1,right-left);
                        int spans=Math.Max(1,(length+3)/6);
                        int q=(u-left)*spans;
                        int a=q/length;
                        int start=left+(a*length+spans/2)/spans;
                        int end=left+((a+1)*length+spans/2)/spans;
                        if(u<=start || u>=end)return post+4;
                        int gap=end-start-1,off=u-start-1;
                        int slice=off==0?0:off==gap-1?7:1+(off-1)*6/(gap-2);
                        return XFold+24*dye+3*slice;
                    }
                    return post+(joins switch
                    {
                        6=>0,12=>1,3=>2,9=>3,2=>5,8=>6,_=>7
                    });
                }
                return cloth?XPost+7:XCourt+(TownGrain(x,y)&3);
            }
        }
    }
}
