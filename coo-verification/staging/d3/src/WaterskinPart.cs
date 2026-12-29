using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Day to day D.3 (Docs/DAY-TO-DAY.md): water you can carry. The Beating's glare
    /// parches by day (<see cref="ParchedEffect"/>, up to three stacks) and nothing could
    /// carry water between wells. A waterskin holds <see cref="MaxCharges"/> drinks; each
    /// drink is the water tonic's rule — one stack of parch pushed back
    /// (<see cref="ParchedEffect.ReduceOneStack"/>). It fills at anything a well-drawer
    /// could drink from — a well, a cistern, a seep (<see cref="WellPart"/>) — or at clean
    /// standing water (a water pool or a water-coated cell) underfoot or beside you.
    /// Refusals change nothing and say why. Charges are per item, so skins never stack.
    /// </summary>
    public sealed class WaterskinPart : Part
    {
        public override string Name => "Waterskin";
        public int Charges = 3;
        public int MaxCharges = 3;
        public const string DrinkCommand = "DrinkWaterskin", FillCommand = "FillWaterskin";

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "ObjectCreated") { Relabel(); return true; }
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (actions != null)
                {
                    if (Charges > 0) actions.AddAction("DrinkWaterskin", "drink from it", DrinkCommand, 'd', 21);
                    if (Charges < MaxCharges) actions.AddAction("FillWaterskin", "fill it with water", FillCommand, 'f', 20);
                }
                return true;
            }
            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (command != DrinkCommand && command != FillCommand) return true;
                var actor = e.GetParameter<Entity>("Actor"); if (actor == null) return true;
                bool done = command == DrinkCommand ? Drink(actor) : Fill(actor, e.GetParameter<Zone>("Zone"));
                if (!done) return true;
                e.Handled = true; return false;
            }
            return true;
        }

        /// <summary>One drink: one stack of parch pushed back. Refused (nothing spent) when
        /// empty or when the drinker is not parched.</summary>
        public bool Drink(Entity actor)
        {
            if (actor == null) return Refuse(actor, "no_actor", null);
            if (Charges <= 0) return Refuse(actor, "empty", "The waterskin is empty.");
            if (!actor.HasEffect<ParchedEffect>()) return Refuse(actor, "not_thirsty", "You are not thirsty; the water keeps.");
            Charges--; Relabel();
            ParchedEffect.ReduceOneStack(actor);
            MessageLog.Add("You drink from the waterskin.");
            if (Diag.IsChannelEnabled("event")) Diag.Record("event", "WaterDrunk", actor: actor, target: ParentEntity, payload: new { charges = Charges, stillParched = actor.HasEffect<ParchedEffect>() });
            return true;
        }

        /// <summary>Fill to the brim at a source within reach. Refused (nothing changes) when
        /// full or when no water is underfoot or beside the actor.</summary>
        public bool Fill(Entity actor, Zone zone)
        {
            if (actor == null) return Refuse(actor, "no_actor", null);
            if (Charges >= MaxCharges) return Refuse(actor, "full", "The waterskin is already full.");
            string source = WaterWithinReach(actor, zone);
            if (source == null) return Refuse(actor, "no_water", "There is no water here to fill it from.");
            int before = Charges; Charges = MaxCharges; Relabel();
            MessageLog.Add("You fill the waterskin.");
            if (Diag.IsChannelEnabled("furniture")) Diag.Record("furniture", "WaterskinFilled", actor: actor, target: ParentEntity, payload: new { before, after = Charges, source });
            return true;
        }

        /// <summary>The kind of water source underfoot or in an adjacent cell, or null.</summary>
        public static string WaterWithinReach(Entity actor, Zone zone)
        {
            if (actor == null || zone == null) return null;
            var at = zone.GetEntityPosition(actor); if (at.x < 0) return null;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                int x = at.x + dx, y = at.y + dy; var cell = zone.GetCell(x, y); if (cell == null) continue;
                for (int i = 0; i < cell.Objects.Count; i++)
                {
                    var o = cell.Objects[i];
                    if (o.GetPart<WellPart>() != null) return "well";
                    var pool = o.GetPart<LiquidPoolPart>(); if (pool != null && pool.LiquidId == "water") return "pool";
                }
                if (zone.TileState != null && zone.TileState.HasCoating(x, y, "water")) return "coating";
            }
            return null;
        }

        private void Relabel()
        {
            var r = ParentEntity?.GetPart<RenderPart>(); if (r == null) return;
            r.DisplayName = Charges <= 0 ? "waterskin (empty)" : "waterskin (" + Charges + "/" + MaxCharges + ")";
        }

        private bool Refuse(Entity actor, string reason, string tell)
        {
            if (tell != null) MessageLog.Add(tell);
            if (Diag.IsChannelEnabled("event")) Diag.Record("event", "WaterskinRejected", actor: actor, target: ParentEntity, payload: new { reason, charges = Charges });
            return false;
        }
    }
}
