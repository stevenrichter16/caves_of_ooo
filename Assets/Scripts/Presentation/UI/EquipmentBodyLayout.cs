using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal static class EquipmentBodyLayout
    {
        private const int Left = 0;
        private const int Center = 1;
        private const int Right = 2;
        private static readonly Vector2Int Missing = new Vector2Int(-1, -1);

        private enum Region { Head, Face, Arms, Torso, Hands, Handwear, Legs, Feet, Other }

        internal static IReadOnlyList<Vector2Int> Build(IReadOnlyList<InventoryScreenData.EquipmentSlot> slots)
        {
            if (slots == null || slots.Count == 0) return Array.Empty<Vector2Int>();

            var positions = new Vector2Int[slots.Count];
            var parts = new List<(int Index, InventoryScreenData.EquipmentSlot Slot, Region Region, int Layer)>();
            var sideCounts = new int[3];
            for (int i = 0; i < slots.Count; i++)
            {
                positions[i] = Missing;
                var slot = slots[i];
                if (slot == null) continue;
                var region = RegionFor(slot.SlotName);
                bool lateral = UsesLaterality(region);
                if (lateral) sideCounts[Side(slot.BodyPartLaterality)]++;
                parts.Add((i, slot, region, lateral ? Layer(slot.BodyPartLaterality) : 0));
            }

            int firstRow = 0;
            int backSide = sideCounts[Left] <= sideCounts[Right] ? Left : Right;
            foreach (var band in parts.GroupBy(part => (part.Region, part.Layer))
                .OrderBy(group => group.Key.Region).ThenBy(group => group.Key.Layer))
            {
                // Each column stacks as many real positions as the anatomy supplies.
                // The next band starts below the tallest column.
                var rows = new int[3];
                foreach (var part in band)
                {
                    int column;
                    if (part.Region == Region.Other)
                    {
                        column = Left;
                        for (int candidate = Center; candidate <= Right; candidate++)
                            if (rows[candidate] < rows[column]) column = candidate;
                    }
                    else if (part.Slot.SlotName == "Back")
                    {
                        column = Side(part.Slot.BodyPartLaterality);
                        if (column == Center)
                        {
                            int otherSide = backSide == Left ? Right : Left;
                            column = rows[otherSide] < rows[backSide] ? otherSide : backSide;
                        }
                    }
                    else
                    {
                        column = UsesLaterality(part.Region) ? Side(part.Slot.BodyPartLaterality) : Center;
                    }
                    positions[part.Index] = new Vector2Int(column, firstRow + rows[column]++);
                }
                firstRow += Math.Max(rows[Left], Math.Max(rows[Center], rows[Right]));
            }
            return positions;
        }

        private static Region RegionFor(string type) => type switch
        {
            "Head" => Region.Head,
            "Face" or "Eye" or "Eyes" or "Ear" or "Ears" or "Mouth" => Region.Face,
            "Arm" or "Wing" => Region.Arms,
            "Body" or "Torso" or "Back" => Region.Torso,
            "Hand" => Region.Hands,
            "Hands" or "Handwear" => Region.Handwear,
            "Leg" => Region.Legs,
            "Foot" or "Feet" or "Roots" => Region.Feet,
            _ => Region.Other
        };

        private static bool UsesLaterality(Region region) => region == Region.Arms || region == Region.Hands
            || region == Region.Handwear || region == Region.Legs || region == Region.Feet;

        private static int Side(int laterality) => (laterality & (Laterality.LEFT | Laterality.RIGHT)) switch
        {
            Laterality.LEFT => Left,
            Laterality.RIGHT => Right,
            _ => Center
        };

        private static int Layer(int laterality)
        {
            if (laterality == Laterality.ANY) return 4;
            int along = (laterality & Laterality.FORE) != 0 ? 0 : (laterality & Laterality.HIND) != 0 ? 2 : 1;
            int high = (laterality & Laterality.UPPER) != 0 ? 0 : (laterality & Laterality.LOWER) != 0 ? 2 : 1;
            return along * 3 + high;
        }
    }
}
