using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Instant player rest on existing ordinary beds. Shares NPC owner
    /// and reservation rules, and the existing rest primitive's clock/healing
    /// behavior. This direct world action cannot join an inventory transaction:
    /// RestSystem has no undo for health, effect callbacks or world time.</summary>
    public static class PlayerBedService
    {
        public const string RestCommand = "SleepOnBed";
        public const string NextBandCommand = "SleepUntilNextBand";

        internal static void AddActions(Entity actor, Entity furniture, Zone zone, InventoryActionList actions)
        {
            if (actions == null || actor?.HasTag("Player") != true) return;
            zone ??= actor.SpatialZone;
            var bed = furniture?.GetPart<BedPart>();
            var refusal = Refusal(actor, furniture, zone, bed);
            PlayerFurnitureUse.AddAction(actions, "Sleep", RestSystem.RestLabel("sleep", zone), RestCommand, 's', 10,
                refusal ?? ClockRefusal(RestCommand));
            PlayerFurnitureUse.AddAction(actions, "SleepNextBand", RestSystem.RestLabel("sleep", zone, nextBand: true),
                NextBandCommand, 'n', 9,
                refusal ?? ClockRefusal(NextBandCommand));
        }

        private static (string Code, string Message)? Refusal(Entity actor, Entity furniture, Zone zone, BedPart bed)
        {
            var health = actor?.GetStat("Hitpoints");
            if (actor?.HasTag("Player") != true || bed == null || health == null
                || zone?.GetEntityCell(actor) == null || zone.GetEntityCell(furniture) == null)
                return ("invalid_context", "That bed cannot be used right now.");
            if (CombatSystem.IsDeathHandled(actor) || health.Value <= 0)
                return ("actor_dead", "You cannot sleep while dead.");
            var physics = furniture.GetPart<PhysicsPart>();
            if (physics == null || physics.Takeable || physics.InInventory != null || physics.Equipped != null)
                return ("portable_bed", "That is not a bed placed for sleeping.");
            if (!PlayerFurnitureUse.OwnerAllows(actor, bed.Owner))
                return ("owned", "That bed is reserved for someone else.");
            if (bed.Occupied || PlayerFurnitureUse.HasOtherCreature(actor, furniture, zone))
                return ("occupied", bed.ShortNap
                    ? "That cot is in use. A nap lasts only a few turns. Wait until the cot clears."
                    : "That bed is already in use.");
            if (actor.HasEffect<SittingEffect>())
                return ("already_sitting", "Stand up before using the bed.");
            if (SpatialQuery.Distance(zone, actor, furniture) != 0)
                return ("not_on_bed", "Step onto the bed's tile to sleep.");
            return null;
        }

        private static (string Code, string Message)? ClockRefusal(string command)
        {
            var clock = TurnManager.Active;
            int tick = clock?.TickCount ?? -1;
            int advance = command == RestCommand ? RestSystem.RestClockTurns : RestSystem.NextBandAdvance(tick);
            return tick < 0 || (long)tick + advance > int.MaxValue
                ? ("invalid_clock", "You cannot settle down here right now.") : null;
        }

        public static bool TryAct(Entity actor, Entity furniture, Zone zone, string command,
            InventoryTransaction transaction = null)
        {
            if (command != RestCommand && command != NextBandCommand) return false;
            if (transaction != null)
                return Reject(actor, furniture, "outer_transaction", "Use that bed directly in the world.");
            var bed = furniture?.GetPart<BedPart>();
            if ((Refusal(actor, furniture, zone, bed) ?? ClockRefusal(command)) is { } refusal)
                return Reject(actor, furniture, refusal.Code, refusal.Message);

            // Keep actor and furniture claims across all synchronous rest callbacks,
            // so another colocated bed cannot rest the same actor reentrantly.
            var claims = new InventoryTransaction();
            try
            {
                if (!claims.TryClaim(actor, actor, command) || !claims.TryClaim(furniture, actor, command))
                    return Reject(actor, furniture, "in_progress", "You are already using that bed.");
                bed.Occupied = true;
                try
                {
                    bool slept = command == RestCommand
                        ? RestSystem.TryRest(actor, zone, "bed", out _)
                        : RestSystem.TryRestUntilNextBand(actor, zone, "bed", out _);
                    if (slept && furniture.BlueprintName is ("CampBedroll" or "Bedroll"))
                        EntityVisualHooks.EmitTool(actor,zone,zone.GetEntityCell(furniture),ToolGesture.SleepOnRoll);
                    return slept;
                }
                finally { bed.Occupied = false; }
            }
            finally { claims.Rollback(); }
        }

        private static bool Reject(Entity actor, Entity furniture, string reason, string message)
        {
            MessageLog.Add(message);
            Diag.Record("furniture", "PlayerBedRejected", actor, furniture, new { reason });
            return false;
        }
    }
}
