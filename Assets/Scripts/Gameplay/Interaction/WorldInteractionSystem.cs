using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Phase 4c of the world action menu plan — dispatcher / query layer for
    /// interactions in a zone cell. The UI (Phase 4d) asks this system:
    ///
    ///   1. "The player clicked cell (x, y). What's the interaction target?"
    ///      → <see cref="ResolveTarget"/>
    ///   2. "What actions can be performed on that target?"
    ///      → <see cref="GatherActions"/>
    ///   3. "Describe this cell in one line." (for the pile case or previews)
    ///      → <see cref="DescribeCell"/>
    ///
    /// Pure functions throughout — no logging or side effects. Safe to call
    /// in previews, tool-tips, or any context where you want to *peek* at
    /// cell state without firing events. Action execution (with its
    /// MessageLog side effects) is the caller's responsibility via the
    /// <c>InventoryAction</c> event.
    ///
    /// Target-resolution rule: top render-layer non-terrain entity wins. If
    /// the cell has only terrain (Wall / Floor / Terrain-tagged), the top
    /// terrain entity is the target. An empty cell returns null.
    /// </summary>
    public static class WorldInteractionSystem
    {
        /// <summary>Opt-in tag for saved bookkeeping owners which occupy an
        /// anchor solely for persistence, never a player-facing world object.
        /// Unrendered ordinary owners retain their existing query behavior.</summary>
        public const string WorldMetadataTag = "WorldMetadata";
        // A hidden occupant must not turn a single visible object into a pile,
        // expose its name in the picker, or remain selectable by an earlier ID.
        private static bool IsQueryable(Entity entity) => entity != null && !entity.HasTag(WorldMetadataTag)
            && entity.GetPart<RenderPart>()?.Visible != false;
        // =========================================================
        // Target resolution
        // =========================================================

        // A fixed roof is a selectable part of its building. Treat it like
        // the floor for menu priority only. A portable awning is still gear.
        private static bool IsStructure(Entity owner) =>
            IsTerrain(owner) || BuildingBlocks.Roofing(owner) != BuildingBlocks.Roof.None;

        /// <summary>
        /// Pick the most interactable entity in a cell.
        ///
        /// Rule (in order):
        ///   - Highest render-layer entity that is NOT terrain-tagged
        ///   - Otherwise, a disclosed solid terrain owner, then other terrain, by layer
        ///   - Otherwise (empty cell or null), null
        ///
        /// Physical occupants can merge anchored entities with multi-cell
        /// owners, so render priority is selected explicitly. Equal layers
        /// retain the last-occupant preference of canonical cell stacks.
        /// </summary>
        public static Entity ResolveTarget(Cell cell)
            => ResolveTarget(cell, null);

        /// <summary>Resolve the world owner beneath the acting entity rather
        /// than selecting that actor as its own interaction target. Only the
        /// exact actor reference is excluded from the cell's physical occupants;
        /// other creatures and Player-tagged owners keep their normal priority.</summary>
        public static Entity ResolveTarget(Cell cell, Entity actor)
        {
            if (cell == null) return null;
            if (cell.Occupants.Count == 0) return null;

            Entity topTerrain = null;
            Entity topObject = null;
            for (int i = 0; i < cell.Occupants.Count; i++)
            {
                var e = cell.Occupants[i];
                if (!IsQueryable(e) || ReferenceEquals(e, actor)) continue;
                if (IsStructure(e))
                {
                    if (PreferTerrain(e, topTerrain, cell)) topTerrain = e;
                    continue;
                }
                if (topObject == null || RenderLayer(e) >= RenderLayer(topObject)) topObject = e;
            }
            return topObject ?? topTerrain;
        }

        // =========================================================
        // Action gathering
        // =========================================================

        /// <summary>
        /// Fire the <c>GetInventoryActions</c> event on <paramref name="target"/>,
        /// collect whatever actions its parts declare, sort by priority, and
        /// return the list.
        ///
        /// Returns an empty list (never null) for null targets so callers can
        /// safely iterate without a null check.
        /// </summary>
        public static List<InventoryAction> GatherActions(Entity target)
        {
            return GatherActions(target, null);
        }

        /// <summary>
        /// Actor-aware overload (M3-L3): when <paramref name="actor"/> is
        /// non-null it rides the event as the "Actor" parameter, letting
        /// listeners declare actor-contextual rows (the crafting stations use
        /// this to offer in-menu mix/kit toggles for the actor's carried
        /// items). Declaring parts must tolerate a missing Actor — the
        /// single-arg form remains actor-less.
        /// </summary>
        public static List<InventoryAction> GatherActions(Entity target, Entity actor)
            => GatherActions(target, actor, compactWorldChoices: false);

        private static List<InventoryAction> GatherActions(Entity target, Entity actor, bool compactWorldChoices)
        {
            if (!IsQueryable(target)) return new List<InventoryAction>(0);

            var list = new InventoryActionList { CompactWorldChoices = compactWorldChoices };
            var e = GameEvent.New("GetInventoryActions");
            e.SetParameter("Actions", list);
            if (actor != null)
                e.SetParameter("Actor", (object)actor);
            // Listeners populate `list` directly; event object is safe to release.
            target.FireEventAndRelease(e);
            list.Sort();
            return list.Actions;
        }

        // =========================================================
        // Cell-level description (for the "pile of items" case)
        // =========================================================

        /// <summary>
        /// Zone-aware overload: whatever the cell names, the GROUND
        /// speaks too (Jet Blast water, oil, embers) — the 'c' menu on a
        /// visibly wet tile saying nothing about the water was half of
        /// the bug that triggered the status-system study.
        ///
        /// <para>The suffix applies on EVERY branch, not just empty
        /// cells: terrain (grass, floor) exists on nearly every cell in
        /// the shipped world, so an empty-only append never fires in
        /// real play — caught live on the first playtest ("You see the
        /// grass." over visibly blue water).</para>
        /// </summary>
        public static string DescribeCell(Cell cell, Zone zone)
        {
            string baseText = DescribeCell(cell);
            if (zone == null || cell == null)
                return baseText;

            string ground = CellStatusReadout.GroundSummary(zone, cell);
            if (string.IsNullOrEmpty(ground))
                return baseText;

            if (baseText == "You see nothing here.")
                return "You see " + ground + " on the ground.";
            return baseText + " (" + ground + " underfoot)";
        }

        /// <summary>
        /// Human-readable one-line description of what a player sees in a cell.
        ///   - 2+ non-terrain entities → a pile for items, otherwise name the occupants together.
        ///   - 1 non-terrain entity    → "You see a {name}."
        ///   - Only terrain            → "You see the {top terrain name}."
        ///   - Empty or null cell      → "You see nothing here."
        ///
        /// Pure function. No MessageLog side effects — use this for previews,
        /// tooltips, and the pile-summary fast path. For the side-effecting
        /// Examine command, fire an <c>InventoryAction</c> event with
        /// <c>Command = "Examine"</c>; ExaminablePart will log there.
        /// </summary>
        public static string DescribeCell(Cell cell)
        {
            if (cell == null || cell.Occupants.Count == 0)
                return "You see nothing here.";

            var nonTerrain = new List<Entity>();
            Entity topTerrain = null;
            foreach (var e in cell.Occupants)
            {
                if (!IsQueryable(e)) continue;
                // B.1 (Docs/BREADTH-PASS.md): the player is the one looking, never the thing
                // described — a title on your own cell names what is underfoot, not "you".
                if (e.HasTag("Player")) continue;
                if (IsStructure(e))
                {
                    if (PreferTerrain(e, topTerrain, cell)) topTerrain = e;
                    continue;
                }
                InsertByRenderLayer(nonTerrain, e);
            }

            if (nonTerrain.Count >= 2) return DescribeGroup(nonTerrain);

            return DescribeEntity(nonTerrain.Count == 1 ? nonTerrain[0] : topTerrain)
                ?? "You see nothing here.";
        }

        // Both readers supply their own visible occupants in display order.
        internal static string DescribeGroup(IReadOnlyList<Entity> occupants)
        {
            bool pile = occupants.All(e => !e.HasTag("Creature")
                && (e.HasTag("Item") || e.GetPart<PhysicsPart>()?.Takeable == true));
            var text = new StringBuilder(pile ? "A pile of items, including: " : "You see ");
            for (int i = 0; i < occupants.Count; i++)
            {
                if (i > 0) text.Append(!pile && i == occupants.Count - 1 ? " and " : ", ");
                string name = occupants[i].GetDisplayName();
                if (!pile) text.Append(GetArticle(name, terrain: true));
                text.Append(name);
            }
            return text.Append('.').ToString();
        }

        internal static string DescribeEntity(Entity entity, Cell cell = null)
        {
            if (!IsQueryable(entity) || entity.HasTag("Player")) return null;
            return ObservationSentence(entity, inWorld: true, cell);
        }

        // Use the movement result, not the top sprite. An unseen blocker must
        // never borrow the visibility or name of something else on the square.
        internal static string BlockedStepMessage(Entity owner, Zone zone, Cell cell, Entity actor)
        {
            if (!IsQueryable(owner) || owner.HasPart<DoorPart>()
                || owner.HasPart<LockPart>() || owner.HasPart<SealedLibraryBarrierPart>()
                || (!owner.HasTag("Solid") && owner.GetPart<PhysicsPart>()?.Solid != true)
                || !CellStatusReadout.IsDisclosedCell(zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                || string.IsNullOrWhiteSpace(owner.GetPart<RenderPart>()?.DisplayName)) return null;
            if (owner.HasTag("Creature"))
            {
                if (owner == actor || owner.HasTag("Player") || owner.GetStatValue("Hitpoints", 0) <= 0
                    || CombatSystem.IsDeathHandled(owner)) return null;
                string who = owner.GetDisplayName();
                if (string.IsNullOrWhiteSpace(who)) return null;
                string reason = "You can't get past " + GetArticle(who, terrain: true) + who + ".";
                if (CanStrikeCalmed(actor, owner, cell))
                    return reason + " Calm is holding. Use Interact to attack deliberately.";
                return CompanionManagementActions.CanAskToStepAside(actor, owner, zone)
                    ? reason + " Use Interact to ask them to step aside." : reason;
            }
            string name = GroundChoiceName(owner, cell);
            string blocked = "You can't walk through " + GetArticle(name, terrain: true) + name + ".";
            if (!DestructionSystem.NeedsIntentionalBreak(owner)) return blocked;
            return owner.HasPart<GuestLockerPart>()
                ? blocked + " Use Interact for the locker or choose Break."
                : blocked + " Use Interact and choose Break to tear it.";
        }

        internal static string GroundChoiceName(Entity item, Cell cell)
            => cell != null && item.GetPart<PhysicsPart>()?.Takeable == true
                && WorldResourceActions.DisclosedGroundOccupant(item, cell.ParentZone, cell)
                ? StorageLabels.ChoiceName(item)
                : StorageLabels.WithPlacedMark(item, cell, item.GetDisplayName());

        // Only format the selected subject. The caller owns visibility, pile selection and state.
        internal static string ObservationSentence(Entity entity, bool inWorld, Cell cell = null)
        {
            string name = entity == null ? "something" : GroundChoiceName(entity, cell);
            if (inWorld && name=="puddle of water" && RiverIcePart.Flowing(entity))
                name=entity.HasPart<RiverClayShelfPart>() ? "river shallows" : "river";
            if (inWorld && entity?.HasPart<GasPoolPart>() == true) return $"You see a cloud of {name}.";
            string article = GetArticle(name, inWorld && (IsTerrain(entity) || entity?.BlueprintName == "PanScales"));
            return $"You see {article}{name}.";
        }

        // =========================================================
        // Predicates
        // =========================================================

        /// <summary>
        /// True if the cell has 2 or more non-terrain entities (the "pile"
        /// case). The UI uses this to decide whether to present a multi-item
        /// summary instead of a single-target Examine.
        /// </summary>
        public static bool IsPileCell(Cell cell)
            => IsPileCell(cell, null);

        /// <summary>The acting entity standing on a single world object does
        /// not make that object a pile. Genuine non-terrain stacks still do.</summary>
        public static bool IsPileCell(Cell cell, Entity actor)
        {
            if (cell == null) return false;
            int count = 0;
            foreach (var e in cell.Occupants)
            {
                if (!IsQueryable(e) || ReferenceEquals(e, actor)) continue;
                if (!IsStructure(e)) count++;
            }
            return count >= 2;
        }

        /// <summary>Prefer a find over its passive compost bed. Keep the underlying
        /// row in the picker. No menu providers run while choosing a subject.</summary>
        internal static Entity CompostFind(Cell cell, Entity actor)
        {
            var zone = actor?.SpatialZone;
            if (!CellStatusReadout.IsDisclosedCell(zone, cell)) return null;
            Entity row = null, find = null;
            foreach (var owner in cell.Occupants)
            {
                if (owner == actor || !IsQueryable(owner) || IsTerrain(owner)) continue;
                if (!WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                    || !WorldResourceActions.Nearby(actor, owner, zone) || owner.HasTag("Creature")
                    || SecondExplorationActions.Special(owner) || LocalPorterReservationPart.Blocks(owner)) return null;
                if (owner.BlueprintName == "CompostRow")
                {
                    if (row != null || owner.GetPart<PhysicsPart>() is not { Solid: false, Takeable: false }
                        || owner.Parts.Any(p => p?.ParentEntity != owner || p.GetType() != typeof(RenderPart)
                            && p.GetType() != typeof(PhysicsPart) && p.GetType() != typeof(ExaminablePart))) return null;
                    row = owner;
                }
                else
                {
                    if (find != null || owner.GetPart<PhysicsPart>()?.Takeable != false
                        || owner.GetPart<HarvestablePart>()?.IsRowFind(actor, zone, cell) != true) return null;
                    find = owner;
                }
            }
            return row == null ? null : find;
        }

        /// <summary>Open the resident's ordinary menu over their own passive work
        /// surface. Leave the surface in Everything here and real piles alone.</summary>
        internal static Entity WorkingResident(Cell cell, Entity actor)
        {
            var zone = actor?.SpatialZone;
            if (!CellStatusReadout.IsDisclosedCell(zone, cell)) return null;
            Entity worker = null, station = null;
            foreach (var owner in cell.Occupants)
            {
                if (owner == actor || !IsQueryable(owner) || IsStructure(owner)) continue;
                if (!LocalGatheringClaims.Ground(owner, zone) || LocalPorterReservationPart.Blocks(owner)) return null;
                if (owner.HasTag("Creature"))
                {
                    if (worker != null) return null;
                    worker = owner;
                }
                else
                {
                    if (station != null) return null;
                    station = owner;
                }
            }
            if (worker == null || station == null || !worker.HasPart<ExaminablePart>()
                || !LocalGatheringClaims.Alive(worker) || !LocalGatheringClaims.Friendly(worker, actor)
                || !WorldResourceActions.Nearby(actor, worker, zone) || !LocalLabor.AtStation(worker, station)
                || station.GetPart<PhysicsPart>().Solid || station.Parts.Any(p => p?.ParentEntity != station
                    || p is not (RenderPart or PhysicsPart or ExaminablePart or ProductionBenchPart
                        or InventoryPart or LocalYieldPart or DryingRackPart))) return null;

            if (station.HasPart<DryingRackPart>())
                return RabbitWorkReadout.Rack(worker) == station ? worker : null;
            if (station.GetPart<ProductionBenchPart>() is { } bench
                && worker.GetPart<LocalProducerPart>() is { } job
                && !string.IsNullOrEmpty(job.MerchantID) && job.MerchantID == bench.MerchantID
                && !string.IsNullOrEmpty(job.Goods) && job.Goods == bench.Goods) return worker;
            return station.GetPart<LocalYieldPart>() is { StoreOnSite: true } crop
                && crop.Keeper == worker && crop.KeeperID == worker.ID
                && worker.Parts.OfType<ArrivalMealPart>().Any(meal => meal.Pantry == station && meal.Goods == crop.Goods)
                ? worker : null;
        }

        /// <summary>When a resident and their seat share a cell, open the resident's
        /// ordinary menu. Loose goods and other occupants still use the pile picker.</summary>
        internal static Entity SeatedSpeaker(Cell cell, Entity actor)
        {
            if (actor?.SpatialZone != cell?.ParentZone || cell is not { IsVisible: true, Explored: true })
                return null;
            foreach (var speaker in cell.Occupants)
            {
                if (speaker == actor || !IsQueryable(speaker) || !speaker.HasPart<ConversationPart>()
                    || speaker.GetEffect<SittingEffect>()?.Furniture is not { } seat
                    || !cell.Objects.Contains(seat) || !LocalGatheringClaims.Alive(speaker)
                    || !WorldResourceActions.DisclosedGroundOccupant(speaker, cell.ParentZone, cell)
                    || !LocalGatheringClaims.Friendly(speaker, actor)) continue;
                if (cell.Occupants.Any(other => IsQueryable(other) && other != actor && other != speaker
                    && other != seat && !IsTerrain(other))) return null;
                return speaker;
            }
            return null;
        }

        // One clear speaker can be addressed over loose items. A crowd
        // still needs an explicit choice in Everything here.
        internal static Entity PileSpeaker(Cell cell, Entity actor)
        {
            var zone = cell?.ParentZone;
            if (zone == null || actor?.SpatialZone != zone || !cell.IsVisible || !cell.Explored) return null;
            Entity found = null;
            foreach (var guest in cell.Occupants)
            {
                if (guest == actor || !IsQueryable(guest) || !guest.HasTag("Creature")
                    || guest.GetPart<ConversationPart>()?.ParentEntity != guest
                    || !LocalGatheringClaims.Alive(guest) || !LocalGatheringClaims.Friendly(guest, actor)
                    || !WorldResourceActions.DisclosedGroundOccupant(guest, zone, cell)
                    || !WorldResourceActions.Nearby(actor, guest, zone)) continue;
                if (found != null) return null;
                found = guest;
            }
            return found;
        }

        /// <summary>
        /// Command prefix for the look-mode "what's here" picker rows; the
        /// suffix is the target entity's ID. InputHandler intercepts these
        /// and reopens the menu showing THAT entity's actions.
        /// </summary>
        public const string PickTargetCommandPrefix = "PickTarget:";

        /// <summary>Command that reopens the "what's here" picker.</summary>
        public const string PickCellCommand = "PickCell";

        /// <summary>
        /// Command that opens the pile's takeable items in the pickup list —
        /// the persistent one, where taking an item leaves the rest on
        /// screen. This is what a loot pile is FOR, so it is the row the
        /// pile menu leads with.
        /// </summary>
        public const string ViewPileCommand = "ViewPile";

        internal const string AscendStairs = "AscendStairs";
        internal const string DescendStairs = "DescendStairs";

        private static bool LocalStair(Entity stair, Cell cell, Entity actor, bool down)
        {
            var zone = cell?.ParentZone;
            return zone != null && IsQueryable(stair)
                && (down ? stair.HasPart<StairsDownPart>() : stair.HasPart<StairsUpPart>())
                && !HelmwoodPassages.HasPassage(cell)
                && WorldResourceActions.DisclosedGroundOccupant(stair, zone, cell)
                && zone.GetEntityCell(stair) == cell && WorldResourceActions.Nearby(actor, stair, zone)
                && (stair.GetPart<RopeShortcutPart>() is not { } rope || (rope.Down == down && rope.Connected(zone)));
        }

        internal static bool CanClimbHere(Entity stair, Cell cell, Entity actor, bool down)
            => LocalStair(stair, cell, actor, down) && cell.ParentZone.GetEntityCell(actor) == cell;

        private static void AddStairRow(List<InventoryAction> rows, Entity stair, Cell cell, Entity actor, bool pile)
        {
            if (stair == null) return;
            bool down = stair.HasPart<StairsDownPart>();
            if (!LocalStair(stair, cell, actor, down)) return;
            string verb = down ? "descend" : "ascend";
            string command = down ? DescendStairs : AscendStairs;
            bool here = cell.ParentZone.GetEntityCell(actor) == cell;
            bool rope = stair.HasPart<RopeShortcutPart>();
            string label = rope ? (down ? "climb down the rope" : "climb up the rope") : verb + " stairs";
            string guidance = rope ? "Step onto the rope landing to climb." : $"Step onto these stairs to {verb}.";
            var row = here
                ? new InventoryAction(command, label, command)
                    { Time = ActionTime.OneAction, Hint = "Travel one level. Takes one action." }
                : new InventoryAction(command, guidance, InventoryAction.DisabledCommandPrefix + command)
                    { DisabledCode = "stand_on_stairs", DisabledReason = "Stand on the landing and interact underfoot (C, then period)." };
            // Preserve the primary pickup action when loose items cover a stair.
            int index = pile && rows.Count > 0 && rows[0].Command == ViewPileCommand ? 1 : 0;
            rows.Insert(index, row.AtVisibleEntity(cell.ParentZone, stair));
        }

        internal const string BuildCampfireCommand = "BuildCampfire";

        internal static bool CanBuildCampfire(Entity actor, Zone zone, Cell cell)
        {
            if (actor?.HasTag("Player") != true || !CarriedStorage.ActorCurrent(actor, zone) || cell?.ParentZone != zone
                || zone.GetCell(cell.X, cell.Y) != cell || !cell.IsVisible || !cell.Explored
                || cell.BlocksMovement()) return false;
            var here = zone.GetEntityCell(actor);
            if (here == cell || Math.Abs(here.X - cell.X) > 1 || Math.Abs(here.Y - cell.Y) > 1) return false;
            foreach (var owner in cell.Occupants)
                if (!IsTerrain(owner) || owner.HasTag("Creature") || PlacementCheck.ReservesGround(owner)
                    || owner.HasPart<LiquidPoolPart>() || owner.HasPart<GasPoolPart>()
                    || owner.HasPart<StairsUpPart>() || owner.HasPart<StairsDownPart>()
                    || owner.HasPart<TriggerOnStepPart>() || owner.HasPart<CropPart>()
                    || owner.HasPart<CultivatedSoilPart>()) return false;
            return true;
        }

        internal static InventoryAction CampfireBuildingRow() => new InventoryAction("Build unlit campfire", "build unlit campfire",
            BuildCampfireCommand, '\0', 28) { Hint = "Build an unlit campfire for free. Add fuel and light it to cook or rest." };

        /// <summary>
        /// Build the "what's here" picker for a clicked cell: one row per
        /// object, non-terrain first (top-most leading, matching what the
        /// player visually clicked), terrain (the floor) last so it stays
        /// reachable. Each row's command is PickTarget:&lt;ID&gt;.
        /// </summary>
        /// <summary>
        /// The menu a PILE cell opens with: what you can do about the pile
        /// as a whole, rather than a wall of one-row-per-object.
        ///
        /// <para>Ordered by what a player actually wants from a heap of
        /// loot: take the items, look at them, then — for the things that
        /// are not simple loot (a chest, a corpse, a signpost sharing the
        /// cell) — the full per-object picker.</para>
        ///
        /// <para>The "take items" row is omitted when nothing in the cell is
        /// takeable, so a cell holding two pieces of scenery does not offer
        /// an empty list.</para>
        /// </summary>
        public static List<InventoryAction> BuildPileSummaryActions(Cell cell, Entity actor)
            => ComposePileActions(cell, actor, groupIgnition: true);

        private static List<InventoryAction> ComposePileActions(Cell cell, Entity actor, bool groupIgnition)
        {
            // InventoryActionList, not a bare List — InventoryAction is not
            // IComparable, so List.Sort() would throw. The list type owns the
            // priority/hotkey comparer that GatherActions already uses.
            var rows = new InventoryActionList();
            if (cell == null) return rows.Actions;

            // A lodged brace makes the door a pile. Present the same one-turn
            // action as selecting that exact object under Everything here.
            foreach (var door in cell.Occupants)
            {
                var brace = VisibleDoorBrace(door, actor, cell);
                if (brace == null) continue;
                var removal = GatherActions(brace, actor).FirstOrDefault(a =>
                    a.Command?.StartsWith("RemoveDoorBrace|", StringComparison.Ordinal) == true);
                if (removal == null) continue;
                removal.Via = brace;
                removal.AtVisibleEntity(cell.ParentZone, brace);
                rows.Actions.Add(removal);
            }

            int takeable = InventorySystem.GetTakeableItemsInCell(cell, actor).Count;
            if (takeable > 0)
            {
                rows.AddAction("ViewPile",
                    takeable == 1 ? "take item (1)" : $"take items ({takeable})",
                    ViewPileCommand, 'g', 40);
            }

            if (PileSpeaker(cell, actor) is { } speaker)
            {
                rows.AddAction("Chat", "chat with " + speaker.GetDisplayName(), "Chat", 'c', 10)
                    .AtVisibleEntity(cell.ParentZone, speaker);
            }

            rows.AddAction("Examine", "examine", "Examine", 'x', 0);
            rows.AddAction("PickCell", "<< everything here", PickCellCommand, '\0', -1);

            rows.Sort();
            foreach (var owner in cell.Occupants)
            {
                AddStairRow(rows.Actions, owner, cell, actor, pile: true);
                RopeShortcutPart.AddLocalRow(rows.Actions, owner, cell, actor, pile: true);
            }
            AppendUnderfootActions(rows.Actions, cell, actor);
            LocalShipmentReceiverPart.AppendWitnessActions(rows.Actions, cell, actor, null);
            AppendIgnitionActions(rows.Actions, cell, actor);
            AppendToolActions(rows.Actions, cell, actor);
            if (groupIgnition) GroupIgnitionRows(rows.Actions);
            return rows.Actions;
        }

        internal static Entity VisibleDoorBrace(Entity door, Entity actor, Cell cell)
        {
            var zone = cell?.ParentZone;
            if (zone == null || actor == null || door?.HasPart<DoorPart>() != true
                || !WorldResourceActions.DisclosedGroundOccupant(door, zone, cell)
                || !WorldResourceActions.Nearby(actor, door, zone)) return null;
            var brace = DoorBraceActions.InstalledBrace(door, zone);
            return brace != null && WorldResourceActions.DisclosedGroundOccupant(brace, zone, cell) ? brace : null;
        }

        /// <summary>Expose underfoot terrain, beds and installed rest fires without
        /// replacing the actor or loot target. Only the actor's occupied cell
        /// qualifies. Picker execution re-resolves the entity by its ID.</summary>
        public static void AppendUnderfootActions(List<InventoryAction> rows, Cell cell, Entity actor, Entity target = null)
        {
            if (rows == null || cell == null || actor == null || !cell.Occupants.Contains(actor)) return;
            foreach (var e in cell.Occupants)
            {
                if (e == target || e == actor || !IsQueryable(e) || string.IsNullOrEmpty(e.ID)) continue;
                bool restFire = IsUnderfootRestFire(e, cell, actor);
                if (!restFire && !e.HasTag("UnderfootInteractable") && !e.HasPart<BedPart>()) continue;
                var pick = new InventoryAction("Underfoot", e.GetDisplayName() + " underfoot",
                    PickTargetCommandPrefix + e.ID, '\0', 0);
                rows.Add(restFire ? pick.AtVisibleEntity(cell.ParentZone, e) : pick);
            }
        }

        // A cold hearth still needs to be reachable for fuel. Its own menu decides
        // whether it is ready for rest, just as when selected from Everything here.
        private static bool IsUnderfootRestFire(Entity owner, Cell cell, Entity actor)
        {
            var fire = owner.GetPart<CampfirePart>();
            if (fire == null || fire.ParentEntity != owner || owner.HasTag("Creature")
                || owner.GetPart<PhysicsPart>()?.Takeable != false || PackableFixturePart.IsInertKit(owner)) return false;
            var zone = cell.ParentZone;
            return CellStatusReadout.IsDisclosedCell(zone, cell) && zone.GetEntityCell(actor) == cell
                && WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                && (fire.AllowRest || (owner.HasPart<HearthRestPart>()
                    && CampfireWorkActions.Source(actor, fire, zone) && CampfireWorkActions.Fuel(fire, out _)));
        }

        /// <summary>Adds the "light it" row for a cell beside the actor where a spark would catch (an oil slick), run by the torch or flint striker the actor carries, so lighting never
        /// needs a trip through the pack menu. Nothing is added for any other cell.</summary>
        public static void AppendIgnitionActions(List<InventoryAction> rows, Cell cell, Entity actor) => FireStarting.AddCellRows(rows, cell, actor);

        /// <summary>
        /// The event a carried tool answers to offer rows for one cell that its pack rows do not already tag (Actor, Zone, Cell, Actions). A tool whose pack rows already name the cell they act on does not need it: it tags
        /// those rows (<see cref="InventoryAction.AtCell"/>) and <see cref="AppendToolActions"/> reads them. A tool that works on whatever is in the cell (a scraper on a vent) answers this event for the cell asked about.
        /// </summary>
        public const string WorldCellActionsEvent = "GetWorldCellActions";

        /// <summary>
        /// Adds what the tools the actor carries (or holds) can do to <paramref name="cell"/>, so using a tool on the environment never needs the pack opened: the rows the pack menu would show for each item that act on this
        /// cell, plus any the item offers for it through <see cref="WorldCellActionsEvent"/>. Each row is run by the item that offered it (<see cref="InventoryAction.Via"/>) with the command and checks the pack row has;
        /// a row that declares no turn cost costs one action, as the pack charges for these; hotkeys are dropped so none can clash with the menu's own; a label that does not say which item is told which; identical rows from identical items collapse to one; and rows come
        /// after the cell's own, most prominent first, so the first row of a menu is never a tool. Rows under one heading (<see cref="InventoryAction.Group"/>) collapse into a single row that opens them once there
        /// are enough of them. Common tool headings group two or more choices. Pour opens a list when more than one vessel offers a distinct choice.
        /// Nothing is added for an actor who cannot act, and nothing about the actor, pack or world changes by asking.
        /// </summary>
        public static void AppendToolActions(List<InventoryAction> rows, Cell cell, Entity actor)
        {
            if (rows == null) return;
            var offered = CollectToolRows(cell, actor); if (offered == null) return;
            var crowded = offered.Where(o => !string.IsNullOrEmpty(o.row.Group) && o.row.Group != ToolGroups.Ignite)
                .GroupBy(o => o.row.Group)
                .Where(group => group.Key switch
                {
                    ToolGroups.Pour => group.Select(member => member.item).Distinct().Skip(1).Any(),
                    ToolGroups.SetDown or ToolGroups.Lay or ToolGroups.Plant or ToolGroups.Spread =>
                        group.Count(member => !member.row.IsDisabled) >= 2,
                    ToolGroups.Cook or ToolGroups.Fill or ToolGroups.Extinguish or ToolGroups.CoolFire or ToolGroups.Drench
                        or ToolGroups.ShareMeal => group.Count() >= 2,
                    _ => group.Count() >= ToolGroupAt
                })
                .ToDictionary(group => group.Key, group => group.ToList());
            var opened = new HashSet<string>();
            foreach (var (row, item) in offered)
            {
                if (!string.IsNullOrEmpty(row.Group) && crowded.TryGetValue(row.Group, out var members)) { if (opened.Add(row.Group)) rows.Add(GroupRow(row.Group, members)); continue; }
                if (row.Group == ToolGroups.Cook && !StoredCooking.UsesBox(row))
                    row.Display = StorageLabels.WithMark(item, $"cook [{InventoryPart.GetUnitDisplayName(item)} x{CookCount(item)}]");
                rows.Add(row);
            }
        }

        internal static int CookCount(Entity food) => food.GetPart<StackerPart>()?.StackCount ?? 1;

        /// <summary>Default minimum for tool headings without a two-choice rule.</summary>
        public const int ToolGroupAt = 3;

        /// <summary>The command of a grouped row (this prefix and the heading), which the input handler turns into the list of that group's rows; and of that list's "back" row.</summary>
        public const string ToolGroupPrefix = "ToolGroup|", ToolGroupBackPrefix = "ToolGroupBack|";

        /// <summary>Whether a command is a grouped row or the back row of its list: menu navigation, not an action on the world.</summary>
        public static bool IsToolGroupCommand(string command) => command != null
            && (command.StartsWith(ToolGroupPrefix, StringComparison.Ordinal) || command.StartsWith(ToolGroupBackPrefix, StringComparison.Ordinal));

        /// <summary>The heading a grouped row or its back row names; null for any other command.</summary>
        public static string ToolGroupHeading(string command) => IsToolGroupCommand(command) ? command.Substring(command.IndexOf('|') + 1) : null;

        /// <summary>What the opened list is titled: its heading, capitalised.</summary>
        public static string ToolGroupTitle(string heading) => string.IsNullOrEmpty(heading) ? "" : char.ToUpperInvariant(heading[0]) + heading.Substring(1);

        /// <summary>
        /// The rows a grouped row opens: every tool row of the cell under that heading, in menu order, then a row that goes back. Built from the same collection as the menu itself, so the list always agrees with the
        /// count the grouped row showed, and a row that is no longer possible is simply not in it.
        /// </summary>
        public static List<InventoryAction> BuildToolGroupActions(Cell cell, Entity actor, string heading,
            Entity target = null, bool pileSummary = false)
        {
            List<InventoryAction> result;
            if (heading == ToolGroups.Ignite)
            {
                var rows = pileSummary ? ComposePileActions(cell, actor, groupIgnition: false)
                    : ComposeCellActions(target ?? ResolveTarget(cell, actor), cell, actor, groupIgnition: false);
                result = rows.Where(IsIgnitionChoice).ToList();
            }
            else
            {
                result = new List<InventoryAction>();
                var offered = CollectToolRows(cell, actor);
                if (offered != null) foreach (var (row, _) in offered) if (row.Group == heading) result.Add(row);
            }
            if (heading is ToolGroups.Ignite or ToolGroups.Extinguish)
                foreach (var sameLabel in result.GroupBy(row => row.Display).Where(group => group.Count() > 1))
                {
                    int number = 1;
                    foreach (var row in sameLabel) row.Display += " #" + number++;
                }
            result.Add(new InventoryAction("ToolGroupBack", "<< back", ToolGroupBackPrefix + heading, '\0', 0));
            return result;
        }

        static bool IsIgnitionChoice(InventoryAction row)
            => row.Group == ToolGroups.Ignite && !row.IsDisabled && (row.IgnitionSource ?? row.Via) != null;

        static void GroupIgnitionRows(List<InventoryAction> rows)
        {
            var choices = rows.Where(IsIgnitionChoice).ToList();
            if (choices.Select(row => row.IgnitionSource ?? row.Via).Distinct().Count() < 2) return;
            int first = rows.FindIndex(IsIgnitionChoice);
            rows.RemoveAll(IsIgnitionChoice);
            rows.Insert(first, new InventoryAction("ToolGroup", "ignite >>", ToolGroupPrefix + ToolGroups.Ignite,
                '\0', choices.Max(row => row.Priority)) { Hint = "Choose what to use to start the fire." });
        }

        internal static InventoryAction PourGroupRow(int priority) =>
            new InventoryAction("ToolGroup", "pour >>", ToolGroupPrefix + ToolGroups.Pour, 'p', priority)
                { Hint = "Choose which liquid to pour and how much." };

        static InventoryAction GroupRow(string heading, List<(InventoryAction row, Entity item)> members)
        {
            int priority = members.Max(member => member.row.Priority);
            if (heading == ToolGroups.ShareMeal)
            {
                var guest = members[0].row.VisibleWorldTarget;
                string whom = guest != null && members.All(pair => pair.row.VisibleWorldTarget == guest)
                    ? " with " + guest.GetDisplayName() : "";
                return new InventoryAction("ToolGroup", $"{heading}{whom} ({members.Count}) >>", ToolGroupPrefix + heading, '\0', priority)
                    { Hint = "Choose one serving from your pack. Sharing takes one action." };
            }
            if (heading == ToolGroups.TrailMark)
                return new InventoryAction("ToolGroup", "mark trail (1 silver sand) >>", ToolGroupPrefix + heading, '\0', priority)
                    { Hint = "Leave a personal note here. Choose an arrow, exit, water or danger." };
            if (heading == ToolGroups.Cook)
                return new InventoryAction("ToolGroup", "cook >>", ToolGroupPrefix + heading, '\0', priority)
                    { Hint = "Choose what to cook." };
            if (heading == ToolGroups.Pour) return PourGroupRow(priority);
            if (heading == ToolGroups.Fill)
                return new InventoryAction("ToolGroup", $"{heading} ({members.Count}) >>", ToolGroupPrefix + heading, '\0', priority)
                    { Hint = "Choose which vessel to fill from this tile." };
            if (heading == ToolGroups.Condense)
                return new InventoryAction("ToolGroup", $"{heading} ({members.Count}) >>", ToolGroupPrefix + heading, '\0', priority)
                    { Hint = "Choose which vessel gets one water. Uses one shared vent catch." };
            if (heading == ToolGroups.CoolFire)
                return new InventoryAction("ToolGroup", "cool or put out fire >>", ToolGroupPrefix + heading, '\0', priority)
                    { Hint = "Choose a vessel. Each choice shows how much it will use." };
            if (heading == ToolGroups.Extinguish)
                return new InventoryAction("ToolGroup", "put out fire >>", ToolGroupPrefix + heading, '\0', priority)
                    { Hint = "Choose what to use to put out the fire." };

            // The expanded list can explain a refused panel. Its parent
            // advertises only the kits that can actually be placed.
            if (heading == ToolGroups.SetDown && members.Any(m => m.row.IsDisabled))
                members = members.Where(m => !m.row.IsDisabled).ToList();
            var names = members.Select(m => ToolName(m.item)).Distinct().ToList();
            string hint = "Choose from: " + string.Join(", ", names.Take(4)) + (names.Count > 4 ? " and " + (names.Count - 4) + " more" : "") + ".";
            return new InventoryAction("ToolGroup", heading + " (" + members.Count + ") >>", ToolGroupPrefix + heading, '\0', priority) { Hint = hint };
        }

        /// <summary>The finished, ordered tool rows of one cell (each row run by the item that offered it, named, told apart by what its item holds, duplicates collapsed), or null when there are none.</summary>
        static List<(InventoryAction row, Entity item)> CollectToolRows(Cell cell, Entity actor)
        {
            var zone = cell?.ParentZone; var pack = actor?.GetPart<InventoryPart>();
            if (zone == null || pack == null || !WorldResourceActions.ActorCurrent(actor, zone)) return null;
            var offered = new List<(InventoryAction row, Entity item)>();
            foreach (var item in pack.Objects.Concat(pack.EquippedItems.Values).Where(i => i != null).Distinct().ToArray())
            {
                foreach (var row in InventorySystem.GatherActions(actor, item, cell))
                    if (row != null && !row.FireOnActor && row.ActsOnCell(cell.X, cell.Y) && row.IsWorldTargetAvailable(zone, cell)) offered.Add((row, item));
                var list = new InventoryActionList(); var e = GameEvent.New(WorldCellActionsEvent);
                e.SetParameter("Actor", (object)actor); e.SetParameter("Zone", (object)zone); e.SetParameter("Cell", (object)cell); e.SetParameter("Actions", (object)list);
                item.FireEventAndRelease(e);
                foreach (var row in list.Actions)
                    if (row != null && !row.FireOnActor && row.IsWorldTargetAvailable(zone, cell)) offered.Add((row, item));
            }
            StoredCooking.Offer(cell, actor, zone, offered);
            if (offered.Count == 0) return null;
            foreach (var (row, item) in offered)
            {
                row.Via ??= item; row.Key = '\0';
                if (StoredCooking.UsesBox(row)) continue;
                if (row.Time == ActionTime.Unspecified && !row.IsDisabled) row.Time = ActionTime.OneAction;
                if (!string.IsNullOrEmpty(row.WorldMenuChoice))
                {
                    row.Display = StorageLabels.WithMark(item, row.WorldMenuChoice);
                    continue;
                }
                string name = ToolName(item);
                if (!row.Shared && (row.Display == null || row.Display.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0)) row.Display = (row.Display ?? "") + " [" + name + "]";
                // The personal mark is part of the choice before equivalent
                // supplies collapse, even when both vessels hold the same amount.
                if (row.Group is ToolGroups.Fill or ToolGroups.Extinguish or ToolGroups.ShareMeal)
                    row.Display = StorageLabels.WithMark(item, row.Display);
            }
            offered.Sort((a, b) =>
            {
                int c = b.row.Priority.CompareTo(a.row.Priority); if (c != 0) return c;
                c = string.CompareOrdinal(a.row.Display, b.row.Display); if (c != 0) return c;
                c = a.row.IsDisabled.CompareTo(b.row.IsDisabled); if (c != 0) return c;   // of two rows that read alike, the one you can use is the one kept
                c = string.CompareOrdinal(a.row.VisibleWorldTarget?.ID, b.row.VisibleWorldTarget?.ID); if (c != 0) return c;
                return string.CompareOrdinal(a.item.ID, b.item.ID);
            });
            // An empty flask and a full one read alike ("fill with water (11,10) [liquid flask]") but do different things: where items of the same name differ in what they hold, each row says what its item holds.
            foreach (var group in offered.Where(o => !o.row.Shared).GroupBy(o => o.row.Display).ToList())
            {
                if (group.Select(o => ToolState(o.item)).Distinct().Count() < 2) continue;
                foreach (var o in group) { string state = ToolState(o.item); if (state.Length > 0) o.row.Display += " (" + state + ")"; }
            }
            // Four flasks of the same mire all read "pour bog mire east (12) [liquid flask]": the same choice four times. Rows that read alike collapse to the first (lowest id), so a full pack does not multiply a menu. A shared
            // row ("make camp here") is offered by every kit and is one choice whichever runs it.
            var seen = new HashSet<(string label, Entity target)>(); var kept = new List<(InventoryAction row, Entity item)>();
            // Cooking consumes the selected stack. Identical words can refer to
            // separately marked food or to two fires occupying the same tile.
            HashSet<(Entity food, string command)> meals = null;
            foreach (var pair in offered)
                if (pair.row.Group == ToolGroups.Cook)
                {
                    meals ??= new HashSet<(Entity, string)>();
                    if (meals.Add((pair.item, pair.row.Command))) kept.Add(pair);
                }
                else if (pair.row.Group == ToolGroups.Ignite
                    || seen.Add((pair.row.Shared ? "shared|" + pair.row.Name + "|" + pair.row.Display : pair.row.Display, pair.row.VisibleWorldTarget))) kept.Add(pair);
            return kept;
        }

        /// <summary>What an item holds, when that decides what its rows do: what a flask or waterskin contains (<see cref="IToolMenuState"/>) and how many are in a stack ("x3"), or an empty string.</summary>
        static string ToolState(Entity item)
        {
            string state = "";
            foreach (var part in item.Parts) if (part is IToolMenuState held) { string text = held.ToolMenuState(); if (!string.IsNullOrEmpty(text)) { state = text; break; } }
            int count = item.GetPart<StackerPart>()?.StackCount ?? 1;
            return count > 1 ? (state.Length == 0 ? "x" + count : state + ", x" + count) : state;
        }

        /// <summary>What a tool is called in a menu row: its plain name, without a stack count or a charge counter.</summary>
        static string ToolName(Entity item) => item.GetPart<RenderPart>()?.DisplayName is string name && name.Length > 0 ? name : item.BlueprintName ?? "tool";

        /// <summary>
        /// The menu the interact (C) key opens for one cell's target: the target's own rows, then the rows that belong to the cell and the actor rather than to any one object there (what is underfoot, lighting an oil slick,
        /// what the tools you carry can do to the cell). The input handler builds the live menu only through this, so a row added here reaches the player and a row added anywhere else does not.
        /// </summary>
        public static List<InventoryAction> GatherCellActions(Entity target, Cell cell, Entity actor)
            => ComposeCellActions(target, cell, actor, groupIgnition: true);

        internal static List<InventoryAction> GatherGroupedCellActions(Entity target, Cell cell, Entity actor)
            => ComposeCellActions(target, cell, actor, groupIgnition: true, compactWorldChoices: true);

        internal const string StrikeCalmedCommand = "StrikeCalmed";

        // Use the actual visible contact. A movement key (including a held
        // diagonal) must never confirm an attack that will break the truce.
        internal static bool CanStrikeCalmed(Entity actor, Entity target, Cell cell)
        {
            if (cell?.ParentZone is not Zone zone || actor?.HasTag("Player") != true
                || !CompanionCombat.UnderCalm(target) || !WorldResourceActions.ActorCurrent(actor, zone)
                || actor.GetPart<PhysicsPart>()?.VisibleMeleeContact(zone, cell) != target
                || !DestructionSystem.IsWithinStrikeReach(actor, target, zone)) return false;
            return FactionManager.IsHostile(actor, target)
                || target.GetPart<SpreadTerritoryPart>()?.IsEnforcingAgainst(actor, zone) == true;
        }

        private static List<InventoryAction> ComposeCellActions(Entity target, Cell cell, Entity actor, bool groupIgnition,
            bool compactWorldChoices = false)
        {
            var actions = GatherActions(target, actor, compactWorldChoices);
            if (CanStrikeCalmed(actor, target, cell))
                actions.Add(new InventoryAction("Attack", "attack (risks breaking Calm)", StrikeCalmedCommand, '\0', -1)
                    { Hint = "Strike once. Damage breaks the truce." });
            AddStairRow(actions, target, cell, actor, pile: false);
            RopeShortcutPart.AddLocalRow(actions, target, cell, actor, pile: false);
            if (CanBuildCampfire(actor, cell?.ParentZone, cell)) actions.Add(CampfireBuildingRow());
            if (FieldworkActions.TillableSoil(actor, cell?.ParentZone, cell) != null
                && FieldworkActions.FindHoe(actor, cell.ParentZone) != null)
                actions.Add(new InventoryAction("TillSoil", "Till soil", FieldworkActions.TillCommand, '\0', 26)
                { Hint = "Prepare this soil for seeds with the hoe in your pack." });
            PortableKindling.AddWorldChoices(actions, actor, target, cell, showSingle: !groupIgnition);
            AppendUnderfootActions(actions, cell, actor, target);
            LocalShipmentReceiverPart.AppendWitnessActions(actions, cell, actor, target);
            AppendIgnitionActions(actions, cell, actor);
            AppendToolActions(actions, cell, actor);
            FireStarting.AddRefusal(actions, target, cell, actor);
            SeedPart.AddFloodedRefusal(actions, cell, actor);
            if (groupIgnition) GroupIgnitionRows(actions);
            return actions;
        }

        public static List<InventoryAction> BuildTargetPickerActions(Cell cell)
            => BuildTargetPickerActions(cell, null);

        /// <summary>Keep every selectable world owner, including terrain, but
        /// omit the acting entity when it physically occupies this cell.</summary>
        public static List<InventoryAction> BuildTargetPickerActions(Cell cell, Entity actor)
        {
            var rows = new List<InventoryAction>();
            if (cell == null) return rows;

            var ordered = new List<Entity>();
            foreach (var entity in cell.Occupants)
                if (IsQueryable(entity) && !ReferenceEquals(entity, actor)) InsertByRenderLayer(ordered, entity);

            for (int pass = 0; pass < 2; pass++)
            {
                bool terrainPass = pass == 1;
                for (int i = ordered.Count - 1; i >= 0; i--)
                {
                    Entity e = ordered[i];
                    if (e == null || string.IsNullOrEmpty(e.ID)) continue;
                    if (IsStructure(e) != terrainPass) continue;

                    rows.Add(new InventoryAction(
                        "PickTarget", GroundChoiceName(e, cell),
                        PickTargetCommandPrefix + e.ID, '\0', 0));
                }
            }

            return rows;
        }

        /// <summary>Resolve an entity in the cell by its ID (null-safe).</summary>
        public static Entity FindInCell(Cell cell, string id)
        {
            if (cell == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < cell.Occupants.Count; i++)
            {
                Entity e = cell.Occupants[i];
                if (IsQueryable(e) && e.ID == id)
                    return e;
            }
            return null;
        }

        // A high render layer of reeds must not hide the wall that stops you.
        // Only the candidate's own visible obstruction can change priority.
        static bool PreferTerrain(Entity candidate, Entity current, Cell cell)
        {
            if (current == null) return true;
            bool Blocks(Entity owner) => owner.GetPart<PhysicsPart>()?.Solid == true
                && WorldResourceActions.DisclosedGroundOccupant(owner, cell.ParentZone, cell);
            bool solid = Blocks(candidate);
            return solid != Blocks(current) ? solid : RenderLayer(candidate) >= RenderLayer(current);
        }

        /// <summary>
        /// True for entities carrying the <c>Wall</c>, <c>Floor</c>, or
        /// <c>Terrain</c> tag. Matches the convention already used by
        /// ZoneBuilder for its cell-clearing safety rail.
        /// </summary>
        public static bool IsTerrain(Entity entity)
        {
            if (entity == null) return false;
            return entity.HasTag("Wall")
                || entity.HasTag("Floor")
                || entity.HasTag("Terrain");
        }

        // =========================================================
        // Private helpers
        // =========================================================

        private static int RenderLayer(Entity entity) => entity.GetPart<RenderPart>()?.RenderLayer ?? 0;

        private static void InsertByRenderLayer(List<Entity> ordered, Entity entity)
        {
            int layer = RenderLayer(entity);
            int index = ordered.Count;
            while (index > 0 && RenderLayer(ordered[index - 1]) > layer) index--;
            ordered.Insert(index, entity);
        }

        /// <summary>
        /// Named subjects and existing determiners take precedence over terrain grammar.
        /// </summary>
        private static string GetArticle(string name, bool terrain)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (char.IsUpper(name[0])) return "";

            string lower = name.ToLowerInvariant();
            if (lower.StartsWith("a ") || lower.StartsWith("an ") ||
                lower.StartsWith("the ") || lower.StartsWith("some ") ||
                lower.StartsWith("your ") || lower.StartsWith("his ") ||
                lower.StartsWith("her ") || lower.StartsWith("their "))
                return "";

            if (terrain) return "the ";
            char first = char.ToLowerInvariant(name[0]);
            bool vowel = first == 'a' || first == 'e' || first == 'i' ||
                         first == 'o' || first == 'u';
            return vowel ? "an " : "a ";
        }
    }
}
