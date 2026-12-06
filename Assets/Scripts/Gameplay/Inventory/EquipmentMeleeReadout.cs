using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory.Planning;

namespace CavesOfOoo.Core
{
    /// <summary>Ordinary hand swings shown by equipment inspection and placement.</summary>
    public static class EquipmentMeleeReadout
    {
        internal static string Hand(BodyPart hand, List<CombatSystem.WeaponSlot> swings,
            Entity held, bool firstGrip, int extraChance, bool preview = false)
        {
            if (hand.Type != "Hand") return null;
            if (held != null && !firstGrip) return "Supporting grip";
            int index = swings.FindIndex(swing => swing.BodyPart == hand);
            if (index < 0) return "No swing from this hand";

            var swing = swings[index];
            string natural = held == swing.Weapon.ParentEntity ? null : swing.Weapon.ParentEntity.GetDisplayName();
            if (index == 0) return natural == null ? "First swing" : "First swing with " + natural;
            string role = swing.IsPrimary ? "Always swings" : $"Extra swing ({Math.Min(100, extraChance)}%{(preview ? " now" : "")})";
            if (natural != null) return role + " - " + natural;
            return preview ? role + " after " + swings[0].Weapon.ParentEntity.GetDisplayName() : role;
        }

        public static string Placement(EquipPlan plan)
        {
            if (plan?.IsValid != true) return null;
            var hand = plan.ClaimedParts.Find(part => part.Type == "Hand");
            if (hand == null) return null;
            (Entity, bool) EquipmentAfter(BodyPart part)
            {
                int claim = plan.ClaimedParts.IndexOf(part);
                if (claim >= 0) return (plan.Item, claim == 0);
                foreach (var displacement in plan.Displacements)
                    if (part == displacement.BodyPart) return (null, false);
                return (part._Equipped, part.FirstSlotForEquipped);
            }
            return Preview(plan.Actor, plan.Body.GetParts(), hand, EquipmentAfter);
        }

        public static string Removal(Entity actor, Entity item, BodyPart selected = null)
        {
            var parts = actor?.GetPart<Body>()?.GetParts();
            if (parts == null || item == null) return null;
            var hand = selected ?? parts.Find(part => part.Type == "Hand" && part._Equipped == item && part.FirstSlotForEquipped)
                ?? parts.Find(part => part.Type == "Hand" && part._Equipped == item);
            if (hand?.Type != "Hand" || hand._Equipped != item) return null;
            return Preview(actor, parts, hand, part => part._Equipped == item
                ? (null, false) : (part._Equipped, part.FirstSlotForEquipped));
        }

        private static string Preview(Entity actor, List<BodyPart> parts, BodyPart hand,
            Func<BodyPart, (Entity item, bool first)> equipment)
        {
            var swings = CombatSystem.GatherMeleeWeapons(parts, new List<CombatSystem.WeaponSlot>(), equipment);
            var (held, first) = equipment(hand);
            // Placement can grant or remove stat bonuses on commit. The preview quotes
            // today's chance; the equipped card reads the settled character's chance.
            return Hand(hand, swings, held, first, CombatSystem.GetOffHandAttackChancePercent(actor), preview: true);
        }
    }
}
