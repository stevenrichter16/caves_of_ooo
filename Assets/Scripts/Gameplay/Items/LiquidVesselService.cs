using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Conserves finite pool/vessel volume. Selections name the actual
    /// source liquid or destination cell; incompatible liquids are refused, not
    /// converted into a pure component. Ground coatings remain the existing
    /// contact/exposure abstraction, not recoverable units of liquid.</summary>
    public static class LiquidVesselService
    {
        public const string PoolBlueprint = "PouredLiquidPool";
        public const int PouredCoatingTurns = 4;
        const string FillPrefix = "FillLiquidVessel|";
        const string OnePrefix = "PourOneLiquidVessel|";
        const string PourPrefix = "PourLiquidVessel|";
        static readonly (int x, int y)[] ColdSourceOffsets = { (0, 0), (0, -1), (1, 0), (0, 1), (-1, 0) };

        /// <summary>Recognizes flask draws and ground pours.</summary>
        public static bool IsLiquidCommand(string command) => command != null
            && (WellFlaskFilling.IsCommand(command) || command.StartsWith(FillPrefix, StringComparison.Ordinal) || IsPour(command));

        // Pack targeting keeps the existing per-cell quotes. A similarly named
        // action from a different Part must not be swallowed by the picker.
        public static bool IsGroundPour(InventoryAction action, bool one) =>
            action?.Name == (one ? "PourOneLiquid" : "PourLiquid")
            && action.Command?.StartsWith(one ? OnePrefix : PourPrefix, StringComparison.Ordinal) == true
            && action.TargetCells?.Count == 1;

        internal static bool IsPour(string command) => command != null
            && (command.StartsWith(PourPrefix, StringComparison.Ordinal) || command.StartsWith(OnePrefix, StringComparison.Ordinal));

        // Both vessels pour into the existing ground-liquid simulation. Keep the
        // actual part for the debit and undo, never a second store of the water.
        internal readonly struct PourSource
        {
            readonly WaterskinPart skin;
            readonly LiquidVesselPart flask;

            PourSource(WaterskinPart skin, LiquidVesselPart flask)
            {
                this.skin = skin;
                this.flask = flask;
            }

            internal Part Owner => (Part)skin ?? flask;
            internal bool WaterOnly => skin != null;
            internal int Volume => WaterOnly ? skin.Charges : flask.Volume;
            internal int Capacity => WaterOnly ? skin.Capacity : flask.Capacity;
            internal string LiquidId => WaterOnly ? (skin.Charges > 0 ? "water" : "") : flask.LiquidId;

            internal void Set(int amount, string liquid)
            {
                if (WaterOnly) skin.Charges = amount;
                else
                {
                    flask.Volume = amount;
                    flask.LiquidId = amount > 0 ? liquid : "";
                }
            }

            internal bool StillAttached(Entity item) => Read(item, out var current) && current.Owner == Owner;

            internal static bool Read(Entity item, out PourSource source)
            {
                var skin = item?.GetPart<WaterskinPart>();
                var flask = item?.GetPart<LiquidVesselPart>();
                source = new PourSource(skin, flask);
                return (skin != null) != (flask != null) && source.Owner.ParentEntity == item;
            }
        }

        static string ValidatePour(Entity actor, Entity item, Zone zone, out PourSource source)
        {
            if (!PourSource.Read(item, out source) || zone == null || actor == null) return "missing-context";
            // Ground pools have no upper deck. A pour must never reach through a bridge.
            if (zone.LevelOf(actor) != WalkLevel.Ground) return "no-ground";
            if (!source.WaterOnly) return Validate(actor, item, zone, out _);
            if (!WaterVesselService.RecipientCurrent(actor, item, zone, out _)) return "invalid-vessel";
            return LiquidRegistry.IsInitialized && LiquidRegistry.Get("water") != null ? null : "unknown-liquid";
        }

        public static bool CanAimPour(Entity actor, Entity item, Zone zone) =>
            ValidatePour(actor, item, zone, out var source) == null && source.Volume > 0;

        // Only quoted cooling commands opt out of the executor's blanket item/stat
        // snapshot. This receipt transfers quantity, never custody or actor stats.
        internal static bool OwnsCoolingReceipt(Entity vessel, string command) =>
            IsPour(command) && command.Split('|').Length == 7 && PourSource.Read(vessel, out _);

        /// <summary>Read-only menu projection of carried contents and physically
        /// nearby pools. Every selected identity/position is checked again when used.</summary>
        public static void AddActions(Entity actor, Entity vessel, Zone zone, InventoryActionList actions, Cell worldToolCell = null)
        {
            if (actions == null || Validate(actor, vessel, zone, out var part) != null) return;
            if (part.Volume < part.Capacity)
            {
                bool canDrawPool = PoolRecipient(actor, vessel, zone, part);
                foreach (var source in zone.GetReadOnlyEntities())
                {
                    if(source.HasPart<WellPart>())
                    {WellFlaskFilling.AddActions(actor,vessel,source,zone,actions);continue;}
                    var contained = source.GetPart<ContainedLiquidSourcePart>();
                    var pool = source.GetPart<LiquidPoolPart>();
                    if (contained != null)
                    {
                        if (!contained.CanFill(actor, zone, part)) continue;
                    }
                    else if (!canDrawPool || ValidSource(zone, actor, source, pool, part) != null) continue;

                    // One supply can border several squares. Name the edge being
                    // examined, or one reachable, disclosed edge in the pack.
                    var contacts = VisibleFillContacts(actor, source, zone).ToArray();
                    if (contacts.Length == 0) continue;
                    var here = zone.GetEntityCell(actor);
                    var at = FillEdge(contacts, worldToolCell, here);
                    string bearing = at == here ? "underfoot" : SoundingRodPart.Bearing(at.X - here.X, at.Y - here.Y);
                    string id = contained?.LiquidId ?? pool.LiquidId;
                    string name = LiquidName(id);
                    int stock = contained?.Volume ?? pool.Volume;
                    int amount = Math.Min(part.Capacity - part.Volume, stock);
                    string tray = contained != null ? " from tray" : "";
                    var row = actions.AddActionWithHint("FillLiquid", $"fill with {name}{tray} ({bearing})",
                        FillPrefix + Encode(source.ID) + "|" + Encode(id),
                        $"Draw {amount} {name}. {stock - amount} left in the {(contained != null ? "tray" : "source")}.", '\0', 19)
                        .InGroup(ToolGroups.Fill);
                    row.VisibleWorldTarget = source;
                    foreach (var contact in contacts) row.AtCell(contact.X, contact.Y);
                }
            }
            AddPourActions(actor, vessel, zone, actions, worldToolCell);
        }

        internal static void AddPourActions(Entity actor, Entity vessel, Zone zone, InventoryActionList actions, Cell worldToolCell)
        {
            if (actions == null || ValidatePour(actor, vessel, zone, out var part) != null || part.Volume == 0) return;
            var origin = zone.GetEntityPosition(actor);
            foreach (var direction in new[] { (0,0,"here"), (0,-1,"north"), (1,-1,"northeast"), (1,0,"east"), (1,1,"southeast"),
                (0,1,"south"), (-1,1,"southwest"), (-1,0,"west"), (-1,-1,"northwest") })
            {
                int x = origin.x + direction.Item1, y = origin.y + direction.Item2;
                var cell = zone.GetCell(x, y);
                if (cell == null || (worldToolCell != null && worldToolCell != cell)
                    || (part.WaterOnly && (!cell.IsVisible || !cell.Explored))) continue;
                if (ValidDestination(zone, actor, part.LiquidId, x, y, out _) != null) continue;
                string name = LiquidRegistry.Get(part.LiquidId).DisplayName ?? part.LiquidId;
                // Over your own lit hearth the row says what the pour would do to the fire (the rule is FireDouse's).
                if (!FireDouse.TryQuote(zone,x,y,part.LiquidId,part.Volume,out var pourQuote)
                    || !FireDouse.TryQuote(zone,x,y,part.LiquidId,1,out var oneQuote)) continue;
                string footingHint = part.LiquidId == "water" && (pourQuote == null || oneQuote == null)
                    ? WaterFootingHint(zone, zone.GetCell(x, y)) : null;
                string pourHint = pourQuote?.Hint ?? footingHint, oneHint = oneQuote?.Hint ?? footingHint;
                var pour = actions.AddAction("PourLiquid", "pour " + name + " " + direction.Item3 + " (" + part.Volume + ")",
                    PourPrefix + Encode(part.LiquidId) + "|" + part.Volume.ToString(CultureInfo.InvariantCulture)
                    + "|" + Encode(zone.ZoneID) + (pourQuote==null ? "" : "|"+Encode(pourQuote.Key)) + "|" + x.ToString(CultureInfo.InvariantCulture) + "|" + y.ToString(CultureInfo.InvariantCulture), '\0', 18);
                var one = actions.AddAction("PourOneLiquid", "pour one " + name + " " + direction.Item3,
                    OnePrefix + Encode(part.LiquidId) + "|" + part.Volume.ToString(CultureInfo.InvariantCulture)
                    + "|" + Encode(zone.ZoneID) + (oneQuote==null ? "" : "|"+Encode(oneQuote.Key)) + "|" + x.ToString(CultureInfo.InvariantCulture) + "|" + y.ToString(CultureInfo.InvariantCulture), '\0', 17);
                if (pourHint != null && pour != null) pour.Hint = pourHint;
                if (oneHint != null && one != null) one.Hint = oneHint;
                pour?.AtCell(x, y).InGroup(ToolGroups.Pour); one?.AtCell(x, y).InGroup(ToolGroups.Pour);
            }
        }

        static string WaterFootingHint(Zone zone, Cell target)
        {
            // An irrigable bed can take the loose water before it touches the ground.
            if (!RouteWorkMenu.Visible(target) || CultivatedSoilPart.IsCultivated(zone, target)) return null;
            int cold = 0;
            foreach (var offset in ColdSourceOffsets)
            {
                var cell = zone.GetCell(target.X + offset.x, target.Y + offset.y);
                if (!RouteWorkMenu.Visible(cell)) continue;
                foreach (var owner in cell.Occupants)
                {
                    var source = owner.GetPart<TileStateSourcePart>();
                    if (source == null || source.ParentEntity != owner || (cell != target && !source.RadiatesEnergy)
                        || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)) continue;
                    if (source.Heat > 0) return null;
                    if (source.Cold > 0) cold += Math.Min(ZoneTileState.MaxEnergy - cold, source.Cold);
                }
            }
            return TileReactionSystem.ColdCanFreezeSpilledWater(cold) ? "Spilled water may form slippery ice." : null;
        }

        /// <summary>Joins an existing inventory transaction or owns one. A true
        /// result transfers volume; contact reactions and success receipts publish
        /// only after commit. A refused or rolled-back action preserves both sides.</summary>
        public static bool TryAct(Entity actor, Entity vessel, Zone zone, string command, InventoryTransaction transaction = null,
            Cell worldToolCell = null)
        {
            if(WellFlaskFilling.IsCommand(command))return WellFlaskFilling.TryAct(actor,vessel,zone,command,transaction);
            if (!IsLiquidCommand(command)) return false;
            bool filling = command.StartsWith(FillPrefix, StringComparison.Ordinal);
            LiquidVesselPart part = null;
            PourSource source = default;
            string invalid = filling ? Validate(actor, vessel, zone, out part) : ValidatePour(actor, vessel, zone, out source);
            if (invalid != null) return Reject(actor, vessel, command, invalid);
            string[] bits = command.Split('|');
            if (filling ? bits.Length != 3 : bits.Length != 6 && bits.Length != 7) return Reject(actor, vessel, command, "invalid-selection");
            bool own = transaction == null;
            transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(actor, actor, command) || !transaction.TryClaim(vessel, actor, command))
                    return Reject(actor, vessel, command, "in-progress");
                return filling ? Fill(actor, vessel, part, zone, bits, command, transaction, own, worldToolCell)
                    : Pour(actor, vessel, source, zone, bits, command, transaction, own, worldToolCell);
            }
            finally { if (own) transaction.Rollback(); }
        }

        static bool Fill(Entity actor, Entity vessel, LiquidVesselPart part, Zone zone, string[] bits,
            string command, InventoryTransaction transaction, bool own, Cell worldToolCell)
        {
            string id = Decode(bits[1]), expectedLiquid = Decode(bits[2]);
            var matches = zone.GetReadOnlyEntities().Where(e => e.ID == id).ToArray();
            if (matches.Length != 1) return Reject(actor, vessel, command, "source-gone-or-ambiguous");
            var source = matches[0]; var pool = source.GetPart<LiquidPoolPart>();
            if(source.HasPart<WellPart>())return Reject(actor,vessel,command,"well-quote-required");
            var contained = source.GetPart<ContainedLiquidSourcePart>();
            if (contained != null) return FillContained(actor, vessel, part, zone, source, contained, expectedLiquid, command, transaction, own);
            if (!PoolRecipient(actor, vessel, zone, part)) return Reject(actor, vessel, command, "invalid-participant");
            string invalid = ValidSource(zone, actor, source, pool, part);
            if (invalid != null) return Reject(actor, vessel, command, invalid);
            var contacts = VisibleFillContacts(actor, source, zone).ToArray();
            if (contacts.Length == 0) return Reject(actor, vessel, command, "source-not-visible");
            var edge = FillEdge(contacts, worldToolCell, zone.GetEntityCell(actor));
            if (pool.LiquidId != expectedLiquid) return Reject(actor, vessel, command, "source-liquid-changed");
            if (part.Volume == part.Capacity) return Reject(actor, vessel, command, "full");
            var pack = actor.GetPart<InventoryPart>();
            if (!StagePoolDraw(actor, vessel, part, source, pool, zone, command, transaction,
                    () => actor.GetPart<InventoryPart>() == pack && PoolRecipient(actor, vessel, zone, part)
                        && VisibleFillContacts(actor, source, zone).Any(), announceCarriedFill: true))
                return Reject(actor, vessel, command, "source-in-use");
            ToolGesture? gesture = vessel.BlueprintName switch
            {
                "LiquidFlask" => ToolGesture.FillFlask,
                "ClayFlask" => ToolGesture.FillClayFlask,
                "TonicFlask" => ToolGesture.FillTonicFlask,
                _ => null
            };
            if (gesture.HasValue)
                transaction.AfterCommit(() => EntityVisualHooks.EmitTool(actor, zone, edge, gesture.Value, expectedLiquid));
            if (own) transaction.Commit();
            return true;
        }

        /// <summary>Read whether one empty vessel can retire this exact pool from a prospective stance.
        /// Box authorization and footing are the caller's separate checks.</summary>
        internal static bool CanDrainToEmptyVessel(Entity source, Entity vessel, Zone zone, Cell stance)
        {
            var part = vessel?.GetPart<LiquidVesselPart>();
            var pool = source?.GetPart<LiquidPoolPart>();
            return stance != null && StoredRecipient(vessel, part) && part.Volume == 0 && string.IsNullOrEmpty(part.LiquidId)
                && pool is { Volume: > 0 } && pool.Volume <= part.Capacity && RetiringSource(source, zone)
                && ValidSource(zone, null, source, pool, part, stance: stance) == null;
        }

        /// <summary>Stage one complete ordinary draw while the exact vessel stays in authorized storage.
        /// The custody check must remain valid when the vessel contains the drawn liquid.</summary>
        internal static bool TryDrainStoredVessel(Entity actor, Entity vessel, Entity source, Zone zone,
            Func<bool> custodyCurrent, InventoryTransaction transaction)
        {
            if (transaction == null || custodyCurrent == null || !RouteWorkMenu.ActorReady(actor, zone)
                || vessel?.GetPart<PhysicsPart>()?.InInventory is not { } holder || holder == actor
                || !CanDrainToEmptyVessel(source, vessel, zone, zone.GetEntityCell(actor))) return false;

            const string command = "FillStoredLiquidVessel";
            var part = vessel.GetPart<LiquidVesselPart>();
            var pool = source.GetPart<LiquidPoolPart>();
            var holderCell = zone.GetEntityCell(holder);
            bool RecipientCurrent() => custodyCurrent() && RouteWorkMenu.ActorReady(actor, zone) && StoredRecipient(vessel, part)
                && vessel.GetPart<PhysicsPart>()?.InInventory == holder && zone.GetEntityCell(holder) == holderCell
                && WorldResourceActions.Nearby(actor, holder, zone) && RetiringSource(source, zone);
            if (!RecipientCurrent() || part.Volume != 0 || !string.IsNullOrEmpty(part.LiquidId) || pool.Volume > part.Capacity
                || ValidSource(zone, actor, source, pool, part) != null
                || !transaction.TryClaim(actor, actor, command) || !transaction.TryClaim(vessel, actor, command)) return false;
            return StagePoolDraw(actor, vessel, part, source, pool, zone, command, transaction,
                RecipientCurrent, announceCarriedFill: false);
        }

        private static bool StagePoolDraw(Entity actor, Entity vessel, LiquidVesselPart part, Entity source, LiquidPoolPart pool,
            Zone zone, string command, InventoryTransaction transaction, Func<bool> recipientCurrent, bool announceCarriedFill)
        {
            if (!transaction.TryClaimAction(actor) || !transaction.TryClaim(source, actor, command)) return false;
            var actorCell = zone.GetEntityCell(actor);
            var sourceCell = zone.GetEntityCell(source);
            var sourcePhysics = source.GetPart<PhysicsPart>();
            var vesselPhysics = vessel.GetPart<PhysicsPart>();
            var actorPhysics = actor.GetPart<PhysicsPart>();
            string actorId = actor.ID, vesselId = vessel.ID, id = source.ID, liquidId = pool.LiquidId;
            int before = part.Volume, oldPool = pool.Volume, capacity = part.Capacity;
            int amount = Math.Min(capacity - before, oldPool);

            transaction.OwnItemActionRollback(vessel, command);
            transaction.Do(null, () =>
            {
                // A moved flask still holds its credit, but a replacement or
                // changed liquid cannot prove any matching credit was recovered.
                int recovered = 0;
                if (vessel.GetPart<LiquidVesselPart>() == part && part.ParentEntity == vessel
                    && part.LiquidId == liquidId && part.Volume > 0)
                {
                    recovered = Math.Min(part.Volume, amount);
                    part.Volume -= recovered;
                    if (part.Volume == 0) part.LiquidId = "";
                }
                if (recovered > 0 && source.GetPart<LiquidPoolPart>() == pool && pool.ParentEntity == source
                    && pool.LiquidId == liquidId && pool.Volume >= 0)
                    pool.Volume = WaterQuantityUndo.Restore(pool.Volume, -recovered);
            });
            part.Volume += amount; part.LiquidId = liquidId; pool.Volume -= amount;

            bool Current() => recipientCurrent()
                && actor.ID == actorId && vessel.ID == vesselId && source.ID == id
                && actor.GetPart<PhysicsPart>() == actorPhysics
                && vessel.GetPart<PhysicsPart>() == vesselPhysics && source.GetPart<PhysicsPart>() == sourcePhysics
                && zone.GetEntityCell(actor) == actorCell && zone.GetEntityCell(source) == sourceCell
                && zone.GetCell(actorCell.X, actorCell.Y, actorCell.Level) == actorCell
                && zone.GetCell(sourceCell.X, sourceCell.Y, sourceCell.Level) == sourceCell
                && zone.GetReadOnlyEntities().Count(entity => entity.ID == id) == 1
                && part.Capacity == capacity && part.Volume == before + amount && part.LiquidId == liquidId
                && pool.Volume == oldPool - amount && pool.LiquidId == liquidId
                && ValidSource(zone, actor, source, pool, part, requireVolume: false) == null;
            transaction.BeforeCommit(Current);
            var audio = liquidId == "water"
                ? WorldAudioUtility.Take(actor, vessel, zone, WorldAudioCue.WaterFill, source, false, Current)
                : null;
            transaction.AfterCommit(()=>audio?.Publish());
            transaction.AfterCommit(() => PublishCommittedPoolDraw(zone, source, pool, sourceCell));
            transaction.AfterCommit(() => Diag.Record("liquid", "VesselFilled", actor, vessel,
                new { source = source.ID, liquidId, amount, remaining = oldPool - amount }));
            if (announceCarriedFill)
            {
                int? left = WorldResourceActions.DisclosedGroundOccupant(source, zone, sourceCell)
                    ? oldPool - amount : (int?)null;
                transaction.AfterCommit(() => MessageLog.Add(WaterVesselService.FillMessage(vessel, amount,
                    LiquidName(liquidId), before + amount, capacity, left)));
            }
            return true;
        }

        static bool FillContained(Entity actor, Entity vessel, LiquidVesselPart part, Zone zone, Entity source,
            ContainedLiquidSourcePart contained, string expectedLiquid, string command, InventoryTransaction tx, bool own)
        {
            if (contained.LiquidId != expectedLiquid || !contained.CanFill(actor, zone, part)) return Reject(actor, vessel, command, "contained-source-unavailable");
            if (!tx.TryClaim(source, actor, command)) return Reject(actor, vessel, command, "source-in-use");
            var pack = actor.GetPart<InventoryPart>(); var actorCell = zone.GetEntityCell(actor); var sourceCell = zone.GetEntityCell(source);
            var sourceParts = source.Parts.ToArray(); var vesselParts = vessel.Parts.ToArray();
            string actorId = actor.ID, sourceId = source.ID, vesselId = vessel.ID, beforeId = part.LiquidId;
            int before = part.Volume, oldSource = contained.Volume, capacity = part.Capacity, sourceCapacity = contained.Capacity;
            int amount = Math.Min(capacity - before, oldSource);
            tx.Do(null, () => { part.Volume = before; part.LiquidId = beforeId; contained.Volume = oldSource; });
            tx.Do(null, () => ContainedLiquidSourcePart.DetachUnexpectedCustody(vessel, actor));
            part.Volume += amount; part.LiquidId = expectedLiquid; contained.Volume -= amount;
            tx.BeforeCommit(() => Validate(actor, vessel, zone, out var current) == null && current == part
                && contained.ParentEntity == source && contained.Context(actor, zone) && actor.GetPart<InventoryPart>() == pack
                && actor.ID == actorId && source.ID == sourceId && vessel.ID == vesselId
                && zone.GetEntityCell(actor) == actorCell && zone.GetEntityCell(source) == sourceCell
                && source.Parts.SequenceEqual(sourceParts) && vessel.Parts.SequenceEqual(vesselParts)
                && source.Parts.All(p => p.ParentEntity == source) && vessel.Parts.All(p => p.ParentEntity == vessel)
                && part.Capacity == capacity && part.Volume == before + amount && part.LiquidId == expectedLiquid
                && contained.Capacity == sourceCapacity && contained.Volume == oldSource - amount && contained.LiquidId == expectedLiquid);
            tx.AfterCommit(() =>
            {
                ZoneRenderHooks.MarkCellDirty(sourceCell, "LiquidVessel.ContainedSourceChanged");
                Diag.Record("liquid", "ContainedSourceDrawn", actor, vessel, new { source = sourceId, liquidId = expectedLiquid, amount, remaining = oldSource - amount });
                MessageLog.Add(WaterVesselService.FillMessage(vessel, amount, LiquidName(expectedLiquid), before + amount, capacity));
            });
            if (own) tx.Commit();
            return true;
        }

        /// <summary>Publish a committed finite-volume change for the exact original
        /// owner, pool and anchor. Persistent sources remain at zero; the existing
        /// poured-pool lifecycle still owns retirement. Outer rollback never calls
        /// this observer, and stale/replaced owners cannot dirty another cell.</summary>
        internal static void PublishCommittedPoolDraw(Zone zone, Entity source, LiquidPoolPart pool, Cell sourceCell)
        {
            var physics = source?.GetPart<PhysicsPart>();
            if (sourceCell == null || source?.SpatialZone != zone || zone?.GetEntityCell(source) != sourceCell
                || !sourceCell.Objects.Contains(source) || pool == null || pool.ParentEntity != source
                || source.GetPart<LiquidPoolPart>() != pool || physics == null || physics.ParentEntity != source
                || physics.Takeable || physics.InInventory != null || physics.Equipped != null || source.HasTag("Creature")) return;
            if (source.GetPart<TileStateSourcePart>() is { RequiresLiquid: true } surface)
                surface.RefreshCoating(zone, sourceCell.X, sourceCell.Y);
            MireFieldSites.RecordDraw(source, zone);
            RetireExhaustedPouredPool(zone, source, pool);
            if (source.SpatialZone == zone && zone.GetEntityCell(source) == sourceCell)
                ZoneRenderHooks.MarkCellDirty(sourceCell, "LiquidVessel.SourceChanged");
        }

        /// <summary>A finite poured owner ends with its last recoverable unit.
        /// Removal uses Zone's normal projection lifecycle and happens only after
        /// commit, so outer rollback retains the exact owner and coating. Natural
        /// authored sources deliberately keep their existing identity/lifetime.</summary>
        internal static void RetireExhaustedPouredPool(Zone zone, Entity source, LiquidPoolPart pool)
        {
            var cell = source == null ? null : zone?.GetEntityCell(source);
            var physics = source?.GetPart<PhysicsPart>();
            if (cell == null || source.BlueprintName != PoolBlueprint || pool == null || pool.Volume != 0
                || source.GetPart<LiquidPoolPart>() != pool || physics == null || physics.Takeable
                || physics.InInventory != null || physics.Equipped != null || source.HasTag("Creature")
                || source.HasPart<TileStateSourcePart>() || source.HasPart<WellPart>()) return;
            if (zone.RemoveEntity(source)) ZoneRenderHooks.MarkCellDirty(cell, "LiquidVessel.SourceExhausted");
        }

        static bool Pour(Entity actor, Entity vessel, PourSource part, Zone zone, string[] bits,
            string command, InventoryTransaction transaction, bool own, Cell worldToolCell)
        {
            if (!int.TryParse(bits[2], NumberStyles.None, CultureInfo.InvariantCulture, out int expectedVolume)
                || !int.TryParse(bits[bits.Length-2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
                || !int.TryParse(bits[bits.Length-1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y))
                return Reject(actor, vessel, command, "invalid-selection");
            string liquidId = part.LiquidId; int before = part.Volume; int amount = command.StartsWith(OnePrefix, StringComparison.Ordinal) ? Math.Min(1, before) : before;
            if (amount <= 0) return Reject(actor, vessel, command, "empty");
            if (Decode(bits[1]) != liquidId || expectedVolume != before || Decode(bits[3]) != zone.ZoneID)
                return Reject(actor, vessel, command, "contents-or-zone-changed");
            var selected = zone.GetCell(x, y);
            if ((worldToolCell != null && worldToolCell != selected)
                || (part.WaterOnly && (selected == null || !selected.IsVisible || !selected.Explored)))
                return Reject(actor, vessel, command, "ground-changed");
            string invalid = ValidDestination(zone, actor, liquidId, x, y, out Entity destination);
            if (invalid != null) return Reject(actor, vessel, command, invalid);
            if (!FireDouse.TryQuote(zone,x,y,liquidId,amount,out var cooling)
                || (bits.Length==7 ? cooling==null || cooling.Key!=Decode(bits[4]) : cooling!=null))
                return Reject(actor,vessel,command,"cooling-selection-changed");
            if(cooling!=null && !transaction.TryClaim(cooling.Hearth,actor,command)) return Reject(actor,vessel,command,"hearth-in-use");
            int residual=cooling?.Residual ?? amount;
            var actorCell=zone.GetEntityCell(actor);
            var vesselParts=vessel.Parts.ToArray(); int vesselCapacity=part.Capacity;
            var irrigation = residual>0 ? CropPourIrrigation.Capture(zone, x, y, liquidId) : null;
            bool created = destination == null && residual > 0;
            if (created)
            {
                destination = MaterialReactionResolver.Factory?.CreateEntity(PoolBlueprint);
                var prepared = destination?.GetPart<LiquidPoolPart>();
                var physical = destination?.GetPart<PhysicsPart>();
                if (prepared == null || prepared.Volume != 0 || !string.IsNullOrEmpty(prepared.LiquidId)
                    || physical == null || physical.Takeable || physical.InInventory != null || physical.Equipped != null
                    || destination.HasTag("Creature") || destination.SpatialZone != null)
                    return Reject(actor, vessel, command, "missing-ground-pool");
                // Factory callbacks are allowed to run arbitrary game code. Recheck
                // the captured actor, contents and destination before paying.
                if (ValidatePour(actor, vessel, zone, out var current) != null || current.Owner != part.Owner
                    || zone.GetEntityCell(actor) != actorCell || part.Capacity != vesselCapacity
                    || (part.WaterOnly && (!selected.IsVisible || !selected.Explored))
                    || part.Volume != before || part.LiquidId != liquidId
                    || ValidDestination(zone, actor, liquidId, x, y, out var appeared) != null || appeared != null)
                    return Reject(actor, vessel, command, "state-changed-during-preparation");
            }
            if (destination!=null && !transaction.TryClaim(destination, actor, command)) return Reject(actor, vessel, command, "destination-in-use");
            var pool = destination?.GetPart<LiquidPoolPart>();
            int oldPool = pool?.Volume ?? 0; string oldId = pool?.LiquidId;
            if (oldPool < 0 || (long)oldPool + residual > int.MaxValue)
                return Reject(actor, vessel, command, "destination-overflow");
            Entity recipient = destination;
            int previousCoating = zone.TileState.CoatingTurns(x, y, liquidId);
            bool vesselDebited = false, poolCredited = false;
            int recoverableCredit=residual;
            transaction.Do(null, () =>
            {
                if (cooling == null) part.Set(before, liquidId);
                else if (vesselDebited)
                {
                    if (part.StillAttached(vessel)
                        && (part.LiquidId == liquidId || part.Volume == 0 && string.IsNullOrEmpty(part.LiquidId)))
                        part.Set(WaterQuantityUndo.Restore(part.Volume, -amount, part.Capacity), liquidId);
                    else Diag.Record("liquid","CoolingUndoIdentityChanged",actor,vessel);
                }
                // Removal must see the staged liquid identity to erase its pool
                // projection, then restore any older independent coating lease.
                if (created && recipient.SpatialZone == zone && (cooling==null || recipient.GetPart<LiquidPoolPart>()==pool
                    && pool.ParentEntity==recipient && recipient.GetPart<PhysicsPart>()?.InInventory==null
                    && recipient.GetPart<PhysicsPart>()?.Equipped==null && pool.LiquidId==liquidId
                    && (pool.Volume==recoverableCredit || pool.Volume==0)))
                {
                    zone.RemoveEntity(recipient);
                    if (previousCoating > 0) zone.TileState.WriteCoating(x, y, liquidId, previousCoating);
                }
                if(pool!=null)
                {
                    if(cooling==null) { pool.Volume=oldPool; pool.LiquidId=oldId; }
                    else if(poolCredited)
                    {
                        if(recipient.GetPart<LiquidPoolPart>()==pool && pool.ParentEntity==recipient && pool.LiquidId==liquidId)
                        { pool.Volume=WaterQuantityUndo.Restore(pool.Volume,recoverableCredit); if(!created && pool.Volume==oldPool) pool.LiquidId=oldId; }
                        else Diag.Record("liquid","CoolingPoolUndoIdentityChanged",actor,recipient);
                    }
                }
            });
            part.Set(before - amount, liquidId);
            vesselDebited = true;
            if(pool!=null && residual>0) { pool.Volume += residual; pool.LiquidId = liquidId; poolCredited=true; }
            if (created)
            {
                pool.Initialize();
                if (recipient.GetPart<RenderPart>() is RenderPart render) render.DisplayName = LiquidName(liquidId) + " puddle";
                if (!zone.AddEntity(recipient, x, y)) return Reject(actor, vessel, command, "placement-refused");
            }
            if (cooling != null || part.WaterOnly)
            {
                transaction.BeforeCommit(() => ValidatePour(actor, vessel, zone, out var current) == null && current.Owner == part.Owner
                    && zone.GetEntityCell(actor) == actorCell && part.Capacity == vesselCapacity && part.Volume == before - amount
                    && part.LiquidId == (before == amount ? "" : liquidId) && vessel.Parts.SequenceEqual(vesselParts)
                    && vesselParts.All(p => p.ParentEntity == vessel) && (cooling == null || cooling.Current()));
                if (cooling != null) transaction.AfterCommit(() => cooling.Publish(actor));
            }
            if (residual > 0 && irrigation?.Apply(actor, zone, recipient, transaction, cooling != null) == true)
                recoverableCredit--;
            if(cooling!=null && pool!=null)
            {
                int committedPool=pool.Volume;
                var recipientCell=zone.GetEntityCell(recipient);
                var recipientPhysics=recipient.GetPart<PhysicsPart>();
                transaction.BeforeCommit(()=>recipientCell==zone.GetCell(x,y) && zone.GetEntityCell(recipient)==recipientCell
                    && recipient.GetPart<LiquidPoolPart>()==pool && pool.ParentEntity==recipient && pool.Volume==committedPool
                    && pool.LiquidId==liquidId && recipient.GetPart<PhysicsPart>()==recipientPhysics && recipientPhysics?.ParentEntity==recipient
                    && recipientPhysics.InInventory==null && recipientPhysics.Equipped==null && !recipientPhysics.Takeable
                    && LiquidSourceSafety.IsUnmixedCell(zone,x,y,liquidId));
            }
            int capacity=part.Capacity;
            var audio=liquidId=="water" && recipient!=null && residual>0?WorldAudioUtility.Take(actor,vessel,zone,WorldAudioCue.WaterPour,recipient,false,
                ()=>part.StillAttached(vessel)&&part.Capacity==capacity&&part.Volume==before-amount
                    &&part.LiquidId==(before==amount?"":"water")&&recipient.GetPart<LiquidPoolPart>()==pool
                    &&pool.ParentEntity==recipient&&pool.Volume==oldPool+residual&&pool.LiquidId=="water"):null;
            transaction.AfterCommit(()=>audio?.Publish());
            if(residual>0) transaction.AfterCommit(() => ApplyContact(zone, actor, recipient, pool, x, y, liquidId, residual));
            if (residual > 0 && vessel.BlueprintName == "GreybladderCup")
                transaction.AfterCommit(() => EntityVisualHooks.EmitTool(actor, zone, zone.GetCell(x,y), ToolGesture.PourCup, liquidId));
            transaction.AfterCommit(() => Diag.Record("liquid", "VesselPoured", actor, vessel,
                new { destination = recipient?.ID, liquidId, amount, evaporated = cooling?.Used ?? 0,
                    absorbed = residual - recoverableCredit, recoverable = recoverableCredit, x, y }));
            transaction.AfterCommit(() =>
            {
                string poured = $"You pour {Measures(amount)} of {LiquidName(liquidId)}";
                MessageLog.Add(poured + (cooling == null ? " onto the ground."
                    : $". {cooling.Used} {(cooling.Used == 1 ? "evaporates" : "evaporate")}. {recoverableCredit} recoverable."));
            });
            if (own) transaction.Commit();
            return true;
        }

        static void ApplyContact(Zone zone, Entity actor, Entity pool, LiquidPoolPart captured, int x, int y, string liquidId, int amount)
        {
            var physical=pool?.GetPart<PhysicsPart>();
            if (zone.GetEntityCell(pool) != zone.GetCell(x,y) || captured==null || pool.GetPart<LiquidPoolPart>()!=captured
                || captured.ParentEntity!=pool || captured.LiquidId!=liquidId || captured.Volume<=0
                || physical==null || physical.ParentEntity!=pool || physical.InInventory!=null || physical.Equipped!=null || physical.Takeable) return;
            foreach (var target in zone.GetOccupants(x, y).Where(e => e.HasTag("Creature")).ToArray())
            {
                var contact = GameEvent.New("EntityEnteredCell");
                contact.SetParameter("Actor", (object)target); contact.SetParameter("Zone", (object)zone);
                pool.FireEventAndRelease(contact);
            }
            ZoneTileStateSystem.WriteCoating(zone, x, y, liquidId, PouredCoatingTurns, actor, "PourLiquidVessel");
            ZoneTileStateSystem.ResolveAfterAbility(zone, actor);
        }

        // A coating can steam away while the physical pool still holds liquid.
        // Measure just this disclosed owner, even when ice or mixing prevents a draw.
        internal static (string Supply, string Blocker) ReadPool(DescribeContext context, LiquidPoolPart pool)
        {
            var owner = context?.Owner;
            var zone = context?.Zone;
            var cell = context?.Cell;
            // Terrain visibility is shared. The actual source and its contact
            // are checked on their own floor, including a raised outlet.
            var ground = cell?.Level == WalkLevel.Upper ? zone?.GetCell(cell.X, cell.Y) : cell;
            if (context?.Viewer == null || pool == null || !CellStatusReadout.IsDisclosedCell(zone, ground)
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                || MorrowfastSceneRuntime.RiverPoolBelowDeck(cell, owner)
                || SpatialQuery.DistanceToCell(zone, context.Viewer, cell.X, cell.Y) > 1) return default;

            if (pool.Volume==0 && owner.HasPart<PeatShelfPart>()
                && PeatShelfPart.At(zone,cell.X,cell.Y)!=PeatShelfPart.Face.None) return default;
            string issue = ValidSource(zone, context.Viewer, owner, pool, null, requireVolume: false);
            if (issue != null && issue is not ("frozen-water" or "mixed-source")) return default;
            string blocker = issue switch
            {
                "frozen-water" => "The liquid is frozen. Thaw it before filling.",
                "mixed-source" => "This pool is mixed. Fill from an unmixed source.",
                _ => null
            };

            if (owner == zone.BankPool || zone.IsSpillReceiver(owner))
            {
                bool high = owner == zone.BankPool;
                if (pool.Volume == 0) return (high ? "The raised pool is dry." : "There is no fresh water to draw here.", null);
                string stock = pool.Volume == 1 ? "1 dram of water." : $"{pool.Volume} drams of water.";
                return (high ? stock + $" One dram can flow over the lip every {Zone.TurnsPerDram} turns." : stock, blocker);
            }

            if (owner.BlueprintName == "SpreadDrawPoint" && pool.LiquidId == "water")
                return (SpreadExplorationReadout.Describe(owner), pool.Volume > 0 ? blocker : null);

            bool seep = pool.LiquidId == "oil" && owner.GetPart<TileStateSourcePart>() is { CoatingTurns: > 0 } film
                && film.ParentEntity == owner && film.EffectiveCoating == pool.LiquidId;
            if (pool.Volume == 0)
                return (seep && zone.TileState.HasCoating(cell.X, cell.Y, pool.LiquidId)
                    ? "No oil left to draw. Oil still coats the ground." : "This pool is empty.", null);

            string amount = Measures(pool.Volume);
            if (seep && blocker == null)
                return ($"{amount} of oil to draw. Use it to refuel an unlit torch or feed a hearth.", null);
            string verb = pool.Volume == 1 ? "remains" : "remain";
            return ($"{amount} of {LiquidName(pool.LiquidId)} {verb}.", blocker);
        }

        internal static string DescribeContainerBlocker(DescribeContext context, LiquidPoolPart pool)
        {
            var actor = context.Viewer;
            var zone = context.Zone;
            var pack = actor?.GetPart<InventoryPart>();
            if (pack == null || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return null;
            bool freshWater = pool.LiquidId == "water";
            bool full = false, otherLiquid = false, stacked = false;
            foreach (var vessel in pack.Objects)
            {
                if (freshWater && WaterVesselService.RecipientCurrent(actor, vessel, zone, out var skin))
                {
                    if (skin.Charges < skin.Capacity) return null;
                    full = true;
                    continue;
                }
                if (Validate(actor, vessel, zone, out var part, allowStack: true) != null
                    || !PoolRecipient(actor, vessel, zone, part, single: false))
                    continue;
                if (part.Volume == part.Capacity) full = true;
                else if (part.Volume > 0 && part.LiquidId != pool.LiquidId) otherLiquid = true;
                else if (vessel.GetPart<StackerPart>()?.StackCount > 1) stacked = true;
                else return null;
            }

            if (stacked) return "Choose Separate one on a flask or cup in your pack before filling.";
            if (!full && !otherLiquid)
                return freshWater ? "Bring a container that can hold water." : $"Bring a flask or cup to collect {LiquidName(pool.LiquidId)}.";

            string vesselName = freshWater ? "water containers" : "flasks";
            string reason = (full, otherLiquid) switch
            {
                (true, true) => $"Your {vesselName} are full or hold another liquid.",
                (true, false) => $"Your {vesselName} are full.",
                _ => $"Your {vesselName} hold another liquid."
            };
            return freshWater ? reason + " Use a water container with room."
                : $"{reason} Use an empty flask to collect {LiquidName(pool.LiquidId)}.";
        }

        static string Validate(Entity actor, Entity vessel, Zone zone, out LiquidVesselPart part, bool allowStack = false)
        {
            part = vessel?.GetPart<LiquidVesselPart>();
            if (actor == null || part == null || zone?.GetEntityCell(actor) == null) return "missing-context";
            if (CombatSystem.IsDeathHandled(actor) || (actor.GetStat("Hitpoints") is Stat hp && hp.Value <= 0)) return "actor-dead";
            if (actor.GetPart<InventoryPart>()?.Objects.Contains(vessel) != true
                || vessel.SpatialZone != null || vessel.GetPart<PhysicsPart>()?.InInventory != actor
                || vessel.GetPart<PhysicsPart>()?.Equipped != null
                || !allowStack && (vessel.GetPart<StackerPart>()?.StackCount ?? 1) != 1) return "not-carried";
            if (part.Capacity <= 0 || part.Volume < 0 || part.Volume > part.Capacity
                || (part.Volume == 0 ? !string.IsNullOrEmpty(part.LiquidId) : string.IsNullOrEmpty(part.LiquidId))) return "invalid-vessel";
            if (!LiquidRegistry.IsInitialized || (part.Volume > 0 && LiquidRegistry.Get(part.LiquidId) == null)) return "unknown-liquid";
            return null;
        }
        static bool PoolRecipient(Entity actor, Entity vessel, Zone zone, LiquidVesselPart part, bool single = true)
            => WorldResourceActions.ActorCurrent(actor, zone) && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && WorldResourceActions.Carried(actor, vessel, single) && part.ParentEntity == vessel
                && vessel.GetPart<LiquidVesselPart>() == part && vessel.Parts.Count(candidate => candidate is LiquidVesselPart) == 1;

        private static bool StoredRecipient(Entity vessel, LiquidVesselPart part)
            => part != null && vessel != null && part.ParentEntity == vessel && vessel.GetPart<LiquidVesselPart>() == part
                && vessel.Parts.Count(candidate => candidate is LiquidVesselPart) == 1 && part.Capacity > 0
                && vessel.SpatialZone == null && !string.IsNullOrEmpty(vessel.ID) && !vessel.HasTag("Creature")
                && !vessel.HasTag("Terrain") && !vessel.HasPart<WaterskinPart>() && !vessel.HasPart<ContainerPart>()
                && vessel.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Equipped: null } physics && physics.ParentEntity == vessel
                && (vessel.GetPart<StackerPart>() is not { } stack || stack.ParentEntity == vessel && stack.StackCount == 1)
                && LiquidRegistry.IsInitialized;

        private static bool RetiringSource(Entity source, Zone zone)
            => source?.BlueprintName == PoolBlueprint && WorldResourceActions.Ground(source, zone)
                && source.GetPart<PhysicsPart>() is { Solid: false, Takeable: false } && !source.HasTag("Solid")
                && !source.HasPart<TileStateSourcePart>() && !source.HasPart<SpatialFootprintPart>()
                && zone.GetEntityCell(source) is { } cell && cell.Occupants.Count(owner => owner.HasPart<LiquidPoolPart>()) == 1
                && zone.GetReadOnlyEntities().Count(owner => owner.ID == source.ID) == 1;

        internal static string ValidSource(Zone zone, Entity actor, Entity source, LiquidPoolPart pool, LiquidVesselPart vessel,
            bool requireVolume = true, Cell stance = null)
        {
            if (pool == null || pool.ParentEntity != source || source.GetPart<LiquidPoolPart>() != pool
                || source.Parts.Count(candidate => candidate is LiquidPoolPart) != 1
                || pool.Volume < 0 || (requireVolume && pool.Volume == 0)
                || source.HasPart<FiniteLiquidFilmPart>() || source.HasPart<WellPart>() || source.HasPart<ContainedLiquidSourcePart>()
                || source.HasTag("Creature") || source.GetPart<PhysicsPart>()?.Takeable != false
                || !PoolReachable(zone, actor, source, stance)) return "source-unavailable";
            if (LiquidRegistry.Get(pool.LiquidId) == null) return "unknown-liquid";
            if ((pool.LiquidId == "water" || LiquidRegistry.Get(pool.LiquidId)?.GroundReactionFamily == "water")
                && !LiquidSourcePhase.CanDrawWater(zone, source)) return "frozen-water";
            if (vessel?.Volume > 0 && vessel.LiquidId != pool.LiquidId) return "unlike-liquids";
            if (!LiquidSourceSafety.IsUnmixedSource(zone, source, pool.LiquidId)) return "mixed-source";
            return null;
        }

        private static bool PoolReachable(Zone zone, Entity actor, Entity source, Cell stance)
        {
            if (stance == null) return WorldResourceActions.Nearby(actor, source, zone);
            return WorldResourceActions.Ground(source, zone) && stance.ParentZone == zone
                && zone.GetCell(stance.X, stance.Y, stance.Level) == stance && zone.GetEntityCell(source) is { } sourceCell
                && sourceCell.Level == stance.Level
                && Math.Max(Math.Abs(stance.X - sourceCell.X), Math.Abs(stance.Y - sourceCell.Y)) == 1;
        }

        private static Cell FillEdge(Cell[] contacts, Cell selected, Cell here)
            => selected != null && contacts.Contains(selected) ? selected
                : contacts.Contains(here) ? here : contacts[0];

        private static IEnumerable<Cell> VisibleFillContacts(Entity actor, Entity source, Zone zone)
        {
            foreach (var cell in zone.GetOccupiedCells(source))
                if (SpatialQuery.DistanceToCell(zone, actor, cell.X, cell.Y) <= 1
                    && WorldResourceActions.DisclosedGroundOccupant(source, zone, cell)) yield return cell;
        }

        static string ValidDestination(Zone zone, Entity actor, string liquidId, int x, int y, out Entity pool)
        {
            pool = null; var cell = zone.GetCell(x, y);
            if (cell == null || SpatialQuery.DistanceToCell(zone, actor, x, y) > 1 || !cell.IsPassable()) return "destination-out-of-reach";
            if (!LiquidSourceSafety.IsUnmixedCell(zone, x, y, liquidId)) return "mixed-destination";
            foreach (var entity in cell.Occupants)
            {
                var candidate = entity.GetPart<LiquidPoolPart>();
                if (candidate == null || entity.HasPart<FiniteLiquidFilmPart>()) continue;
                var physical = entity.GetPart<PhysicsPart>();
                if (physical?.Takeable == true || physical?.InInventory != null || physical?.Equipped != null)
                    return "destination-not-ground";
                if (candidate.Volume < 0 || (candidate.Volume > 0 && candidate.LiquidId != liquidId)) return "invalid-destination";
                if (candidate.LiquidId == liquidId && pool == null) pool = entity;
            }
            return null;
        }
        internal static string Measures(int amount) => amount == 1 ? "1 measure" : $"{amount} measures";

        static string LiquidName(string id) => LiquidRegistry.Get(id)?.DisplayName ?? id;
        static string Encode(string value) => Uri.EscapeDataString(value ?? "");
        static string Decode(string value) => Uri.UnescapeDataString(value ?? "");
        static bool Reject(Entity actor, Entity vessel, string command, string reason)
        {
            Diag.Record("liquid", "VesselRejected", actor, vessel, new { command, reason });
            MessageLog.Add("You cannot transfer that liquid (" + reason.Replace('-', ' ') + ").");
            return false;
        }
    }

    /// <summary>Conservative purity check for the single-liquid pool model.
    /// Co-located unlike physical pools/coatings cannot be sampled as clean water
    /// or separated into pure components through inventory actions.</summary>
    public static class LiquidSourceSafety
    {
        public static bool IsUnmixedPool(Zone zone, Entity source)
        {
            var part = source?.GetPart<LiquidPoolPart>();
            if (part == null || part.Volume <= 0 || source.HasPart<FiniteLiquidFilmPart>() || string.IsNullOrEmpty(part.LiquidId) || zone?.GetEntityCell(source) == null) return false;
            return IsUnmixedSource(zone, source, part.LiquidId);
        }
        /// <summary>Checks every occupied source cell, including renewing springs
        /// that have no finite LiquidPoolPart. This never purifies a mixed cell.</summary>
        public static bool IsUnmixedSource(Zone zone, Entity source, string liquidId)
        {
            if (zone?.GetEntityCell(source) == null) return false;
            foreach (var cell in zone.GetOccupiedCells(source))
                if (!Unmixed(zone, cell, liquidId)) return false;
            return true;
        }
        public static bool IsUnmixedCell(Zone zone, int x, int y, string liquidId)
        {
            return Unmixed(zone, zone?.GetCell(x, y), liquidId);
        }

        static bool Unmixed(Zone zone, Cell cell, string liquidId)
        {
            if (cell == null || string.IsNullOrEmpty(liquidId)) return false;
            foreach (var entity in cell.Occupants)
            {
                var pool = entity.GetPart<LiquidPoolPart>();
                if (pool != null && (pool.Volume < 0 || (pool.Volume > 0 && pool.LiquidId != liquidId))) return false;
                var source = entity.GetPart<TileStateSourcePart>();
                if (source != null && source.CoatingTurns > 0 && !string.IsNullOrEmpty(source.EffectiveCoating) && source.EffectiveCoating != liquidId) return false;
            }
            // The tile coating grid belongs to the ground beneath the bank.
            if (cell.Level == WalkLevel.Upper) return true;
            var coatings = zone.TileState.Get(cell.X, cell.Y)?.Coatings;
            return coatings == null || !coatings.Any(c => c.Turns > 0 && c.Id != liquidId);
        }
    }
}
