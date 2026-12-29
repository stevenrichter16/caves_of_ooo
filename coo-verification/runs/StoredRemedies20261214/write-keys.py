from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Items/KeyPart.cs');s=p.read_text();a=s.index('    ///\n    /// LK.2');b=s.index('    /// </summary>',a);s=s[:a]+'''    /// Matching keys are reusable and remain in their current holder.
'''+s[b:];i=s.index('        public string KeyId = "";')+len('        public string KeyId = "";');s=s[:i]+'''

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
                if (contents == null || contents.Count >= 64) continue;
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
'''+s[i:];p.write_text(s)
p=Path('Assets/Scripts/Gameplay/Items/LockPart.cs');s=p.read_text();a=s.index('                var inv = actor.GetPart<InventoryPart>();');b=s.index('                succeeded = !IsLocked;',a)+len('                succeeded = !IsLocked;');s=s[:a]+'''                var zone = e.GetParameter<Zone>("Zone") ?? ParentEntity?.SpatialZone ?? actor.SpatialZone;
                keyUsed = KeyPart.FindAccessible(actor, KeyId, zone);
                succeeded = keyUsed != null;
                if (succeeded) IsLocked = false;'''+s[b:];s=s.replace('                MessageLog.Add($"{actorName} unlocks the {thing}.");','''                MessageLog.Add(actor?.HasTag("Player") == true
                    ? $"You unlock the {thing}."
                    : $"{actorName} unlocks the {thing}.");''');p.write_text(s)
p=Path('Assets/Scripts/Gameplay/AI/AIHelpers.cs');s=p.read_text();a=s.index('            var inventory = actor.GetPart<InventoryPart>();',s.index('private static bool CanRetreatUnlock'));b=s.index('            return false;',a)+len('            return false;');s=s[:a]+'''            return KeyPart.FindAccessible(actor, latch.KeyId, zone) != null;'''+s[b:];p.write_text(s)
p=Path('Assets/Scripts/Gameplay/World/StillleafCustody.cs');s=p.read_text();a=s.index('        {',s.index('public static bool HasKey'));b=s.index('        private static Entity FindRegister',a);s=s[:a]+'''            => KeyPart.FindAccessible(player, SealedLibraryBuilder.KeyID, player?.SpatialZone) != null;

'''+s[b:];p.write_text(s)
