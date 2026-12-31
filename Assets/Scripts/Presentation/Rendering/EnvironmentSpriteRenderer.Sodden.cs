using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // One texel per submitted square. Never project a hidden tree from the
        // generator's plan, or treat a depleted or covered pool as a mirror.
        // Red holds liquid, green the foot of a disclosed silhouette, blue
        // the dry substrate and alpha the work over it. Same y as windArt.
        sealed class FenSurface
        {
            internal readonly Texture2D Snags = Resources.Load<Texture2D>("SoddenSnags");
            internal readonly Texture2D Weather = Resources.Load<Texture2D>("SoddenWeather");
            internal readonly Texture2D Bank = new Texture2D(Zone.Width,Zone.Height,TextureFormat.RGBA32,false,true)
            {
                name="Visible Sodden shores",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            readonly Color32[] cells = new Color32[Zone.Width*Zone.Height];
            internal Color32 Stamp;
            internal Vector4 Origin;
            bool dirty=true;

            internal bool Liquid(int index) => cells[index].r!=0;

            internal void Clear()
            {
                System.Array.Clear(cells,0,cells.Length);
                dirty=true;
            }

            internal void Record(int index)
            {
                ref var last=ref cells[index];
                if (last.r==Stamp.r && last.g==Stamp.g && last.b==Stamp.b && last.a==Stamp.a) return;
                last=Stamp;
                dirty=true;
            }

            internal void Apply()
            {
                if (!dirty) return;
                Bank.SetPixels32(cells);
                Bank.Apply(false,false);
                dirty=false;
            }
        }

        FenSurface shores;
        internal bool PaintingFen { get; private set; }

        void OpenFen(Zone zone)
        {
            bool open=zone!=null && PeatWorksRelief.OpenFen(zone);
            if (!open)
            {
                if (PaintingFen) shores.Clear();
                PaintingFen=false;
                return;
            }
            shores ??= new FenSurface();
            PaintingFen=shores.Weather!=null;
            var (x,y,_)=WorldMap.FromZoneID(zone.ZoneID);
            // Keep UVs small. Adjacent world cells meet at the same pixel.
            var formation=FormationSelector.For(BiomeType.Sodden,zone.ZoneID);
            shores.Origin=new Vector4(x*1280%1536,(2-y)*600%768,formation switch
            {
                Formation.DrownedCopse=>1, Formation.Causeway=>2, Formation.OpenMire=>3,
                Formation.ReedMaze=>4, Formation.PeatCuts=>5, _=>6
            },0);
        }

        void RecordFen(Zone zone,in FlatPixelGreyboxCell flat,Color32 plants,int x,int y,bool trunk,bool bare)
        {
            ref var mark=ref shores.Stamp;
            if (flat.RepresentedMire && (plants.g==WaterSurface || plants.r==WaterSurface)) mark.r=1;
            else if (shores.Origin.z==1 && plants.r==WaterSurface && _peatWorks.Flood
                && !flat.RepresentedAcid) mark.r=2;
            mark.b=bare ? (byte)1 : _peatWorks.FenTurf;
            if (zone.UpperLayout!=null && zone.GetCell(x,y,WalkLevel.Upper) is { IsVisible:true,Explored:true }
                && (zone.HasCauseway || zone.HasCopseWalk) &&
                zone.UpperLayout.TrySupport(x,y,out var support) && support==UpperSupport.Span)
            {
                mark.a=1;
                if (zone.HasCauseway && upperArt?.Style==PlatformArtMode.Original &&
                    ArchwayArt.HasTrestlePile(zone.UpperLayout,x,y)) mark.a=2;
            }
            if (!flat.NativeForeground || flat.Owner==null) return;
            if (trunk && shores.Origin.z==1 && flat.Owner.BlueprintName=="DeadTree")
                mark.g=(byte)(1+PeatWorksRelief.BoleShape(x,y));
            else if (flat.Owner.BlueprintName=="Reeds" && plants.g==Rush) mark.g=16;
            else if (flat.Owner.BlueprintName=="PeatBank") mark.g=17;
            else if (flat.Owner.BlueprintName=="Duckboard") mark.g=18;
        }

        // Both materials use the same continuous motion. Fog, actors, trees,
        // objects on the deck and interaction cues remain separate layers.
        internal void FenLight(Vector4 light,float rain)
        {
            if (!PaintingFen) return;
            var place=shores.Origin;
            place.w=rain;
            turfWind.Sky(light,place);
            plantWind.Sky(light,place);
        }
    }
}
