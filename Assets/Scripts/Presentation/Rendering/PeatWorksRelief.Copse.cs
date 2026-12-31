using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        bool copse,marsh;

        internal static bool OpenFen(Zone zone)
            => FlatPixelSoddenTravelCatalog.IsSupportedZone(zone) && IsMarsh(zone.ZoneID);

        // All ordinary surfaces share water, grass, people and fog. The
        // travel catalog still owns actual zone and lair admission.
        internal static bool IsMarsh(string id)
            => id!=OilCut && SoddenCompositionPlan.IsWildernessZone(id) && !SoddenDistrictPlan.IsSupportedZone(id)
                && FormationSelector.For(BiomeType.Sodden,id) is Formation.DrownedCopse or Formation.ReedMaze
                    or Formation.OpenMire or Formation.PeatCuts or Formation.BogFace or Formation.Causeway;
        readonly Texture2D acidPond=Resources.Load<Texture2D>("Sprites/Environment/acid_pond");

        // This only identifies a formation. Supports still checks the real
        // biome, active graph, site and lair exclusions before painting.
        internal static bool IsCopse(string id)
            => id!=null && id!=OilCut && id!=Spivenor && !SoddenDistrictPlan.IsSupportedZone(id)
                && FormationSelector.For(BiomeType.Sodden,id)==Formation.DrownedCopse;

        // Scatter leaves two cells clear around each trunk. Run four
        // plots of 3x3 across by three down, slipping one column west
        // per band. Start a fresh band at the additional low lane (y=10).
        // Use the next digit of the zone hash after the formation roll.
        // Neither a neighboring felling nor a sight change rerolls a tree.
        internal static int BoleShape(string zoneID,int x,int y)
        {
            const int count=PeatWorksPalette.BoleCount;
            int offset=FormationSelector.StableIndex(zoneID,count*count)/count;
            int band=(y+2)/3;
            int plot=(x+band)/3+4*band;
            return (5*plot+offset)%count;
        }

        static int Wood(Zone zone,int x,int y)
            => PeatWorksPalette.Bole + BoleShape(zone.ZoneID,x,y)*6;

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

        // A wayside is made of individual objects. A slate can be carried away,
        // the post can break, and the steps can have water beneath them.
        // Use this same lookup for the visible world and the Examine reader.
        static int? FerryBody(Entity owner)
        {
            if (owner?.GetPart<PhysicsPart>() is not { InInventory:null, Equipped:null } body
                || body.ParentEntity!=owner || owner.HasTag("Creature") || owner.HasTag("Player")
                || owner.GetPart<DestructiblePart>() is { Gone:true }) return null;
            return owner.BlueprintName switch
            {
                // A fallen animal must read differently from a living one.
                // No hint about harvestability, loot or cause of death.
                "CreatureCorpse" when owner.HasTag("Corpse") && PlainForm(owner,"%")
                    && !string.IsNullOrWhiteSpace(owner.GetProperty("SourceID"))
                    => owner.GetProperty("SourceBlueprint") switch
                    {
                        "MawToad" or "Bandfrog" or "Reedfrog" or "GinFrog" => PeatWorksPalette.FrogRemains,
                        "SariSnake" => PeatWorksPalette.FallenSnake,
                        _ => null
                    },
                "BoatHookPost" when body.Solid && PlainForm(owner,"|") => PeatWorksPalette.LandingPost,
                "WaysiteNoteFerrySlate1" or "WaysiteNoteFerrySlate2" when PlainForm(owner,"?")
                    && owner.GetPart<ReadableDocumentPart>()?.ParentEntity==owner => PeatWorksPalette.FerrySlate,
                "Bedroll" when PlainForm(owner,"=") && owner.GetPart<BedPart>()?.ParentEntity==owner
                    => PeatWorksPalette.Oilcloth,
                "Campfire" when FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(owner)
                    => PeatWorksPalette.WoodFire,
                "StairsDown" when PlainForm(owner,">") && owner.HasTag("StairsDown") && !owner.HasTag("StairsUp")
                    && owner.GetPart<StairsDownPart>()?.ParentEntity==owner => PeatWorksPalette.WoodSteps,
                _ => null
            };
        }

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

        static int? MarshPortrait(Zone zone,Entity owner,int x,int y)
        {
            if (FerryBody(owner) is int prop) return prop;
            if (HasBeam(owner)) return PeatWorksPalette.Beam;
            if (owner.BlueprintName=="DeadTree" && Native(zone,x,y,owner))
                return IsCopse(zone.ZoneID) ? Wood(zone,x,y)+4 : Snag(x,y,TimberOffset(zone))+PeatWorksPalette.Root;
            if (owner.BlueprintName=="AcidPool" && AcidAt(zone,x,y)) return AcidFrame(zone,x,y);
            return CopseFrog(owner);
        }
    }
}
