using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory.Planning;

namespace CavesOfOoo.Core
{
    /// <summary>Ordinary hand swings shown by equipment inspection and placement.</summary>
    public static class EquipmentMeleeReadout
    {
        internal const string Heading = "Ordinary melee";

        internal static string Hand(BodyPart hand, List<CombatSystem.WeaponSlot> swings,
            Entity held, bool firstGrip, int extraChance, bool preview = false, bool nameLeader = false)
        {
            if (hand.Type != "Hand") return null;
            if (held != null && !firstGrip) return "Supporting grip";
            int index = swings.FindIndex(slot => slot.BodyPart == hand);
            if (index < 0) return "No swing from this hand";

            var swing = swings[index];
            string natural = held == swing.Weapon.ParentEntity ? null : swing.Weapon.ParentEntity.GetDisplayName();
            if (index == 0) return natural == null ? "First swing" : "First swing with " + natural;
            string role = swing.IsPrimary ? "Always swings" : $"Extra swing ({Math.Min(100, extraChance)}%{(preview ? " now" : "")})";
            if (natural != null) return role + " - " + natural;
            return preview || nameLeader ? role + " after " + swings[0].Weapon.ParentEntity.GetDisplayName() : role;
        }

        internal static string EquippedDetails(Entity actor, Entity item, List<BodyPart> parts)
            => DescribeHands(actor, parts, parts.Where(part => part._Equipped == item), null, nameHands: true);

        public static string Placement(EquipPlan plan) => Placement(plan, nameHands: false);

        internal static string PlacementDetails(EquipPlan plan)
            => plan?.Item?.HasPart<MeleeWeaponPart>() == true ? Placement(plan, nameHands: true) : null;

        private static string Placement(EquipPlan plan, bool nameHands)
        {
            if (plan?.IsValid != true || !plan.ClaimedParts.Exists(part => part.Type == "Hand")) return null;
            (Entity, bool) EquipmentAfter(BodyPart part)
            {
                int claim = plan.ClaimedParts.IndexOf(part);
                if (claim >= 0) return (plan.Item, claim == 0);
                foreach (var displacement in plan.Displacements)
                    if (part == displacement.BodyPart) return (null, false);
                return (part._Equipped, part.FirstSlotForEquipped);
            }
            return DescribeHands(plan.Actor, plan.Body.GetParts(), plan.ClaimedParts, EquipmentAfter, nameHands);
        }

        public static string Removal(Entity actor, Entity item, BodyPart selected = null)
        {
            var parts = actor?.GetPart<Body>()?.GetParts();
            if (parts == null || item == null) return null;
            var hand = selected ?? parts.Find(part => part.Type == "Hand" && part._Equipped == item && part.FirstSlotForEquipped)
                ?? parts.Find(part => part.Type == "Hand" && part._Equipped == item);
            if (hand?.Type != "Hand" || hand._Equipped != item) return null;
            return DescribeHands(actor, parts, new[] { hand }, part => part._Equipped == item
                ? (null, false) : (part._Equipped, part.FirstSlotForEquipped), nameHands: false);
        }

        private static string DescribeHands(Entity actor, List<BodyPart> parts, IEnumerable<BodyPart> grips,
            Func<BodyPart, (Entity item, bool first)> equipment, bool nameHands)
        {
            var swings = CombatSystem.CollectHandWeapons(parts, new List<CombatSystem.WeaponSlot>(), equipment);
            int chance = CombatSystem.GetOffHandAttackChancePercent(actor);
            var named = nameHands ? new List<string>() : null;
            foreach (var hand in grips)
            {
                if (hand.Type != "Hand") continue;
                var (held, first) = equipment == null ? (hand._Equipped, hand.FirstSlotForEquipped) : equipment(hand);
                // A proposed placement quotes the current chance; equip callbacks
                // and gear bonuses can change the character's settled statistics.
                string role = Hand(hand, swings, held, first, chance, preview: equipment != null, nameLeader: nameHands);
                if (!nameHands) return role;
                named.Add(hand.GetDisplayName() + " - " + role);
            }
            return named != null && named.Count > 0 ? string.Join("\n", named) : null;
        }
    }
}
