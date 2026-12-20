using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Only the narrow inhabited side has color. The profile is a function
    // of the map address and seed. Neither current growth nor undisclosed
    // objects may change the edge seen in memory.
    internal readonly struct OverwritVerge
    {
        internal readonly OverwritFormation Kind;
        readonly int facing, phase;
        internal bool Active=>Kind!=OverwritFormation.Blank;

        internal static bool Supports(Zone z)=>OverwritCompositionPlan.IsRimZone(z?.ZoneID)
            && FlatPixelOverwritMaterialsCatalog.IsSupportedZone(z);

        internal static OverwritVerge For(Zone zone)
        {
            if(!Supports(zone))return default;
            var (x,y,_)=WorldMap.FromZoneID(zone.ZoneID);
            int seed=WorldLocationContext.For(zone).WorldSeed;
            return new OverwritVerge(OverwritCompositionPlan.RimFormation(zone.ZoneID),
                OverwritCompositionPlan.InwardQuarterTurns(zone.ZoneID),
                PeatWorksRelief.Pattern(x+seed,y));
        }

        OverwritVerge(OverwritFormation kind,int direction,int offset)
        {
            Kind=kind;
            facing=direction;
            phase=offset;
        }

        // Half-cell depths at each joint. The two ends of the same
        // joint always match. The rim never extends beyond eight cells.
        // A long bank and two smaller scallops. Each curve changes by
        // less than one half-cell per sample, so the five joints suffice.
        // Bake once, outside the visible-cell loop and fog updates.
        static readonly byte[] contours=BuildContours();
        const int Stride=Zone.Width+32;
        static byte[] BuildContours()
        {
            var samples=new byte[Stride*3];
            for(int i=0;i<Stride;i++)
            {
                double green=10.9+2.7*System.Math.Sin(.158*i)
                    +1.46*System.Math.Sin(.306*i+.4)+.3*System.Math.Cos(.39*i);
                double dry=9.4+2.9*System.Math.Cos(.113*i+.8)
                    +1.4*System.Math.Sin(.258*i)+.45*System.Math.Cos(.573*i);
                double verge=11.6+1.65*System.Math.Sin(.204*i)
                    +1.12*System.Math.Cos(.351*i+.6)+.46*System.Math.Sin(.547*i);
                samples[i]=(byte)System.Math.Round(green);
                samples[i+Stride]=(byte)System.Math.Round(dry);
                samples[i+2*Stride]=(byte)System.Math.Round(verge);
            }
            return samples;
        }
        int Depth(int t)=>contours[((int)Kind-1)*Stride+phase+t];

        internal int Floor(int x,int y)
        {
            int variant=PeatWorksRelief.Pattern(x,y);
            int paper=PeatWorksPalette.Scrape+variant%16;
            if(!Active)return paper;
            bool longEdge=(facing&1)==0;
            int along=longEdge?x:y;
            int across=facing switch { 0=>Zone.Height-1-y, 1=>x, 2=>y, _=>Zone.Width-1-x };
            if(across>=8)return paper;
            int a=Depth(along),b=Depth(along+1);
            if(2*across>=System.Math.Max(a,b))return paper;
            int land=(int)Kind-1;
            if(2*across+2<=System.Math.Min(a,b))
                return Kind==OverwritFormation.PilgrimageRim && across<2
                    ? PeatWorksPalette.PilgrimDust+(across==1?0:4)+variant%4 : PeatWorksPalette.VergeSoil+land*12+variant%12;
            // Possible half-cell pairs: 0→1, 1→0/1/2, 2→1.
            int cut=a==2*across ? 0 : a==2*across+2 ? 4 : 1+b-2*across;
            return PeatWorksPalette.VergeCut+land*20+facing*5+cut;
        }
    }

    internal sealed partial class PeatWorksRelief
    {
        OverwritVerge verge;
        readonly Texture2D scrapedGround=Resources.Load<Texture2D>(FlatPixelOverwritMaterialsCatalog.ResourcePath);
        readonly Texture2D scrapedWear=Resources.Load<Texture2D>(FlatPixelOverwritMaterialsCatalog.WearResourcePath);

        static int PilgrimDamage(Entity owner) => owner.GetPart<DestructiblePart>() is DestructiblePart body
            ? DestructiblePart.DamageBand(body.HP,body.MaxHP) : 0;

        void PaintVerge(int x,int y,in FlatPixelGreyboxCell flat,ref Tile ground,ref Tile front)
        {
            var seen=SeenTerrain.Unknown;
            if(flat.LocalGround && (Frame(ground,scrapedGround,out int slab) && slab<4 || Frame(ground,scrapedWear,out _)))
            {
                ground=At(verge.Floor(x,y));
                seen=SeenTerrain.StoneFloor;
            }
            var owner=flat.Owner;
            if(flat.NativeForeground && Frame(front,scrapedGround,out int i))
            {
                if(owner?.BlueprintName=="OverwritNewGrowth" && i is 4 or 5)
                    front=At(PeatWorksPalette.VergeSprig+((int)verge.Kind-1)*8+Pattern(x,y)%8);
                else if(owner?.BlueprintName=="OverwritPilgrimBench" && i==6)
                    front=At(PeatWorksPalette.PilgrimSeat+PilgrimDamage(owner));
                else if(owner?.BlueprintName=="OverwritWaymarker" && i==7)
                    front=At(PeatWorksPalette.PilgrimPost+PilgrimDamage(owner));
            }
            // The marker becomes ordinary rubble. Share the broken stone
            // frame and leave other occupants and remembered cells alone.
            if(verge.Kind==OverwritFormation.PilgrimageRim && !flat.Remembered &&
                owner?.BlueprintName=="Rubble" && owner.GetPart<RenderPart>() is {Visible:true,RenderString:","} rock &&
                string.IsNullOrEmpty(rock.VisualID) && rock.ParentEntity==owner)
                front=At(PeatWorksPalette.Windbreak+6);
            if(!flat.Remembered && owner?.BlueprintName=="StairsDown" && FieldDescent(owner).HasValue)
                front=At(PeatWorksPalette.Descent);
            Fog.Observe(x,y,seen);
        }
    }
}
