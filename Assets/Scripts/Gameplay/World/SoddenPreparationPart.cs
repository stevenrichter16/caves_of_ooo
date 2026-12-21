using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>One repaired, staffed southern Sodden bench. Each preparation
    /// consumes actual carried ingredients and pays its saved worker atomically.</summary>
    public sealed class SoddenPreparationPart : Part, IDescribeUse, IDescribeUseRows
    {
        public int Order => 30;

        public override string Name => "SoddenPreparation";
        public const string PrepareCommand = "PrepareSoddenDressing";
        public const string StopZoneID = "Overworld.15.7.0";
        internal const string BenchBlueprint = "SoddenDressingBench";
        internal const string LegacyBraceSentence = " Sella needs two sound timber lengths to brace it.";
        internal const string LegacyUseSentences = " Once repaired, the keeper wraps one sumpsieve pad and one knotflax cord into a field dressing for two drams."
            + " Dressings treat existing ordinary poison and bleeding; they do not protect against marsh gas.";
        const string Pad = "SumpsievePad", Cord = "KnotflaxCord", Preparation = "prepare dressing";
        public const int Fee = 2;
        static string Price => $"1 sumpsieve pad, 1 knotflax cord, {Fee} drams";
        public bool Configured;
        public Entity Worker;
        public string WorkerID = "", ZoneID = "", StationID = "";
        public int StationX, StationY;

        /// <summary>Binds the actual placed cutter and bench once during fresh
        /// generation. Normal save fields retain this identity; no load-time rebinding.</summary>
        public bool Configure(Zone zone, Entity worker)
        {
            if (Configured || zone?.ZoneID != StopZoneID || !Station(zone) || !WorkerPresent(worker, zone)
                || worker == ParentEntity || worker.ID == ParentEntity.ID
                || SpatialQuery.Distance(zone, worker, ParentEntity) > 1) return false;
            var cell = zone.GetEntityCell(ParentEntity);
            Worker = worker; WorkerID = worker.ID; ZoneID = zone.ZoneID; StationID = ParentEntity.ID;
            StationX = cell.X; StationY = cell.Y; Configured = true;
            worker.GetPart<RenderPart>().DisplayName = "Sella, dressing keeper";
            var conversation = worker.GetPart<ConversationPart>();
            if (conversation != null) conversation.ConversationID = "SoddenSella_1";
            return true;
        }

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            if (!AtRecordedBench(context.Zone)) return;
            bool broken = RepairablePart.BlocksFunction(ParentEntity);
            if (broken) guide.How.Add("Brace the dressing bench first.");
            guide.How.Add("Press C beside it and choose Prepare dressing while the keeper is available.");
            guide.How.Add("One dressing treats ordinary poison and bleeding together in one action.");
            guide.Needs.Add(Price);
            if (broken) guide.How.Add("Look for timber two stretches east at the abandoned cutting works, beyond the cutbank.");
            else guide.WhyNot = "The dressing service is unavailable.";
            guide.Notes.Add("A sumpsieve pad alone treats ordinary or gas poison. Make a bandage from one knotflax cord to stop bleeding. You can carry either treatment with you.");
            guide.Notes.Add("Treat wounds and fungal infection with separate remedies.");
        }

        bool Station(Zone zone)
        {
            var owner = ParentEntity;
            return owner?.BlueprintName == BenchBlueprint && owner.GetPart<SoddenPreparationPart>() == this
                && owner.Parts.Count(p => p is SoddenPreparationPart) == 1 && !owner.HasTag("Creature")
                && SoddenPreparationRules.Ground(owner, zone) && owner.Parts.Count(p => p is RepairablePart) == 1
                && owner.Parts.Count(p => p is CompositionPart) == 1
                && owner.GetPart<RepairablePart>()?.ParentEntity == owner
                && owner.GetPart<RepairablePart>().RecipeId == "timber-dressing-bench"
                && owner.GetPart<CompositionPart>()?.ParentEntity == owner && owner.GetPart<CompositionPart>().Contains("Wood");
        }
        static bool WorkerPresent(Entity worker, Zone zone) => worker?.BlueprintName == "PeatCutter"
            && worker.HasTag("Creature") && SoddenPreparationRules.Ground(worker, zone)
            && worker.GetPart<BrainPart>()?.ParentEntity == worker && worker.GetPart<InventoryPart>()?.ParentEntity == worker;
        bool AtRecordedBench(Zone zone) => Configured && ZoneID == StopZoneID && zone?.ZoneID == ZoneID
            && ParentEntity?.ID == StationID && Station(zone) && zone.GetEntityPosition(ParentEntity) == (StationX, StationY);

        bool StaffedFor(Entity actor, Zone zone)
        {
            if (actor == null || !AtRecordedBench(zone)
                || Worker?.ID != WorkerID || Worker == actor
                || WorkerID == StationID || !WorkerPresent(Worker, zone) || !SoddenPreparationRules.Alive(Worker)
                || Worker.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || SpatialQuery.Distance(zone, Worker, ParentEntity) > 1
                || !SoddenPreparationRules.Seen(ParentEntity, zone) || !SoddenPreparationRules.Seen(Worker, zone)
                || !SoddenPreparationRules.CurrentActor(actor, zone, zone.GetEntityCell(actor))) return false;
            return !FactionManager.IsHostile(Worker, actor) && !FactionManager.IsHostile(actor, Worker)
                && !Worker.GetPart<BrainPart>().IsPersonallyHostileTo(actor)
                && actor.GetPart<BrainPart>()?.IsPersonallyHostileTo(Worker) != true;
        }

        bool Context(Entity actor, Zone zone) => !RepairablePart.BlocksFunction(ParentEntity)
            && StaffedFor(actor, zone) && SpatialQuery.Distance(zone, actor, ParentEntity) <= 1;

        // Talking requires a place beside the keeper. Only preparation requires a sound bench and a place beside it.
        internal static string Greeting(Entity speaker, Entity actor, Zone zone)
        {
            if (zone?.ZoneID != StopZoneID || SettlementRuntime.ActiveZone != zone
                || WorldLocationContext.For(zone)?.ActiveZone != zone) return null;
            var benches = zone.GetReadOnlyEntitiesWithPart<SoddenPreparationPart>();
            if (benches.Count != 1 || benches[0].GetPart<SoddenPreparationPart>() is not { } service
                || service.Worker != speaker || !service.StaffedFor(actor, zone)
                || SpatialQuery.Distance(zone, speaker, actor) > 1 || !SoddenPreparationRules.Seen(actor, zone)
                || actor.GetPart<RenderPart>()?.Visible != true || speaker.GetPart<BrainPart>().SightRadius < 1) return null;

            var bleed = actor.GetEffect<BleedingEffect>();
            if (SoddenDressingPart.TreatsActiveEffect(bleed) && bleed.Owner == actor)
                return "Sella spots the blood. 'Make a bandage from one knotflax cord. If you've got a field dressing, use it now. No sense bleeding at my door.'";

            bool broken = RepairablePart.BlocksFunction(service.ParentEntity);
            if (actor.GetStat("Hitpoints") is Stat hp && hp.Value < hp.Max)
                return broken
                    ? "'Let the split bench wait. You're hurt.' Sella points across the path. 'Try the bed there if it's free and the ground's quiet.'"
                    : "'The bench holds, but a dressing won't heal that wound.' Sella points across the path. 'Try the bed there when it's safe.'";
            return broken
                ? "Sella props up the bench with one knee. 'I mend cutters. Who mends my bench? Two lengths of salvaged timber would do it.'"
                : $"Sella leans on the bench. 'Good. Both hands free again. Bring me a sumpsieve pad, a knotflax cord and {Fee} drams for a field dressing.'";
        }

        (string Code, string Reason) Quote(Entity actor, InventoryPart pack, EntityFactory factory, out Entity[] payment)
        {
            payment = null;
            if (pack?.ParentEntity != actor || factory == null || !factory.Blueprints.ContainsKey("SoddenFieldDressing"))
                return ("missing-supplies", "The bench cannot prepare a usable dressing right now.");
            if (TradeSystem.GetDrams(actor) < Fee)
                return ("currency", $"You need {Fee} drams for the fee.");
            if ((long)TradeSystem.GetDrams(Worker) + Fee > int.MaxValue)
                return ("currency", "The keeper cannot accept payment right now.");

            Entity Find(string blueprint) => pack.Objects.FirstOrDefault(item => item?.BlueprintName == blueprint
                && SoddenPreparationRules.Carried(actor, pack, item));
            var pad = Find(Pad);
            var cord = Find(Cord);
            if (pad == null || cord == null)
            {
                string missing = pad == null ? (cord == null ? "sumpsieve pad and knotflax cord" : "sumpsieve pad") : "knotflax cord";
                return ("ingredients", $"Missing {missing}.");
            }
            payment = new[] { pad, cord };
            return default;
        }

        public void AddUseRows(Entity actor, Zone zone, InventoryActionList rows)
            => AddPreparationRow(actor, zone, rows, Preparation);

        void AddPreparationRow(Entity actor, Zone zone, InventoryActionList rows, string display)
        {
            if (rows == null || !Context(actor, zone)) return;
            var (code, reason) = Quote(actor, actor.GetPart<InventoryPart>(), SeedPart.Factory, out _);
            if (code == null) rows.AddAction(Name, display, PrepareCommand, 'p', 20);
            else rows.AddDisabled(Name, display, code, reason, 'p', 20);
        }

        public override bool HandleEvent(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? ParentEntity?.SpatialZone;
            if (e.ID == "GetInventoryActions")
            {
                AddPreparationRow(actor, zone, e.GetParameter<InventoryActionList>("Actions"), $"{Preparation} ({Price})");
                return true;
            }
            if (e.ID != "InventoryAction" || e.GetStringParameter("Command") != PrepareCommand) return true;
            if (e.GetParameter<bool>("SoddenPreparationAttempted")) return true;
            e.SetParameter("SoddenPreparationAttempted", true);
            if (!Prepare(actor, zone, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
            e.Handled = true; return false;
        }
        bool Prepare(Entity actor, Zone zone, InventoryTransaction tx)
        {
            if (tx == null || !Context(actor, zone)) return Reject(actor, "unavailable", "The repaired dressing bench needs its living keeper beside it.");
            var pack = actor.GetPart<InventoryPart>(); var factory = SeedPart.Factory; var worker = Worker;
            var actorCell = zone.GetEntityCell(actor);
            var (code, reason) = Quote(actor, pack, factory, out var payment);
            if (code != null) return Reject(actor, code, reason);
            foreach (var item in payment.Concat(new[] { actor, ParentEntity, worker }))
                if (!tx.TryClaim(item, actor, PrepareCommand)) return Reject(actor, "in-progress", "Those supplies or that bench are already in use.");
            var quoted = payment.Select(item => new { item, id = item.ID, blueprint = item.BlueprintName,
                count = item.GetPart<StackerPart>()?.StackCount ?? 1, parts = item.Parts.ToArray() }).ToArray();
            var benchParts = ParentEntity.Parts.ToArray(); var workerParts = worker.Parts.ToArray();
            bool Current() => Context(actor, zone) && Worker == worker && SeedPart.Factory == factory
                && actor.GetPart<InventoryPart>() == pack && SoddenPreparationRules.CurrentActor(actor, zone, actorCell)
                && ParentEntity.Parts.SequenceEqual(benchParts) && worker.Parts.SequenceEqual(workerParts);
            var output = factory.CreateEntity("SoddenFieldDressing");
            if (!Current() || quoted.Any(q => !SoddenPreparationRules.Carried(actor, pack, q.item) || q.item.ID != q.id
                || q.item.BlueprintName != q.blueprint || !q.item.Parts.SequenceEqual(q.parts) || (q.item.GetPart<StackerPart>()?.StackCount ?? 1) != q.count))
                return Reject(actor, "source-changed", "The keeper, bench or supplies changed before preparation could finish.");
            if (!SoddenPreparationRules.FreshDressing(output) || pack.Objects.Any(item => item == output || item?.ID == output.ID)
                || zone.GetReadOnlyEntities().Any(item => item == output || item.ID == output.ID) || !tx.TryClaim(output, actor, PrepareCommand))
                return Reject(actor, "invalid-output", "The bench could not produce a usable dressing.");
            if (pack.Objects.Any(item => item?.BlueprintName == "SoddenFieldDressing"
                && (!SoddenPreparationRules.Carried(actor, pack, item) || !SoddenPreparationRules.Dressing(item))))
                return Reject(actor, "invalid-destination", "Your supplies cannot receive that dressing.");
            var receipt = InventoryTransferSnapshot.Capture(pack, output); tx.Do(null, receipt.Restore); Entity received = null;
            if (!receipt.Apply(() =>
            {
                foreach (var item in payment)
                    if (!SoddenPreparationRules.Carried(actor, pack, item) || !pack.TryConsumeOne(item)) return false;
                return pack.AddCraftedUnit(output, out received) && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight);
            }) || !receipt.ClaimChanges(tx, actor, PrepareCommand) || !Current()
                || !SoddenPreparationRules.Carried(actor, pack, received) || !SoddenPreparationRules.Dressing(received))
                return Reject(actor, "transfer-refused", "Preparation failed; the supplies and fee are unchanged.");
            tx.DeferCurrencyTransfer(actor, worker, Fee);
            tx.AfterCommit(() =>
            {
                MessageLog.Add("Sella binds the sumpsieve pad with knotflax cord into one field dressing.");
                Diag.Record("furniture", "SoddenPrepared", actor, ParentEntity, new { workerId = worker.ID, fee = Fee, outputId = received.ID });
            });
            return true;
        }
        bool Reject(Entity actor, string reason, string message)
        { MessageLog.Add(message); Diag.Record("furniture", "SoddenPreparationRejected", actor, ParentEntity, new { reason }); return false; }
    }

    // Shared only by this bench and its dressing; there is no general recipe or service registry.
    internal static class SoddenPreparationRules
    {
        internal static bool Alive(Entity actor) => actor != null && actor.GetStatValue("Hitpoints", 0) > 0 && !CombatSystem.IsDeathHandled(actor);
        internal static bool CurrentActor(Entity actor, Zone zone, Cell anchor) => InkActionRules.CurrentActor(actor, zone, anchor)
            && actor.GetPart<InventoryPart>()?.ParentEntity == actor;
        internal static bool Carried(Entity actor, InventoryPart pack, Entity item) => InkActionRules.Carried(actor, pack, item)
            && pack.CanConsumeOne(item) && !item.HasPart<SpatialFootprintPart>()
            && (item.GetPart<DestructiblePart>() is not DestructiblePart d || !d.Gone && d.HP > 0);
        internal static bool Ground(Entity owner, Zone zone)
        {
            if (owner == null || zone == null) return false;
            var physics = owner.GetPart<PhysicsPart>(); var render = owner.GetPart<RenderPart>(); var cell = zone.GetEntityCell(owner);
            return owner != null && !string.IsNullOrEmpty(owner.ID) && zone != null && owner.SpatialZone == zone
                && cell?.ParentZone == zone && cell.Objects.Contains(owner) && physics?.ParentEntity == owner
                && !physics.Takeable && physics.InInventory == null && physics.Equipped == null
                && render?.ParentEntity == owner && render.Visible && !owner.HasPart<SpatialFootprintPart>()
                && (owner.GetPart<DestructiblePart>() is not DestructiblePart d || !d.Gone && d.HP > 0);
        }
        internal static bool Seen(Entity owner, Zone zone) => zone.GetEntityCell(owner) is Cell cell && cell.IsVisible && cell.Explored;
        internal static bool Dressing(Entity item) => item?.BlueprintName == "SoddenFieldDressing"
            && item.GetPart<SoddenDressingPart>()?.ParentEntity == item && item.Parts.Count(p => p is SoddenDressingPart) == 1
            && !item.HasPart<TonicPart>() && !item.HasPart<FoodPart>();
        internal static bool FreshDressing(Entity item)
        {
            var physical = item?.GetPart<PhysicsPart>(); var stack = item?.GetPart<StackerPart>();
            return Dressing(item) && !string.IsNullOrEmpty(item.ID) && item.HasTag("Item") && !item.HasTag("Creature") && !item.HasTag("Terrain")
                && item.SpatialZone == null && physical?.ParentEntity == item && physical.Takeable && !physical.Solid
                && physical.InInventory == null && physical.Equipped == null && !item.HasPart<SpatialFootprintPart>()
                && (stack == null || stack.ParentEntity == item && stack.StackCount == 1 && stack.MaxStack >= 1);
        }
    }
}
