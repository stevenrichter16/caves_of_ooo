namespace CavesOfOoo.Core
{
    // Stored on the weapon. Keep the numbers stable across saves.
    public enum MyceliumKind { None = 0, Sporefan = 1, Bloodroot = 2, ChoirCrown = 3, FairyRing = 4 }

    /// <summary>The Choir changes how a sword flowers on contact. No combat
    /// part, material, enhancement slot or gas pool changes with the pattern.</summary>
    public static class MyceliumGraft
    {
        internal const string Property = "MyceliumGraft";

        static bool Accepts(Entity weapon) =>
            weapon?.BlueprintName is "ShortSword" or "LongSword" or "TemperedLongSword" or "Greatsword" or "Sporeblade"
            && weapon.HasTag("Item") && !weapon.HasTag("Rentable") && !weapon.HasPart<RentalPart>()
            && !weapon.HasPart<EnhancementChoirIron>() && weapon.HasPart<MeleeWeaponPart>();

        static MyceliumKind Native(Entity weapon) =>
            weapon.BlueprintName == "Sporeblade" ? MyceliumKind.Sporefan : MyceliumKind.None;

        public static MyceliumKind Read(Entity weapon)
        {
            if (!Accepts(weapon)) return MyceliumKind.None;
            int pattern = weapon.GetIntProperty(Property);
            return pattern >= (int)MyceliumKind.Sporefan && pattern <= (int)MyceliumKind.FairyRing
                ? (MyceliumKind)pattern : Native(weapon);
        }

        public static bool TryApply(Entity weapon, MyceliumKind kind)
        {
            if (!Accepts(weapon) || (uint)kind > (uint)MyceliumKind.FairyRing ||
                weapon.GetPart<StackerPart>() is { StackCount: not 1 }) return false;
            // Clearing a sporeblade reveals the pattern it grew with.
            weapon.SetIntProperty(Property, kind == Native(weapon) ? 0 : (int)kind, removeIfZero: true);
            return true;
        }

        internal static string Name(MyceliumKind kind) => kind switch
        {
            MyceliumKind.Sporefan => "Sporefan",
            MyceliumKind.Bloodroot => "Bloodroot",
            MyceliumKind.ChoirCrown => "Choir Crown",
            MyceliumKind.FairyRing => "Fairy Ring",
            _ => null
        };

        // Follow the hand order used for the displayed swing. Never skip an
        // ineligible held weapon to decorate a different one in the other hand.
        static Entity HeldBlade(Entity actor)
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (pack == null) return null;
            Entity held = null;
            foreach (var hand in CombatSystem.PreviewHandAttacks(actor))
            {
                var item = hand.Weapon?.ParentEntity;
                if (item == null || hand.BodyPart?.Equipped != item) continue;
                held = item;
                break;
            }
            if (!actor.HasPart<Body>()) held = pack.GetEquippedWithPart<MeleeWeaponPart>();
            return Accepts(held) && held.GetPart<PhysicsPart>()?.Equipped == actor &&
                pack.EquippedItems.ContainsValue(held) ? held : null;
        }

        static bool CanChange(Entity weapon, string pattern, out MyceliumKind kind)
        {
            kind = pattern switch
            {
                nameof(MyceliumKind.Sporefan) => MyceliumKind.Sporefan,
                nameof(MyceliumKind.Bloodroot) => MyceliumKind.Bloodroot,
                nameof(MyceliumKind.ChoirCrown) => MyceliumKind.ChoirCrown,
                nameof(MyceliumKind.FairyRing) => MyceliumKind.FairyRing,
                _ => MyceliumKind.None
            };
            if (weapon == null) return false;
            if (pattern == nameof(MyceliumKind.None)) return weapon.GetIntProperty(Property) != 0;
            return kind != MyceliumKind.None && Read(weapon) != kind;
        }

        internal static bool Offered(Entity speaker, Entity listener, string pattern) =>
            CanChange(HeldBlade(listener), pattern, out _);

        internal static string Change(Entity speaker, Entity listener, string pattern)
        {
            var weapon = HeldBlade(listener);
            if (!CanChange(weapon,pattern,out var kind) || !TryApply(weapon,kind)) return "graft_unavailable";
            var name = Name(Read(weapon));
            MessageLog.Add(name == null ? "The threads slip free of your " + weapon.GetDisplayName() + "."
                : name + " takes root on your " + weapon.GetDisplayName() + ".");
            return null;
        }
    }
}
