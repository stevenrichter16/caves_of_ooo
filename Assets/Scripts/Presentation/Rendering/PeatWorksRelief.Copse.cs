using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        bool copse;
        readonly Texture2D acidPond=Resources.Load<Texture2D>("Sprites/Environment/acid_pond");

        // This only identifies a formation. Supports still checks the real
        // biome, active graph, site and lair exclusions before painting.
        internal static bool IsCopse(string id)
            => id!=null && id!=OilCut && !SoddenDistrictPlan.IsSupportedZone(id)
                && FormationSelector.For(BiomeType.Sodden,id)==Formation.DrownedCopse;

        static int Wood(int x,int y)
            => PeatWorksPalette.Bole + Pattern(x,y)%PeatWorksPalette.BoleCount*6;

        bool ForestWater(Zone zone,int x,int y,ref Tile ground)
        {
            // Both approved water strips encode *dry* banks in the low
            // four bits. Do not join by consulting remembered neighbors.
            if (!Frame(ground,canal,out int frame) && !Frame(ground,road,out frame)) return false;
            int mask=frame&15;
            int v=Pattern(x,y);
            int slot=PeatWorksPalette.Backwater+mask+16*(v%4);
            if (mask==0)
            {
                slot=PeatWorksPalette.OpenWater+v%12;
                if (SourceAt(zone,x,y-1).kind==Source.Tree
                    && zone.TileState.Get(x,y-1)?.Coatings is { Count:1 } liquid
                    && liquid[0].Id=="water" && liquid[0].Turns==ZoneTileState.Permanent
                    && string.IsNullOrEmpty(liquid[0].ProjectionOwnerId))
                    slot=PeatWorksPalette.Reflection+v%6;
            }
            ground=At(slot);
            return true;
        }

        static bool AcidAt(Zone zone,int x,int y)
        {
            var cell=zone.GetCell(x,y);
            return FlatPixelSoddenTravelCatalog.AcidSurface(zone,cell,out var pool,out _)
                && FlatPixelSoddenTravelCatalog.AcidVisibleUnder(zone,cell,pool,VisibleSource(zone,x,y));
        }

        static int AcidFrame(Zone zone,int x,int y)
        {
            int mask=(AcidAt(zone,x,y-1)?1:0) | (AcidAt(zone,x+1,y)?2:0)
                | (AcidAt(zone,x,y+1)?4:0) | (AcidAt(zone,x-1,y)?8:0);
            return PeatWorksPalette.Sulfur+mask+(Pattern(x,y)%3)*16;
        }

        static bool HasBeam(Entity owner) => owner?.BlueprintName=="FallenBeam" && PlainForm(owner,"|")
            && owner.GetPart<PhysicsPart>() is { Solid:true,Takeable:false,InInventory:null,Equipped:null }
            && owner.HasPart<HandlingPart>() && !owner.HasTag("Creature") && !owner.HasTag("Item")
            && owner.GetPart<DestructiblePart>() is not { Gone:true };

        static int? CopseFrog(Entity owner)
        {
            if (owner==null || !owner.HasTag("Creature") || owner.HasTag("Corpse")) return null;
            return owner.BlueprintName switch
            {
                "Bandfrog" when PlainForm(owner,"f") => PeatWorksPalette.Banded,
                "GinFrog" when PlainForm(owner,"f") => PeatWorksPalette.Gin,
                "Reedfrog" when PlainForm(owner,"f") => PeatWorksPalette.ReedFrog,
                "MawToad" when PlainForm(owner,"t") => PeatWorksPalette.Toad,
                _ => null
            };
        }

        static int? CopsePortrait(Zone zone,Entity owner,int x,int y)
        {
            if (HasBeam(owner)) return PeatWorksPalette.Beam;
            if (owner.BlueprintName=="DeadTree" && Native(zone,x,y,owner)) return Wood(x,y)+4;
            if (owner.BlueprintName=="AcidPool" && AcidAt(zone,x,y)) return AcidFrame(zone,x,y);
            return CopseFrog(owner);
        }
    }
}
