using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // The dig is a held-open book. Dark, interrupted bands at the cut
        // answer the twin fields of patched felt under the reading linen.
        // One small page per visit. The register stores drawing addresses only.
        internal static class Archive
        {
            internal const int Sedge=0, Street=32, Pool=80, Board=144, CanalDeck=176,
                Snag=192, Edge=208, Weathered=240,
                // Slots 256 through 288 are shared fixtures.
                Stair=289, Ticket=290, Reading=293, Staff=294, Line=297,
                Fire=300, Signal=306, Circle=310, Salver=312, Offering=316,
                Caddy=317, Canvas=320, Pleat=352, Fold=368, Rope=384,
                End=400, Basalt=416, Cornice=480, Gable=504, Plinth=512,
                Floor=528, Row=18, Blanket=Floor+Row*6, Window=Blanket+11*5,
                DuckRun=731, Flats=768, Breadth=21, Tall=10,
                Nose=Flats+Breadth*Tall,Tread=Nose+6,
                Size=(Tread+45+Columns-1)/Columns*Columns;

            internal static int Bed(int x,int y,int edge) => Pool+(edge&15)+16*(TownGrain(x,y)&3);
            internal static int Crossing(int x,int y,int mask)
                => mask switch
                {
                    6 when x==29=>Nose,
                    14 when x==30=>Nose+1,
                    12 when x==31=>Nose+2,
                    3 when x==29=>Nose+3,
                    11 when x==30=>Nose+4,
                    9 when x==31=>Nose+5,
                    5=>CanalDeck+(TownGrain(x,y)&15),
                    7 or 13 or 15=>DuckRun+(y%12)*3+(mask==7?0:mask==15?1:2),
                    _=>Board+mask+16*(TownGrain(x,y)&1)
                };
            internal static int Scarp(int x,int y,int mask)
                => mask==10 ? Weathered+(x&15): Edge+mask+16*(TownGrain(x,y)&1);
        }

        internal sealed partial class TownPage
        {
            internal DrownedLedgerCompositionPlan Dig;

            internal int Bog(int x,int y)
            {
                if(Dig!=null && x is >=36 and <=44 && y is >=10 and <=14)
                    return Archive.Tread+(x-36)+(y-10)*9;
                if(Dig!=null && Dig.IsApproach(x,y))
                {
                    int mask=(Dig.IsApproach(x,y-1)?1:0)|(Dig.IsApproach(x+1,y)?2:0)|
                        (Dig.IsApproach(x,y+1)?4:0)|(Dig.IsApproach(x-1,y)?8:0);
                    return Archive.Street+mask+16*(TownGrain(x,y)%3);
                }
                return Archive.Flats+(x+7*(y/Archive.Tall))%Archive.Breadth+(y%Archive.Tall)*Archive.Breadth;
            }

            internal int ReadingRoom(int x,int y)
            {
                if(Dig!=null)
                for(int k=0;k<Dig.Rooms.Count;k++)
                {
                    var room=Dig.Rooms[k];
                    int u=x-room.X-1,v=y-room.Y-1;
                    if((uint)u>=room.Width-2 || (uint)v>=room.Height-2)continue;
                    return k switch
                    {
                        0=>Archive.Floor+u+v*Archive.Row,
                        1=>Archive.Blanket+u+v*11,
                        _=>Archive.Window+u+v*10
                    };
                }
                return Archive.Plinth+(TownGrain(x,y)&15);
            }

            internal int ReadingCloth(int x,int y,int mask,bool damaged)
            {
                if(Dig==null || damaged)return Archive.Canvas+mask+(damaged?16:0);
                var room=Dig.Rooms[0];
                int u=x-room.X;
                if(y==room.Y && mask==10)
                    return Archive.Pleat+((u+2)&3);
                if(y==room.DoorY && mask==10)return Archive.Fold+((u+1)&3);
                if(mask==5)return Archive.Rope+(x==room.X?0:4)+((y-room.Y+3)&3);
                if(y==room.DoorY && (mask==8 && x==room.DoorX-2 || mask==2 && x==room.DoorX+2))
                    return Archive.End+(mask==2?4:0);
                return Archive.Canvas+mask;
            }

            internal int ArchiveWall(int x,int y,int mask)
            {
                if(Dig!=null)
                for(int k=1;k<Dig.Rooms.Count;k++)
                {
                    var room=Dig.Rooms[k];
                    int u=x-room.X-1;
                    if(y==room.Y && mask==10 && (uint)u<room.Width-2)
                        return Archive.Cornice+(k-1)*12+u;
                    if(y==room.DoorY && (mask==8 && x==room.DoorX-2 || mask==2 && x==room.DoorX+2))
                        return Archive.Gable+(k-1)*2+(mask==2?1:0);
                }
                return Archive.Basalt+mask+16*(TownGrain(x,y)&3);
            }

            internal int DigRecall(SeenTerrain kind,int x,int y,int mask) => kind switch
            {
                SeenTerrain.Yard or SeenTerrain.QuayRoad=>Bog(x,y),
                SeenTerrain.StoneFloor=>ReadingRoom(x,y),
                SeenTerrain.Sandstone=>ArchiveWall(x,y,mask),
                SeenTerrain.GuestWall=>ReadingCloth(x,y,mask,false),
                SeenTerrain.Duckboard=>Archive.Crossing(x,y,mask),
                SeenTerrain.PeatBank=>Archive.Scarp(x,y,mask),
                SeenTerrain.Canal=>Archive.Bed(x,y,15^mask),
                _=>-1
            };
        }
    }
}
