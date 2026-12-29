using System;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Day to day D.4 (Docs/DAY-TO-DAY.md): cooking at a fire. Raw meat (from beast kills),
    /// starapples and mushrooms have cooked forms that heal more, but nothing could cook
    /// them. Beside anything that burns for people — a campfire, a hearth, an oven, a
    /// stove (every <see cref="CampfirePart"/> owner) — "cook it" turns the whole carried
    /// stack into its cooked form in one action. Refusals change nothing and say why.
    /// </summary>
    public sealed class CookablePart : Part
    {
        public override string Name => "Cookable";
        /// <summary>The cooked blueprint this becomes.</summary>
        public string Into = "";
        public const string CookCommand = "CookAtFire";
        /// <summary>Injected by GameBootstrap; null = cooking refused (graceful).</summary>
        public static EntityFactory Factory;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions"); var actor = e.GetParameter<Entity>("Actor");
                if (actions != null && actor != null && Carried(actor) && FireWithinReach(actor, SettlementRuntime.ActiveZone) != null)
                    actions.AddAction("CookAtFire", "cook it", CookCommand, 'c', 21);
                return true;
            }
            if (e.ID == "InventoryAction")
            {
                if (e.GetStringParameter("Command") != CookCommand) return true;
                var actor = e.GetParameter<Entity>("Actor"); if (actor == null) return true;
                if (!Cook(actor, e.GetParameter<Zone>("Zone") ?? SettlementRuntime.ActiveZone)) return true;
                e.Handled = true; return false;
            }
            return true;
        }

        /// <summary>Cook the whole carried stack. Returns true when cooked.</summary>
        public bool Cook(Entity actor, Zone zone)
        {
            if (actor == null || ParentEntity == null) return Refuse(actor, "no_actor", null);
            if (!Carried(actor)) return Refuse(actor, "not_carried", "You need to be carrying it to cook it.");
            var fire = FireWithinReach(actor, zone);
            if (fire == null) return Refuse(actor, "no_fire", "There is no fire here to cook over.");
            if (Factory == null || string.IsNullOrEmpty(Into) || !Factory.Blueprints.ContainsKey(Into)) return Refuse(actor, "no_recipe", null);
            var inventory = actor.GetPart<InventoryPart>();
            int count = ParentEntity.GetPart<StackerPart>()?.StackCount ?? 1;
            var cooked = Factory.CreateEntity(Into); if (cooked == null) return Refuse(actor, "no_recipe", null);
            var stacker = cooked.GetPart<StackerPart>(); if (stacker != null) stacker.StackCount = count; else count = 1;
            string rawName = ParentEntity.GetDisplayName();
            if (!inventory.RemoveObject(ParentEntity)) return Refuse(actor, "not_carried", null);
            if (!inventory.AddObject(cooked))
            {
                inventory.AddObject(ParentEntity); // put the raw food back: nothing is lost on a refusal
                return Refuse(actor, "no_room", "You cannot carry what you would cook.");
            }
            MessageLog.Add("You cook the " + rawName + " over the " + fire.GetDisplayName() + ".");
            if (Diag.IsChannelEnabled("event")) Diag.Record("event", "Cooked", actor: actor, target: fire, payload: new { from = ParentEntity.BlueprintName, into = Into, count });
            return true;
        }

        private bool Carried(Entity actor) => actor?.GetPart<InventoryPart>()?.Objects.Contains(ParentEntity) == true;

        /// <summary>A fire owner underfoot or in an adjacent cell, or null.</summary>
        public static Entity FireWithinReach(Entity actor, Zone zone)
        {
            if (actor == null || zone == null) return null;
            var at = zone.GetEntityPosition(actor); if (at.x < 0) return null;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                var cell = zone.GetCell(at.x + dx, at.y + dy); if (cell == null) continue;
                for (int i = 0; i < cell.Objects.Count; i++) if (cell.Objects[i].GetPart<CampfirePart>() != null) return cell.Objects[i];
            }
            return null;
        }

        private bool Refuse(Entity actor, string reason, string tell)
        {
            if (tell != null) MessageLog.Add(tell);
            if (Diag.IsChannelEnabled("event")) Diag.Record("event", "CookRejected", actor: actor, target: ParentEntity, payload: new { reason, into = Into });
            return false;
        }
    }
}
