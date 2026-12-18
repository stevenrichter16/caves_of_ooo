namespace CavesOfOoo.Core
{
    /// <summary>A currently attached Part may suppress the legacy fallback
    /// snapshot for its exact command family. This grants no action permission:
    /// execution must validate and enlist its complete undo before mutation.
    /// Predicates must be pure and bounded.</summary>
    public interface IInventoryActionReceiptOwner
    {
        bool OwnsInventoryReceipt(string command);
    }

    /// <summary>Opt in only when every owned command marks its own cells and
    /// dependent neighbors on commit. Other turn, lighting and visibility
    /// invalidations are independent of the action menu's fallback refresh.</summary>
    public interface IMarksActionCells : IInventoryActionReceiptOwner { }

    /// <summary>Publishes an exact action's informational after-event after its inventory receipt commits.</summary>
    public interface IPostCommitInventoryActionNotification : IInventoryActionReceiptOwner
    {
        bool NotifyAfterCommit(string command);
    }
}
