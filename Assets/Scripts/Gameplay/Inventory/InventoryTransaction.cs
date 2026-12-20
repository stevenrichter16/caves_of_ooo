using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core.Inventory
{
    /// <summary>
    /// Minimal transaction primitive for inventory command execution.
    /// Apply changes in order, and rollback in reverse order if needed.
    /// </summary>
    public sealed class InventoryTransaction
    {
        private readonly List<Action> _undoActions = new List<Action>();
        private bool _completed;
        private static readonly ConditionalWeakTable<Entity, InventoryTransaction> ActiveTransfers
            = new ConditionalWeakTable<Entity, InventoryTransaction>();
        private readonly List<Entity> _claimedItems = new List<Entity>();
        private readonly List<IDisposable> _actionLeases = new List<IDisposable>();
        private readonly Dictionary<(Entity Actor, string Property), long> _currencyDeltas = new();
        private List<Action> _committedObservers;
        private List<Func<bool>> _commitConditions;
        private List<(Action Apply, Action Undo)> _settlementWrites;
        private List<CurrencyChange> _sealedCurrencyChanges;
        private HashSet<(Entity Item, string Command)> _itemActionRollbacks;
        public bool ActionCommitted { get; private set; }

        // Several sources can share a menu command. An exact native branch
        // authorizes its own undo only after selecting the actual source.
        internal void OwnItemActionRollback(Entity item, string command)
            => (_itemActionRollbacks ??= new HashSet<(Entity, string)>()).Add((item, command));
        internal bool HasItemActionRollback(Entity item, string command)
            => _itemActionRollbacks?.Contains((item, command)) == true;

        /// <summary>Recheck a captured target after inventory event callbacks,
        /// before any payment is committed. Predicates must be read-only. A false
        /// result or exception leaves undo intact for the command executor.</summary>
        internal void BeforeCommit(Func<bool> condition)
        {
            if (_completed || ActionCommitted) throw new InvalidOperationException("Transaction validation is already sealed.");
            if (condition != null) (_commitConditions ??= new List<Func<bool>>()).Add(condition);
        }

        /// <summary>Stage reversible field writes that must settle with payment.
        /// They must not fire events or run other commands. Observers see the
        /// final fields and balances together.</summary>
        internal void ApplyAtCommit(Action apply, Action undo)
        {
            if (_completed || ActionCommitted) throw new InvalidOperationException("Transaction settlement is already sealed.");
            (_settlementWrites ??= new List<(Action, Action)>()).Add((apply, undo));
        }

        /// <summary>Publish an informational receipt only after the complete
        /// command and wallet changes commit. Rollback discards it. Observer
        /// failures are diagnosed but cannot undo payment or suppress later receipts.</summary>
        internal void AfterCommit(Action observer)
        {
            if (_completed) throw new InvalidOperationException("Transaction is already complete.");
            if (observer != null) (_committedObservers ??= new List<Action>()).Add(observer);
        }

        /// <summary>Queue a positive pickup credit. It is unavailable to independent
        /// spending until commit; rollback discards it without rewinding other payments.</summary>
        internal void DeferCurrencyCredit(Entity actor, int amount) => AddCurrencyDelta(actor, amount);

        internal void DeferCurrencyDebit(Entity actor, int amount) => AddCurrencyDelta(actor, -(long)amount);

        internal void DeferInkCredit(Entity actor, int amount) => AddCurrencyDelta(actor, amount, RentalSystem.INK_PROP);

        internal void DeferInkDebit(Entity actor, int amount) => AddCurrencyDelta(actor, -(long)amount, RentalSystem.INK_PROP);

        /// <summary>Queue both sides of a purchase/sale. Commit publishes all resulting
        /// purses before notifying observers, so no listener sees half a payment.</summary>
        internal void DeferCurrencyTransfer(Entity payer, Entity receiver, int amount)
        {
            AddCurrencyDelta(payer, -(long)amount);
            AddCurrencyDelta(receiver, amount);
        }
        private void AddCurrencyDelta(Entity actor, long amount, string property = TradeSystem.CURRENCY_PROP)
        {
            if (_completed || ActionCommitted) throw new InvalidOperationException("Transaction payment is already sealed.");
            var balance = (actor, property);
            _currencyDeltas.TryGetValue(balance, out long pending);
            _currencyDeltas[balance] = pending + amount;
        }

        bool claimedCommercialLot;

        /// <summary>Protect a participating item until commit/rollback. Direct nested
        /// commands sharing this transaction remain allowed; separate reentrant commands
        /// on that item refuse. Independent items may still transfer.</summary>

        internal bool TryClaim(Entity item, Entity actor, string action)
        {
            if (item == null || _completed) return false;
            if (ActiveTransfers.TryGetValue(item, out var owner))
            {
                if (ReferenceEquals(owner, this)) return true;
                Diag.Record("event", "InventoryTransferRejected", actor: actor, target: item,
                    payload: new { action, reason = "transfer_in_progress" });
                return false;
            }
            ActiveTransfers.Add(item, this);
            _claimedItems.Add(item);
            if (item.HasPart<CommercialLotPart>()) claimedCommercialLot = true;
            return true;
        }
        /// <summary>Guard a forced cleanup through its callbacks without vetoing
        /// injury/death. An existing command already guards this item; return
        /// null so its claim cannot be released by the forced operation. A new
        /// guard belongs to the caller and must be committed in finally.</summary>
        internal static InventoryTransaction GuardForcedCleanup(Entity item)
        {
            if (item == null || ActiveTransfers.TryGetValue(item, out _)) return null;
            var guard = new InventoryTransaction();
            ActiveTransfers.Add(item, guard);
            guard._claimedItems.Add(item);
            return guard;
        }

        /// <summary>Own one paid action through rollback/final observer cleanup.
        /// Never reuse this lease to authorize a second throw in a callback.</summary>
        internal bool TryClaimAction(Entity actor)
        {
            if (_completed) return false;
            var lease = ActionResolutionGuard.TryEnterAction(actor);
            if (lease == null) return false;
            _actionLeases.Add(lease); return true;
        }
        private void ReleaseActions()
        {
            foreach (var lease in _actionLeases) lease.Dispose();
            _actionLeases.Clear();
        }

        private void ReleaseClaims()
        {
            foreach (var item in _claimedItems) ActiveTransfers.Remove(item);
            _claimedItems.Clear();
        }

        public bool IsCommitted { get; private set; }

        public bool IsRolledBack { get; private set; }

        public int StepCount => _undoActions.Count;

        public void Do(Action apply, Action undo)
        {
            if (_completed)
                throw new InvalidOperationException("Transaction is already complete.");

            apply?.Invoke();

            if (undo != null && !ActionCommitted)
                _undoActions.Add(undo);
        }

        /// <summary>Cross an irreversible gameplay boundary without publishing
        /// receipts or releasing item claims. Authoritative effects run inline
        /// after this call. Final Commit still disposes claims and notifies observers.</summary>
        public void SealAction()
        {
            if (_completed) throw new InvalidOperationException("Transaction is already complete.");
            if (ActionCommitted) return;
            _sealedCurrencyChanges = PrepareCommit();
            _undoActions.Clear();
            ActionCommitted = true;
        }

        /// <summary>Validate queued wallet changes, then commit. A refused wallet
        /// change throws before payment; callers must Rollback (the executor does).
        /// Property notifications occur after commit and cannot undo committed items.</summary>
        public void Commit()
        {
            if (_completed) return;
            var changes = ActionCommitted ? _sealedCurrencyChanges : PrepareCommit();
            _sealedCurrencyChanges = null;
            _undoActions.Clear();
            _itemActionRollbacks = null;
            ReleaseClaims();
            _completed = true;
            IsCommitted = true;
            IsRolledBack = false;
            try { PublishCommit(changes); }
            finally { ReleaseActions(); }
        }

        private List<CurrencyChange> PrepareCommit()
        {
            if (_custodyLost) throw new InvalidOperationException("The holder was lost during the transfer.");
            if (_commitConditions != null)
                foreach (var condition in _commitConditions)
                    if (!condition())
                    {
                        Diag.Record("event", "InventoryCommitRejected", payload: new { reason = "target-changed" });
                        throw new InvalidOperationException("The selected item or target changed before the action completed.");
                    }
            List<CurrencyChange> changes = null;
            if (_currencyDeltas.Count > 0)
            {
                changes = new List<CurrencyChange>(_currencyDeltas.Count);
                foreach (var delta in _currencyDeltas)
                {
                    var (actor, property) = delta.Key;
                    int before = actor.GetIntProperty(property, 0);
                    long after = before + delta.Value;
                    if (after < 0 || after > int.MaxValue)
                    {
                        Diag.Record("event", delta.Value < 0 ? "CurrencyDebitRejected" : "CurrencyCreditRejected",
                            actor: actor, target: actor,
                            payload: new { amount = delta.Value, reason = after < 0 ? "insufficient_currency" : "currency_overflow" });
                        throw new InvalidOperationException(after < 0 ? "There is not enough currency." : "You cannot carry that much currency.");
                    }
                    if (after != before) changes.Add(new CurrencyChange(actor, property, before, (int)after));
                }
            }
            if (_settlementWrites != null)
            {
                foreach (var write in _settlementWrites)
                {
                    _undoActions.Add(write.Undo);
                    write.Apply();
                }
                _settlementWrites = null;
            }
            // SetIntProperty notifies synchronously. Settle the validated balance
            // batch silently, then publish the normal notifications after commit.
            if (changes != null)
                foreach (var change in changes)
                    change.Actor.IntProperties[change.Property] = change.After;
            _currencyDeltas.Clear();
            _commitConditions = null;
            return changes;
        }

        private void PublishCommit(List<CurrencyChange> changes)
        {
            var observers = _committedObservers;
            _committedObservers = null;
            if (observers != null)
            {
                foreach (var observer in observers)
                {
                    try { observer(); }
                    catch (Exception error)
                    {
                        Diag.Record("event", "InventoryCommitObserverFailed",
                            payload: new { error = error.GetType().Name, message = error.Message });
                    }
                }
            }
            if (changes == null) return;
            foreach (var change in changes)
            {
                Diag.Record("event", change.After > change.Before ? "CurrencyCreditApplied" : "CurrencyDebitApplied",
                    actor: change.Actor, target: change.Actor,
                    payload: change.Property == TradeSystem.CURRENCY_PROP
                        ? (object)new { amount = (long)change.After - change.Before, dramsAfter = change.After }
                        : new { amount = (long)change.After - change.Before, inkAfter = change.After });
                var notification = GameEvent.New("IntPropertyChanged");
                notification.SetParameter("Name", change.Property);
                notification.SetParameter("OldValue", change.Before); notification.SetParameter("NewValue", change.After);
                try { change.Actor.FireEvent(notification); }
                catch (Exception error)
                {
                    // A post-commit observer cannot turn paid goods into a failed
                    // acquisition or stop another recipient receiving its notification.
                    Diag.Record("event", "CurrencyObserverFailed", actor: change.Actor, target: change.Actor,
                        payload: new { property = change.Property, error = error.GetType().Name, message = error.Message });
                }
                finally { notification.Release(); }
            }
        }
        private readonly struct CurrencyChange
        {
            internal readonly Entity Actor;
            internal readonly string Property;
            internal readonly int Before, After;
            internal CurrencyChange(Entity actor, string property, int before, int after)
            { Actor = actor; Property = property; Before = before; After = after; }
        }

        // Once a claimed container is really destroyed, retract its pending
        // transfer *before* spilling. Keep claims until the executor unwinds.
        // Otherwise a later snapshot restore could also put a spilled item
        // back into a pack, or reinsert it into an already removed container.
        internal static void BeforeWorkerLoss(Entity worker)
        {
            if (ActiveTransfers.TryGetValue(worker, out var tx) && (tx.claimedCommercialLot || tx._claimedItems.Exists(item =>
                item.HasPart<PublicCargoStoragePart>() || item.HasPart<CargoFittingsPart>() || item.HasPart<CargoPermitPart>()
                || item.HasPart<RoadsideOfferPart>())))
                BeforeCustodyLoss(worker);
        }

        internal static void BeforeCustodyLoss(Entity owner)
        {
            if (!ActiveTransfers.TryGetValue(owner, out var tx) || tx.ActionCommitted || tx._completed || tx._custodyLost) return;
            tx._custodyLost = true;
            tx.UndoPending();
        }

        bool _custodyLost;

        public void Rollback()
        {
            if (_completed)
                return;
            if (ActionCommitted) { Commit(); return; }
            UndoPending();
            _itemActionRollbacks = null;
            _currencyDeltas.Clear();
            _committedObservers = null;
            ReleaseClaims();
            _commitConditions = null;
            _settlementWrites = null;
            _completed = true;
            IsCommitted = false;
            IsRolledBack = true;
            ReleaseActions();
        }

        void UndoPending()
        {
            while (_undoActions.Count > 0)
            {
                int last = _undoActions.Count - 1;
                var undo = _undoActions[last];
                _undoActions.RemoveAt(last);
                try { undo?.Invoke(); }
                catch
                {
                    // Best-effort rollback. Continue attempting remaining steps.
                }
            }
        }
    }
}
