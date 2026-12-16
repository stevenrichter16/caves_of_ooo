using System;
using System.Collections.Generic;
using System.Text;
using CavesOfOoo.Core.Anatomy;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Generates organized inventory data for display.
    /// Pure data model — no Unity dependencies, fully testable.
    /// Mirrors Qud's inventory screen: items grouped by category,
    /// equipment listed by body part, with weight/value summaries.
    /// </summary>
    public static class InventoryScreenData
    {
        /// <summary>
        /// A single item for display.
        /// </summary>
        public class ItemDisplay
        {
            public Entity Item;
            public string Name;
            public string State;
            public string Category;
            internal string AlternateCategory;
            public int Weight;
            public int Value;
            public int StackCount;
            public bool IsEquipped;
            public string EquippedSlot;
            public List<InventoryAction> Actions;
            internal string GroupingKey;
        }

        /// <summary>
        /// A group of items in one category.
        /// </summary>
        public class CategoryGroup
        {
            public string CategoryName;
            public int SortOrder;
            public List<ItemDisplay> Items = new List<ItemDisplay>();
        }

        /// <summary>
        /// Equipment slot display info.
        /// </summary>
        public class EquipmentSlot
        {
            public int BodyPartLaterality;
            public string SlotName;
            public string BodyPartName;
            public Entity EquippedItem;
            public string ItemName;
            public Entity DefaultBehavior;

            // Paperdoll layout fields
            public int GridX;
            public int GridY;
            public string ShortLabel;
            public int BodyPartID;
            // Null means this position is never rolled. Zero is a real, exposed location.
            public int? HitArmor;
        }

        /// <summary>
        /// Display-ready player stat line for the inventory UI.
        /// </summary>
        public class StatDisplay
        {
            public string Name;
            public string Label;
            public string Value;
        }

        /// <summary>
        /// Full inventory screen state.
        /// </summary>
        public class ScreenState
        {
            public List<CategoryGroup> Categories = new List<CategoryGroup>();
            public List<EquipmentSlot> Equipment = new List<EquipmentSlot>();
            public List<StatDisplay> PlayerStats = new List<StatDisplay>();
            public int CarriedWeight;
            public int MaxCarryWeight;
            public int TotalItems;
            public int Drams;
            public int Ink;
        }

        /// <summary>
        /// Build the full inventory screen data for an entity.
        /// </summary>
        public static ScreenState Build(Entity actor)
        {
            var state = new ScreenState();
            if (actor == null) return state;

            var inventory = actor.GetPart<InventoryPart>();
            if (inventory == null) return state;

            state.CarriedWeight = inventory.GetCarriedWeight();
            state.MaxCarryWeight = inventory.GetMaxCarryWeight();
            state.Drams = TradeSystem.GetDrams(actor);
            state.Ink = RentalSystem.GetInk(actor);
            state.PlayerStats = BuildPlayerStats(actor);

            // Gather all items (carried + equipped) into one list, deduplicated
            var categoryMap = new Dictionary<string, CategoryGroup>();
            var seen = new HashSet<Entity>();

            // Build a set of equipped items for status lookup
            var equippedSet = new HashSet<Entity>();
            var equippedSlotMap = new Dictionary<Entity, string>();
            foreach (var kvp in inventory.EquippedItems)
            {
                if (kvp.Value != null)
                {
                    equippedSet.Add(kvp.Value);
                    if (!equippedSlotMap.ContainsKey(kvp.Value))
                        equippedSlotMap[kvp.Value] = kvp.Key;
                }
            }

            // Combine all items: carried items + equipped items
            var allItems = new List<Entity>();
            for (int i = 0; i < inventory.Objects.Count; i++)
            {
                if (seen.Add(inventory.Objects[i]))
                    allItems.Add(inventory.Objects[i]);
            }
            foreach (var kvp in inventory.EquippedItems)
            {
                if (kvp.Value != null && seen.Add(kvp.Value))
                    allItems.Add(kvp.Value);
            }

            // Sort by entity ID for stable ordering across equip/unequip
            allItems.Sort((a, b) => string.Compare(a.ID, b.ID, System.StringComparison.Ordinal));

            for (int i = 0; i < allItems.Count; i++)
            {
                var item = allItems[i];
                bool equipped = equippedSet.Contains(item);
                string slot = equipped && equippedSlotMap.TryGetValue(item, out var s) ? s : null;
                var display = BuildItemDisplay(actor, item, equipped, slot);
                AddToCategory(categoryMap, display);
                state.TotalItems++;
            }

            // Sort categories
            var categories = new List<CategoryGroup>(categoryMap.Values);
            categories.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));
            state.Categories = categories;

            // Build equipment list and compute paperdoll layout
            state.Equipment = BuildEquipmentList(actor, inventory);
            BuildPaperdollLayout(state.Equipment);

            return state;
        }

        // The sidebar reads this every frame. Include real hit locations even when
        // the corresponding equipment slot is hidden (for example, no gloves owned).
        private static readonly List<BodyPart> ArmorParts = new List<BodyPart>(16);
        public static string ArmorValueText(Entity actor)
        {
            var body = actor.GetPart<Body>();
            if (body == null) return CombatSystem.GetAV(actor).ToString();

            int low = int.MaxValue, high = int.MinValue;
            ArmorParts.Clear();
            body.GetParts(ArmorParts);
            foreach (var part in ArmorParts)
            {
                if (!CombatSystem.IsHitLocation(part)) continue;
                int av = CombatSystem.GetPartAV(actor, part);
                low = Math.Min(low, av);
                high = Math.Max(high, av);
            }
            ArmorParts.Clear();
            if (low > high) return CombatSystem.GetAV(actor).ToString();
            return low == high ? low.ToString() : $"{low}-{high}";
        }

        private static readonly string[] StatPriority =
        {
            "Hitpoints",
            "Level",
            "Experience",
            "MP",
            "Strength",
            "Agility",
            "Toughness",
            "Intelligence",
            "Willpower",
            "Ego",
            "Speed"
        };

        private static List<StatDisplay> BuildPlayerStats(Entity actor)
        {
            var result = new List<StatDisplay>();
            if (actor == null || actor.Statistics == null)
                return result;

            // Defense is computed below; raw modifier stats must not shadow
            // those values in UI consumers that select the first matching name.
            var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "AV", "DV" };

            for (int i = 0; i < StatPriority.Length; i++)
            {
                string statName = StatPriority[i];
                if (!actor.Statistics.TryGetValue(statName, out Stat stat))
                    continue;

                result.Add(BuildStatDisplay(statName, stat));
                added.Add(statName);
            }

            var remaining = new List<string>();
            foreach (var kvp in actor.Statistics)
            {
                if (!added.Contains(kvp.Key))
                    remaining.Add(kvp.Key);
            }

            remaining.Sort(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < remaining.Count; i++)
            {
                string statName = remaining[i];
                if (actor.Statistics.TryGetValue(statName, out Stat stat))
                    result.Add(BuildStatDisplay(statName, stat));
            }

            result.Add(new StatDisplay
            {
                Name = "AV",
                Label = "AV",
                Value = ArmorValueText(actor)
            });

            result.Add(new StatDisplay
            {
                Name = "DV",
                Label = "DV",
                Value = CombatSystem.GetDV(actor).ToString()
            });

            return result;
        }

        private static StatDisplay BuildStatDisplay(string name, Stat stat)
        {
            return new StatDisplay
            {
                Name = name,
                Label = GetStatLabel(name),
                Value = FormatStatValue(name, stat)
            };
        }

        private static string GetStatLabel(string statName)
        {
            string n = statName ?? string.Empty;
            switch (n.ToLowerInvariant())
            {
                case "hitpoints": return "HP";
                case "level": return "LV";
                case "xp": return "XP";
                case "experience": return "XP";
                case "mp": return "MP";
                case "strength": return "STR";
                case "agility": return "AGI";
                case "toughness": return "TGH";
                case "intelligence": return "INT";
                case "willpower": return "WIL";
                case "ego": return "EGO";
                case "speed": return "SPD";
                default:
                    if (n.Length <= 3)
                        return n.ToUpperInvariant();
                    return n.Substring(0, 3).ToUpperInvariant();
            }
        }

        private static string FormatStatValue(string statName, Stat stat)
        {
            if (stat == null)
                return "0";

            if (string.Equals(statName, "Hitpoints", StringComparison.OrdinalIgnoreCase))
            {
                int max = stat.Max > 0 ? stat.Max : stat.Value;
                return stat.Value + "/" + max;
            }

            if (IsAttributeStat(statName))
            {
                int modifier = StatUtils.GetModifier(stat.Value);
                string modText = modifier >= 0 ? "+" + modifier : modifier.ToString();
                return stat.Value + " (" + modText + ")";
            }

            return stat.Value.ToString();
        }

        private static bool IsAttributeStat(string statName)
        {
            return string.Equals(statName, "Strength", StringComparison.OrdinalIgnoreCase)
                || string.Equals(statName, "Agility", StringComparison.OrdinalIgnoreCase)
                || string.Equals(statName, "Toughness", StringComparison.OrdinalIgnoreCase)
                || string.Equals(statName, "Intelligence", StringComparison.OrdinalIgnoreCase)
                || string.Equals(statName, "Willpower", StringComparison.OrdinalIgnoreCase)
                || string.Equals(statName, "Ego", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Build a list of all equipment slots and what's in them.
        /// Body-part-aware when available, falls back to legacy slots.
        /// </summary>
        public static List<EquipmentSlot> BuildEquipmentList(Entity actor, InventoryPart inventory)
        {
            var slots = new List<EquipmentSlot>();

            var body = actor.GetPart<Body>();
            if (body != null)
            {
                var parts = body.GetParts();
                var extraSlots = new HashSet<string>(StringComparer.Ordinal);
                foreach (var item in inventory.Objects)
                    if (item?.GetPart<EquippablePart>() is { } gear)
                        foreach (string type in gear.GetSlotArray()) extraSlots.Add(type);
                for (int i = 0; i < parts.Count; i++)
                {
                    var part = parts[i];
                    if (part.Abstract) continue;

                    // Only show equippable slots
                    string slotType = part.Type;
                    if (slotType == "Body" || slotType == "Head" || slotType == "Hand" ||
                        slotType == "Arm" || slotType == "Feet" || slotType == "Back" ||
                        slotType == TrinketSlots.SlotType || part._Equipped != null || extraSlots.Contains(slotType))
                    {
                        var slot = new EquipmentSlot
                        {
                            SlotName = slotType,
                            BodyPartName = part.GetDisplayName(),
                            EquippedItem = part._Equipped,
                            ItemName = part._Equipped != null ? part._Equipped.GetDisplayName() : "(empty)",
                            DefaultBehavior = part._DefaultBehavior,
                            BodyPartID = part.ID,
                            HitArmor = CombatSystem.IsHitLocation(part) ? CombatSystem.GetPartAV(actor, part) : (int?)null,
                            BodyPartLaterality = part.GetLaterality()
                        };
                        slots.Add(slot);
                    }
                }
            }
            else
            {
                // Legacy slot display
                foreach (var kvp in inventory.EquippedItems)
                {
                    var slot = new EquipmentSlot
                    {
                        SlotName = kvp.Key,
                        BodyPartName = kvp.Key,
                        EquippedItem = kvp.Value,
                        ItemName = kvp.Value != null ? kvp.Value.GetDisplayName() : "(empty)"
                    };
                    slots.Add(slot);
                }
            }

            return slots;
        }

        /// <summary>
        /// Assign grid positions and short labels to equipment slots
        /// for paperdoll-style spatial rendering.
        /// </summary>
        public static void BuildPaperdollLayout(List<EquipmentSlot> slots)
        {
            if (slots == null || slots.Count == 0) return;

            const int BOX_W = 5;
            const int H_GAP = 2;
            const int PANEL_W = 30;
            const int CENTER_X = 12;
            const int LEFT_X = 5;
            const int RIGHT_X = 19;
            const int ROW0_Y = 9;
            const int ROW1_Y = 16;
            const int ROW2_Y = 23;
            const int ROW3_Y = 30;

            // Classify slots
            EquipmentSlot head = null, body = null, back = null, feet = null;
            EquipmentSlot leftArm = null, rightArm = null;
            EquipmentSlot leftHand = null, rightHand = null;
            var extraArms = new List<EquipmentSlot>();
            var extraHands = new List<EquipmentSlot>();
            var extraFeet = new List<EquipmentSlot>();
            var trinkets = new List<EquipmentSlot>();

            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                string name = s.BodyPartName.ToLowerInvariant();
                string type = s.SlotName;

                if (type == TrinketSlots.SlotType) { trinkets.Add(s); continue; }
                if (type == "Head") { if (head == null) head = s; continue; }
                if (type == "Body") { if (body == null) body = s; continue; }
                if (type == "Back") { if (back == null) back = s; continue; }
                if (type == "Feet")
                {
                    if (feet == null) feet = s;
                    else extraFeet.Add(s);
                    continue;
                }
                if (type == "Arm")
                {
                    if (name.Contains("left") && leftArm == null) leftArm = s;
                    else if (name.Contains("right") && rightArm == null) rightArm = s;
                    else extraArms.Add(s);
                    continue;
                }
                if (type == "Hand")
                {
                    if (name.Contains("left") && leftHand == null) leftHand = s;
                    else if (name.Contains("right") && rightHand == null) rightHand = s;
                    else extraHands.Add(s);
                    continue;
                }
            }

            // Assign base humanoid positions
            if (head != null) AssignSlot(head, CENTER_X, ROW0_Y, "Head");
            if (leftArm != null) AssignSlot(leftArm, LEFT_X, ROW1_Y, "L.Arm");
            if (back != null) AssignSlot(back, CENTER_X, ROW1_Y, "Back");
            if (rightArm != null) AssignSlot(rightArm, RIGHT_X, ROW1_Y, "R.Arm");
            if (leftHand != null) AssignSlot(leftHand, LEFT_X, ROW2_Y, "L.Hand");
            if (body != null) AssignSlot(body, CENTER_X, ROW2_Y, "Body");
            if (rightHand != null) AssignSlot(rightHand, RIGHT_X, ROW2_Y, "R.Hand");
            if (feet != null) AssignSlot(feet, CENTER_X, ROW3_Y, "Feet");

            // Place extra arms at expanding offsets
            int extraLeftX = LEFT_X - (BOX_W + H_GAP);
            int extraRightX = RIGHT_X + (BOX_W + H_GAP);
            for (int i = 0; i < extraArms.Count; i++)
            {
                bool goLeft = (i % 2 == 0);
                int x = goLeft ? extraLeftX : extraRightX;
                if (x < 0) x = 0;
                if (x + BOX_W > PANEL_W) x = PANEL_W - BOX_W;
                string label = "Arm " + (3 + i);
                AssignSlot(extraArms[i], x, ROW1_Y, label);
                if (goLeft) extraLeftX -= (BOX_W + H_GAP);
                else extraRightX += (BOX_W + H_GAP);
            }

            // Place extra hands below their corresponding arm row
            extraLeftX = LEFT_X - (BOX_W + H_GAP);
            extraRightX = RIGHT_X + (BOX_W + H_GAP);
            for (int i = 0; i < extraHands.Count; i++)
            {
                bool goLeft = (i % 2 == 0);
                int x = goLeft ? extraLeftX : extraRightX;
                if (x < 0) x = 0;
                if (x + BOX_W > PANEL_W) x = PANEL_W - BOX_W;
                string label = "Hand " + (3 + i);
                AssignSlot(extraHands[i], x, ROW2_Y, label);
                if (goLeft) extraLeftX -= (BOX_W + H_GAP);
                else extraRightX += (BOX_W + H_GAP);
            }

            // Place extra feet in a row
            int feetX = CENTER_X - (BOX_W + H_GAP);
            for (int i = 0; i < extraFeet.Count; i++)
            {
                if (feetX < 0) feetX = 0;
                string label = "Feet " + (2 + i);
                AssignSlot(extraFeet[i], feetX, ROW3_Y, label);
                feetX -= (BOX_W + H_GAP);
            }

            // The ledger lists these like other equipment. Give the legacy
            // paperdoll distinct positions as capacity grows as well.
            for (int i = 0; i < trinkets.Count; i++)
                AssignSlot(trinkets[i], LEFT_X + (i % 3) * (BOX_W + H_GAP),
                    ROW3_Y + (1 + i / 3) * (BOX_W + H_GAP), "T" + (i + 1));
        }

        private static void AssignSlot(EquipmentSlot slot, int x, int y, string label)
        {
            slot.GridX = x;
            slot.GridY = y;
            slot.ShortLabel = label;
        }

        private static ItemDisplay BuildItemDisplay(Entity actor, Entity item, bool equipped, string slot)
        {
            var stacker = item.GetPart<StackerPart>();
            var display = new ItemDisplay
            {
                Item = item,
                Name = item.GetDisplayName(),
                State = PublicItemState(actor, item),
                Category = ItemCategory.GetCategory(item, out string alternate),
                AlternateCategory = alternate,
                Weight = InventoryPart.GetItemWeight(item),
                Value = TradeSystem.GetItemValue(item),
                StackCount = stacker != null ? stacker.StackCount : 1,
                IsEquipped = equipped,
                EquippedSlot = slot,
                Actions = InventorySystem.GetActions(actor, item)
            };
            display.GroupingKey = InventoryItemGroups.CaptureIdentity(actor, display);
            return display;
        }

        // Public, opt-in summaries only. Never enumerate arbitrary Part names,
        // private fields or full descriptions just to paint/filter a pack row.
        internal static bool CanReadState(Entity actor, Entity item)
        {
            var pack = actor?.GetPart<InventoryPart>(); var physics = item?.GetPart<PhysicsPart>(); var render = item?.GetPart<RenderPart>();
            if (pack?.ParentEntity != actor || actor == null || item == null || item.SpatialZone != null
                || physics?.ParentEntity != item || render?.ParentEntity != item || !render.Visible
                || (item.GetPart<StackerPart>()?.StackCount ?? 1) <= 0) return false;
            return pack.Objects.Contains(item) && physics.InInventory == actor && physics.Equipped == null
                || pack.EquippedItems.ContainsValue(item) && physics.Equipped == actor && physics.InInventory == null;
        }
        static string PublicItemState(Entity actor, Entity item)
        {
            if (!CanReadState(actor, item)) return "";
            var states = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var part in item.Parts.ToArray())
            {
                if (part?.ParentEntity != item || !item.Parts.Contains(part)) continue;
                if (part is IToolMenuState tool && !ReadState(actor, item, part, tool.ToolMenuState, states)) return "";
                if (part is IItemEnhancement enhancement && !ReadState(actor, item, part, enhancement.GetInventoryState, states)) return "";
            }
            return StateLine(string.Join("; ", states), 256);
        }
        static bool ReadState(Entity actor, Entity item, Part part, Func<string> read, SortedSet<string> states)
        {
            string text;
            try { text = StateLine(read(), 160); }
            catch (Exception) { text = "state unavailable"; }
            // A public provider is a read-only contract, but a faulty callback
            // must not publish a summary after replacing its owner or custody.
            if (part.ParentEntity != item || !item.Parts.Contains(part) || !CanReadState(actor, item)) return false;
            if (text.Length > 0) states.Add(text);
            return true;
        }
        static string StateLine(string text, int limit)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var result = new StringBuilder(Math.Min(text.Length, limit + 1));
            bool space = false;
            foreach (char ch in text)
            {
                if (char.IsWhiteSpace(ch) || char.IsControl(ch)) { space = result.Length > 0; continue; }
                if (space) { result.Append(' '); space = false; }
                result.Append(ch); if (result.Length > limit) return result.ToString(0, limit - 3) + "...";
            }
            return result.ToString();
        }

        private static void AddToCategory(Dictionary<string, CategoryGroup> map, ItemDisplay display)
        {
            if (!map.TryGetValue(display.Category, out var group))
            {
                group = new CategoryGroup
                {
                    CategoryName = display.Category,
                    SortOrder = ItemCategory.GetSortOrder(display.Category)
                };
                map[display.Category] = group;
            }
            group.Items.Add(display);
        }
    }
}
