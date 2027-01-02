using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Offsets belong to the one active village page. The three building
        // interiors and the turning marks in the dirt are continuous drawings.
        // Art never supplies a wall, board, wetness, boat or collision.
        internal static class Shipyard
        {
            internal const int Haul=0, Cut=32,
                Rush=104, Plank=136, Bank=168,
                Combed=200, Broken=216, EndPlank=232, RaisedBow=248, Shaving=250,
                Wall=352, Flags=416, Frames=422, Flat=460,
                House=476, Pump=556, Bow=558, Rolls=560, Packing=561, Tin=563,
                Bed=564, Watch=570, Vials=574, Earth=576, Span=23, Rise=11,
                Work=Earth+Span*Rise, Bend=11*11,
                Ring=Work+Bend*3, Court=9*7, Size=(Ring+Court+9+Columns-1)/Columns*Columns;

            internal static int Water(int x,int y,int banks)
                => Cut+(banks&15)+16*(TownGrain(x,y)&3);

            internal static int Walk(int x,int y,int joins)
                => (joins&15)==5 ? EndPlank+(TownGrain(x,y)&15)
                    : Plank+(joins&15)+16*(TownGrain(x,y)&1);

            internal static int Base(int x,int y)
            {
                // Each little strip shares its lighting at both ends. Offset
                // successive rows so an entire clump never tiles in a grid.
                int j=(y/Rise+3)*7;
                return Earth+(x+j)%Span+y%Rise*Span;
            }

            internal static int Rim(int x,int y,int joins)
                => (joins&15)==10 ? (y%2==0?Combed:Broken)+(x&15)
                    : Bank+(joins&15)+16*(TownGrain(x,y)&1);

            internal static int Stone(int x,int y,int joins)
                => Wall+(joins&15)+16*(TownGrain(x,y)&3);
        }

        internal sealed partial class TownPage
        {
            internal SumpholdCompositionPlan Works;

            internal int YardEarth(int x,int y)
            {
                if(x is >=36 and <=44 && y is >=9 and <=15)
                    return Shipyard.Ring+(y-9)*9+x-36;
                if(Works!=null && y>=13 && y<=23)
                    for(int i=0;i<Works.WorkAreas.Count;i++)
                    {
                        int u=x-Works.WorkAreas[i].X+5;
                        if((uint)u<11)return Shipyard.Work+i*Shipyard.Bend+(y-13)*11+u;
                    }
                return Shipyard.Base(x,y);
            }

            internal int HaulingLine(int x,int y,int joins)
            {
                if(x is >=36 and <=44 && y is >=9 and <=15)
                    return y==12 ? Shipyard.Ring+Shipyard.Court+x-36
                        : Shipyard.Ring+(y-9)*9+x-36;
                return Shipyard.Haul+16*(TownGrain(x,y)&1)+(joins&15);
            }

            internal int BoatRoom(int x,int y)
            {
                if(Works!=null)
                for(int j=0;j<Works.Rooms.Count;j++)
                {
                    var r=Works.Rooms[j];
                    int u=x-r.DoorX+2,v=y-r.Y-2;
                    int height=j==2?3:4;
                    if((uint)u<5 && (uint)v<height)return Shipyard.House+20*j+v*5+u;
                }
                return Shipyard.Flat+(TownGrain(x,y)&15);
            }

            internal int HungFrame(int x,int y,int mask)
            {
                if(Works!=null)
                for(int j=0;j<Works.Rooms.Count;j++)
                {
                    var r=Works.Rooms[j];
                    int d=x-r.DoorX;
                    // A whole beam is carved within masonry. Neither the
                    // cloth nor the hung timber bridges a missing joint.
                    if(y==r.DoorY && Math.Abs(d)==2 && (mask==0 || mask==(d<0?8:2)))
                        return Shipyard.Flags+2*j+(d>0?1:0);
                    int half=j==0?5:j==1?4:3;
                    if(y==r.Y && Math.Abs(d)<=half && mask==10)
                        return Shipyard.Frames+12*j+d+half;
                }
                return Shipyard.Stone(x,y,mask);
            }

            internal int YardRecall(SeenTerrain surface,int x,int y,int joins) => surface switch
            {
                SeenTerrain.Yard=>YardEarth(x,y),
                SeenTerrain.QuayRoad=>HaulingLine(x,y,joins),
                SeenTerrain.StoneFloor=>BoatRoom(x,y),
                SeenTerrain.Sandstone=>HungFrame(x,y,joins),
                SeenTerrain.Duckboard=>Shipyard.Walk(x,y,joins),
                SeenTerrain.PeatBank=>Shipyard.Rim(x,y,joins),
                SeenTerrain.Canal=>Shipyard.Water(x,y,15^joins),
                _=>-1
            };
        }
    }
}
