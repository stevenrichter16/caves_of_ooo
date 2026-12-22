using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Player use of ordinary chairs shares NPC ownership/reservations.
    /// Standing on the seat avoids hidden movement, hazard or teleport side effects.</summary>
    public static class PlayerSeatService
    {
        public const string SitCommand = "SitOnChair", StandCommand = "StandFromChair";
        internal static void AddActions(Entity actor, Entity furniture, Zone zone, InventoryActionList actions)
        {
            if (actions == null || actor?.HasTag("Player") != true) return;
            var seated = actor.GetEffect<SittingEffect>();
            bool standing = seated?.Furniture == furniture;
            var refusal = Refusal(actor, furniture, zone ?? actor.SpatialZone, furniture?.GetPart<ChairPart>(), seated, standing);
            PlayerFurnitureUse.AddAction(actions, standing ? "Stand" : "Sit", standing ? "stand up" : "sit in chair",
                standing ? StandCommand : SitCommand, 's', 10, refusal);
        }

        private static (string Code, string Message)? Refusal(Entity actor, Entity furniture, Zone zone,
            ChairPart chair, SittingEffect seated, bool standing)
        {
            if (CombatSystem.IsDeathHandled(actor) || (actor?.GetStat("Hitpoints") is Stat hp && hp.Value <= 0))
                return ("actor_dead", "You cannot sit while dead.");
            if (actor?.HasTag("Player") != true || chair == null || zone == null
                || zone.GetEntityCell(actor) == null || zone.GetEntityCell(furniture) == null)
                return ("invalid_context", "That chair cannot be used right now.");
            if (standing)
                return seated?.Furniture == furniture && chair.Occupant == actor
                    ? null : ("not_your_seat", "You are not sitting in that chair.");
            if (!PlayerFurnitureUse.OwnerAllows(actor, chair.Owner))
                return ("owned", "That chair is reserved for someone else.");
            if (chair.Occupied || chair.Occupant != null || PlayerFurnitureUse.HasOtherCreature(actor, furniture, zone))
                return ("occupied", "That chair is already in use.");
            if (seated != null)
                return ("already_sitting", "Stand up before using another chair.");
            if (SpatialQuery.Distance(zone, actor, furniture) != 0)
                return ("not_on_seat", "Step onto the chair's tile to sit.");
            return null;
        }

        public static bool TryAct(Entity actor, Entity furniture, Zone zone, string command, InventoryTransaction transaction = null)
        {
            bool standing = command == StandCommand;
            if (command != SitCommand && !standing) return false;
            var chair = furniture?.GetPart<ChairPart>();
            // ApplyEffect creates the container for a player's first status.
            var effects = actor?.GetPart<StatusEffectsPart>();
            var seated = effects?.GetEffect<SittingEffect>();
            if (Refusal(actor, furniture, zone, chair, seated, standing) is { } refusal)
                return Reject(actor, furniture, refusal.Code, refusal.Message);
            bool own = transaction == null;
            transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(actor, actor, command) || !transaction.TryClaim(furniture, actor, command))
                    return Reject(actor, furniture, "in_progress", "That seat is already being used.");
                bool beforeOccupied = chair.Occupied;
                Entity beforeOccupant = chair.Occupant;
                var created = standing ? null : new SittingEffect(furniture);
                int index = -1;
                if (standing)
                { var all = effects.GetAllEffects(); for (int i = 0; i < all.Count; i++) if (ReferenceEquals(all[i], seated)) index = i; }
                bool restored = false;
                Action restore = () =>
                {
                    if (restored) return;
                    restored = true;
                    try
                    {
                        if (created != null) actor.RemoveEffect(effect => ReferenceEquals(effect, created));
                        if (seated != null) effects.RestoreRemovedEffectForInventoryUndo(seated, index);
                    }
                    finally { chair.Occupied = beforeOccupied; chair.Occupant = beforeOccupant; }
                };
                transaction.Do(null, restore);
                if (standing) effects.RemoveEffect(effect => ReferenceEquals(effect, seated));
                else
                {
                    chair.Occupied = true; chair.Occupant = actor;
                    if (!actor.ApplyEffect(created, actor, zone))
                    { restore(); return Reject(actor, furniture, "effect_refused", "You cannot sit down right now."); }
                }
                transaction.AfterCommit(() => Diag.Record("furniture", standing ? "PlayerStood" : "PlayerSat", actor, furniture,
                    new { owner = chair.Owner }));
                transaction.AfterCommit(() => MessageLog.Add(standing ? "You stand up." : "You sit in the chair."));
                if (own) transaction.Commit();
                return true;
            }
            finally { if (own) transaction.Rollback(); }
        }

        /// <summary>Called after actual movement, so a blocked move keeps the seat.</summary>
        internal static void AfterMovement(Entity actor)
        {
            // Older saves can have a follower still seated when recruited.
            if (actor == null || (!actor.HasTag("Player") && !actor.HasEffect<RecruitedEffect>())) return;
            var sitting = actor.GetPart<StatusEffectsPart>()?.GetEffect<SittingEffect>();
            if (sitting != null && SpatialQuery.Distance(actor.SpatialZone, actor, sitting.Furniture) != 0)
                actor.RemoveEffect<SittingEffect>();
        }
        private static bool Reject(Entity actor, Entity furniture, string reason, string message)
        { MessageLog.Add(message); Diag.Record("furniture", "PlayerSeatRejected", actor, furniture, new { reason }); return false; }
    }

    internal static class PlayerFurnitureUse
    {
        internal static bool OwnerAllows(Entity actor, string owner)
            => string.IsNullOrEmpty(owner) || owner == actor.ID || actor.HasTag(owner);

        internal static bool HasOtherCreature(Entity actor, Entity furniture, Zone zone)
        {
            foreach (var cell in zone.GetOccupiedCells(furniture))
                foreach (var occupant in cell.Occupants)
                    if (occupant != actor && occupant.HasTag("Creature")) return true;
            return false;
        }

        internal static void AddAction(InventoryActionList actions, string name, string label, string command,
            char key, int priority, (string Code, string Message)? refusal)
        {
            if (refusal is { } reason)
                actions.AddDisabled(name, label, reason.Code, reason.Message, key, priority);
            else
                actions.AddAction(name, label, command, key, priority);
        }
    }
}
