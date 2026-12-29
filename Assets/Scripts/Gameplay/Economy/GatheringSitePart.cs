using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A place that must be worked in person. The site chooses the
    /// standing position and debits its physical inputs. LocalYieldPart owns
    /// the output, carrying limits and cooldown in the same transaction.</summary>
    public abstract class GatheringSitePart : Part
    {
        public int InwardX, InwardY;
        internal TravelPoint Approach(Cell cell) =>
            new TravelPoint(cell.ParentZone.ZoneID, cell.X - InwardX, cell.Y - InwardY);

        internal virtual void StartShift(int tick) { }
        internal abstract string Condition();
        internal abstract int Available();
        internal virtual bool WholeYield => false;
        internal abstract bool CanReach(Entity worker);
        internal abstract bool StageHarvest(Entity worker, Entity[] products, InventoryTransaction tx);
    }
}
