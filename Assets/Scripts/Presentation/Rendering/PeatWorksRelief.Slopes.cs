using CavesOfOoo.Core;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        Formation slope;

        internal static bool IsSlope(Zone z)=>SlopeOf(z)!=Formation.None;

        internal static Formation SlopeOf(Zone z)
        {
            if(!FlatPixelStumpMaterialsCatalog.IsSupportedZone(z) ||
               !StumpCompositionPlan.IsWildernessZone(z.ZoneID))return Formation.None;
            var p=WorldMap.FromZoneID(z.ZoneID);
            if(StumpBands.BandAt(p.x,p.y)!=StumpBand.Slopes)return Formation.None;
            return FormationSelector.ForStump(StumpBand.Slopes,z.ZoneID);
        }

        void PaintSlope(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,ref Tile ground,ref Tile front)
        {
            bool root=slope==Formation.ButtressRidge;
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround && Frame(ground,stumpStone,out int substrate) && substrate<4)
            {
                seen=SeenTerrain.StoneFloor;
                ground=At(PeatWorksPalette.WoodFloor(x,y,root));
            }
            if(flat.NativeForeground && Frame(front,stumpStone,out int i))
            {
                // Use the real material catalog's visible perimeter. The
                // four quiet interior variants have no exposed edges.
                if(flat.Owner?.BlueprintName=="GrainRidge" && (i is >=6 and <10 or >=41 and <56))
                {
                    front=At(PeatWorksPalette.WoodRib(x,y,i<10?0:i-40,root));
                    seen=SeenTerrain.StoneWall;
                }
                else if(flat.Owner?.BlueprintName=="TepuiboneVein" && i is 24 or 25)
                    front=At(PeatWorksPalette.BoneVein+Pattern(x,y)%4);
            }
            if(flat.NativeForeground && flat.Owner?.BlueprintName=="Tree" && Frame(front,orchardSheet,out int tree) && tree==0)
                front=At(PeatWorksPalette.WoodCrown+Pattern(x,y)%4);
            if(flat.NativeForeground && flat.Owner?.BlueprintName=="Bush" && Frame(front,brushSheet,out int bush) && bush==5)
                front=At(PeatWorksPalette.WoodFern+Pattern(x,y)%4);
            if(!flat.Remembered && flat.Owner?.BlueprintName=="StairsDown" &&
               FieldDescent(flat.Owner).HasValue && ReferenceEquals(VisibleSource(zone,x,y),flat.Owner))
                front=At(PeatWorksPalette.Descent);
            else if(!flat.Remembered && flat.Owner?.BlueprintName=="BrinePool" &&
                    JoinedBank(zone,x,y,flat.Owner) is int basin)
            {
                ground=At(PeatWorksPalette.WoodFloor(x,y,root));
                int local=basin-PeatWorksPalette.Salt;
                front=At(local%16==0 ? PeatWorksPalette.WoodSalt+local/16+(root?4:0) : basin);
            }
            Fog.Observe(x,y,seen);
        }
    }
}
