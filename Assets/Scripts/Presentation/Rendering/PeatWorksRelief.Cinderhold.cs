using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Art = CavesOfOoo.Rendering.PeatWorksPalette;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private readonly Texture2D packedRoad = Resources.Load<Texture2D>(FlatPixelBeatingMaterialsCatalog.ResourcePath);

        private static bool IsIronTown(Zone zone)
        {
            if (zone?.ZoneID!=CinderholdCompositionPlan.ZoneID ||
                !FlatPixelSettlementGroundCatalog.IsSupportedZone(zone)) return false;
            var world=WorldLocationContext.For(zone);
            var map=world.WorldMap;
            var poi=map.GetPOI(6,6);
            return map.GetBiome(6,6)==BiomeType.Grovelands && poi?.Name=="Cinderhold"
                && AreaCompositionScope.IsCinderholdSite(poi) && !LairStacks.HasSavedColumn(world,zone.ZoneID);
        }

        // Use only the installed pump's existing public state. Drawing must
        // never open a contract, seed a settlement or reveal a basket's stock.
        private static int PumpFrame(Zone zone)
        {
            var settlements=WorldLocationContext.For(zone)?.SettlementManager;
            if (settlements!=null && settlements.TryGetExistingSite(zone.ZoneID,"Pump",out var site))
            {
                if (site.Stage>=RepairStage.StableRepair) return PeatWorksPalette.HoistWorking;
                if (site.Stage==RepairStage.TemporarilyPurified) return PeatWorksPalette.HoistBound;
            }
            return PeatWorksPalette.HoistBroken;
        }

        private static int? TownSubject(Zone zone,Entity owner)
        {
            if (owner?.GetPart<PhysicsPart>() is not { InInventory:null, Equipped:null } physics ||
                physics.ParentEntity!=owner) return null;
            if (owner.BlueprintName==CinderholdCompositionPlan.WorkshopPorter)
                return PlainForm(owner,"@") && owner.HasPart<BrainPart>() && owner.HasPart<LocalPorterPart>()
                    && owner.HasTag("Creature") && !owner.HasTag("Player") ? PeatWorksPalette.YardPorter : null;
            if (physics.Takeable || owner.HasTag("Creature") || owner.HasTag("Item")) return null;
            return owner.BlueprintName switch
            {
                "MinePump" when physics.Solid && PlainForm(owner,"P")
                    && owner.GetPart<PlaceSiteObjectPart>() is { Place:"Cinderhold", SiteId:"Pump" } pump
                    && pump.ParentEntity==owner => PumpFrame(zone),
                CinderholdCompositionPlan.FireMossPatch when !physics.Solid && PlainForm(owner,"%")
                    && owner.GetPart<HarvestablePart>() is { YieldBlueprint:"FireMoss", Harvested:false } herb
                    && herb.ParentEntity==owner => PeatWorksPalette.HearthMoss,
                "TinkersForge" when PlainForm(owner,"n") && owner.GetPart<ForgePart>()?.ParentEntity==owner &&
                    StationReadiness.Evaluate(owner,zone,"forge",out _)
                    => PeatWorksPalette.ShopForge,
                "SmithAnvil" when PlainForm(owner,"n") => PeatWorksPalette.IronAnvil,
                _ => QuayProp(zone,owner)
            };
        }

        private void PaintIronTown(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Tile detail,out Color tint)
        {
            tint=Color.white;
            var terrain=SeenTerrain.Unknown;
            if (flat.LocalGround)
            {
                if (Frame(ground,packedRoad,out int path) && path is 32 or 33)
                {
                    terrain=SeenTerrain.QuayRoad;
                    ground=At(PeatWorksPalette.HaulFrame(x,y));
                }
                else if (Frame(ground,rooms,out int slab) && slab>=4 && slab<8)
                {
                    terrain=SeenTerrain.StoneFloor;
                    ground=At(PeatWorksPalette.CastFloor+(Pattern(x,y)&3));
                }
                else if (Frame(ground,groveGrass,out _))
                {
                    terrain=SeenTerrain.Grass;
                    ground=At(PeatWorksPalette.ShoulderFrame(x,y));
                }
            }

            var owner=flat.Owner;
            if (front && owner!=null)
            {
                if (owner.BlueprintName=="SandstoneWall" && flat.NativeForeground &&
                    PlainForm(owner,"#") && FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(owner,x,y)>=0)
                {
                    terrain=SeenTerrain.Sandstone;
                    int links=Walls(zone,x,y);
                    int extra=FoundryMasonry(x,y,links);
                    front=extra>=0 ? town.Get(extra) : At(Art.Ashlar(x,y,links));
                    CourtShade[y*Zone.Width+x]=true;
                }
                else if (owner.BlueprintName=="Player" && PlainForm(owner,"@"))
                    front=At(PeatWorksPalette.Traveler);
                else if (owner.BlueprintName=="SariSnake" && PlainForm(owner,"s"))
                    front=At(PeatWorksPalette.Snake);
                else if (PeatWorksFigures.LocalBody(zone,owner) is int body && body!=0)
                    front=At(Art.Residents+body-PeatWorksFigures.Watch);
                else if (ShiftProp(zone,owner,x,y) is int shift)
                {
                    front=town.Get(shift);
                    if(owner.GetPart<PhysicsPart>()?.Solid==true)CourtShade[y*Zone.Width+x]=true;
                }
                else if (TownSubject(zone,owner) is int subject)
                {
                    front=At(subject);
                    if(owner.BlueprintName is "MinePump" or "TinkersForge" or "SmithAnvil")
                        CourtShade[y*Zone.Width+x]=true;
                }
            }

            Fog?.Observe(x,y,terrain);
            if (detail || terrain is SeenTerrain.Unknown or SeenTerrain.Sandstone) return;
            if(zone.TileState.Get(x,y) is not {IsEmpty:false})
            {
                if(terrain==SeenTerrain.QuayRoad)detail=town.Get(Haulage(zone,x,y));
                if(terrain==SeenTerrain.StoneFloor)detail=WorkshopFloor(zone,x,y,owner);
                if(terrain==SeenTerrain.Grass && owner?.BlueprintName=="Grass" &&
                    VisibleSource(zone,x,y+1,"MinePump") is {BlueprintName:"MinePump"} lift &&
                    TownSubject(zone,lift) is int drive && drive is >= Art.HoistBroken and <= Art.HoistWorking)
                    detail=town.Get(Art.IYoke);
            }
            if (detail!=null)return;
            if (IsActor(flat)) { detail=At(PeatWorksPalette.Footing); return; }
            if (!Evening) return;
            for (int dy=-1;dy<=1;dy++)
            for (int dx=-1;dx<=1;dx++)
            {
                var source=SourceAt(zone,x+dx,y+dy);
                if (source.kind!=Source.Lamp) continue;
                detail=At(PeatWorksPalette.Lamp+(1-dy)*3+1-dx);
                tint.a=source.strength;
                return;
            }
        }
    }
}
