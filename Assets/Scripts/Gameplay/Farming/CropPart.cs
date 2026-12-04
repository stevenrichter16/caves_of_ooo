using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A planted crop growing in a zone cell. Data-driven via blueprint
    /// params (all public fields — EntityFactory reflection sets them,
    /// and SaveSystem's Tier-3 <c>WritePublicFields</c> round-trips them
    /// automatically). See <c>Docs/CROPS-WATERING-GRIMOIRE.md</c>.
    ///
    /// <para><b>Growth model:</b> 0 (seed) and 1 (sprout) advance only
    /// while moist. Legacy crops then drop produce automatically. Opt-in
    /// <see cref="HarvestAtMaturity"/> crops remain at 2 (ripe) until the
    /// player harvests them. Moisture still dries after ripening, but the
    /// harvest does not spoil. CropSystem owns all growth/moisture ticks;
    /// this Part owns the explicit harvest event and saved definition.</para>
    ///
    /// <para><b>Wet-soil visual:</b> while moist, the crop's own
    /// <see cref="RenderPart.BackgroundColor"/> is set to
    /// <see cref="WET_SOIL_BG"/> — the renderer paints it as a solid
    /// block behind the glyph, auto-darkened
    /// (<c>QudColorParser.DarkenForBackground</c>, ZoneRenderer.cs:933),
    /// which reads as dark wet earth around the plant. The renderer only
    /// ever paints the TOP visible entity per cell, so darkening the
    /// terrain entity underneath would be invisible — the bg block on
    /// the crop itself is the correct mechanism (see the plan doc's
    /// correction C2). Crop blueprints must not author their own
    /// BackgroundColor: dry-out "restores" by clearing to empty.</para>
    /// </summary>
    public class CropPart : Part
    {
        public override string Name => "Crop";

        /// <summary>Background color code applied while moist. `^w`
        /// (brown) renders as a dark wet-earth block behind the crop
        /// glyph after the renderer's automatic background darkening.</summary>
        public const string WET_SOIL_BG = "^w";

        /// <summary>0 = seed, 1 = sprout. Completing stage 1 converts
        /// the crop into produce, or enters standing ripe stage 2 when
        /// HarvestAtMaturity is enabled (handled by CropSystem).</summary>
        public int GrowthStage = 0;

        /// <summary>Ticks of growth accumulated inside the current stage.
        /// Only advances while moist.</summary>
        public int TicksInStage = 0;

        /// <summary>Ticks required to complete each stage. Blueprint
        /// param. Each authored unit now takes ten elapsed world ticks;
        /// direct OnTickEnd fixture drivers still advance one unit.</summary>
        public int TicksPerStage = 20;

        /// <summary>Remaining moisture. Growth advances and moisture
        /// decrements only while &gt; 0 (both in CropSystem's tick).</summary>
        public int MoistureTicks = 0;

        /// <summary>Zero identifies an unstamped legacy/new owner. Versioned
        /// public fields survive the existing reflection save stream.</summary>
        public int GrowthTimingVersion;
        /// <summary>Last reconciled saved world tick. Legacy crops begin at the
        /// restored current tick, never at a guessed historical planting time.</summary>
        public int LastGrowthWorldTick = -1;
        /// <summary>Elapsed wet world ticks toward the next authored unit,
        /// 0..9. Preserved by wet top-ups; discarded when moisture expires.</summary>
        public int GrowthWetTickRemainder;
        public int LastNaturalRainWorldTick = -1;

        /// <summary>CSV of one glyph per stage, e.g. ".,τ". Parsed
        /// leniently: whitespace-trimmed, first char of each entry.</summary>
        public string StageGlyphsRaw = "";

        /// <summary>CSV of one color code per stage, e.g. "&amp;w,&amp;g".</summary>
        public string StageColorsRaw = "";

        /// <summary>Produce blueprint spawned when the sprout stage
        /// completes (legacy) or is harvested (cultivated).</summary>
        public string YieldBlueprint = "";

        /// <summary>How many produce items drop at maturity.</summary>
        public int YieldCount = 1;

        /// <summary>Opt-in cultivated crops remain at stage 2 until harvested.
        /// False preserves the original seed/sprout/automatic-drop lifecycle.</summary>
        public bool HarvestAtMaturity;
        /// <summary>Optional real seed blueprint and units returned alongside
        /// produce. Only the opt-in cultivated harvest uses these saved fields.</summary>
        public string SeedYieldBlueprint = "";
        public int SeedYieldCount;
        /// <summary>Saved once-only preparation; compost changes stage length, never time or moisture.</summary>
        public bool Composted;

        internal const string PickCommand = "PickRipeProduce";

        // Species rules come from content, so previously saved plants and freshly
        // planted seeds share the same capability. Keep custom yield recipes intact.
        internal bool SupportsRootedPicking
        {
            get
            {
                if (!HarvestAtMaturity || YieldCount <= 0 || SeedYieldCount <= 0
                    || YieldCount > CropYieldService.MaximumYieldUnits - SeedYieldCount) return false;
                var species = BiomeCropCatalog.ByBlueprint(ParentEntity?.BlueprintName);
                return species?.RegrowsAfterPicking == true && species.CropBlueprint == ParentEntity.BlueprintName
                    && species.YieldBlueprint == YieldBlueprint && species.SeedBlueprint == SeedYieldBlueprint;
            }
        }

        internal bool CanPick(Entity actor, Zone zone)
        {
            return GrowthStage == 2 && SupportsRootedPicking && zone == SettlementRuntime.ActiveZone
                && CropTime.IsCurrentOwner(this, zone) && WorldResourceActions.Nearby(actor, ParentEntity, zone)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && zone.GetEntityCell(ParentEntity).IsVisible && ParentEntity.GetPart<RenderPart>()?.Visible == true;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var queryingActor = e.GetParameter<Entity>("Actor");
                CultivationPreparationService.AddActions(queryingActor, this, PreparationActions.ZoneFor(e, queryingActor), e.GetParameter<InventoryActionList>("Actions"));
                CropWateringService.AddActions(queryingActor, ParentEntity,
                    e.GetParameter<Zone>("Zone") ?? queryingActor?.SpatialZone ?? SettlementRuntime.ActiveZone,
                    e.GetParameter<InventoryActionList>("Actions"));
                var queryingZone = e.GetParameter<Zone>("Zone") ?? queryingActor?.SpatialZone ?? SettlementRuntime.ActiveZone;
                if (FieldworkActions.CanClear(queryingActor, this, queryingZone))
                    e.GetParameter<InventoryActionList>("Actions")?.AddAction("ClearCrop",
                        LocalGatheringClaims.WarningFor(queryingActor, ParentEntity, queryingZone) != null ? "clear young crop (Nella's tied reserve; no yield)" : "clear young crop (no yield)", "ClearCrop", '\0', 18);
                if (HarvestAtMaturity && GrowthStage == 2)
                {
                    string warning = LocalGatheringClaims.WarningFor(queryingActor, ParentEntity, queryingZone) == null
                        ? "" : " (Nella's tied reserve)";
                    var actions = e.GetParameter<InventoryActionList>("Actions");
                    bool rooted = SupportsRootedPicking;
                    bool pitchpod = rooted && ParentEntity.BlueprintName == "PitchpodCrop" && TicksPerStage > 0
                        && YieldBlueprint == "PitchpodResin" && SeedYieldBlueprint == "PitchpodSeed"
                        && HasVisibleGrowth(queryingZone, e.GetParameter<Cell>("WorldMenuCell") ?? queryingZone?.GetEntityCell(ParentEntity));
                    string harvest = pitchpod ? $"{YieldCount} resin and {SeedYieldCount} {(SeedYieldCount == 1 ? "seed" : "seeds")}" : null;
                    actions?.AddActionWithHint("Harvest", (rooted ? "uproot for produce and seed" : "harvest") + warning, "HarvestCultivatedCrop",
                        pitchpod ? $"{harvest} fall on the ground. The plant is uprooted." : "", 'h', 20);
                    actions?.AddActionWithHint("GatherCrop", (rooted ? "uproot and gather into pack" : "gather into pack") + warning, "GatherCrop",
                        pitchpod ? $"Uproot for {harvest}. What fits goes in your pack. The rest stays on the ground." : "", '\0', 19);
                    if (CanPick(queryingActor, queryingZone))
                        actions?.AddActionWithHint(PickCommand, "pick one and leave the roots" + warning, PickCommand,
                            pitchpod ? $"1 resin drops here. Roots fruit again after {TicksPerStage} moist {(TicksPerStage == 1 ? "round" : "rounds")}. Uproot now for {harvest}." : "", '\0', 21);
                }
                return true;
            }
            if (e.ID == "InventoryAction" && CultivationPreparationService.Handle(e, this))
            { e.Handled = true; return false; }
            if (e.ID == "InventoryAction" && CropWateringService.IsCommand(e.GetStringParameter("Command")))
            {
                if (!CropWateringService.TryWater(e.GetParameter<Entity>("Actor"), ParentEntity,
                    e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone,
                    e.GetStringParameter("Command"), e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true;
                return false;
            }
            if (e.ID == "InventoryAction" && e.GetStringParameter("Command") == "ClearCrop")
            {
                if (!FieldworkActions.Clear(e.GetParameter<Entity>("Actor"), this, e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone,
                    e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true; return false;
            }
            if (e.ID != "InventoryAction") return true;
            string command = e.GetStringParameter("Command");
            if (command != "HarvestCultivatedCrop" && command != "GatherCrop" && command != PickCommand) return true;
            var actor = e.GetParameter<Entity>("Actor");
            if (actor == null) return true;
            var zone = e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone;
            if (command == PickCommand && !CanPick(actor, zone)) return true;
            if ((command == PickCommand || TurnManager.Active != null) && !CropTime.Reconcile(this, zone, WorldClock.CurrentTick)) return true;
            var mode = command == PickCommand ? CropHarvestMode.Pick : command == "GatherCrop" ? CropHarvestMode.Gather : CropHarvestMode.Full;
            if (!CropYieldService.TryRelease(this, zone, actor, e.GetParameter<InventoryTransaction>("InventoryTransaction"), mode)) return true;
            e.Handled = true;
            return false;
        }


        /// <summary>
        /// Water this crop: top-up semantics — moisture becomes
        /// max(current, <paramref name="ticks"/>), never additive (two
        /// casts don't stack to 80). Applies the wet-soil background and
        /// repaints the cell. Idempotent under repeat watering.
        /// </summary>
        public void Water(int ticks)
        {
            if (ticks <= 0) return;
            // Settle old water before adding any new supply. Detached blueprint
            // setup and direct fixtures have no elapsed physical interval.
            var zone = ParentEntity?.SpatialZone;
            if (zone != null && TurnManager.Active != null)
            {
                if (!CropTime.Reconcile(this, zone, WorldClock.CurrentTick)
                    || !CropTime.IsCurrentOwner(this, zone)) return;
            }
            ApplyWater(ticks);
        }

        internal void ApplyWater(int ticks)
        {
            if (ticks > MoistureTicks)
                MoistureTicks = ticks;

            var render = ParentEntity?.GetPart<RenderPart>();
            if (render != null && render.BackgroundColor != WET_SOIL_BG)
            {
                render.BackgroundColor = WET_SOIL_BG;
                MarkOwnCellDirty("CropWatered");
            }

            if (Diag.IsChannelEnabled("crop"))
                Diag.Record("crop", "CropWatered", target: ParentEntity,
                    payload: new { moistureTicks = MoistureTicks });
        }

        /// <summary>
        /// Dry out: clear the wet-soil background and repaint. Called by
        /// CropSystem exactly once, when MoistureTicks reaches 0.
        /// </summary>
        public void OnDriedOut()
        {
            var render = ParentEntity?.GetPart<RenderPart>();
            if (render != null && !string.IsNullOrEmpty(render.BackgroundColor))
            {
                render.BackgroundColor = "";
                MarkOwnCellDirty("SoilDried");
            }

            if (Diag.IsChannelEnabled("crop"))
                Diag.Record("crop", "SoilDried", target: ParentEntity);
        }

        /// <summary>Glyph for a given stage from the CSV, or '\0' when
        /// the CSV has no usable entry for that stage (caller keeps the
        /// current glyph).</summary>
        public char GlyphForStage(int stage)
        {
            string entry = CsvEntry(StageGlyphsRaw, stage);
            return string.IsNullOrEmpty(entry) ? '\0' : entry[0];
        }

        /// <summary>Color code for a given stage from the CSV, or null
        /// when absent (caller keeps the current color).</summary>
        public string ColorForStage(int stage)
        {
            string entry = CsvEntry(StageColorsRaw, stage);
            return string.IsNullOrEmpty(entry) ? null : entry;
        }

        private static string CsvEntry(string csv, int index)
        {
            if (string.IsNullOrEmpty(csv) || index < 0) return null;
            string[] parts = csv.Split(',');
            if (index >= parts.Length) return null;
            return parts[index].Trim();
        }

        // Both Examine and action hints disclose live growth only for the selected physical crop.
        private bool HasVisibleGrowth(Zone zone, Cell cell)
        {
            var owner = ParentEntity;
            if (owner == null || !ReferenceEquals(owner.GetPart<CropPart>(), this)
                || zone == null || !ReferenceEquals(SettlementRuntime.ActiveZone, zone)
                || cell == null || cell.ParentZone != zone || !cell.IsVisible
                || owner.SpatialZone != zone || !ReferenceEquals(zone.GetEntityCell(owner), cell)
                || !cell.Objects.Contains(owner) || GrowthStage < 0 || GrowthStage > (HarvestAtMaturity ? 2 : 1)
                || MoistureTicks < 0 || TicksPerStage <= 0 || TicksInStage < 0)
                return false;
            var render = owner.GetPart<RenderPart>();
            var physics = owner.GetPart<PhysicsPart>();
            return render?.ParentEntity == owner && render.Visible
                && physics?.ParentEntity == owner && physics.InInventory == null && physics.Equipped == null;
        }

        internal string DescribeGrowth(Zone zone, Cell cell)
        {
            if (!HasVisibleGrowth(zone, cell)) return null;
            if (SupportsRootedPicking && GrowthStage == 2)
            {
                string watering = TicksPerStage <= CropWateringService.MoisturePerUnit && CultivatedSoilPart.IsCultivated(zone, cell)
                    ? " Water these roots once and they can fruit again while you travel."
                    : " The roots will ripen again while the soil stays moist, even if you travel.";
                return $"Growth: ripe. Pick one and leave the roots for another crop in {TicksPerStage} moist rounds."
                    + watering + " Uproot now for the whole yield and seed to plant elsewhere.";
            }
            if (HarvestAtMaturity && GrowthStage == 2)
                return "Growth: ripe. Harvest this crop by hand; its produce and saved seed remain here to pick up. The prepared bed can be planted again.";
            return "Growth: " + (GrowthStage == 0 ? "seed" : "sprout") + ". Soil is "
                + (MoistureTicks > 0 ? "moist; growth continues." : "dry; growth is paused.")
                + " Conjure Rain nearby to water this crop, or use a carried vessel of clean water on a prepared bed. "
                + (SupportsRootedPicking ? "When ripe, pick one and keep the plant growing here, or uproot it for produce and seed."
                    : HarvestAtMaturity ? "At maturity, Harvest by hand; produce and saved seed remain here to pick up."
                    : "At maturity, produce falls here to pick up.")
                + " Growth follows passing world time while the soil is moist." + CropRain.Examine(this, zone, cell);
        }

        private void MarkOwnCellDirty(string source)
        {
            var zone = SettlementRuntime.ActiveZone;
            if (zone == null || ParentEntity == null) return;
            var pos = zone.GetEntityPosition(ParentEntity);
            if (pos.x >= 0)
                ZoneRenderHooks.MarkCellDirty(pos.x, pos.y, source);
        }
    }
}
