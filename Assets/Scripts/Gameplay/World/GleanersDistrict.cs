using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Cold generation only: a repair service and a real cellar entrance
    /// in the existing glade. Loaded graphs are never retrofitted. These two small
    /// district zones are retained even after every visible owner is destroyed.</summary>
    public static class GleanersDistrict
    {
        public const string RoleKey="GleanersDistrict.Role";
        public const string SurfaceID=ReferenceGladePlan.ZoneID;
        public const int EntranceX=28, EntranceY=19;
        internal const string LegacyWellFlavor = "Fire clay seals this well's fired lining. A sound lining allows drinking and vessel filling; repairing a split takes two measures of fire clay. The old supply cellar in the western ruin stored repair clay. The reed basin nearby holds only a few drinks; it cannot refill this well.";
        const string WellFlavor = "A sound fired lining holds water for drinking and filling vessels. Repair clay was stored beneath the western ruin. The nearby reed basin holds a separate supply of only a few drinks.";
        const string OpeningNoticeTail = " The kitchen southeast offers one-action healing and bleed treatment in a wrapped field meal, while separate ingredients heal more in total. Its public oven and cot need no repair. Sill lies west, the alembic north, the forge east, and Marrowstye south of the kitchen. Inspect each place for its current condition.";
        static readonly (string blueprint,string role,int x,int y)[] placements=
        {
            ("RepairLinedWell","well",41,8),
            ("StairsDown","stairs",EntranceX,EntranceY),
            ("Signpost","notice",41,10)
        };

        /// <summary>Fixed bounded retention, not generation authority. Retaining
        /// a legacy graph preserves it literally and cannot add new owners.</summary>
        public static bool Retain(string id)=>id==SurfaceID||id==GleanersCellarBuilder.ZoneID;

        public static bool SupportsColumn(OverworldZoneManager manager)
            =>manager?.WorldMap!=null&&manager.WorldMap.GetBiome(11,10)==BiomeType.Spread
                &&manager.WorldMap.GetPOI(11,10)==null&&ReferenceGladeBuilder.SupportsContent(manager.Factory)
                &&GleanersCellarBuilder.SupportsContent(manager.Factory)
                &&placements.All(p=>manager.Factory.Blueprints.ContainsKey(p.blueprint));

        /// <summary>A cellar needs an actual, current surface endpoint and exact
        /// saved route. An address alone must not adopt an old saved glade.</summary>
        public static bool CanBuildCellar(OverworldZoneManager manager)
        {
            if(!SupportsColumn(manager)||!manager.CachedZones.TryGetValue(SurfaceID,out var surface)
                ||surface.ZoneID!=SurfaceID)return false;
            return surface.GetCell(EntranceX,EntranceY).Objects.Any(e=>e.GetProperty(RoleKey)=="stairs"&&e.HasPart<StairsDownPart>())
                &&manager.GetConnections(SurfaceID).Any(c=>c.SourceZoneID==SurfaceID&&c.SourceX==EntranceX&&c.SourceY==EntranceY
                    &&c.TargetZoneID==GleanersCellarBuilder.ZoneID&&c.TargetX==GleanersCellarBuilder.StairsX
                    &&c.TargetY==GleanersCellarBuilder.StairsY&&c.Type=="StairsDown");
        }

        /// <summary>Stage the whole addition before publishing. A cached cellar,
        /// occupied placement, missing dependency or callback mutation preserves
        /// the original glade and registers no route.</summary>
        public static bool TryInstall(Zone zone,OverworldZoneManager manager)
        {
            if(zone?.ZoneID!=SurfaceID||!SupportsColumn(manager)
                ||manager.CachedZones.ContainsKey(SurfaceID)||manager.CachedZones.ContainsKey(GleanersCellarBuilder.ZoneID)
                ||zone.GetReadOnlyEntities().Any(e=>e.GetProperty(RoleKey)!=null))return false;
            bool opening=manager.Exploration?.Enabled==true&&manager.Exploration.Version>=17;
            (string blueprint,string role,int x,int y)[] layout=opening?placements.Concat(new[]{("Wall","crossing",28,17),("Signpost","cellar-lead",29,18)}).ToArray():placements;
            bool Clear()=>layout.All(p=>zone.GetCell(p.x,p.y).Objects.All(e=>e.BlueprintName=="Grass"||e.BlueprintName=="RoadStone"));
            bool CrossingClear()=>!opening||new[]{(27,17),(29,17),(27,16),(28,16),(29,16)}.All(at=>zone.GetCell(at.Item1,at.Item2).Objects.All(e=>e.BlueprintName=="Grass"||e.BlueprintName=="RoadStone"));
            if(!Clear()||!CrossingClear())return Reject(zone,"occupied-placement");
            var original=new HashSet<Entity>(zone.GetReadOnlyEntities());
            var unchanged=SpreadGenerationReceipt.CaptureFinalState(zone,original);
            var ids=new HashSet<string>(original.Select(e=>e.ID));
            var staged=new List<Entity>();var added=new List<Entity>();
            var detachedProofs=new List<Func<bool>>();
            var placedProofs=new List<Func<bool>>();
            bool Authority()=>SupportsColumn(manager)&&!manager.CachedZones.ContainsKey(SurfaceID)
                &&!manager.CachedZones.ContainsKey(GleanersCellarBuilder.ZoneID);
            bool Before()=>Authority()&&unchanged()&&original.SetEquals(zone.GetReadOnlyEntities())&&Clear()&&CrossingClear()
                &&detachedProofs.All(proof=>proof());
            try
            {
                foreach(var p in layout)
                {
                    var e=manager.Factory.CreateEntity(p.blueprint);
                    if(e==null||e.BlueprintName!=p.blueprint||e.SpatialZone!=null||string.IsNullOrEmpty(e.ID)||!ids.Add(e.ID)
                        ||e.Parts.Any(part=>part==null||part.ParentEntity!=e)||e.GetPart<PhysicsPart>() is not PhysicsPart physics
                        ||physics.Takeable||physics.InInventory!=null||physics.Equipped!=null||e.GetPart<RenderPart>()?.Visible!=true
                        ||e.HasPart<SpatialFootprintPart>()||!Before())
                        return Reject(zone,"invalid-staged-owner");
                    e.Properties[RoleKey]=p.role;
                    if(p.role=="well")
                    {
                        var recipe=RepairRecipeRegistry.Get("clay-well-lining");
                        if(e.GetPart<RepairablePart>()?.RecipeId!="clay-well-lining"||e.GetPart<WellPart>()?.IsUsable!=false
                            ||recipe==null||e.Parts.Count(part=>part is RepairablePart)!=1||e.Parts.Count(part=>part is CompositionPart)!=1
                            ||e.GetPart<CompositionPart>()?.Contains(recipe.Composition)!=true)
                            return Reject(zone,"invalid-well");
                        if(manager.Exploration?.Enabled==true && manager.Exploration.Version>=11 && !ConnectedSpreadProgress.BindRepair(e,manager.Exploration.WorldKey))return Reject(zone,"invalid-well-origin");
                        e.GetPart<RenderPart>().DisplayName="gleaners' lined well";
                        Describe(e, opening && manager.Exploration.Version >= 26 ? WellFlavor : LegacyWellFlavor);
                    }
                    else if(p.role=="stairs")
                    {
                        if(!e.HasPart<StairsDownPart>()||physics.Solid||e.HasTag("Solid"))return Reject(zone,"invalid-stair");
                        e.GetPart<RenderPart>().DisplayName="steps to the gleaners' supply cellar";
                        Describe(e,"Worn steps lead to the gleaners' old supply store. Clay for the cracked well was kept below. Scratching travels up the nearer passage; a longer service passage runs around the store. The landing remains the way back.");
                    }
                    else if(p.role=="crossing")
                    {
                        if(!physics.Solid||!e.HasTag("Solid")||!e.HasPart<DestructiblePart>())return Reject(zone,"invalid-crossing");
                        SpreadExplorationWorksites.DressLowCrossing(e);
                        e.GetPart<RenderPart>().DisplayName="worn crossing wall";
                        Describe(e,"A low wall with worn footing on either side. Vault crosses two cells when the landing is clear. A gap here could shorten a carrier's walk around the ruin. If the loading marker is in use, check its current fare. A trapped store once stood one stretch south of this glade. These old marks do not promise surviving supplies.");
                    }
                    else if(p.role=="cellar-lead")
                    {
                        e.GetPart<RenderPart>().DisplayName="ditchkeepers' cellar signpost";
                        Describe(e,"Scratching in the broad passage. Take the service passage if you want to give it a wide berth. The ditchkeepers kept repair clay and a book of crossing tricks below.");
                        e.Properties[ExaminablePart.NotesKey] =
                            "Read Ditchkeepers' Footwork to learn Vault. Try it across the worn wall beside the steps, or walk around either end.";
                        const string yard = "Overworld.11.11.0";
                        if (opening && manager.Exploration.Version >= 26
                            && manager.Exploration.TryGetPlacement(manager, yard, out var entry)
                            && entry.Family == SpreadExplorationFamily.TrappersStore
                            && manager.Exploration.DispositionFor(yard) != 1)
                            e.Properties[ExaminablePart.NotesKey] +=
                                "\n\nOld dispatch tally\nOne load of frost lichen from the trappers' yard, one stretch south of here. Lost a boot to the teeth. Next time, cut a wedge from the beam."
                                + (SillCourtComposition.MatchesSite(manager, WorldMap.StartingZoneID)
                                    ? " Our last hatchet came from the smithy north of Sill's well, opposite the larder."
                                    : " Bring a hatchet.");
                    }
                    else
                    {
                        e.GetPart<RenderPart>().DisplayName="gleaners' notice board";
                        string text="WELL LINING SPLIT. Two measures of fire clay needed. Stores below the western ruin; leave the landing clear. A second hand adds: the field alembic is one stretch north, the forge one east. Frost lichen can be brewed into a freezing coating and used to quench a melee weapon at a forge, at a cost to its durability. Put the weapon in your pack first. Sill is west; the wayside kitchen is southeast. Marrowstye's receiving hall lies one stretch farther south from the kitchen.";
                        if(manager.Exploration?.Enabled==true && manager.Exploration.Version>=11)
                            text+=" Another hand notes: the kitchen's batch pan also needs two measures of fire clay, for wrapped field meals. Its public oven and cot need no repair. Clay spent there cannot line this well until more is found.";
                        if (opening) text = OpeningNotice(manager, e);
                        Describe(e,text);
                    }
                    staged.Add(e);
                    detachedProofs.Add(SpreadGenerationReceipt.CaptureDetachedState(e));
                }
                if(!Before())return Reject(zone,"changed-before-publication");
                for(int i=0;i<staged.Count;i++)
                {
                    if(!Authority()||!unchanged()||!original.Concat(added).ToHashSet().SetEquals(zone.GetReadOnlyEntities())
                        ||!placedProofs.All(proof=>proof())||!detachedProofs.Skip(i).All(proof=>proof()))return Reject(zone,"changed-during-publication");
                    var p=layout[i];if(!zone.AddEntity(staged[i],p.x,p.y))return Reject(zone,"placement-refused");added.Add(staged[i]);
                    placedProofs.Add(SpreadGenerationReceipt.CaptureFinalState(zone,new[]{staged[i]}));
                }
                if(!Authority()||!unchanged()||!original.Concat(added).ToHashSet().SetEquals(zone.GetReadOnlyEntities())
                    ||!placedProofs.All(proof=>proof()))return Reject(zone,"changed-after-publication");
                manager.RegisterConnection(new ZoneConnection{SourceZoneID=SurfaceID,SourceX=EntranceX,SourceY=EntranceY,
                    TargetZoneID=GleanersCellarBuilder.ZoneID,TargetX=GleanersCellarBuilder.StairsX,TargetY=GleanersCellarBuilder.StairsY,Type="StairsDown"});
                added.Clear();
                Diag.Record("worldgen","GleanersDistrictInstalled",payload:new{zoneId=zone.ZoneID,cellar=GleanersCellarBuilder.ZoneID});
                return true;
            }
            catch(Exception error){return Reject(zone,"staging-"+error.GetType().Name);}
            finally{foreach(var e in added)if(e.SpatialZone==zone)zone.RemoveEntity(e);}
        }
        static string OpeningNotice(OverworldZoneManager manager, Entity sign)
        {
            const string cellar = "Crossing tricks and repair clay were stored below the western ruin.";
            var plan = manager.Exploration;
            if (plan.Version < 26)
                return cellar + " This well and the kitchen's batch pan each need two measures of fire clay; keep them if neither suits your next trip." + OpeningNoticeTail;

            // A historical lead from the placement plan. Never instantiate the kitchen
            // to inspect the cook, the pan or today's stock.
            var well = RepairRecipeRegistry.Get("clay-well-lining");
            bool Planned(string zoneId, SpreadExplorationFamily family) =>
                plan.TryGetPlacement(manager, zoneId, out var entry) && entry.Family == family
                && plan.DispositionFor(zoneId) != 1;
            var pan = Planned(KitchenBatchPart.KitchenZoneID, SpreadExplorationFamily.WaysideKitchen)
                ? RepairRecipeRegistry.Get("clay-batch-pan") : null;
            string wellBill = RepairablePart.FormatBill(well);
            string panBill = pan == null ? null : RepairablePart.FormatBill(pan);
            string needs = wellBill == panBill
                ? " The well and the kitchen's batch pan each need " + wellBill + "."
                : " The well needs " + wellBill + "." + (panBill == null ? "" : " The kitchen's batch pan needs " + panBill + ".");
            sign.Properties[ExaminablePart.NotesKey] =
                "The old store lies under the western ruin, past the low wall. The service passage skirts the broad one. Look for Ditchkeepers' Footwork, a manual for crossing ditches."
                + "\n\n" + needs.TrimStart()
                + (pan == null ? "" : " Bring two emberwheat, one claspbean pulp and two drams for a wrapped field meal. It heals and stops ordinary bleeding in one action. Toast the grain yourself for more healing on average and apply the pulp separately. The public oven and cot need no repair.")
                + (Planned(SpreadExplorationWorksites.NorthWorksZoneID, SpreadExplorationFamily.FieldAlembic) ? "\nThe field alembic is one stretch north." : "")
                + (Planned("Overworld.12.10.0", SpreadExplorationFamily.TemperingShelter) ? "\nThe forge is one stretch east." : "");
            string front = "Fire clay stored below the west ruin. "
                + (well.Quantity == 2 ? "Two measures" : wellBill)
                + " for the split well lining. Scratching in the broad passage again.";
            return pan == null ? front : front +
                "\n\nIn a cramped second hand\nOrven could use "
                + (pan.Quantity == 2 ? "two" : panBill)
                + " for his pan. Kitchen one stretch southeast. The oven's yours either way.";
        }

        // A local direction scratched in the stone, never a report of an
        // unseen repair. Older glades need no new scenery or saved flags.
        internal static string BasinInscription(Entity basin, Zone zone)
        {
            if (!ReferenceGladePlan.IsActive(zone)) return "";
            var origin = zone.GetEntityCell(basin);
            if (origin == null) return "";
            foreach (var well in zone.GetReadOnlyEntitiesWithPart<WellPart>())
                if (well.GetPart<WellPart>() is { Stock: -1 } supply && supply.ParentEntity == well
                    && !well.HasPart<LiquidPoolPart>() && ResolveWellFlavor(well) == WellFlavor
                    && zone.GetEntityCell(well).X > origin.X)
                    return " Cut into the rim: ‘For a second flask, try the well east of here. A sound lining holds for every draw.’";
            return "";
        }

        internal static string ResolveWellFlavor(Entity owner)
        {
            var well = owner.SpatialZone;
            var repair = owner.GetPart<RepairablePart>();
            return owner.BlueprintName == "RepairLinedWell" && owner.GetProperty(RoleKey) == "well"
                && repair?.ParentEntity == owner && !repair.PortableEquipment && repair.RecipeId == "clay-well-lining"
                && well?.ZoneID == SurfaceID && well.GetEntityCell(owner)?.Objects.Contains(owner) == true
                ? WellFlavor : LegacyWellFlavor;
        }

        static void Describe(Entity e,string text)
        {
            var part=e.GetPart<ExaminablePart>();if(part==null){part=new ExaminablePart();e.AddPart(part);}part.Text=text;
        }
        static bool Reject(Zone zone,string reason)
        {Diag.Record("worldgen","GleanersDistrictRejected",payload:new{zoneId=zone?.ZoneID,reason});return false;}
    }
}
