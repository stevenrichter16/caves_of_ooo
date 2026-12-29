using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        Formation summit;

        internal static Formation SummitOf(Zone zone)
        {
            if(!FlatPixelStumpMaterialsCatalog.IsSupportedZone(zone) ||
               !StumpCompositionPlan.IsWildernessZone(zone.ZoneID))return Formation.None;
            var (x,y,_)=WorldMap.FromZoneID(zone.ZoneID);
            return StumpBands.BandAt(x,y)==StumpBand.Summit
                ? FormationSelector.ForStump(StumpBand.Summit,zone.ZoneID) : Formation.None;
        }

        // Only join visible supplies of the same material and depth. The
        // dried-out source still owns a depression, never a liquid surface.
        static int RockWater(Zone zone,int x,int y,Entity owner)
        {
            if(owner==null || !ReferenceEquals(VisibleSource(zone,x,y),owner))return -1;
            if(owner.BlueprintName=="TarSeep")
            {
                int tar=FlatPixelBeatingMaterialsCatalog.TarFrame(owner,zone.TileState.Get(x,y));
                return tar<0 ? -1 : tar==1 ? 8 : 6;
            }
            if(owner.BlueprintName is not ("BrinePool" or "PeatBog") ||
               BankMaterial(zone,x,y,owner) is not int material)return -1;
            bool salt=owner.BlueprintName=="BrinePool";
            int band=(material-(salt?PeatWorksPalette.Salt:PeatWorksPalette.Bog))/16;
            return (salt ? 0 : 3)+(band==2 ? 0 : band==1 ? 1 : 2);
        }

        void PaintRockPool(Zone zone,int x,int y,Entity owner,ref Tile ground,ref Tile front)
        {
            int band=RockWater(zone,x,y,owner);
            if(band<0)return;
            bool Join(int u,int v)=>RockWater(zone,u,v,VisibleSource(zone,u,v))==band;
            int mask=(Join(x,y-1)?1:0)+(Join(x+1,y)?2:0)+(Join(x,y+1)?4:0)+(Join(x-1,y)?8:0);
            ground=BareSoil(zone,x,y);
            front=At(PeatWorksPalette.CloudBasin+band*16+mask);
        }

        void PaintSummit(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,ref Tile ground,ref Tile front)
        {
            bool rim=summit==Formation.RimForest;
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround && Frame(ground,stumpStone,out int slab) && slab<4)
            {
                ground=At(PeatWorksPalette.SummitFloor(x,y,rim));
                SummitGrass=true;
                seen=SeenTerrain.StoneFloor;
            }
            var owner=flat.Owner;
            if(flat.NativeForeground && Frame(front,stumpStone,out int i))
            {
                if(owner?.BlueprintName=="StoneDome" && (i is 20 or 21 or >=56 and <=70))
                {
                    front=At(PeatWorksPalette.SummitRock(x,y,i<22?0:i-55));
                    seen=SeenTerrain.StoneWall;
                }
                else if(owner?.BlueprintName=="TankBrocchinia" && i is 22 or 23)
                    front=At(PeatWorksPalette.Cup+Pattern(x,y)%4);
            }
            if(flat.NativeForeground && owner?.BlueprintName=="Bush" && Frame(front,brushSheet,out int b) && b==5)
                front=At(PeatWorksPalette.SkyHeath+Pattern(x,y)%4+(rim?4:0));
            if(!flat.Remembered && owner?.BlueprintName=="StairsDown" && FieldDescent(owner).HasValue)
                front=At(PeatWorksPalette.Descent);
            if(!flat.Remembered && owner?.BlueprintName is "BrinePool" or "PeatBog" or "TarSeep")
                PaintRockPool(zone,x,y,owner,ref ground,ref front);

            // Low, wind-bent crowns are two rows high. The trunk stays
            // behind passing bodies. Claim only the disclosed branch slices.
            if(flat.NativeForeground && owner?.BlueprintName=="Tree" && Frame(front,orchardSheet,out int tree) && tree==0)
            {
                front=At(PeatWorksPalette.SummitTree(x,y,rim)+4);
                WatchRow=-1;
            }
            else if(!flat.Remembered && owner?.BlueprintName is not ("TankBrocchinia" or "StairsDown"))
            {
                for(int row=0;row<2 && !ForegroundBranch;row++)
                for(int dx=-1;dx<=1;dx++)
                {
                    if(dx==0 && row==0)continue;
                    int u=x+dx,v=y+row;
                    var e=VisibleSource(zone,u,v,"Tree");
                    if(e?.BlueprintName!="Tree" || FlatPixelStumpMaterialsCatalog.DryFrame(e,u,v)!=0)continue;
                    BranchRow=row;
                    ForegroundBranch=At(PeatWorksPalette.SummitTree(u,v,rim)+3*(1-row)+1-dx);
                    if(row==1 && dx==0 && !IsActor(flat))WatchRow=1;
                    break;
                }
            }
            Fog.Observe(x,y,seen);
        }
    }
}
