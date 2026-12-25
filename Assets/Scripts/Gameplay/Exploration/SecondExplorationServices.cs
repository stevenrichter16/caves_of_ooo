using System;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Core.Inventory.Planning;

namespace CavesOfOoo.Core
{
    public sealed class ScribeCopyServicePart : SecondExplorationServicePart
    {
        public override string Name => "ScribeCopyService";
        protected override string[] Verbs => new[] { "CopyVolume" };
        static bool Original(Entity actor, Entity book) => SecondExplorationActions.Carried(actor, book)
            && !SecondExplorationActions.Special(book) && book.BlueprintName != "GrimoireCopy" && book.HasTag("Grimoire")
            && book.GetPart<GrimoirePart>() is GrimoirePart g && (!string.IsNullOrEmpty(g.SkillClassName) || !string.IsNullOrEmpty(g.KnowledgeProperty));
        bool FreshCopy(Entity copy, Entity actor, Zone zone)
        {
            if (!SecondExplorationActions.Fresh(copy, "GrimoireCopy") || SecondExplorationActions.Units(copy) != 1
                || copy.GetPart<GrimoirePart>() == null || copy.GetPart<RenderPart>() == null) return false;
            // Save identity must be fresh throughout the current physical owner graph,
            // including carried/equipped goods and nested containers. Command-only bound.
            var pending = new Stack<Entity>(zone.GetReadOnlyEntities()); pending.Push(actor); pending.Push(ParentEntity);
            var seen = new HashSet<Entity>();
            while (pending.Count > 0)
            {
                var owner = pending.Pop(); if (owner == null || !seen.Add(owner)) continue;
                if (seen.Count > 8192 || owner.ID == copy.ID) return false;
                var inventory = owner.GetPart<InventoryPart>();
                if (inventory != null) foreach (var item in inventory.Objects.Concat(inventory.EquippedItems.Values)) pending.Push(item);
                var container = owner.GetPart<ContainerPart>(); if (container != null) foreach (var item in container.Contents) pending.Push(item);
            }
            return true;
        }
        static bool HasVial(Entity actor) => actor.GetPart<InventoryPart>().Objects.Any(item =>
            item?.BlueprintName == "InkVial" && SecondExplorationActions.Carried(actor, item)
            && SecondExplorationActions.Units(item) > 0);

        protected override void Choices(Entity actor, Zone zone, InventoryActionList actions)
        {
            string cost = !HasVial(actor) ? "need vial + 5dr"
                : TradeSystem.GetDrams(actor) < 5 ? "need 5dr + 1 ink vial" : "5dr + 1 ink vial";
            foreach (var book in actor.GetPart<InventoryPart>().Objects.Where(e => Original(actor, e)))
                Offer(actions, "copy [" + cost + "]: " + SecondExplorationActions.BookTitle(book),
                    SecondExplorationActions.Choice("CopyVolume", book));
        }
        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var book = SecondExplorationActions.Selected(actor, command); if (!Original(actor, book) || !tx.TryClaim(book, actor, command)) return false;
            if (!HasVial(actor) || TradeSystem.GetDrams(actor) < 5)
            {
                if (actor.HasTag("Player")) MessageLog.Add("A counter copy costs 5 drams and a vial of ink from your pack.");
                return false;
            }
            var g = book.GetPart<GrimoirePart>(); string skill = g.SkillClassName, knowledge = g.KnowledgeProperty, learn = g.LearnMessage, known = g.AlreadyKnownMessage;
            var copy = SecondExplorationActions.Content(zone)?.CreateEntity("GrimoireCopy");
            if (!FreshCopy(copy, actor, zone)) return false;
            var cg = copy.GetPart<GrimoirePart>(); cg.SkillClassName = skill; cg.KnowledgeProperty = knowledge; cg.LearnMessage = learn; cg.AlreadyKnownMessage = known;
            copy.GetPart<RenderPart>().DisplayName = "copy of " + book.GetDisplayName(); if (copy.GetPart<StackerPart>() is StackerPart s) s.MaxStack = 1;
            if (!SecondExplorationActions.Pay(tx, actor, ParentEntity, 5) || !SecondExplorationActions.Spend(tx, actor, "InkVial", 1, command)
                || !Current(actor, zone) || !Original(actor, book) || book.GetPart<GrimoirePart>() != g || g.SkillClassName != skill || g.KnowledgeProperty != knowledge
                || !FreshCopy(copy, actor, zone)) return false;
            if (!SecondExplorationActions.Give(tx, actor, copy, command)) return false;
            if (actor.HasTag("Player"))
            {
                string title = SecondExplorationActions.BookTitle(book);
                tx.AfterCommit(() => MessageLog.Add("You get a copy of " + title + " for 5 drams and a vial of ink."));
            }
            return true;
        }
    }
    public sealed class ArtisanRepairServicePart : SecondExplorationServicePart
    {
        public override string Name => "ArtisanRepairService";
        protected override string[] Verbs => new[] { "ArtisanRepair" };
        static bool Eligible(Entity actor, Entity item) => SecondExplorationActions.Carried(actor, item, true) && !SecondExplorationActions.Special(item)
            && !item.HasPart<RentalPart>() && item.GetPart<RepairablePart>()?.PortableEquipment == true && item.HasEffect<BrokenEffect>();
        protected override void Choices(Entity actor, Zone zone, InventoryActionList a)
        { foreach (var item in actor.GetPart<InventoryPart>().Objects.Where(e => Eligible(actor, e))) Offer(a, "(8dr) repair " + item.GetDisplayName(), SecondExplorationActions.Choice("ArtisanRepair", item)); }
        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var item = SecondExplorationActions.Selected(actor, command); if (!Eligible(actor, item) || !tx.TryClaim(item, actor, command)) return false;
            var fault = item.GetPart<RepairablePart>(); var recipe = RepairRecipeRegistry.Get(fault.RecipeId);
            if (recipe == null || item.GetPart<CompositionPart>()?.Contains(recipe.Composition) != true
                || !SecondExplorationActions.Pay(tx, actor, ParentEntity, 8)
                || !SecondExplorationActions.Spend(tx, ParentEntity, recipe.MaterialBlueprint, recipe.Quantity, command)
                || !Current(actor, zone) || !Eligible(actor, item) || item.GetPart<RepairablePart>() != fault || RepairRecipeRegistry.Get(fault.RecipeId) != recipe) return false;
            fault.RemoveBrokenWithUndo(tx); return !item.HasEffect<BrokenEffect>();
        }
    }
    public sealed class RentalDeskPart : SecondExplorationServicePart, IInventoryActionReceiptOwner, ITraderStockPolicy
    {
        internal const string FieldRack = "FieldToolRack";
        const string RackTool = "FieldToolLoan";
        static readonly string[] WorkTools = { "HandSieve", "Scraper" };
        static readonly string[] ShoreTools = { "KnotflaxCastNet" };

        internal static bool IsFieldToolLoan(Entity item) => item?.HasTag(RackTool) == true;
        internal static bool UsesToolRack(Entity counter, string blueprint)
            => counter != null && (counter.HasTag(FieldRack) || counter.HasTag("FishingNetRack"))
                && (Array.IndexOf(WorkTools, blueprint) >= 0 || Array.IndexOf(ShoreTools, blueprint) >= 0);

        bool ITraderStockPolicy.AllowsTrade(Entity item, bool fromTrader)
            => !fromTrader || !IsFieldToolLoan(item);

        internal static void OpenFieldRack(Entity counter, CavesOfOoo.Data.EntityFactory factory)
        {
            var stock = counter?.GetPart<InventoryPart>();
            if (factory == null || stock == null) return;
            if (!counter.HasPart<RentalDeskPart>()) counter.AddPart(new RentalDeskPart());
            bool lakeside = counter.SpatialZone?.ZoneID == TineCompositionPlan.ZoneID;
            counter.SetTag(lakeside ? "FishingNetRack" : FieldRack);
            foreach (var blueprint in lakeside ? ShoreTools : WorkTools)
            {
                string issue = RackTool + "." + blueprint;
                if (counter.GetIntProperty(issue) == 1 || !factory.Blueprints.ContainsKey(blueprint)) continue;
                // Opening a conversation again never replaces a tool that has left this counter.
                counter.SetIntProperty(issue, 1);
                var tool = factory.CreateEntity(blueprint);
                // This particular copy is on loan. The player's own nets still stack.
                if (tool.GetPart<StackerPart>() is StackerPart stack) stack.MaxStack = 1;
                tool.SetTag("Rentable");
                tool.SetTag(RackTool);
                if (!stock.AddObject(tool)) counter.SetIntProperty(issue, 0);
            }
        }

        const string Return = "ReturnRental";
        const string ReturnPrefix = Return + "|";
        public override string Name => "RentalDesk";
        protected override string[] Verbs => new[] { Return, "BuyRental" };
        protected override bool Civilian => ParentEntity?.HasTag("Creature") == true;
        bool Loan(Entity actor, Entity item) => SecondExplorationActions.OwnedExact(actor, item) && SecondExplorationActions.Units(item) == 1
            && item.GetPart<RentalPart>() is RentalPart loan && loan.InkPaid >= 0 && loan.LessorBlueprintName == ParentEntity.BlueprintName;

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(ReturnPrefix, StringComparison.Ordinal) == true;

        public override bool HandleEvent(GameEvent e)
        {
            string command = e.GetStringParameter("Command");
            if (e.ID != "InventoryAction" || !OwnsInventoryReceipt(command) || command.IndexOf('|', ReturnPrefix.Length) < 0)
                return base.HandleEvent(e);
            if (!RouteWorkMenu.Act(ParentEntity, e)) return true;
            SecondExplorationActions.Report(e.GetParameter<InventoryTransaction>("InventoryTransaction"),
                e.GetParameter<Entity>("Actor"), ParentEntity, command);
            e.Handled = true;
            return false;
        }

        protected override void Choices(Entity actor, Zone zone, InventoryActionList a)
        {
            var desk = ParentEntity;
            var loans = SecondExplorationActions.Owned(actor).Where(e => Loan(actor, e)).ToArray();
            var stored = RentalSystem.FindStoredReturns(actor, desk, zone);
            RouteWorkMenu.Rows(desk, actor, zone, a, loans.Select(item => QuoteReturn(actor, zone, item))
                .Concat(stored.Select(quote => quote.WorldChoice(() => ParentEntity == desk && Current(actor, zone)))), true, priority: 24);
            foreach (var item in loans)
            {
                int price = TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(actor), ParentEntity);
                if (price > 0) Offer(a, "(" + price + "dr; no Ink refund) buy " + item.GetDisplayName(), SecondExplorationActions.Choice("BuyRental", item));
            }
        }

        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var item = SecondExplorationActions.Selected(actor, command); if (!Loan(actor, item) || !tx.TryClaim(item, actor, command)) return false;
            if (OwnsInventoryReceipt(command))
            {
                var quote = QuoteReturn(actor, zone, item);
                if (!tx.TryClaimAction(actor) || !quote.Before() || !quote.Apply(tx) || !quote.After()) return false;
                tx.BeforeCommit(quote.After);
                return true;
            }

            var loan = item.GetPart<RentalPart>();
            int price = TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(actor), ParentEntity);
            if (!SecondExplorationActions.Pay(tx, actor, ParentEntity, price)) return false;
            tx.Do(() => item.RemovePart(loan), () => { if (!item.Parts.Contains(loan)) item.AddPart(loan); });
            return true;
        }

        RouteWorkMenu.Entry QuoteReturn(Entity actor, Zone zone, Entity item)
        {
            var desk = ParentEntity;
            var pack = actor.GetPart<InventoryPart>();
            var stock = desk.GetPart<InventoryPart>();
            var origin = zone.GetEntityCell(actor);
            var counter = zone.GetEntityCell(desk);
            var loan = item.GetPart<RentalPart>();
            var physics = item.GetPart<PhysicsPart>();
            string itemId = item.ID, blueprint = item.BlueprintName, lessor = loan.LessorBlueprintName, display = item.GetDisplayName();
            int paid = loan.InkPaid, refund = RentalSystem.GetRefund(paid);

            bool Context() => ParentEntity == desk && Current(actor, zone) && zone.GetEntityCell(actor) == origin
                && zone.GetEntityCell(desk) == counter && actor.GetPart<InventoryPart>() == pack
                && stock?.ParentEntity == desk && desk.GetPart<InventoryPart>() == stock && pack != stock
                && item.ID == itemId && item.BlueprintName == blueprint && item.GetPart<PhysicsPart>() == physics
                && loan.InkPaid == paid && loan.LessorBlueprintName == lessor
                && desk.BlueprintName == lessor && RentalSystem.GetInk(actor) <= int.MaxValue - refund;
            bool Matches(Entity other) => other == item || other?.ID == itemId;
            bool Before() => Context() && Loan(actor, item) && item.GetPart<RentalPart>() == loan && loan.ParentEntity == item
                && pack.Objects.Concat(pack.EquippedItems.Values).Where(Matches).Distinct().Count() == 1
                && !stock.Objects.Concat(stock.EquippedItems.Values).Any(Matches);
            bool After() => Context() && item.GetPart<RentalPart>() == loan && loan.ParentEntity == item
                && SecondExplorationActions.Carried(desk, item, true)
                && !pack.Objects.Concat(pack.EquippedItems.Values).Any(Matches) && pack.FindEquippedBodyPart(item) == null;

            bool Transfer(InventoryTransaction tx)
            {
                if (actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true || !Before()) return false;
                if (physics.Equipped == actor)
                {
                    var context = new InventoryContext(actor, zone);
                    var unequip = new UnequipCommand(item, emitSuccessMessage: false);
                    if (!unequip.Validate(context).IsValid || !unequip.Execute(context, tx).Success) return false;
                }
                if (!Before() || !SecondExplorationActions.Carried(actor, item)) return false;

                var from = InventoryTransferSnapshot.Capture(pack, item);
                var to = InventoryTransferSnapshot.Capture(stock, item);
                bool placed = false;
                tx.Do(null, () =>
                {
                    // Restore only custody still belonging to this transfer. A
                    // callback may have moved the loan to the ground or another owner.
                    if (item.GetPart<PhysicsPart>() != physics || item.SpatialZone != null || physics.Equipped != null) return;
                    bool atCounter = physics.InInventory == desk && stock.Objects.Contains(item);
                    if (!atCounter && (placed || physics.InInventory != null)) return;
                    to.Restore();
                    if (actor.GetPart<InventoryPart>() == pack && !pack.Objects.Concat(pack.EquippedItems.Values).Any(Matches))
                        from.Restore();
                    else
                    {
                        physics.InInventory = null;
                        var home = actor.SpatialZone?.GetEntityCell(actor) ?? origin;
                        home.ParentZone.AddEntity(item, home.X, home.Y);
                    }
                });
                if (!from.Apply(() => to.Apply(() => pack.RemoveObject(item) && (placed = stock.AddRetrievedObject(item))))
                    || !from.ClaimChanges(tx, actor, Return) || !to.ClaimChanges(tx, actor, Return)) return false;

                tx.DeferInkCredit(actor, refund);
                // Keep the loan marker while the handoff is provisional. It
                // prevents a callback re-renting or selling the item mid-return.
                tx.AfterCommit(() =>
                {
                    item.RemovePart(loan);
                    MessageLog.Add($"You return {display} and recover {refund} Ink.");
                });
                return true;
            }

            return new RouteWorkMenu.Entry
            {
                Actor = actor, Zone = zone, Cell = counter, Claims = new[] { item },
                Key = SecondExplorationActions.Choice(Return, item), Label = $"(+{refund} Ink) return {display}",
                Hint = "Return this exact loan for the displayed Ink refund.",
                Before = Before, After = After, Apply = Transfer
            };
        }
    }
    public sealed class GuestLockerPart : SecondExplorationServicePart, IInventoryActionReceiptOwner
    {
        const string Claim = "ClaimGuestLocker";
        public override string Name => "GuestLocker";
        public Entity ClaimedBy;
        protected override string[] Verbs => new[] { Claim };
        protected override bool Civilian => false;

        bool IsUnclaimed => ClaimedBy == null && ParentEntity.GetPart<ContainerPart>()?.Locked == true;
        public bool OwnsInventoryReceipt(string command) => command == Claim;

        static string GuestRightRefusal(UnderTheClothEffect oath)
        {
            if (oath == null) return "Ask the host for guest-right first.";
            if (oath.Broken) return "Your guest-right is broken.";
            if (oath.Withdrawn) return "The host withdrew your guest-right.";
            return oath.ExpiryTick <= WorldClock.CurrentTick ? "Your guest-right has expired. Ask the host again." : null;
        }

        protected override void Choices(Entity actor, Zone zone, InventoryActionList a)
        {
            if (!IsUnclaimed || a == null) return;
            string refusal = GuestRightRefusal(actor.GetEffect<UnderTheClothEffect>());
            if (refusal != null)
                a.AddDisabled(Claim, "claim locker", "guest-right-unavailable", refusal, priority: 24);
            else
                a.AddActionWithHint(Claim, "claim locker", Claim,
                    "Opens this locker for storage. It stays open after your guest-right ends.", priority: 24, time: ActionTime.OneAction);
        }

        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (command != Claim || !IsUnclaimed) return false;
            var oath = actor.GetEffect<UnderTheClothEffect>();
            if (GuestRightRefusal(oath) is string refusal)
            {
                MessageLog.Add(refusal);
                return false;
            }

            var locker = ParentEntity;
            var container = locker.GetPart<ContainerPart>();
            var position = zone.GetEntityCell(locker);
            tx.Do(() => { container.Locked = false; ClaimedBy = actor; }, () =>
            {
                if (ClaimedBy != actor) return;
                ClaimedBy = null;
                if (locker.GetPart<ContainerPart>() == container) container.Locked = true;
            });
            tx.BeforeCommit(() => ParentEntity == locker && Current(actor, zone) && zone.GetEntityCell(locker) == position
                && locker.GetPart<ContainerPart>() == container && !container.Locked && ClaimedBy == actor
                && actor.GetEffect<UnderTheClothEffect>() == oath && GuestRightRefusal(oath) == null);
            tx.AfterCommit(() => MessageLog.Add("You claim the guest locker. You can open it to store items."));
            return true;
        }
    }
    public sealed class LocksmithServicePart : Part, IInventoryActionReceiptOwner
    {
        const string Open = "LocksmithOpen";
        const int Fee = 6;
        public override string Name => "LocksmithService";

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Open + "|", StringComparison.Ordinal) == true;

        bool Available(Entity actor, Zone zone, Entity provider, Cell cell) => ParentEntity == provider && provider != null
            && provider.Parts.Count(part => part is LocksmithServicePart) == 1
            && WorldResourceActions.DisclosedGroundOccupant(provider, zone, cell)
            && zone.GetEntityCell(provider) == cell && SecondExplorationActions.Willing(actor, provider, zone);

        static bool Eligible(Entity chest, Zone zone, Entity provider, Cell cell) =>
            WorldResourceActions.DisclosedGroundOccupant(chest, zone, cell) && zone.GetEntityCell(chest) == cell
            && SecondExplorationActions.Live(chest) && chest.GetPart<DestructiblePart>() is not { Gone: true }
            && SpatialQuery.Distance(zone, provider, chest) <= 2 && !chest.HasTag("Creature") && !SecondExplorationActions.Special(chest)
            && !chest.HasPart<DoorPart>() && chest.BlueprintName != "CurationCounterfoilCabinet" && !chest.BlueprintName.StartsWith("Curation", StringComparison.Ordinal)
            && !chest.BlueprintName.StartsWith("Stillleaf", StringComparison.Ordinal)
            && chest.GetPart<ContainerPart>() is { } container && container.ParentEntity == chest
            && chest.GetPart<LockPart>() is { IsLocked: true } locked && locked.ParentEntity == chest;

        public override bool HandleEvent(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            var provider = ParentEntity;
            if (e.ID == "GetInventoryActions" && e.GetParameter<InventoryActionList>("Actions") is { } rows)
            {
                var cell = zone?.GetEntityCell(provider);
                if (Available(actor, zone, provider, cell))
                    RouteWorkMenu.Rows(provider, actor, zone, rows, Choices(actor, zone, provider, cell, rows), true, priority: 24);
                return true;
            }

            string command = e.GetStringParameter("Command");
            if (e.ID != "InventoryAction" || !OwnsInventoryReceipt(command)
                || actor?.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true || !RouteWorkMenu.Act(provider, e)) return true;
            SecondExplorationActions.Report(e.GetParameter<InventoryTransaction>("InventoryTransaction"), actor, provider, command);
            e.Handled = true;
            return false;
        }

        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Zone zone, Entity provider, Cell cell, InventoryActionList rows)
        {
            string providerId = provider.ID;
            var origin = zone.GetEntityCell(actor);
            foreach (var chest in zone.GetReadOnlyEntities())
            {
                var target = zone.GetEntityCell(chest);
                if (!Eligible(chest, zone, provider, target)) continue;
                var locked = chest.GetPart<LockPart>();
                var container = chest.GetPart<ContainerPart>();
                string targetId = chest.ID, blueprint = chest.BlueprintName, keyId = locked.KeyId, name = chest.GetDisplayName();
                bool containerLocked = container.Locked;
                int distance = SpatialQuery.Distance(zone, provider, chest);
                string bearing = SoundingRodPart.Bearing(target.X - cell.X, target.Y - cell.Y);
                string where = distance == 0 ? "here" : $"{distance} {bearing}";
                string label = $"({Fee}dr) unlock {name} · {where}";
                if (TradeSystem.GetDrams(actor) < Fee)
                {
                    rows.AddDisabled(Open, label, "locksmith-funds", $"You need {Fee} drams for this service.", priority: 24).AtCell(cell.X, cell.Y);
                    continue;
                }

                bool ExactOffer() => Available(actor, zone, provider, cell) && provider.ID == providerId && zone.GetEntityCell(actor) == origin
                    && Eligible(chest, zone, provider, target) && chest.ID == targetId && chest.BlueprintName == blueprint
                    && chest.GetPart<LockPart>() == locked && locked.KeyId == keyId
                    && chest.GetPart<ContainerPart>() == container && container.Locked == containerLocked;

                yield return new RouteWorkMenu.Entry
                {
                    Actor = actor, Zone = zone, Cell = cell, Claims = new[] { chest }, Key = SecondExplorationActions.Choice(Open, chest),
                    Label = label,
                    Hint = $"Pays the locksmith {Fee} drams to unlock the selected container. Its contents stay inside.",
                    Before = ExactOffer, After = ExactOffer,
                    Apply = tx =>
                    {
                        if (!SecondExplorationActions.Pay(tx, actor, provider, Fee)) return false;
                        tx.ApplyAtCommit(() => { locked.IsLocked = false; container.Locked = false; },
                            () => { locked.IsLocked = true; container.Locked = containerLocked; });
                        tx.AfterCommit(locked.RefreshAfterUnlock);
                        tx.AfterCommit(() => MessageLog.Add($"The locksmith unlocks {name} for {Fee} drams."));
                        return true;
                    }
                };
            }
        }
    }
    public sealed class CivilianCourtesyPart : SecondExplorationServicePart, IInventoryActionReceiptOwner
    {
        const string Step = "StepAside";
        const string NoSpace = "No clear place to step aside.";
        const string PassageResident = "CivilianCourtesy.Resident";
        const string PassageActions = "CivilianCourtesy.InputActions";
        public Entity PassageRequester;
        public override string Name => "CivilianCourtesy";
        protected override string[] Verbs => new[] { Step };
        public bool OwnsInventoryReceipt(string command) => command == Step;

        internal static void OnRequesterInputEnded(Entity actor)
        {
            if (!actor.IntProperties.TryGetValue(PassageActions, out int remaining)) return;
            if (remaining > 1) actor.IntProperties[PassageActions] = remaining - 1;
            else
            {
                actor.IntProperties.Remove(PassageActions);
                actor.Properties.Remove(PassageResident);
            }
        }

        internal bool HoldingStationReturn(Zone zone)
        {
            var requester = PassageRequester;
            if (requester == null) return false;
            if (requester.GetProperty(PassageResident) == ParentEntity.ID && requester.GetIntProperty(PassageActions) > 0
                && SecondExplorationActions.Live(requester) && WorldResourceActions.Ground(requester, zone)
                && SpatialQuery.Distance(zone, requester, ParentEntity) <= 2) return true;
            PassageRequester = null;
            return false;
        }

        bool CanOfferStep(Zone zone)
        {
            var resident = ParentEntity;
            return WorldResourceActions.DisclosedGroundOccupant(resident, zone, zone.GetEntityCell(resident))
                && !resident.HasPart<SpatialFootprintPart>() && !DragSystem.IsDragging(resident);
        }

        internal bool AcceptsRequest(Entity actor, Zone zone) => Current(actor, zone) && CanOfferStep(zone);

        protected override void Choices(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !CanOfferStep(zone)) return;
            if (CompanionManagementActions.AsideCell(actor, ParentEntity, zone) == null)
                actions.AddDisabled(Step, "ask to step aside", "step-aside-no-space", NoSpace, priority: 24);
            else Offer(actions, "ask to step aside", Step);
        }

        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (command != Step || !tx.TryClaimAction(actor)) return false;
            var resident = ParentEntity;
            var brain = resident.GetPart<BrainPart>();
            var from = zone.GetEntityCell(resident);
            if (!WorldResourceActions.DisclosedGroundOccupant(resident, zone, from)) return false;
            var destination = CompanionManagementActions.AsideCell(actor, resident, zone);
            if (destination == null) { MessageLog.Add(NoSpace); return false; }

            var actorCell = zone.GetEntityCell(actor);
            bool RequestStillPresent() => ParentEntity == resident && resident.GetPart<CivilianCourtesyPart>() == this
                && resident.GetPart<BrainPart>() == brain && WorldResourceActions.ActorCurrent(actor, zone)
                && zone.GetEntityCell(actor) == actorCell;
            if (!CompanionManagementActions.TryStepAside(resident, zone, destination, tx,
                () => RequestStillPresent() && Current(actor, zone) && WorldResourceActions.DisclosedGroundOccupant(resident, zone, from),
                () => RequestStillPresent() && WorldResourceActions.ActorCurrent(resident, zone)))
            {
                MessageLog.Add($"{resident.GetDisplayName()} cannot step aside right now.");
                return false;
            }
            if (actor.HasTag("Player") && brain.Staying)
                tx.AfterCommit(() =>
                {
                    if (zone.GetEntityCell(resident) != destination || resident.GetPart<BrainPart>() != brain
                        || !brain.Staying || brain.Target != null || brain.PartyLeader != null) return;
                    // The request itself pays the first input action. Keep the
                    // passage open through the next, even for unequal speeds.
                    PassageRequester = actor;
                    actor.Properties[PassageResident] = resident.ID;
                    actor.IntProperties[PassageActions] = 2;
                });
            return true;
        }
    }
    public sealed class CivilianAidPart : SecondExplorationServicePart, IDescribeState, IInventoryActionReceiptOwner
    {
        const string Treat = "TreatPatient";
        public static bool IsTreatment(string command) => command?.StartsWith(Treat + "|", StringComparison.Ordinal) == true;
        const int ThreatRange = 3;
        public override string Name => "CivilianAid";
        protected override string[] Verbs => new[] { Treat };
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 45;

        internal static void BindSillResident(Zone zone, OverworldZoneManager manager)
        {
            if (zone == null || !SillCourtComposition.MatchesSite(manager, zone.ZoneID)) return;
            var residents = zone.GetReadOnlyEntitiesWithPart<ConversationPart>().Where(owner =>
                owner.BlueprintName == "Scribe" && WorldResourceActions.Ground(owner, zone)
                && owner.HasTag("Creature") && owner.HasPart<BrainPart>()
                && FactionManager.GetFaction(owner) == "Villagers" && owner.GetProperty("SettlementId") == zone.ZoneID
                && owner.GetProperty("LocalCulture") == "Villagers" && owner.GetProperty("LocalRole") == "scribe"
                && !string.IsNullOrWhiteSpace(owner.GetProperty("LocalPersonalName"))
                && owner.GetPart<ConversationPart>()?.ConversationID == "Scribe_1").Take(2).ToArray();
            if (residents.Length == 1 && SecondExplorationActions.Live(residents[0]) && !residents[0].HasPart<CivilianAidPart>())
                residents[0].AddPart(new CivilianAidPart());
        }

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<CivilianAidPart>() == this
            && command?.StartsWith(Treat + "|", StringComparison.Ordinal) == true;

        public string DescribeState(DescribeContext context) => SecondExplorationActions.Live(ParentEntity)
            && ParentEntity.GetStat("Hitpoints") is Stat hp && hp.Value < hp.Max ? "Looks wounded." : null;

        protected override bool Current(Entity actor, Zone zone) => base.Current(actor, zone) && !UnderAttack(zone);

        bool UnderAttack(Zone zone)
        {
            var patient = ParentEntity;
            foreach (var hunter in zone.GetReadOnlyEntitiesWithPart<BrainPart>())
            {
                var brain = hunter.GetPart<BrainPart>();
                if (brain == null || brain.GoalCount == 0 || SpatialQuery.Distance(zone, hunter, patient) > ThreatRange
                    || !SecondExplorationActions.Live(hunter) || !WorldResourceActions.Ground(hunter, zone)) continue;
                for (int i = brain.GoalCount - 1; i >= 0; i--)
                {
                    var goal = brain.PeekGoalAt(i);
                    if (goal is KillGoal hunt && !hunt.Finished())
                    {
                        if (hunt.Target == patient) return true;
                        break;
                    }
                    if (goal?.CanFight() == false) break;
                }
            }
            return false;
        }

        internal static bool AcceptsRemedy(Entity item)
        {
            if (item == null || SecondExplorationActions.Special(item) || item.HasPart<RentalPart>()
                || item.Parts.Any(part => part.ParentEntity != item)) return false;
            var tonic = item.GetPart<TonicPart>();
            bool simpleTonic = tonic != null && string.IsNullOrEmpty(tonic.StatBoost)
                && !item.HasPart<StatusTonicPart>() && !item.HasPart<BrewItemPart>();
            if (item.BlueprintName is "HealingTonic" or BrewingService.BrewBlueprintName)
            {
                if (!simpleTonic || item.HasPart<CureTonicPart>()) return false;
                if (item.BlueprintName == "HealingTonic") return tonic.Healing == "4d6+4";

                // The shipped pure mending grades share the same drinking payload across recipes and forms.
                return tonic.GetType() == typeof(TonicPart) && item.Parts.Count(part => part is TonicPart) == 1
                    && tonic is { Drink: true, Duration: 0, Healing: "1d4" or "2d4" } && string.IsNullOrEmpty(tonic.Effect);
            }
            if (item.BlueprintName == "Antidote") return simpleTonic && item.GetPart<CureTonicPart>()?.CureEffect == nameof(PoisonedEffect);
            return item.BlueprintName == "SoddenFieldDressing" && item.HasPart<SoddenDressingPart>();
        }

        bool Needed(Entity item)
        {
            if (!AcceptsRemedy(item)) return false;
            if (item.BlueprintName == "Antidote")
                return ParentEntity.GetEffect<PoisonedEffect>() is { Duration: not 0 }
                    || ParentEntity.GetEffect<PoisonedByGasEffect>() is { Duration: not 0 };
            if (item.BlueprintName == "SoddenFieldDressing")
                return ParentEntity.GetPart<StatusEffectsPart>()?.GetAllEffects().Any(SoddenDressingPart.TreatsActiveEffect) == true;
            return ParentEntity.GetStat("Hitpoints") is Stat hp && hp.Value < hp.Max && hp.BaseValue < hp.Max;
        }

        protected override void Choices(Entity actor, Zone zone, InventoryActionList a)
        {
            var pack = actor.GetPart<InventoryPart>();
            if (pack == null) return;
            foreach (var item in pack.Objects.Where(e => SecondExplorationActions.Carried(actor, e) && Needed(e) && pack.CanConsumeOne(e)))
            {
                string command = SecondExplorationActions.Choice(Treat, item);
                bool dressing = item.BlueprintName == "SoddenFieldDressing";
                var dose = dressing ? null : item.GetPart<TonicPart>();
                string display = "treat with " + InventoryPart.GetUnitDisplayName(item) + " (1)";
                string other = dressing ? "Treats ordinary poison and bleeding." : null;
                if (!FirstAidPreview.TryHint(ParentEntity, dose, other, out string hint))
                {
                    a?.AddDisabled(command, display, "care-container", hint, priority: 24);
                    continue;
                }
                string gain = FirstAidPreview.Gain(ParentEntity, dose?.Healing);
                if (gain != null) display += " - " + gain;
                a?.AddActionWithHint(command, display, command, hint, priority: 24);
            }
        }
        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var medicine = SecondExplorationActions.Selected(actor, command);
            if (!SecondExplorationActions.Carried(actor, medicine) || !Needed(medicine) || !tx.TryClaim(medicine, actor, command)) return false;
            var patient = ParentEntity;
            var pack = actor.GetPart<InventoryPart>();
            var physics = medicine.GetPart<PhysicsPart>();
            var stack = medicine.GetPart<StackerPart>();
            var origin = zone.GetEntityCell(actor);
            var target = zone.GetEntityCell(patient);
            int units = SecondExplorationActions.Units(medicine);
            string patientId = patient.ID, medicineId = medicine.ID, blueprint = medicine.BlueprintName;
            var acceptedParts = medicine.Parts.ToArray();
            var tonic = medicine.GetPart<TonicPart>(); var cure = medicine.GetPart<CureTonicPart>();
            if (blueprint != "SoddenFieldDressing" && !tonic.StageTreatmentVessel(zone, pack, tx)) return false;
            var payload = (tonic?.Healing, tonic?.StatBoost, tonic?.Effect, tonic?.Duration, tonic?.Drink, cure?.CureEffect);

            bool SameMedicine() => medicine.ID == medicineId && medicine.GetPart<PhysicsPart>() == physics
                && medicine.GetPart<StackerPart>() == stack;
            var receipt = InventoryTransferSnapshot.Capture(pack, medicine);
            tx.Do(null, () =>
            {
                bool moved = medicine.SpatialZone != null || physics.Equipped != null
                    || (physics.InInventory != null && physics.InInventory != actor);
                if (SameMedicine() && !moved && !pack.Objects.Any(e => e != medicine && e?.ID == medicineId))
                {
                    receipt.Restore();
                    return;
                }
                // Independent relocation keeps its custody. Undo only our
                // staged unit delta when the exact remainder is still intact.
                if (SameMedicine() && moved && units > 1 && stack.StackCount == units - 1)
                {
                    stack.StackCount = units;
                    (physics.InInventory ?? physics.Equipped)?.GetPart<InventoryPart>()?.RefreshHandlingCarryPenalty();
                }
                receipt.RestoreExcept(new HashSet<Entity> { medicine });
            });
            if (!receipt.Apply(() => pack.TryStageConsumeOne(medicine, tx)) || !receipt.ClaimChanges(tx, actor, command)) return false;
            receipt.WatchChangedOwners(tx);

            bool Paid() => ReferenceEquals(ParentEntity, patient) && patient.ID == patientId && Current(actor, zone)
                && zone.GetEntityCell(actor) == origin && zone.GetEntityCell(patient) == target
                && actor.GetPart<InventoryPart>() == pack && pack.ParentEntity == actor
                && SameMedicine() && medicine.BlueprintName == blueprint
                && medicine.Parts.SequenceEqual(acceptedParts) && Needed(medicine)
                && (tonic?.Healing, tonic?.StatBoost, tonic?.Effect, tonic?.Duration, tonic?.Drink, cure?.CureEffect) == payload
                && (units > 1 ? SecondExplorationActions.Carried(actor, medicine) && stack.StackCount == units - 1
                    : medicine.SpatialZone == null && physics.InInventory == null && physics.Equipped == null
                        && !pack.Objects.Any(e => e == medicine || e?.ID == medicineId) && !pack.EquippedItems.ContainsValue(medicine)
                        && pack.FindEquippedBodyPart(medicine) == null);
            if (!Paid()) return false;
            tx.BeforeCommit(Paid);
            tx.AfterCommit(() =>
            {
                if (actor.HasTag("Player")) MessageLog.Add($"You treat {patient.GetDisplayName()} with {InventoryPart.GetUnitDisplayName(medicine)}.");
                if (blueprint == "SoddenFieldDressing")
                { patient.RemoveEffect(typeof(PoisonedEffect)); patient.RemoveEffect(typeof(BleedingEffect)); }
                else tonic.ApplyTo(patient, actor, zone, consumeItem: false, showUseMessage: false);
            }); return true;
        }
    }
    public sealed class CivilianEquipmentGiftPart : SecondExplorationServicePart
    {
        public override string Name => "CivilianEquipmentGift";
        protected override string[] Verbs => new[] { "DonateEquipment" };
        bool Eligible(Entity actor, Entity item) => SecondExplorationActions.Carried(actor, item, true) && !SecondExplorationActions.Special(item)
            && !item.HasPart<RentalPart>() && item.HasPart<EquippablePart>() && (item.HasPart<MeleeWeaponPart>() || item.HasPart<ArmorPart>())
            && ParentEntity.GetPart<Body>() != null;
        protected override void Choices(Entity actor, Zone zone, InventoryActionList a)
        { foreach (var item in actor.GetPart<InventoryPart>().Objects.Where(e => Eligible(actor, e))) Offer(a, "give (free slot): " + item.GetDisplayName(), SecondExplorationActions.Choice("DonateEquipment", item)); }
        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var item = SecondExplorationActions.Selected(actor, command);
            if (!Eligible(actor, item) || !SecondExplorationActions.Transfer(tx, actor, actor, ParentEntity, item, command) || !Current(actor, zone)) return false;
            return EquipCommand.ExecuteInternal(new InventoryContext(ParentEntity, zone), tx, item, null, false, true).Success;
        }
    }
    public sealed class BurialPart : SecondExplorationServicePart
    {
        public override string Name => "Burial";
        protected override string[] Verbs => new[] { "InterCorpse" };
        protected override bool Civilian => false;
        bool Corpse(Entity actor, Entity item) => ParentEntity.HasTag("Graveyard") && ParentEntity.GetPart<ContainerPart>()?.IsLocked == false
            && SecondExplorationActions.Carried(actor, item, true) && item.HasTag("Corpse") && !item.HasTag("Creature") && !SecondExplorationActions.Special(item);
        protected override void Choices(Entity actor, Zone zone, InventoryActionList a)
        { foreach (var item in actor.GetPart<InventoryPart>().Objects.Where(e => Corpse(actor, e))) Offer(a, "inter " + item.GetDisplayName(), SecondExplorationActions.Choice("InterCorpse", item)); }
        protected override bool Apply(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var corpse = SecondExplorationActions.Selected(actor, command); if (!Corpse(actor, corpse)) return false;
            var context = new InventoryContext(actor, zone); var put = new PutInContainerCommand(ParentEntity, corpse);
            return put.Validate(context).IsValid && put.Execute(context, tx).Success;
        }
    }
}
