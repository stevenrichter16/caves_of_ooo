using System;

namespace CavesOfOoo.Core
{
    /// <summary>Weapon mod: +1 to hit. Works on any weapon in the hand, with or without an edge.</summary>
    public sealed class BalancedTinkerModification : ITinkerModification
    {
        internal const string ModTag = "ModBalanced";
        internal const string Adjective = "balanced";
        internal const int HitBonus = 1;

        public string Id => "mod_balanced";
        public string DisplayName => "Balanced";

        public bool CanApply(Entity item, out string reason)
        {
            reason = item == null ? "Target item is missing."
                : !item.HasPart<MeleeWeaponPart>() ? "Only a weapon can be balanced."
                : item.HasTag(ModTag) ? "Item is already balanced."
                : item.GetPart<StackerPart>()?.StackCount > 1 ? "Split the stack before applying a modification." : string.Empty;
            return reason.Length == 0;
        }

        public bool Apply(Entity item, out string reason)
        {
            if (!CanApply(item, out reason)) return false;
            item.GetPart<MeleeWeaponPart>().HitBonus += HitBonus;
            var render = item.GetPart<RenderPart>();
            if (!string.IsNullOrWhiteSpace(render?.DisplayName)) render.DisplayName = Adjective + " " + render.DisplayName.Trim();
            item.SetTag(ModTag, string.Empty);
            item.ModIntProperty("ModificationCount", 1);
            return true;
        }
    }
}
