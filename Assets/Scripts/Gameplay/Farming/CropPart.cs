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
    public class CropPart : Part, IInventoryActionReceiptOwner
    {
        public override string Name => "Crop";

        /// <summary>Background color code applied while moist. `^w`
        /// (brown) renders as a dark wet-earth block behind the crop
        /// glyph after the renderer's automatic background darkening.</summary>
        public const string WET_SOIL_BG = "^w";

        // A village can put a crop out for anyone to tend. This belongs
        // to the original plant, never to later sowings on the same soil.
        internal const string PublicCrop = "Crop.Public";
        private bool PublicSprout => GrowthStage == 1 && !HarvestAtMaturity
            && ParentEntity?.GetIntProperty(PublicCrop) == 1;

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

        // Hand watering settles its two fields together. A cancellation must
        // leave independent changes to the actor and old growth untouched.
        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<CropPart>() == this
            && CropWateringService.IsCommand(command);

        internal static string ReserveLabel(bool claimed) => claimed ? " (Nella's tied reserve)" : "";
        internal static string ReserveHint(bool claimed) => claimed ? " Nella can suspend gathering rights if she sees you take without leave." : "";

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
                {
                    bool claimed = LocalGatheringClaims.WarningFor(queryingActor, ParentEntity, queryingZone) != null;
                    e.GetParameter<InventoryActionList>("Actions")?.AddActionWithHint("ClearCrop",
                        "clear young crop (no yield)" + ReserveLabel(claimed), "ClearCrop",
                        "You lose both seed and crop. Examine to check water." + ReserveHint(claimed), '\0', -1);
                }
                if (HarvestAtMaturity && GrowthStage == 2)
                {
                    bool claimed = LocalGatheringClaims.WarningFor(e.GetParameter<Entity>("Actor"), ParentEntity,
                        e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone) != null;
                    var rows = e.GetParameter<InventoryActionList>("Actions");
                    string warning = ReserveLabel(claimed);
                    string contents = HarvestContents();
                    rows?.AddActionWithHint("Harvest", "harvest onto the ground" + warning, "HarvestCultivatedCrop",
                        "Cut the plant and leave " + contents + " on this tile." + ReserveHint(claimed), 'h', 20);
                    rows?.AddActionWithHint("GatherCrop", "harvest into your pack" + warning, "GatherCrop",
                        "Cut the plant and pack " + contents + ". Anything too heavy stays here." + ReserveHint(claimed), '\0', 19);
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
            if (e.ID != "InventoryAction" || (e.GetStringParameter("Command") != "HarvestCultivatedCrop" && e.GetStringParameter("Command") != "GatherCrop")) return true;
            var actor = e.GetParameter<Entity>("Actor");
            if (actor == null) return true;
            var zone = e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone;
            if (TurnManager.Active != null && !CropTime.Reconcile(this, zone, WorldClock.CurrentTick)) return true;
            if (!CropYieldService.TryRelease(this, zone,
                actor, e.GetParameter<InventoryTransaction>("InventoryTransaction"), e.GetStringParameter("Command") == "GatherCrop")) return true;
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

            // The last wet round can also be the harvest. Announce only a
            // visible interruption, never a pause on an already ripe crop.
            if (PublicSprout && TicksInStage < TicksPerStage && VisibleHere())
            {
                int left = TicksPerStage - TicksInStage;
                MessageLog.Add($"The {ParentEntity.GetDisplayName()} stops growing as the bed dries. "
                    + $"{left} more moist {(left == 1 ? "round" : "rounds")} to harvest.");
            }
        }

        internal bool VisibleHere()
        {
            var zone = ParentEntity?.SpatialZone;
            var cell = zone?.GetEntityCell(ParentEntity);
            return zone == SettlementRuntime.ActiveZone && CellStatusReadout.IsDisclosedCell(zone, cell)
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell);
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

        private string HarvestContents()
        {
            var factory = ParentEntity?.ContentFactory ?? CropSystem.Factory;
            string produce = YieldCount + " × " + (factory?.GetBlueprintDisplayName(YieldBlueprint) ?? "produce");
            if (SeedYieldCount <= 0 || string.IsNullOrEmpty(SeedYieldBlueprint)) return produce;
            return produce + " and " + SeedYieldCount + " × " + (factory?.GetBlueprintDisplayName(SeedYieldBlueprint) ?? "seed");
        }

        /// <summary>Read-only visible-world description. A detached, hidden or
        /// foreign crop cannot advertise live growth through a stale reader.</summary>
        internal string DescribeGrowth(Zone zone, Cell cell)
        {
            var owner = ParentEntity;
            if (owner == null || !ReferenceEquals(owner.GetPart<CropPart>(), this)
                || zone == null || !ReferenceEquals(SettlementRuntime.ActiveZone, zone)
                || cell == null || cell.ParentZone != zone || !cell.IsVisible
                || owner.SpatialZone != zone || !ReferenceEquals(zone.GetEntityCell(owner), cell)
                || !cell.Objects.Contains(owner) || GrowthStage < 0 || GrowthStage > (HarvestAtMaturity ? 2 : 1)
                || MoistureTicks < 0 || TicksPerStage <= 0 || TicksInStage < 0 || !CropTime.ValidClockStamp(this, WorldClock.CurrentTick))
                return null;
            var render = owner.GetPart<RenderPart>();
            var physics = owner.GetPart<PhysicsPart>();
            if (render == null || render.ParentEntity != owner || !render.Visible
                || physics == null || physics.ParentEntity != owner
                || physics.InInventory != null || physics.Equipped != null)
                return null;
            if (HarvestAtMaturity && GrowthStage == 2)
                return "Growth: ripe. Cutting this plant yields " + HarvestContents() + ". Leave it on the ground or gather it into your pack. The prepared bed can be planted again.";
            var (remaining, moisture, stage) = CropTime.WaterUntilHarvest(this);
            if (remaining == 0) return "Growth: ready to mature. No more water needed.";
            string rounds = remaining == 1 ? "round" : "rounds";
            if (PublicSprout && CultivatedSoilPart.ExactBed(zone, cell) != null)
            {
                string progress = moisture >= remaining ? $"Enough water to reach harvest in {remaining} growing {rounds}."
                    : moisture > 0 ? $"Soil water covers {moisture} of {remaining} remaining growing {rounds}."
                    : $"Dry roots. Growth is paused. Needs {remaining} moist {rounds}.";
                return "Public bed. " + progress + CropRain.Examine(this, zone, cell, moisture)
                    + (moisture < remaining ? " You can water it from a vessel." : "")
                    + $" At maturity, pick up {HarvestContents()} here.";
            }
            string water = moisture == 0
                ? $" Needs {remaining} moist {rounds}. Even spray from a water spell helps."
                : moisture >= remaining
                    ? $" Enough water to reach harvest in {remaining} growing {rounds}."
                    : $" Soil water covers {moisture} of {remaining} remaining growing {rounds}.";
            return "Growth: " + (stage == 0 ? "seed" : "sprout") + ". Soil is "
                + (moisture > 0 ? "moist; growth continues." : "dry; growth is paused.") + water
                + CropRain.Examine(this, zone, cell, moisture)
                + (moisture >= remaining ? "" : CultivatedSoilPart.ExactBed(zone, cell) != null
                    ? " Use a vessel of clean water or Conjure Rain for a deep soak."
                    : CultivatedSoilPart.IsFlooded(zone, cell)
                    ? " This bed is flooded. Drain it for ordinary rain or hand watering. Conjure Rain still reaches the roots."
                    : " Conjure Rain soaks the roots. There's no prepared bed for a vessel.")
                + (HarvestAtMaturity ? " At maturity, harvest onto the ground or directly into your pack."
                    : " At maturity, produce falls here to pick up.");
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
