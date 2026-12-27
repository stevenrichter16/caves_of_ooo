using System.Collections.Generic;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Builds the pure data snapshot consumed by the gameplay hotbar renderer.
    /// </summary>
    public static class HotbarStateBuilder
    {
        // Fixed-size presentation caches retain strings only, never players or
        // abilities. Gameplay fields are public/mutable, so validate their exact
        // visible values on every call instead of relying on event invalidation.
        // Like the other HUD builders, this is used on the main thread only.
        private static readonly HotbarSlotSnapshot[] SlotScratch =
            new HotbarSlotSnapshot[GameplayHotbarLayout.SlotCount];
        private static readonly string[] DisplayNames = new string[GameplayHotbarLayout.SlotCount];
        private static readonly string[] ShortNames = new string[GameplayHotbarLayout.SlotCount];
        private static readonly char[] Glyphs = new char[GameplayHotbarLayout.SlotCount];
        private static HotbarSnapshot _cachedSnapshot;

        public static HotbarSnapshot Build(Entity player, int selectedSlot, ActivatedAbility pendingAbility)
        {
            var abilities = player?.GetPart<ActivatedAbilitiesPart>();
            var slots = SlotScratch;
            string hint = pendingAbility?.Command == "CommandVault"
                ? "Move cursor  [Enter] vault  [Esc] cancel"
                : pendingAbility != null ? "Direction keys  Cast now   [Esc] Cancel" : "[] cycle  [Enter] cast";
            int pendingSlot = pendingAbility != null && abilities != null
                ? abilities.GetSlotForAbility(pendingAbility.ID)
                : -1;

            for (int slot = 0; slot < GameplayHotbarLayout.SlotCount; slot++)
            {
                ActivatedAbility ability = abilities?.GetAbilityBySlot(slot);
                bool occupied = ability != null;
                GrimoireTooltip tooltip = occupied
                    ? GrimoireTooltipData.GetOrDefault(ability.SourcePowerClass)
                    : default;
                string displayName = occupied
                    ? (!string.IsNullOrEmpty(tooltip.DisplayName) ? tooltip.DisplayName : ability.DisplayName)
                    : string.Empty;
                displayName = displayName ?? string.Empty;
                if (occupied && DisplayNames[slot] != displayName)
                {
                    DisplayNames[slot] = displayName;
                    ShortNames[slot] = BuildShortName(displayName);
                    Glyphs[slot] = BuildGlyph(displayName);
                }

                slots[slot] = new HotbarSlotSnapshot(
                    slot,
                    SlotToHotkey(slot),
                    displayName,
                    occupied ? ShortNames[slot] : "empty",
                    tooltip.ColorCode,
                    tooltip.Mechanics,
                    occupied ? Glyphs[slot] : '.',
                    ability?.CooldownRemaining ?? 0,
                    occupied,
                    slot == selectedSlot,
                    slot == pendingSlot,
                    ability?.IsUsable ?? false,
                    HudHotbarPresentation.IconFor(ability?.SourcePowerClass),
                    ability?.Command == "CommandVault" ? AbilityTargetingMode.CursorCell : ability?.TargetingMode ?? AbilityTargetingMode.AdjacentCell,
                    ability?.Command == "CommandVault" ? 2 : ability?.Range ?? 0,
                    slot == selectedSlot && ability?.IsUsable == true
                        ? AbilityDetailsBuilder.ConditionToClear(player, ability.SourcePowerClass) : null,
                    ability?.TargetingMode == AbilityTargetingMode.DirectionLine
                        && ToolFieldGuide.IsConePower(ability.SourcePowerClass),
                    GrimoireInk.NeedFor(player, ability));
            }

            bool unbound = pendingAbility != null && pendingSlot < 0;
            string unboundText = unbound ? pendingAbility.DisplayName + " | AIM" : null;
            if (_cachedSnapshot != null && _cachedSnapshot.SelectedSlot == selectedSlot &&
                (!unbound || _cachedSnapshot.SummaryText == unboundText) &&
                _cachedSnapshot.PendingSlot == pendingSlot && _cachedSnapshot.HintText == hint)
            {
                bool unchanged = true;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!SlotsEqual(slots[i], _cachedSnapshot.Slots[i]))
                    {
                        unchanged = false;
                        break;
                    }
                }
                if (unchanged)
                    return _cachedSnapshot;
            }

            int summarySlot = pendingSlot >= 0 ? pendingSlot : selectedSlot;
            string summaryText = unboundText ?? BuildSummaryText(slots, summarySlot);

            // A retained snapshot must not point at the next call's scratch data.
            // Wrap the copy to prevent callers from downcasting and mutating it.
            _cachedSnapshot = new HotbarSnapshot(
                "GRIMOIRES",
                summaryText,
                hint,
                System.Array.AsReadOnly((HotbarSlotSnapshot[])slots.Clone()),
                selectedSlot,
                pendingSlot, unbound);
            return _cachedSnapshot;
        }

        internal static bool SlotsEqual(HotbarSlotSnapshot left, HotbarSlotSnapshot right)
        {
            return left.SlotIndex == right.SlotIndex && left.Hotkey == right.Hotkey &&
                left.DisplayName == right.DisplayName && left.ShortName == right.ShortName &&
                left.AccentColorCode == right.AccentColorCode && left.MechanicsText == right.MechanicsText &&
                left.Glyph == right.Glyph && left.CooldownRemaining == right.CooldownRemaining &&
                left.Occupied == right.Occupied && left.Selected == right.Selected &&
                left.Pending == right.Pending && left.Usable == right.Usable &&
                left.ConditionToClear == right.ConditionToClear && left.InkNeed == right.InkNeed &&
                left.Icon == right.Icon && left.TargetsCone == right.TargetsCone &&
                left.TargetingMode == right.TargetingMode && left.Range == right.Range;
        }

        public static char SlotToHotkey(int slot)
        {
            if (slot >= 0 && slot <= 8)
                return (char)('1' + slot);
            if (slot == 9)
                return '0';
            return '?';
        }

        private static string BuildSummaryText(IReadOnlyList<HotbarSlotSnapshot> slots, int summarySlot)
        {
            if (summarySlot < 0 || summarySlot >= slots.Count)
                return "No ability assigned. Use Abilities to set a slot.";

            HotbarSlotSnapshot slot = slots[summarySlot];
            if (!slot.Occupied)
                return "No ability assigned. Use Abilities to set a slot.";

            string prefix = "[" + slot.Hotkey + "] " + slot.DisplayName;
            if (slot.LacksInk && slot.CooldownRemaining <= 0)
                return prefix + " | " + HudHotbarPresentation.TargetLabel(slot) + " | " + GrimoireInk.Hint(slot.InkNeed);
            return prefix + " | " + HudHotbarPresentation.StateLabel(slot)
                + " | " + (slot.ConditionToClear == null ? HudHotbarPresentation.TargetLabel(slot)
                    : AbilityDetailsBuilder.ClearHint(slot.ConditionToClear));
        }

        private static string BuildShortName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
                return string.Empty;

            string[] words = displayName.Split(' ');
            if (words.Length > 1)
            {
                var condensed = new System.Text.StringBuilder();
                for (int i = 0; i < words.Length && condensed.Length < 6; i++)
                {
                    if (string.IsNullOrEmpty(words[i]))
                        continue;
                    condensed.Append(char.ToUpperInvariant(words[i][0]));
                }

                if (condensed.Length > 0)
                    return condensed.ToString();
            }

            string compact = displayName.Replace(" ", string.Empty);
            return compact.Length <= 6 ? compact : compact.Substring(0, 6);
        }

        private static char BuildGlyph(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
                return '?';

            for (int i = 0; i < displayName.Length; i++)
            {
                char c = displayName[i];
                if (char.IsLetterOrDigit(c))
                    return char.ToUpperInvariant(c);
            }

            return '?';
        }
    }
}
