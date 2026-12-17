using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class SandstoneRelief
    {
        enum Liquid { Brine, Water, Acid, Mire, Bath, Memory, Tar, Count }
        const int Levels=3, WetFrames=(int)Liquid.Count*Levels*Faces*Masks;
        const int Trace=WetFrames, Dry=Trace+(int)Liquid.Count, BasinCount=Dry+1;

        internal readonly struct Basin
        {
            internal readonly int Index;
            internal readonly string Id;
            internal readonly bool Exposed;

            internal Basin(int index,LiquidPoolPart pool,Entity top)
            {
                Index=index;
                Id=pool.LiquidId;
                Exposed=pool.ParentEntity==top;
            }
        }

        static bool Above(Entity e) => e.HasTag("Creature") || e.HasTag("Player")
            || e.BlueprintName=="CrackedGlowQuartz" || e.GetPart<PhysicsPart>()?.Takeable==true;

        internal static bool OrdinaryFloor(Entity owner) => owner.BlueprintName switch
        {
            "SandstoneFloor" => FlatPixelShallowCavesCatalog.OrdinaryFloor(owner),
            "LimestoneFloor" => FlatPixelLimestoneCavesCatalog.OrdinaryFloor(owner),
            "ShaleFloor" => FlatPixelShaleCavesCatalog.OrdinaryFloor(owner),
            _ => false
        };

        // Only join open, visible pools. The liquid stays on the ground when
        // something steps across it. Neither the floor nor a wall can be a pool.
        static LiquidPoolPart Surface(Zone zone,int x,int y,out Liquid kind)
        {
            kind=Liquid.Count;
            var cell=zone.GetCell(x,y);
            if(cell==null || !cell.IsVisible || !cell.Explored || cell.ParentZone!=zone) return null;
            bool floor=false;
            LiquidPoolPart pool=null;
            foreach(var owner in cell.Occupants)
            {
                if(!FlatPixelFallbackCatalog.CurrentOwner(zone,cell,owner,out var r)) continue;
                if(owner.BlueprintName is "SandstoneFloor" or "LimestoneFloor" or "ShaleFloor")
                {
                    if(floor || !OrdinaryFloor(owner)) return null;
                    floor=true;
                    continue;
                }
                var part=owner.GetPart<LiquidPoolPart>();
                if(part==null)
                {
                    if(!Above(owner)) return null;
                    continue;
                }
                if(pool!=null || part.ParentEntity!=owner || part.Volume<0) return null;
                pool=part;
                if(owner.BlueprintName=="BrinePool")
                {
                    if(!FlatPixelKitchenBrineCatalog.HasBrineBody(owner)) return null;
                    kind=Liquid.Brine;
                    continue;
                }
                var t=owner.GetPart<ThermalPart>();
                var m=owner.GetPart<MaterialPart>();
                if(!owner.HasTag("Terrain") || owner.HasTag("Creature") || owner.HasTag("Item")
                    || owner.GetPart<PhysicsPart>() is not { Solid:false, Takeable:false }
                    || r.RenderString!="~" || !string.IsNullOrEmpty(r.VisualID)
                    || !string.IsNullOrEmpty(r.VisualVariant) || !string.IsNullOrEmpty(r.GlyphVariants)
                    || t?.ParentEntity!=owner || m?.ParentEntity!=owner
                    || !float.IsFinite(t.Temperature) || !float.IsFinite(t.FreezeTemperature)
                    || t.Temperature<=t.FreezeTemperature || owner.HasEffect<FrozenEffect>()
                    || owner.HasEffect<ElectrifiedEffect>()) return null;
                kind=(owner.BlueprintName,part.LiquidId,m.MaterialID) switch
                {
                    ("WaterPuddle","water","Water") => Liquid.Water,
                    ("TarSeep","oil","Tar") when r.ColorString=="&K" && r.RenderLayer==1
                        && owner.GetPart<TileStateSourcePart>()?.EffectiveCoating=="oil" => Liquid.Tar,
                    ("AcidPool","acid","Acid") => Liquid.Acid,
                    ("MirePool","bog-mire","Peat") when owner.GetPart<TileStateSourcePart>()?.EffectiveCoating=="bog-mire" => Liquid.Mire,
                    ("ConvalescencePool","convalessence","Water") => Liquid.Bath,
                    ("MemoryBathPool","memory-bath","Water") => Liquid.Memory,
                    _ => Liquid.Count
                };
            }
            if(!floor || pool==null || kind==Liquid.Count) return null;
            var state=zone.TileState.Get(x,y);
            bool bare=state==null || state.Coatings.Count==0;
            bool matches=kind switch
            {
                Liquid.Brine => FlatPixelKitchenBrineCatalog.IsSoleLiveBrine(state) || (bare && pool.Volume==0),
                Liquid.Mire => FlatPixelSoddenTravelCatalog.IsSoleLiveMire(state) || (bare && pool.Volume==0),
                Liquid.Tar => (bare && pool.Volume==0) || (state?.Coatings.Count==1 && state.Coatings[0].Id=="oil"
                    && state.Coatings[0].Turns>0 && string.IsNullOrEmpty(state.Coatings[0].ProjectionOwnerId)),
                Liquid.Acid => bare || FlatPixelSoddenTravelCatalog.IsSoleAcid(state),
                _ => bare || (state.Coatings.Count==1 && state.Coatings[0].Id==pool.LiquidId
                    && state.Coatings[0].Turns==ZoneTileState.Permanent && string.IsNullOrEmpty(state.Coatings[0].ProjectionOwnerId))
            };
            return matches ? pool : null;
        }

        static bool Joins(Zone zone,int x,int y,Liquid kind)
            => Surface(zone,x,y,out var adjacent) is { Volume:>0 } && adjacent==kind;

        internal static bool TryBasin(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,out Basin basin)
        {
            basin=default;
            if(flat.Remembered || flat.Owner==null || zone.GetCell(x,y).Occupants.Count<2
                || !(flat.Owner.HasPart<LiquidPoolPart>() || Above(flat.Owner))
                || BedFor(zone)==Sheet.None) return false;
            var pool=Surface(zone,x,y,out var kind);
            if(pool==null || zone.GetCell(x,y).GetTopVisibleObject()!=flat.Owner) return false;
            int index;
            if(pool.Volume==0)
            {
                // A remaining coating is a contact hazard, never a full vessel.
                index=zone.TileState.Get(x,y)?.Coatings.Count>0 ? Trace+(int)kind : Dry;
            }
            else
            {
                int mask=(Joins(zone,x-1,y,kind)?West:0) | (Joins(zone,x+1,y,kind)?East:0)
                    | (Joins(zone,x,y-1,kind)?North:0) | (Joins(zone,x,y+1,kind)?South:0);
                int brim=kind switch { Liquid.Brine=>90, Liquid.Tar=>95, Liquid.Water=>120, Liquid.Bath=>80, _=>60 };
                int depth=pool.Volume>=brim ? 0 : pool.Volume<=12 ? 2 : 1;
                index=(((int)kind*Levels+depth)*Faces+Salt(x,y)%Faces)*Masks+mask;
            }
            basin=new Basin(index,pool,flat.Owner);
            return true;
        }

        internal FlatPixelGreyboxCell WithBasin(in FlatPixelGreyboxCell flat,in Basin basin)
            => new FlatPixelGreyboxCell(Frame(basin.Index),basin.Exposed?null:flat.ForegroundTile,
                Color.white,flat.ForegroundColor,flat.Owner,flat.Kind,
                basin.Id=="water"?FlatPixelGreyboxGround.Water:FlatPixelGreyboxGround.Ground,
                false,flat.BlocksMovement,flat.GroundDecorationTile,
                nativeForeground:!basin.Exposed && flat.NativeForeground, localGround:true,
                representedBrine:basin.Id=="brine",representedMire:basin.Id=="bog-mire",
                preserveRenderColorCue:flat.PreserveRenderColorCue,representedAcid:basin.Id=="acid",
                preserveAuthoredNativeColor:flat.PreserveAuthoredNativeColor);

        internal Tile BasinPortrait(Zone zone,int x,int y,in FlatPixelGreyboxCell flat)
            => TryBasin(zone,x,y,flat,out var basin) && basin.Exposed ? Frame(basin.Index) : null;
    }
}
