namespace CavesOfOoo.Core
{
    /// <summary>
    /// Universal "Examine" action provider. Any entity carrying this part
    /// contributes an "Examine" action to the world-action menu and, when
    /// selected, logs a description of the entity via <see cref="MessageLog"/>.
    ///
    /// Mirrors Qud's <c>Description</c> part, which declares the "Look"
    /// action on every describable object. Attach via the <c>PhysicalObject</c>
    /// base blueprint so every item/creature/furniture entity inherits it —
    /// no per-blueprint wiring needed for the common case.
    ///
    /// Optional <see cref="Text"/> field lets individual blueprints supply
    /// flavor prose (e.g., "A sturdy wooden chest with iron bands.") while
    /// entities without a Text override begin with a plain
    /// "You see a {display name}." line. Supported parts contribute current
    /// item mechanics, contextual directions, enhancements and afflictions.
    ///
    /// Intended consumers:
    /// - <c>GetInventoryActions</c> event — adds the Examine menu entry
    ///   (priority 0 so richer actions like Chat, Open sort above it)
    /// - <c>InventoryAction</c> event with <c>Command == "Examine"</c> —
    ///   logs the examine text.
    ///
    /// Presentation belongs to the consumer: world actions log the description,
    /// while supported inventory inspections show it in an announcement popup.
    /// Non-goals:
    /// - No Understood/Identified gating. Every entity is considered known.
    /// - No "Recall Story" sub-action (Qud-only flavor today).
    /// </summary>
    public class ExaminablePart : Part
    {
        public override string Name => "Examinable";

        /// <summary>
        /// Optional flavor text set by the blueprint. If non-empty, appended
        /// to the examine message. If empty, the opening line is simply
        /// "You see a {display name}."; other parts may still contribute detail.
        /// </summary>
        public string Text = "";

        // Authored notes travel with the individual object. Old signs with only Text
        // keep their literal wording and the ordinary reader layout.
        internal const string NotesKey = "Examine.Notes";
        internal string Notes => ParentEntity?.GetProperty(NotesKey);

        /// <summary>
        /// Alias for <see cref="Text"/>. 40 shipped blueprints author their
        /// examine copy under the JSON key <c>"Description"</c> — a name
        /// that reads more naturally in content — but
        /// <c>EntityFactory.ApplyParameters</c> binds blueprint params by
        /// exact field/property name via reflection and silently no-ops on
        /// a miss, so every one of those 40 objects examined as a bare
        /// "You see a {name}." with the authored prose dropped on the
        /// floor. A property, not a rename, so blueprints already using
        /// either spelling keep working (Docs/FELLING-W1-W2-PLAN.md SM0).
        /// </summary>
        public string Description { get => Text; set => Text = value; }

        internal const string RepairInstructionsHeading = "Repair instructions";

        // These are physical references for the existing settlement repairs, not
        // learnable recipes. Derive their instructions without changing saved Text.
        internal string RepairInstructions
        {
            get
            {
                if (ParentEntity?.GetPart<ExaminablePart>() != this) return null;
                return ParentEntity.BlueprintName switch
                {
                    SettlementRepairDefinitions.OvenBuildersGuideBlueprint =>
                        "In Sill or Wellmeet, bring this guide to the damaged oven and choose Rebuild the firebox. You can also ask the local farmer.\n"
                        + "The permanent repair costs 1 fire clay from your pack. You keep the guide and can cook at the oven afterward.",
                    SettlementRepairDefinitions.WellMaintenanceManualBlueprint =>
                        "Bring this manual to the well-keeper in Sill or Wellmeet. Ask about the well and offer to rebuild the filtration ring.\n"
                        + "The permanent repair costs 1 silver sand from your pack. You keep the manual.",
                    _ => null
                };
            }
        }

        /// <summary>Current flavor copy without changing authored or saved Text/Description fields.</summary>
        public string GetDescriptionText()
        {
            var owner = ParentEntity;
            // These authored descriptions also live in saves. Read the current
            // latch and the historical issue record without rewriting either.
            if (owner?.BlueprintName == "CurationIntakeIndex" && owner.GetPart<ExaminablePart>() == this
                && owner.GetPart<CurationIntakePart>()?.Issued == true)
                return "Two final remarks, both stamped. The ledger records one counterfoil issued for the released-tools cabinet in the east supply wing.";
            if (owner?.BlueprintName == "CurationServiceGate" && owner.GetPart<ExaminablePart>() == this
                && owner.GetPart<RepairablePart>() is { Repaired: true, RecipeId: "timber-gate-frame" }
                && owner.GetPart<DoorPart>() is { } service)
                return service.IsOpen ? "The braced gate stands open to the southern service passage."
                    : "The braced gate is closed between the holding room and the southern service passage.";
            if (owner?.BlueprintName == "CurationTransferGate" && owner.GetPart<ExaminablePart>() == this)
                return Text?.Replace("the empty holding room", "the holding room");
            // Old saves retain the tray's original instructions even after permission.
            // The viewer's claim supplies the current warning, if any.
            if (owner?.BlueprintName == "ConnectedReserveTray" && owner.GetPart<ExaminablePart>() == this
                && Text == "Two cord loops match the keeper's tied beds. Nella reserves these plants and this tray for gathering partners. Ask her before taking from them. The four open crop beds remain public.")
                return "Two cord loops match the ties on Nella's beds. Gathering partners may take from both the beds and the tray.";
            if (owner?.HasTag("MeatCurer") == true && Text == "A regular customer of the local exchange.")
                return "The curer dries one strip at a time for the shop.";
            if (RabbitWorkReadout.IsPen(owner) && Text == "Tended by the meat curer.")
                return "A worn path leads up to the latch.";
            if (owner?.HasPart<ReadableDocumentPart>() == true && Concerns.ConcernWorld.Amendment(owner) is string amendment)
                return amendment;
            if (owner?.BlueprintName == "SealedLibraryDoor" && owner.GetPart<ExaminablePart>() == this
                && owner.GetPart<SealedLibraryBarrierPart>() is { IsClosed: false } archive)
                return archive.OpenDoorText;
            // Old filings overwrote the attached slate with the drawer's status.
            // Recover the original wording on inspection without respawning anything.
            if (owner?.ID == StillleafArchive.RegisterId && owner.BlueprintName == StillleafArchive.RegisterBlueprint
                && owner.GetPart<ExaminablePart>() == this
                && Text == "The Stillleaf register, filed beside its keeper's line, unread. Status: continuing.")
            {
                var zone = owner.SpatialZone ?? owner.GetPart<PhysicsPart>()?.InInventory?.SpatialZone;
                var data = WorldLocationContext.For(zone)?.Factory?.Blueprints;
                if (data != null && data.TryGetValue(owner.BlueprintName, out var book)
                    && book.Parts.TryGetValue("Examinable", out var cover) && cover.TryGetValue("Description", out var slate))
                    return slate;
            }
            // Older saves printed the password on the sealed file before
            // the traveler could learn it. Preserve later custody inscriptions.
            if (owner?.BlueprintName == StillleafSaltVault.CabinetBlueprint && owner.GetPart<ExaminablePart>() == this
                && Text == "A salt-sealed drawer beside the Indexer's desk, its lead-line pressed into the lid: \"" + StillleafArchiveContent.LastWords + "\" Curation's files open for the words, or not at all.")
                return "Salt crusts the edge of the drawer. A strip of lead covers the keeper's last words. Ask the Indexer how to look up a file.";
            // The old crop profile quotes the unamended time from seed.
            // Live turns remaining, including compost, belong to DescribeGrowth.
            if (owner?.GetPart<ExaminablePart>() == this && owner.HasPart<CropPart>()
                && Text?.Contains(" moist rounds to become ripe.") == true)
                return Text.Replace("The planted crop takes ", "Without compost, the crop takes ");
            // Older allotments saved the wet appearance even in dry weather.
            // RainSeamHarvestPart describes the current condition separately.
            if (owner?.BlueprintName is RainClaySeamSite.Source or RainClaySeamSite.BarkSource
                && owner.GetPart<ExaminablePart>() == this && owner.GetPart<RainSeamHarvestPart>()?.ParentEntity == owner)
            {
                if (owner.BlueprintName == RainClaySeamSite.Source
                    && Text == "Rain has cut back the bank here and left a lip of red clay standing out of it, soft enough to take a thumbprint.")
                    return "A band of red clay runs through the gravel.";
                if (owner.BlueprintName == RainClaySeamSite.BarkSource
                    && Text == "Wet leaves the rain brought down. A few flat strips of bark lie among them, and the water beads on those.")
                    return "Flakes of bark show through the leaves.";
            }
            // Older nests saved a prediction that stayed on screen even after the defenders emerged.
            if (owner?.BlueprintName == "PricklebrowNest" && owner.GetPart<ExaminablePart>() == this
                && owner.GetPart<PricklebrowNestPart>()?.ParentEntity == owner
                && Text == "Sixteen pale eggs share a hollow under the leaf litter. Blue-black brows watch from the surrounding cracks. A foot in that hollow would have many answers.")
                return "Sixteen pale eggs share a hollow under the leaf litter. Narrow cracks run through the rock around it.";
            if (owner?.BlueprintName == "Cistern" && owner.GetPart<WellPart>()?.ParentEntity == owner
                && owner.GetPart<ExaminablePart>() == this
                && Text == "A stone-capped cistern sunk below the sand, filled by what little rain the Beating gets. Under the cover the water is dark and very cold, and there is not much of it.")
                return "A stone cap covers a cistern sunk below the sand. It keeps the little rain caught here cold and dark.";
            if (owner?.ID == RepairCultivationSite.AnchorID && owner.BlueprintName == "Signpost"
                && owner.SpatialZone?.ZoneID == RepairCultivationSite.ZoneID
                && owner.GetProperty(RepairCultivationSite.RoleKey) == "notice" && owner.GetPart<ExaminablePart>() == this)
                return Text?.Replace(RepairCultivationSite.LegacyWellRepairGuidance, RepairCultivationSite.WellRepairGuidance);
            if (owner?.BlueprintName == "GuestClothPole" && owner.GetPart<RestoredPlaceRestPart>()?.ParentEntity == owner)
                return "A public guest-cloth pole at Gantry.";
            if (Text == GleanersDistrict.LegacyWellFlavor && owner?.GetPart<ExaminablePart>() == this)
                return GleanersDistrict.ResolveWellFlavor(owner);
            if (owner?.BlueprintName == "FishingWeir" && owner.GetPart<ExaminablePart>() == this
                && Text == "A line of oak stakes driven across the shallows with a gap woven in for the fish to be driven toward. The perch run along it, or round it when it fails.")
                return "A line of wooden stakes driven across the shallows, with timber woven between them. The perch run along it, or round it when it fails.";
            if (Text == "A sprung frame laid flat on the ground, loaded. The next thing to step here sets it off."
                && owner?.BlueprintName == SpringTrapKitPart.DeviceBlueprint && owner.GetPart<ExaminablePart>() == this
                && owner.GetPart<SpringTrapPart>()?.ParentEntity == owner)
                return "A wooden frame holds a spring and a trip plate.";
            if (owner?.GetPart<ExaminablePart>() == this && owner.GetPart<DeliveryStoragePart>() is { } storage
                && storage.ParentEntity == owner)
            {
                if (owner.BlueprintName == GleanersReceivingSite.ShelfBlueprint)
                    return Text?.Replace("An open shelf for one small box containing two measures of lining clay.",
                        $"An open shelf for one small box containing {DeliveryStoragePart.ParcelMeasureText(owner, owner.SpatialZone)} measures of lining clay.");
                if (owner.BlueprintName == GleanersReceivingSite.ParcelBlueprint)
                    return Text?.Replace("A small wooden box for two measures of lining clay.",
                        "A small wooden box that holds up to two measures of lining clay.");
            }
            if (owner?.GetPart<ExaminablePart>() == this && owner.GetPart<KitchenBatchPart>() is KitchenBatchPart batch
                && batch.ParentEntity == owner)
                return batch.ResolveDescription(Text);
            if (owner?.GetPart<ExaminablePart>() == this && owner.GetPart<RecoverableLampPart>() is RecoverableLampPart lamp
                && lamp.ParentEntity == owner)
                return lamp.ResolveDescription(Text);
            if (owner?.GetPart<ExaminablePart>() == this && RopeShortcutPart.CutPin(owner))
                return RopeShortcutPart.CutReason + "\n" + Text;
            if (owner?.GetPart<ExaminablePart>() == this && owner.GetPart<RopeShortcutPart>()?.ParentEntity == owner
                && Text?.EndsWith(RopeShortcutPart.LegacyGuidance, System.StringComparison.Ordinal) == true)
                return Text.Substring(0, Text.Length - RopeShortcutPart.LegacyGuidance.Length);
            if (owner?.BlueprintName == SoddenPreparationPart.BenchBlueprint && owner.GetPart<ExaminablePart>() == this
                && owner.GetPart<SoddenPreparationPart>()?.ParentEntity == owner)
            {
                string flavor = Text?.Replace(SoddenPreparationPart.LegacyBraceSentence, "")
                    .Replace(SoddenPreparationPart.LegacyUseSentences, "");
                return owner.GetPart<RepairablePart>()?.Repaired == true
                    ? flavor?.Replace("A split-legged dressing bench", "A braced dressing bench") : flavor;
            }
            if (owner?.BlueprintName == "GroundwireScreen" && owner.GetPart<ExaminablePart>() == this)
                return Text?.Replace("Spare screens remain in the abandoned works locker east of the cutbank.",
                    "The cutters kept these screens in the north locker at the abandoned works east of Cutbank.");
            if ((owner?.BlueprintName == "SoddenRouteNotice" || owner?.BlueprintName == "SoddenPassagePost"
                || owner?.BlueprintName == "SoddenPassageGuard")
                && owner.GetPart<ExaminablePart>() == this)
                return SoddenDistrict.DescribeDistrictDirections(owner, Text);
            if (owner?.GetPart<ExaminablePart>() == this && FieldWorkRigRules.Payload(owner))
                return (Text ?? "").Replace("It can be hauled locally; release it before working.",
                    "It can be hauled locally. Across a straight area edge, align it behind you on plain, clear ground: "
                    + "preparation costs two hauling rounds before crossing. If interrupted, spent effort is not returned. Release it before working.");
            if (owner?.GetPart<ExaminablePart>() == this && CausewaySteamSeam.ScaleClue(owner) is string scaleClue)
                return string.IsNullOrWhiteSpace(Text) ? scaleClue : Text.TrimEnd() + " " + scaleClue;
            // Saved packet prose is part of its admitted payload. The current
            // state reader supplies the yield while display keeps the flavor.
            if (owner?.BlueprintName == "DryClaySpoil")
                return Text?.Replace("A dry, known clay-working mixture: two measures of fine fire clay and one measure of coarse grit.",
                    "A dry, known clay-working mixture.");
            if (owner?.BlueprintName == "HandSieve" && Text == "A timber frame stretched with a fine knotflax mesh. Screen a real packet of salt-bearing quarry sweepings into its declared pale-salt and silver-sand fractions. The same sieve is kept.")
                return "A fine knotflax mesh in a timber frame. It separates small grains from larger pieces.";
            if (owner?.BlueprintName == "QuarrySweepings")
                return Text?.Replace(" A carried hand sieve separates one pale-salt and two silver sand; two weight of dust is discarded.", "");
            if (owner?.BlueprintName == SeasonalSeedSite.Bundle)
                return Text?.Replace(" Winnow it at a public seed frame for one plantable knotflax seed.", "");
            if (owner?.BlueprintName == SeedFramePart.Chaff)
                return Text?.Replace("dry husks caught by the winnowing frame", "dry husks saved while winnowing");
            return Text;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                // Priority 0: lowest-priority universal action. Entity-specific
                // actions (Chat at 10, Open at 30) rank above it so the menu's
                // default-selection still favors the meaningful interaction.
                // Hotkey 'x' to avoid colliding with 'o' (Open) / 'c' (Chat).
                bool plan = ParentEntity?.HasPart<ShelterPlanPart>() == true;
                string label = RepairInstructions != null ? "read repair instructions" : plan ? "read plan" : "examine";
                actions?.AddAction("Examine", label, "Examine", 'x', plan ? 10 : 0);
                return true;
            }

            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (command == "Examine")
                {
                    MessageLog.Add(BuildExamineLine());
                    e.Handled = true;
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Compose the current description without displaying it. Preserves
        /// authored flavor and appends supported mechanics/contextual details.
        /// Does not apply effects, consume items or turns, record travel notes,
        /// or generate destination zones. Callers choose log or popup presentation.
        ///
        /// Indefinite-article handling is minimal on purpose — roguelikes
        /// often use natural-language polish that's out of scope here. If the
        /// display name already starts with "a ", "an ", "the ", or is a
        /// proper noun (starts uppercase), we leave it alone. Otherwise we
        /// prepend "a ".
        /// </summary>
        public string BuildExamineLine() => BuildDescription(false, null,
            intent: CombatIntentReadout.ActorLine(ParentEntity, ParentEntity?.SpatialZone) ?? ActivityReadout.Line(ParentEntity, ParentEntity?.SpatialZone));

        // An otherwise empty world reading may explain this visible object's own
        // obstruction. A different occupant of the same cell might be hidden.
        internal string BareObstacle(Zone zone, Cell cell, Entity viewer)
        {
            var owner = ParentEntity;
            if (!WorldResourceActions.Ground(viewer, zone) || owner == viewer
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                || owner.GetPart<ExaminablePart>() != this || !string.IsNullOrWhiteSpace(Text)
                || owner.GetPart<PhysicsPart>() is not { Takeable: false } body || body.ParentEntity != owner
                || owner.HasTag("Creature") || owner.HasPart<BrainPart>() || owner.HasPart<DestructiblePart>()
                || owner.HasPart<DoorPart>() || owner.HasPart<SealedLibraryBarrierPart>()) return null;
            return body.Solid || owner.HasTag("Solid") ? "Blocks movement on foot." : null;
        }

        /// <summary>World reader snapshot: immediate effects and visible ground precede long flavor.</summary>
        public string BuildWorldExamineLine(Zone zone, Cell cell, Entity viewer = null)
        {
            string description = BuildDescription(true, CellStatusReadout.GroundLine(zone, cell),
                ParentEntity?.GetPart<CampfirePart>()?.DescribeFiniteCooking(zone, cell),
                ParentEntity?.GetPart<CropPart>()?.DescribeGrowth(zone, cell),
                CombatIntentReadout.ActorLine(ParentEntity, zone) ?? ActivityReadout.Line(ParentEntity, zone), CombatIntentReadout.ThreatLine(zone, cell), zone, cell, viewer);
            string warning = LocalGatheringClaims.WarningFor(viewer, ParentEntity, zone);
            return string.IsNullOrEmpty(warning) ? description : warning + "\n\n" + description;
        }

        private string BuildDescription(bool inWorld, string ground, string cooking = null, string growth = null,
            string intent = null, string threat = null, Zone zone = null, Cell cell = null, Entity viewer = null)
        {
            string baseLine = WorldInteractionSystem.ObservationSentence(ParentEntity, inWorld,
                inWorld && ParentEntity?.HasPart<StorageLabelPart>() == true ? cell : null);
            int observationLength = baseLine.Length;
            if (RepairInstructions is string instructions)
                baseLine += "\n\n" + RepairInstructionsHeading.ToUpperInvariant() + "\n" + instructions;
            bool disclosed = inWorld && WorldResourceActions.Ground(viewer, zone)
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell);
            var repair = RepairExamine.Section(ParentEntity, disclosed ? viewer : null, disclosed ? zone : null);
            if (repair != null) baseLine += "\n\n" + repair.Heading.ToUpperInvariant() + "\n" + repair.Text + "\n";
            if (!string.IsNullOrEmpty(intent)) baseLine += "\n" + intent;
            if (!string.IsNullOrEmpty(threat)) baseLine += "\n" + threat;
            if (CellStatusReadout.TryFireLines(ParentEntity, out var fireFuel, out var fireTurns))
                return baseLine + "\n" + fireFuel + "\n" + fireTurns;
            // The state lines come from one collector (film, kitchen, dressing, oil, contained liquid, repair, trap, and any Part added later).
            bool fieldRig = FieldWorkRigRules.Payload(ParentEntity);
            var stateLines = new System.Collections.Generic.List<string>();
            StateReader.Collect(ParentEntity, false, disclosed ? zone : ParentEntity?.SpatialZone,
                disclosed ? cell : null, disclosed ? viewer : null, stateLines,
                part => (!(part is RepairablePart) || !fieldRig && repair == null)
                    && (!(part is PlaceSiteObjectPart) || repair == null), restrictQuickContext: disclosed);
            for (int i = 0; i < stateLines.Count; i++) baseLine += "\n" + stateLines[i];
            if (ParentEntity?.HasPart<CultivatedSoilPart>() == true)
                baseLine += "\nTilled growing bed. Plant a carried seed here when the bed is empty. Conjure Rain waters planted crops; watered crops keep growing while you travel and rest, but dry soil stops growth.";
            if (inWorld)
            {
                baseLine += DescribeAfflictions();
                if (!string.IsNullOrEmpty(ground)) baseLine += "\n" + ground;
                if (!string.IsNullOrEmpty(cooking)) baseLine += "\n" + cooking;
                if (!string.IsNullOrEmpty(growth)) baseLine += "\n" + growth;
                if (CinderholdLoadingVerge.Notice(ParentEntity, zone) is { } vergeNotice) baseLine += "\n" + vergeNotice;
            }
            // How to use it, what it needs and whether it can be used right now (machines and tools): ahead of the flavor, which is only what the thing is.
            var useLines = new System.Collections.Generic.List<string>();
            bool compactGuide = fieldRig || ParentEntity?.BlueprintName == SoddenPreparationPart.BenchBlueprint
                || ParentEntity?.HasPart<ForgePart>() == true || ParentEntity?.HasPart<FishTrapPart>() == true
                || ParentEntity?.HasPart<SteepTroughPart>() == true;
            bool hasGuide = UseGuides.Collect(ParentEntity, zone, cell, viewer, useLines, includeNotes: !compactGuide, hasRepairBill: repair != null);
            for (int i = 0; i < useLines.Count; i++) baseLine += "\n" + useLines[i];
            string flavor = compactGuide && hasGuide ? null : GetDescriptionText();
            if (!string.IsNullOrWhiteSpace(flavor))
                baseLine += (inWorld || useLines.Count > 0 ? "\n\n" : " ") + flavor.Trim();

            if (!string.IsNullOrWhiteSpace(Notes))
                baseLine += "\n\n" + Notes;

            var carriedReward = ParentEntity?.GetPart<LegendaryIdentityPart>()?.DescribeCarriedReward();
            if (!string.IsNullOrWhiteSpace(carriedReward))
                baseLine += "\n" + carriedReward;

            var water = ParentEntity?.GetPart<TacticalSupplyPart>()?.Describe();
            if (!string.IsNullOrEmpty(water)) baseLine += "\n" + water;

            var medicine = ParentEntity?.GetPart<FieldMedicinePart>()?.Describe();
            if (!string.IsNullOrEmpty(medicine)) baseLine += "\n" + medicine;

            var directions = ParentEntity?.GetPart<RegionalSignpostPart>()?.GetDirectionsText();
            if (!string.IsNullOrWhiteSpace(directions))
                baseLine += "\n" + directions;

            if (ParentEntity?.GetPart<MeleeTraumaProfilePart>()?.AllowIncidentalDismemberment == false)
                baseLine += "\nIts ordinary melee attacks can wound and kill, but do not cause incidental limb loss. This does not protect against other hazards.";

            var exploration = SpreadExplorationReadout.DescribeResident(ParentEntity);
            if (!string.IsNullOrEmpty(exploration)) baseLine += "\n" + exploration;

            if (ItemExamineService.TryDescribeDetails(ParentEntity, out string itemDetails))
                baseLine += "\n" + itemDetails;

            // Item Enhancements (E.1–E.5): append per-enhancement effect
            // lines so the player sees what each attached IItemEnhancement
            // does. Tier-aware text comes from each enhancement's
            // GetEffectDescription override. Items with no enhancements
            // (the vast majority) produce no extra output here.
            if (ParentEntity?.Parts != null)
            {
                for (int i = 0; i < ParentEntity.Parts.Count; i++)
                {
                    if (ParentEntity.Parts[i] is IItemEnhancement enh)
                    {
                        // ASCII bullet — the bullet dot is not a CP437 glyph
                        // and rendered as '?' in the log.
                        baseLine += "\n  - " + enh.GetEffectDescription();
                    }
                }
            }

            if (!inWorld) baseLine += DescribeAfflictions();
            else if (baseLine.Length == observationLength && BareObstacle(zone, cell, viewer) is string obstacle)
                baseLine += "\n" + obstacle;
            return baseLine;
        }

        private string DescribeAfflictions()
        {
            var effects = ParentEntity?.GetPart<StatusEffectsPart>()?.GetAllEffects();
            string heading = CellStatusReadout.EffectHeading(effects);
            if (heading == null) return string.Empty;
            string result = "\n" + heading;
            for (int i = 0; i < effects.Count; i++)
                if (effects[i] != null) result += "\n  - " + EffectDescriber.Describe(effects[i]);
            return result;
        }
    }
}
