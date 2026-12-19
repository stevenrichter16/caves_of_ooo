using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        bool gorge;
        readonly Texture2D stumpStone=Resources.Load<Texture2D>(FlatPixelStumpMaterialsCatalog.ResourcePath);

        internal static bool IsGorge(Zone zone)
        {
            if(!FlatPixelStumpMaterialsCatalog.IsSupportedZone(zone) ||
               !StumpCompositionPlan.IsWildernessZone(zone.ZoneID)) return false;
            var p=WorldMap.FromZoneID(zone.ZoneID);
            return StumpBands.BandAt(p.x,p.y)==StumpBand.Foothills;
        }

        // A covered pool still has a shore. A hidden one must never
        // change the outline of the last visible tile next to it.
        static bool SprayWater(Zone zone,int x,int y)
        {
            if(zone.GetCell(x,y) is not { IsVisible:true,Explored:true } c ||
               zone.TileState.CoatingTurns(x,y,"water")!=ZoneTileState.Permanent) return false;
            foreach(var e in c.Objects)
                if(e.BlueprintName=="SprayPool" && e.GetPart<RenderPart>()?.Visible==true &&
                    e.GetPart<LiquidPoolPart>() is { LiquidId:"water",Volume:>=0 }) return true;
            return false;
        }

        static int SprayEdges(Zone zone,int x,int y)
            => (SprayWater(zone,x,y-1)?0:1) | (SprayWater(zone,x+1,y)?0:2)
             | (SprayWater(zone,x,y+1)?0:4) | (SprayWater(zone,x-1,y)?0:8);

        void PaintGorge(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail)
        {
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround && Frame(ground,stumpStone,out int substrate))
            {
                if(substrate<4)
                {
                    seen=SeenTerrain.StoneFloor;
                    ground=At(PeatWorksPalette.GorgeBed(x,y));
                    if(!detail && !IsActor(flat) && Pattern(x,y)%3!=0 && SprayWater(zone,x,y+1))
                        detail=At(PeatWorksPalette.SprayFern+Pattern(x,y)%4);
                }
                else if(substrate is >=12 and <20)
                {
                    seen=SeenTerrain.CaveBasin;
                    int mask=SprayEdges(zone,x,y);
                    ground=At(substrate>=16 || zone.TileState.Get(x,y)?.Cold>0
                        ? PeatWorksPalette.QuietSpray+mask
                        : PeatWorksPalette.Spray+4*(mask+16*(Pattern(x,y)%3)));
                }
            }
            if(flat.NativeForeground && Frame(front,stumpStone,out int frame))
            {
                if(flat.Owner?.BlueprintName=="TepuiWall")
                {
                    // Reuse the approved, visibility-aware exposed-edge mask.
                    int mask=frame>=56 ? frame-55 : frame>=26 ? frame-25 : 0;
                    front=At(frame>=56 ? PeatWorksPalette.WetCliff+mask : PeatWorksPalette.GorgeFace(x,y,mask));
                    seen=SeenTerrain.StoneWall;
                }
                else if(flat.Owner?.BlueprintName=="DescentLedge")
                    front=At(PeatWorksPalette.SprayLedge+Pattern(x,y)%4);
            }
            Fog.Observe(x,y,seen);
        }
    }
}
