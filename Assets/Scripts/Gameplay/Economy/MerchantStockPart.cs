using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Saved ownership of a small, ordinary consignment. Loading this
    /// record never creates, destroys or restocks goods.</summary>
    public sealed class MerchantStockPart : Part, ICommercialNeed
    {
        public string ProfileId;
        public int Generation;
        public int LastSpecialTick = -1;
        public int LastStapleTick = -1;
        public string SelectionRaw;
        public bool BonusApplied;
        public List<Entity> Specials = new List<Entity>();
        public List<string> SpecialKeys = new List<string>();

        string ICommercialNeed.Purpose => ProfileId == "WeaponsmithStock" ? WorkshopQuenchStock.Purpose : null;
        int ICommercialNeed.OpenUnits(Entity sample, int tick) =>
            WorkshopQuenchStock.MaterialOf(sample) != null ? WorkshopQuenchStock.LocalRoom(ParentEntity) : 0;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != AIBoredEvent.ID || ProfileId != "WeaponsmithStock"
                || !MerchantStockService.WorkDueLot(ParentEntity, ParentEntity?.SpatialZone, WorldClock.CurrentTick, atCounter: true))
                return true;
            e.Handled = true;
            return false;
        }
    }
}
