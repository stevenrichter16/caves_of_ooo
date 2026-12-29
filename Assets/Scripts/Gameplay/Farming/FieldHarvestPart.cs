using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>A finite gleaning from a standing field row. Unlike mineral or
    /// corpse harvesting, the native owner remains as cut stubble. Public fields
    /// are saved by the normal Part reflection path; no growth clock is attached.</summary>
    public sealed class FieldHarvestPart : Part, IDescribeQuickWorldState, IMarksActionCells
    {
        public override string Name => "FieldHarvest";
        public bool Harvested;
        public string YieldBlueprint = "Emberwheat";
        public int YieldCount = 1;
        internal const string LooseSeed = "EmberwheatSeed";
        const string Strip = "StripSeed|";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;

        // Only a live wild gleaning. The old row's Harvested flag pays for
        // either output, including after loading a world from before this rule.
        internal static bool WildField(Zone zone)
        {
            if (!SpreadCompositionPlan.IsWildernessZone(zone?.ZoneID) || zone.ZoneID == ReferenceGladePlan.ZoneID)
                return false;
            var world = WorldLocationContext.For(zone);
            if (world?.WorldMap == null || world.ActiveZone != zone
                || !world.CachedZones.TryGetValue(zone.ZoneID, out var current) || current != zone) return false;
            var p = WorldMap.FromZoneID(zone.ZoneID);
            return world.WorldMap.GetBiome(p.x,p.y) == BiomeType.Spread && world.WorldMap.GetPOI(p.x,p.y) == null
                && !LairStacks.HasSavedColumn(world, zone.ZoneID);
        }

        internal int SeedYear(Zone zone, bool observed)
        {
            var row = ParentEntity;
            if (Harvested || YieldBlueprint != "Emberwheat" || YieldCount != 1 || row?.BlueprintName != "RipeCropRow"
                || row.GetPart<FieldHarvestPart>() != this || !row.HasTag("Terrain") || !row.HasTag("Vegetation")
                || row.GetPart<PhysicsPart>() is not { Solid:false, Takeable:false }
                || row.HasPart<CultivatedSoilPart>() || row.HasPart<SpatialFootprintPart>() || row.HasTag("Creature")
                || SecondExplorationActions.Special(row) || LocalPorterReservationPart.Blocks(row)
                || !WildField(zone) || !WorldResourceActions.Ground(row,zone)) return 0;
            var cell = zone.GetEntityCell(row);
            if (cell.IsInterior || cell.HasObjectWithPart<LiquidPoolPart>() || cell.HasObjectWithPart<CropPart>()
                || zone.TileState.Get(cell.X,cell.Y) is { IsEmpty:false }
                || observed && !WorldResourceActions.DisclosedGroundOccupant(row,zone,cell)) return 0;
            var now = RegionalWeather.Current(zone,WorldClock.CurrentTick,RegionalWeather.PolicyVersion);
            return now.Valid && now.Season == 2 ? 1 + now.Window/RegionalWeather.CycleWindows : 0;
        }

        public string DescribeState(DescribeContext context) =>
            context?.Owner == ParentEntity && context != null && SeedYear(context.Zone,true) > 0
                ? "Cut one sheaf or strip one seed to plant. A grazing reedback shakes a seed loose." : null;
        string SeedCommand(int year) => Strip + ParentEntity.ID + "|" + year;
        public bool OwnsInventoryReceipt(string command) =>
            command != null && command.StartsWith(Strip,StringComparison.Ordinal);

        public override bool HandleEvent(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone;
            if (e.ID == "GetInventoryActions")
            {
                zone ??= actor?.SpatialZone;
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (!Harvested)
                {
                    string crop = ParentEntity.ContentFactory?.GetBlueprintDisplayName(YieldBlueprint) ?? "grain";
                    int year = SeedYear(zone,true);
                    actions?.AddActionWithHint("Harvest", year > 0 ? "cut one emberwheat sheaf" : "harvest into your pack", "Harvest",
                        $"Cut the row for {YieldCount} × {crop}. Stubble stays planted and any grain that won't fit falls here.", 'h', 20);
                    if (year > 0 && WorldResourceActions.Nearby(actor,ParentEntity,zone))
                        actions?.AddActionWithHint("StripSeed","strip one emberwheat seed",SeedCommand(year),
                            "Take one seed for planting. This spends the whole row. If your pack is full, the seed falls here.",
                            's',19,time:ActionTime.OneAction);
                }
                if (FieldworkActions.CanPrepare(actor, this, zone)) actions?.AddAction("PrepareFieldBed", "prepare cut stubble for planting", "PrepareFieldBed", '\0', 19);
                return true;
            }
            if (e.ID != "InventoryAction") return true;
            string command = e.GetStringParameter("Command");
            var tx = e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction");
            if (OwnsInventoryReceipt(command))
            {
                int year = SeedYear(zone,true);
                if (year <= 0 || command != SeedCommand(year) || e.GetParameter<Entity>("Item") != ParentEntity
                    || !FieldHarvestService.TryHarvest(actor,this,zone,tx,year)) return true;
                e.Handled = true;
                return false;
            }
            bool success = command == "Harvest" ? FieldHarvestService.TryHarvest(actor, this, zone, tx)
                : command == "PrepareFieldBed" && FieldworkActions.Prepare(actor, this, zone, tx);
            if (!success) return true; e.Handled = true; return false;
        }

        // The grazer verified both rows and spent its single meal. Commit the
        // stubble before creating a seed so no callback can harvest twice.
        internal void ConsumeByGrazer()
        {
            var zone = ParentEntity.SpatialZone;
            var row = zone?.GetEntityCell(ParentEntity);
            bool shed = SeedYear(zone,false) > 0;
            SetStubble();
            if (shed)
            {
                var seed = ParentEntity.ContentFactory?.CreateEntity(LooseSeed);
                if (FieldHarvestService.PlantableSeed(seed) && Harvested && ParentEntity.GetPart<FieldHarvestPart>() == this
                    && zone.GetEntityCell(ParentEntity) == row && zone.AddEntity(seed,row.X,row.Y)
                    && WorldResourceActions.DisclosedGroundOccupant(seed,zone,row))
                    MessageLog.Add("An emberwheat seed falls into the stubble.");
            }
            if (row != null) ZoneRenderHooks.MarkCellDirty(row.X, row.Y, "FieldGrazed");
        }

        internal void SetStubble()
        {
            Harvested = true;
            var render = ParentEntity.GetPart<RenderPart>();
            if (render != null)
            {
                render.DisplayName = "cut emberwheat row";
                render.RenderString = "\"";
                render.ColorString = "&w";
            }
            var examine = ParentEntity.GetPart<ExaminablePart>();
            if (examine != null) examine.Text = "Cut emberwheat stubble in an old field strip. The grain has already been gathered.";
        }

        private bool Reject(Entity actor, string reason)
        {
            if (Diag.IsChannelEnabled("loot")) Diag.Record("loot", "FieldHarvestRejected", actor: actor,
                target: ParentEntity, payload: new { reason });
            return true;
        }
    }
}
