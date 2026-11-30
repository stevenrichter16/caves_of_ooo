using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>A local worker who may quote for a physical handover.</summary>
    public sealed class LocalPorterPart : Part, IInventoryActionReceiptOwner, IDescribeState
    {
        public override string Name => "LocalPorter";
        public Entity Ledger;
        private const int MaximumSteps = 32;
        private static readonly (int dx, int dy)[] Directions = { (0, -1), (1, 0), (0, 1), (-1, 0) };
        internal static ReadOnlySpan<(int dx, int dy)> ApproachDirections => Directions;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 38;

        public bool OwnsInventoryReceipt(string command) => LocalCarrierOutfitting.IsCommand(command);

        public string DescribeState(DescribeContext context) => Ledger?.GetPart<LocalPorterLedgerPart>()?.Worker == ParentEntity
            && context.Viewer?.HasTag("Player") == true && WorldResourceActions.Nearby(context.Viewer, ParentEntity, context.Zone)
            && RouteWorkMenu.Visible(context.Zone.GetEntityCell(ParentEntity)) ? LocalCarrierOutfitting.Describe(ParentEntity) : null;

        public bool TryQuote(Entity payer, Entity parcel, Entity shelf, Zone zone, out LocalPorterQuote quote, out string refusal)
        {
            quote = default;
            var worker = ParentEntity;
            if (!LocalGatheringClaims.Alive(payer) || !PreparationActions.CurrentActor(payer, zone)
                || payer.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true || !Available(worker, zone)
                || payer == worker || SpatialQuery.Distance(zone, payer, worker) > 1 || FactionManager.IsHostile(worker, payer))
                return Refuse("Speak to a porter who is free to work.", out refusal);
            if (!WorldResourceActions.Ground(parcel, zone) || parcel.GetPart<PhysicsPart>()?.Takeable != true
                || SpatialQuery.Distance(zone, worker, parcel) > 1 || SpatialQuery.Distance(zone, payer, parcel) > 1)
                return Refuse($"Set a box with {DeliveryStoragePart.ParcelMeasureText(shelf, zone)} measures of lining clay beside you and the porter.", out refusal);
            int weight = DeliveryStoragePart.ParcelWeightOrZero(parcel, zone, shelf);
            if (weight == 0)
                return Refuse($"The shelf takes one box packed with {DeliveryStoragePart.ParcelMeasureText(shelf, zone)} measures of lining clay.", out refusal);
            long looseWeight = parcel.GetPart<ContainerPart>().Contents.Sum(item => (long)InventoryPart.GetItemWeight(item));
            if (looseWeight < 0 || looseWeight > weight)
                return Refuse("The contents do not match the weight of this box.", out refusal);
            if (!LocalGatheringClaims.Ground(shelf, zone) || shelf.GetPart<DeliveryStoragePart>() is not { ReceivesParcels: true } storage
                || !storage.Intact(shelf, shelf.GetPart<ContainerPart>()) || shelf.GetPart<ContainerPart>().IsLocked
                || shelf.GetPart<ContainerPart>().Contents.Count != 0)
                return Refuse("The receiving shelf needs an open place for the box.", out refusal);
            if (new[] { payer, worker, parcel, shelf }.Any(owner => zone.GetReadOnlyEntities().Count(e => e.ID == owner.ID) != 1))
                return Refuse("The people, loading point and shelf must still be here.", out refusal);

            if (!Fits(worker, parcel, alreadyCarried: false, out int freeBefore, shelf))
                return Refuse("The porter cannot carry this box with their current gear.", out refusal);

            var steps = Route(worker, shelf, zone);
            if (steps == null || steps.Count == 0)
                return Refuse("The porter needs a short, clear route to the receiving shelf.", out refusal);
            int fare = FareFor(steps.Count, weight);
            if (TradeSystem.GetDrams(payer) < fare)
                return Refuse("The fare is " + fare + " drams. You can still carry the box yourself.", out refusal);

            int pace = worker.GetPart<InventoryPart>().SpeedWithAddedObject(parcel);
            quote = new LocalPorterQuote(fare, weight, (int)looseWeight, freeBefore, steps.AsReadOnly(), pace);
            refusal = null;
            return true;
        }

        internal bool TryFasterQuote(Entity payer, Entity shelf, Zone zone, LocalPorterQuote ordinary, out LocalPorterQuote quote)
        {
            quote = default;
            if (ordinary.ClearWalkingTurns == null || ordinary.WalkingEnergy <= ordinary.Steps.Count * TurnManager.ActionThreshold)
                return false;
            var steps = FasterObservedRoute(ParentEntity, zone.GetEntityCell(shelf), zone, ordinary);
            if (steps == null) return false;
            int fare = FareFor(steps.Count, ordinary.LoadedWeight);
            if (TradeSystem.GetDrams(payer) < fare) return false;
            quote = new LocalPorterQuote(fare, ordinary.LoadedWeight, ordinary.LooseWeight, ordinary.FreeBefore,
                steps.AsReadOnly(), ordinary.Pace);
            return quote.ClearWalkingTurns < ordinary.ClearWalkingTurns;
        }

        private static int FareFor(int steps, int weight) => 2 + (steps + 7) / 8 + (weight + 3) / 4;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID is "GetInventoryActions" or "InventoryAction")
                return LocalCarrierOutfitting.Handle(ParentEntity, e, AtEquipmentPost);
            if (e.ID != AIBoredEvent.ID || Ledger?.GetPart<LocalPorterLedgerPart>() is not { } order || order.Worker != ParentEntity)
                return true;
            var zone = ParentEntity?.SpatialZone;
            if (order.TryAct(zone) || !order.Active && ReturnToPost(zone, order)) { e.Handled = true; return false; }
            return true;
        }

        private bool AtEquipmentPost(Zone zone) => Ledger?.GetPart<LocalPorterLedgerPart>() is { Active: false } order
            && order.Worker == ParentEntity && order.SiteCurrent(zone) && Available(ParentEntity, zone)
            && SpatialQuery.Distance(zone, ParentEntity, Ledger) <= 1;

        private bool ReturnToPost(Zone zone, LocalPorterLedgerPart order)
        {
            var worker = ParentEntity;
            if (!Available(worker, zone) || !order.SiteCurrent(zone)) return false;
            var route = Route(worker, Ledger, zone);
            if (route == null || route.Count == 0) return false;
            var here = zone.GetEntityCell(worker);
            var next = route[0];
            return MovementSystem.TryMoveChecked(worker, zone, next.X - here.X, next.Y - here.Y,
                () => zone.GetEntityCell(worker) == here && Available(worker, zone)
                    && order.SiteCurrent(zone) && !order.Active && ClearStep(worker, zone, next));
        }

        internal bool Fits(Entity worker, Entity parcel, bool alreadyCarried, out int freeBefore, Entity shelf = null)
        {
            freeBefore = 0;
            return worker?.SpatialZone is { } zone && FitsWeight(worker, parcel,
                DeliveryStoragePart.ParcelWeightOrZero(parcel, zone, shelf), alreadyCarried, out freeBefore);
        }

        internal static bool FitsWeight(Entity worker, Entity parcel, int weight, bool alreadyCarried, out int freeBefore)
        {
            freeBefore = 0;
            if (worker?.GetPart<InventoryPart>() is not { } pack || worker.SpatialZone == null) return false;
            if (weight <= 0 || !HandlingService.CanLift(worker, parcel, out _)) return false;
            int capacity = pack.GetMaxCarryWeight();
            if (pack.MaxWeight >= 0) capacity = Math.Min(capacity, pack.MaxWeight);
            int carried = pack.GetCarriedWeight();
            if (carried < 0 || capacity < (long)carried + (alreadyCarried ? 0 : weight)) return false;
            freeBefore = capacity - carried;
            return true;
        }

        internal bool Available(Entity worker, Zone zone) =>
            worker?.GetPart<LocalPorterPart>() == this && worker.GetStatValue("Strength") > 0
            && CanDoLocalWork(worker, zone);

        internal static bool CanDoLocalWork(Entity worker, Zone zone)
        {
            if (!LocalGatheringClaims.Alive(worker) || !PreparationActions.CurrentActor(worker, zone)
                || !worker.HasTag("Creature") || worker.HasTag("Player") || worker.HasPart<SpatialFootprintPart>()
                || worker.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || worker.HasEffect<RootedEffect>() || worker.GetEffect<GrappledEffect>() is { Broken: false }
                || worker.GetPart<BrainPart>() is not BrainPart brain || brain.Target != null || brain.PartyLeader != null
                || brain.PeekGoal()?.IsBusy() == true
                || TradeSystem.TraderUnableToTrade(worker, out _)) return false;
            var manager = WorldLocationContext.For(zone);
            if (manager != null && manager.ActiveZone != zone) return false;
            var from = zone.GetEntityCell(worker);
            return !zone.GetReadOnlyEntities().Any(other => other != worker && other.HasTag("Creature")
                && LocalGatheringClaims.Alive(other) && FactionManager.IsHostile(other, worker)
                && zone.GetEntityCell(other) is Cell at && Distance(from, at) <= Math.Min(8, brain.SightRadius)
                && AIHelpers.HasLineOfSight(zone, from.X, from.Y, at.X, at.Y));
        }

        internal static List<Cell> Route(Entity worker, Entity shelf, Zone zone, Func<Cell, bool> suitableEndpoint = null)
            => RouteToCell(worker, zone.GetEntityCell(shelf), zone, suitableEndpoint);

        internal static List<Cell> RouteToCell(Entity worker, Cell target, Zone zone, Func<Cell, bool> suitableEndpoint = null,
            Cell plannedStart = null)
            => FindRoute(worker, target, zone, plannedStart, MaximumSteps, false, suitableEndpoint);

        internal static List<Cell> RouteToCellAfterDrain(Entity worker, Cell target, Zone zone,
            Func<Cell, bool> suitableEndpoint, Cell plannedStart, Entity drainedPool)
            => FindRoute(worker, target, zone, plannedStart, MaximumSteps, false, suitableEndpoint, drainedPool);

        internal static List<Cell> RouteToExactCell(Entity worker, Cell target, Zone zone, int maximumSteps)
            => FindRoute(worker, target, zone, null, Math.Min(maximumSteps, MaximumSteps), true, null);

        private static List<Cell> FindRoute(Entity worker, Cell target, Zone zone, Cell plannedStart, int maximumSteps,
            bool exact, Func<Cell, bool> suitableEndpoint, Entity drainedPool = null)
        {
            if (zone == null || maximumSteps < 0) return null;
            var start = plannedStart ?? zone.GetEntityCell(worker);
            if (start?.ParentZone != zone || target?.ParentZone != zone
                || Distance(start, target) > maximumSteps + (exact ? 0 : 1)) return null;
            var opening = drainedPool == null ? null : zone.GetEntityCell(drainedPool);
            if (drainedPool != null && !StepAfterDrain(worker, zone, opening, drainedPool)) return null;
            bool CanStopAt(Cell cell) => exact ? cell == target
                : Distance(cell, target) <= 1 && suitableEndpoint?.Invoke(cell) != false;
            if (CanStopAt(start)) return new List<Cell>();
            var visited = new Dictionary<Cell, (Cell prior, int steps)> { [start] = (null, 0) };
            var pending = new Queue<Cell>();
            pending.Enqueue(start);
            while (pending.Count > 0)
            {
                var at = pending.Dequeue();
                if (CanStopAt(at))
                {
                    var result = new List<Cell>();
                    for (var next = at; next != start; next = visited[next].prior) result.Add(next);
                    result.Reverse();
                    return result;
                }
                int steps = visited[at].steps + 1;
                if (steps > maximumSteps) continue;
                foreach (var (dx, dy) in Directions)
                {
                    var next = zone.GetCell(at.X + dx, at.Y + dy);
                    if (next == null || (!exact && next == target) || visited.ContainsKey(next)
                        || (next != opening && !ClearStep(worker, zone, next))) continue;
                    visited.Add(next, (at, steps));
                    pending.Enqueue(next);
                }
            }
            return null;
        }

        private static List<Cell> FasterObservedRoute(Entity worker, Cell target, Zone zone, LocalPorterQuote ordinary)
        {
            var start = zone.GetEntityCell(worker);
            if (start == null || target == null) return null;
            var entryCosts = new Dictionary<Cell, int>();
            int EntryCost(Cell cell)
            {
                if (entryCosts.TryGetValue(cell, out int cached)) return cached;
                int cost = ObserveTransitStep(zone, cell, worker) == true
                    ? TurnManager.ActionThreshold + WalkingFootingPart.EntrySurcharge(cell, disclosedOnly: true)
                    : 0;
                entryCosts.Add(cell, cost);
                return cost;
            }

            // The comparison needs a known cost on both walks. Unknown squares cannot favor either quote.
            if (ordinary.Steps.Any(step => EntryCost(step) == 0)) return null;
            int bestEffort = ordinary.WalkingEnergy;
            int bestVisit = -1;
            var visits = new List<(Cell cell, int effort, int prior)> { (start, 0, -1) };
            var lowestEffort = new Dictionary<Cell, int> { [start] = 0 };
            int first = 0;
            // Expand in step-count order. An earlier visit with at most this effort dominates
            // a later visit to the same square under both the step and energy limits.
            for (int depth = 1; depth <= MaximumSteps && first < visits.Count; depth++)
            {
                int end = visits.Count;
                for (; first < end; first++)
                {
                    var visit = visits[first];
                    foreach (var (dx, dy) in Directions)
                    {
                        var next = zone.GetCell(visit.cell.X + dx, visit.cell.Y + dy);
                        if (next == null || next == target) continue;
                        int remaining = Math.Max(0, Math.Abs(next.X - target.X) - 1)
                            + Math.Max(0, Math.Abs(next.Y - target.Y) - 1);
                        if (depth + remaining > MaximumSteps) continue;
                        int cost = EntryCost(next);
                        int effort = visit.effort + cost;
                        if (cost == 0 || effort + remaining * TurnManager.ActionThreshold >= bestEffort
                            || (lowestEffort.TryGetValue(next, out int earlier) && earlier <= effort)) continue;
                        lowestEffort[next] = effort;
                        visits.Add((next, effort, first));
                        if (remaining != 0) continue;
                        bestEffort = effort;
                        bestVisit = visits.Count - 1;
                    }
                }
            }
            if (bestVisit < 0) return null;
            var path = new List<Cell>();
            for (int i = bestVisit; i > 0; i = visits[i].prior) path.Add(visits[i].cell);
            path.Reverse();
            return path;
        }

        internal static bool ClearStep(Entity worker, Zone zone, Cell step) => UnobstructedStep(worker, zone, step)
            && HasUsableFooting(step, zone.TileState.Get(step.X, step.Y), step)
            && TerrainNavigationWeight.ForStep(zone, step.X, step.Y, worker) == 0;

        private static bool UnobstructedStep(Entity worker, Zone zone, Cell step, Entity ignoredPool = null)
        {
            if (!zone.CanPlaceFootprint(worker, step.X, step.Y, ignoring: ignoredPool)) return false;
            foreach (var owner in step.Occupants)
            {
                if (owner == ignoredPool) continue;
                if (owner.HasPart<TriggerOnStepPart>() || (owner != worker && owner.HasTag("Creature"))
                    || owner.HasEffect<BurningEffect>() || owner.GetPart<ThermalPart>()?.IsAflame == true
                    || (owner.HasPart<LiquidPoolPart>() && !MorrowfastSceneRuntime.RiverPoolBelowDeck(step, owner))) return false;
            }
            return true;
        }

        // Ordinary poured pools remove their single legacy coating when the
        // last owner draws empty. Everything else remains after the draw.
        private static bool StepAfterDrain(Entity worker, Zone zone, Cell step, Entity pool)
        {
            if (step == null || pool.BlueprintName != LiquidVesselService.PoolBlueprint
                || pool.HasPart<FiniteLiquidFilmPart>() || pool.HasPart<TileStateSourcePart>() || pool.HasPart<SpatialFootprintPart>()
                || pool.GetPart<LiquidPoolPart>() is not { } liquid || !UnobstructedStep(worker, zone, step, pool)
                || SteamContact.ForCell(step, worker) != 0
                || step.Occupants.Any(other => other != pool && (other.HasPart<LiquidPoolPart>() || other.HasPart<GasPoolPart>()
                    || other.HasEffect<BurningEffect>() || other.GetPart<ThermalPart>()?.IsAflame == true))) return false;
            var state = zone.TileState.Get(step.X, step.Y);
            return state == null || state.Heat == 0 && state.Cold == 0 && state.Charge == 0
                && string.IsNullOrEmpty(state.Cloud) && state.Residues.Count == 0
                && (state.Coatings.Count == 0 || state.Coatings is { Count: 1 } coats && coats[0] is { } coat
                    && coat.Turns == ZoneTileState.Permanent && string.IsNullOrEmpty(coat.ProjectionOwnerId)
                    && coat.Id == liquid.LiquidId);
        }

        internal static bool CanOpenStepWithGrit(Entity worker, Zone zone, Cell step, Entity target)
        {
            var at = zone.GetEntityCell(worker);
            var end = zone.GetEntityCell(target);
            if (step == null || at == null || end == null || step == end
                || Math.Abs(step.X - at.X) + Math.Abs(step.Y - at.Y) != 1) return false;
            var state = zone.TileState.Get(step.X, step.Y);
            return state != null && state.Residues.Count == 0
                && state.Heat == 0 && state.Cold == 0 && state.Charge == 0 && string.IsNullOrEmpty(state.Cloud)
                && SurfaceCoatingsAllowWalking(step, step, state, withGrit: true, observed: false, out bool slippery)
                && slippery && UnobstructedStep(worker, zone, step)
                && TerrainNavigationWeight.ForStep(zone, step.X, step.Y, worker, step) == 0
                && Distance(at, end) <= MaximumSteps + 1
                && RouteToCell(worker, end, zone, plannedStart: step) is { Count: < MaximumSteps };
        }

        // A local observation, before a particular carrier or route is known.
        // It shares footing with ClearStep and reads only disclosed obstacles.
        internal static bool? ObserveApproachStep(Zone zone, Cell step, Entity viewer)
            => ObserveFooting(zone, step, viewer, allowBriefWater: false);

        internal static bool? ObserveTransitStep(Zone zone, Cell step, Entity viewer)
            => ObserveFooting(zone, step, viewer, allowBriefWater: true);

        private static bool? ObserveFooting(Zone zone, Cell step, Entity viewer, bool allowBriefWater)
        {
            if (step == null) return false;
            if (!CellStatusReadout.IsDisclosedCell(zone, step)) return null;
            if (!MorrowfastSceneRuntime.BridgeAnchorDisclosed(step)) return null;
            bool deck = MorrowfastSceneRuntime.BridgeDeckAt(step)?.GetPart<RenderPart>()?.Visible == true;
            Cell disclosedDeck = deck ? step : null;
            if (!HasUsableFooting(disclosedDeck, zone.TileState.Get(step.X, step.Y),
                allowBriefWater ? step : null, observed: true)) return false;
            if (WorldResourceActions.DisclosedGroundOccupant(MorrowfastSceneRuntime.BlockingOwner(step, viewer), zone, step)) return false;
            bool hasGround = deck;
            foreach (var owner in step.Occupants)
            {
                if (owner == viewer || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, step)) continue;
                if (owner.HasTag("Solid") || owner.GetPart<PhysicsPart>()?.Solid == true
                    || owner.GetPart<DoorPart>()?.IsClosed == true || owner.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true
                    || owner.HasTag("Creature") || (owner.HasPart<LiquidPoolPart>() && !MorrowfastSceneRuntime.RiverPoolBelowDeck(disclosedDeck, owner))
                    || owner.HasPart<GasPoolPart>()
                    || owner.HasPart<TriggerOnStepPart>() || owner.HasEffect<BurningEffect>() || owner.GetPart<ThermalPart>()?.IsAflame == true)
                    return false;
                hasGround |= owner.HasTag("Terrain");
            }
            return hasGround;
        }

        private static bool HasUsableFooting(Cell deck, ZoneTileState.TileState state, Cell waterGround, bool observed = false)
        {
            if (state == null || state.IsEmpty) return true;
            if (state.Heat != 0 || state.Cold != 0 || state.Charge != 0 || !string.IsNullOrEmpty(state.Cloud)
                || state.Residues.Count > 1) return false;

            // The normal movement resolver already suppresses slips over this grit.
            // The freight route retains its separate checks for ground hazards and contact.
            bool withGrit = state.Residues.Count == 1;
            if (withGrit && (state.Residues[0] is not { Id: CombatUtilityActions.GritResidue,
                Turns: > 0 and < ZoneTileState.Permanent } grit || !string.IsNullOrEmpty(grit.ProjectionOwnerId))) return false;
            return SurfaceCoatingsAllowWalking(deck, waterGround, state, withGrit, observed, out _);
        }

        private static bool SurfaceCoatingsAllowWalking(Cell deck, Cell waterGround, ZoneTileState.TileState state,
            bool withGrit, bool observed, out bool slippery)
        {
            slippery = false;
            foreach (var coating in state.Coatings)
            {
                if (MorrowfastSceneRuntime.RiverCoatingBelowDeck(deck, coating)) continue;
                if (coating == null || coating.Turns <= 0 || coating.Turns == ZoneTileState.Permanent
                    || !string.IsNullOrEmpty(coating.ProjectionOwnerId)) return false;
                var liquid = LiquidRegistry.Get(coating.Id);
                if (liquid == null || liquid.BlockAction || liquid.Sticky || liquid.PerTurnDamage?.Amount > 0
                    || liquid.StatModifiers?.Count > 0 || liquid.ResistanceModifiers?.Count > 0
                    || !string.IsNullOrEmpty(liquid.FollowOnEffect)) return false;
                if (coating.Id == "water" && !liquid.Slippery && SupportsBriefWater(waterGround, observed)) continue;
                if (!withGrit || !liquid.Slippery || liquid.SlipChance <= 0) return false;
                slippery = true;
            }
            return true;
        }

        private static bool SupportsBriefWater(Cell step, bool observed)
        {
            if (step == null) return false;
            bool ground = false;
            foreach (var owner in step.Occupants)
            {
                if (observed && !WorldResourceActions.DisclosedGroundOccupant(owner, step.ParentZone, step)) continue;
                if (owner.GetPart<TileStateSourcePart>() is { Coating: "water", CoatingTurns: > 0 }) return false;
                ground |= owner.HasTag("Terrain");
            }
            return ground;
        }

        private static int Distance(Cell a, Cell b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        private static bool Refuse(string reason, out string refusal)
        {
            refusal = reason;
            return false;
        }
    }

    public readonly struct LocalPorterQuote
    {
        public readonly int Fare;
        public readonly int LoadedWeight;
        public readonly int LooseWeight;
        public readonly int FreeBefore;
        public int FreeAfter => FreeBefore - LoadedWeight;
        public readonly IReadOnlyList<Cell> Steps;
        public readonly int? ClearWalkingTurns;
        internal readonly int Pace, WalkingEnergy;

        internal LocalPorterQuote(int fare, int loadedWeight, int looseWeight, int freeBefore, IReadOnlyList<Cell> steps, int pace)
        {
            Fare = fare;
            LoadedWeight = loadedWeight;
            LooseWeight = looseWeight;
            FreeBefore = freeBefore;
            Steps = steps;
            Pace = pace;
            // The scheduler retains extra energy between steps, so round the
            // leg once. One normal turn earns a whole action at DefaultSpeed.
            int energy = steps.Count * TurnManager.ActionThreshold;
            foreach (Cell step in steps)
                energy += WalkingFootingPart.EntrySurcharge(step, disclosedOnly: true);
            long energyPerNormalTurn = (long)TurnManager.ActionThreshold * pace;
            WalkingEnergy = energy;
            ClearWalkingTurns = pace > 0
                ? (int)(((long)energy * TurnManager.DefaultSpeed + energyPerNormalTurn - 1) / energyPerNormalTurn)
                : null;
        }
    }
}
