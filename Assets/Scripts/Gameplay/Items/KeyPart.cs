namespace CavesOfOoo.Core
{
    /// <summary>
    /// Marks an inventory item as a key for matching <see cref="LockPart"/>s.
    /// Matching keys are reusable and remain in their current holder.
    /// </summary>
    public sealed class KeyPart : Part
    {
        public override string Name => "Key";

        /// <summary>
        /// Identifier matched against <see cref="LockPart.KeyId"/>.
        /// Empty string = no-op key (matches no lock by ID).
        /// </summary>
        public string KeyId = "";

        internal static Entity FindAccessible(Entity actor, string keyId, Zone zone)
        {
            var items = actor?.GetPart<InventoryPart>()?.Objects;
            if (items == null || string.IsNullOrEmpty(keyId)) return null;

            foreach (var item in items)
                if (item?.GetPart<KeyPart>()?.KeyId == keyId) return item;

            foreach (var holder in items)
            {
                if (!CarriedStorage.UsesCarriedContents(holder)) continue;
                var contents = holder.GetPart<ContainerPart>()?.Contents;
                if (contents == null || contents.Count > CarriedStorage.MaxContents) continue;
                foreach (var item in contents)
                {
                    var key = item?.GetPart<KeyPart>();
                    if (key?.KeyId == keyId && key.ParentEntity == item
                        && CarriedStorage.CanWithdraw(actor, holder, item, zone, out _))
                        return item;
                }
            }
            return null;
        }
    }
}
