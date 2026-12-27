using System.Collections.Generic;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Read-only presentation snapshot for the bottom gameplay hotbar.
    /// </summary>
    public sealed class HotbarSnapshot
    {
        public HotbarSnapshot(
            string title,
            string summaryText,
            string hintText,
            IReadOnlyList<HotbarSlotSnapshot> slots,
            int selectedSlot,
            int pendingSlot,
            bool unboundTargeting = false)
        {
            Title = title ?? string.Empty;
            SummaryText = summaryText ?? string.Empty;
            HintText = hintText ?? string.Empty;
            Slots = slots ?? new List<HotbarSlotSnapshot>();
            SelectedSlot = selectedSlot;
            PendingSlot = pendingSlot;
            IsTargeting = pendingSlot >= 0 || unboundTargeting;
        }

        public string Title { get; }
        public string SummaryText { get; }
        public string HintText { get; }
        public IReadOnlyList<HotbarSlotSnapshot> Slots { get; }
        public int SelectedSlot { get; }
        public int PendingSlot { get; }
        public bool IsTargeting { get; }
    }

    public readonly struct HotbarSlotSnapshot
    {
        public HotbarSlotSnapshot(
            int slotIndex,
            char hotkey,
            string displayName,
            string shortName,
            string accentColorCode,
            string mechanicsText,
            char glyph,
            int cooldownRemaining,
            bool occupied,
            bool selected,
            bool pending,
            bool usable,
            SkillHudIcon icon = SkillHudIcon.Fallback,
            AbilityTargetingMode targetingMode = AbilityTargetingMode.AdjacentCell,
            int range = 1,
            string conditionToClear = null,
            bool targetsCone = false,
            GrimoireNeed inkNeed = GrimoireNeed.None)
        {
            SlotIndex = slotIndex;
            Hotkey = hotkey;
            DisplayName = displayName ?? string.Empty;
            ShortName = shortName ?? string.Empty;
            AccentColorCode = accentColorCode ?? string.Empty;
            MechanicsText = mechanicsText ?? string.Empty;
            Glyph = glyph;
            CooldownRemaining = cooldownRemaining;
            Occupied = occupied;
            Selected = selected;
            Pending = pending;
            Usable = usable;
            Icon = icon;
            TargetingMode = targetingMode;
            Range = range;
            ConditionToClear = conditionToClear;
            TargetsCone = targetsCone;
            InkNeed = inkNeed;
        }

        public int SlotIndex { get; }
        public char Hotkey { get; }
        public string DisplayName { get; }
        public string ShortName { get; }
        public string AccentColorCode { get; }
        public string MechanicsText { get; }
        public char Glyph { get; }
        public int CooldownRemaining { get; }
        public bool Occupied { get; }
        public bool Selected { get; }
        public bool Pending { get; }
        public bool Usable { get; }
        public SkillHudIcon Icon { get; }
        public AbilityTargetingMode TargetingMode { get; }
        public int Range { get; }
        public string ConditionToClear { get; }
        public bool TargetsCone { get; }
        public GrimoireNeed InkNeed { get; }
        public bool LacksInk => InkNeed != GrimoireNeed.None;
    }
}
