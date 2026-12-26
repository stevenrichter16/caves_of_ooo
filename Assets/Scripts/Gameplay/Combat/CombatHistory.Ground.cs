using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public static partial class CombatHistory
    {
        internal static string Place(Cell cell) => "(" + cell.X + ", " + cell.Y + ")";

        internal static void GroundInput(Cell cell, string layer)
        {
            if (Active && cell?.IsVisible == true && !string.IsNullOrEmpty(layer))
                (pending.Ground ??= new HashSet<(Cell, string)>()).Add((cell, layer));
        }

        private static bool Linked(Cell cell, string layer)
            => Active && pending.Ground?.Contains((cell, layer)) == true;

        internal static void Spread(Zone zone, int x, int y, int toX, int toY, string layer)
        {
            var from = zone.GetCell(x, y);
            var to = zone.GetCell(toX, toY);
            if (!Linked(from, layer) || to?.IsVisible != true) return;
            GroundInput(to, layer);
            Add(CombatChange.Ground, (layer == "charge" ? "Charge" : "Fire") + " spread from " + Place(from), Place(to));
        }

        // Resolving an ability also sweeps unrelated cells in the zone.
        // Only follow a witnessed input or a witnessed step of its propagation.
        internal static ReactionScope Reaction(Cell cell, TileReactionSystem.TileReaction rule, out string impact)
        {
            impact = null;
            if (!Active) return default;
            if (cell?.IsVisible != true || !(Linked(cell, rule.InputEnergy) ||
                Linked(cell, rule.InputCoating) || Linked(cell, rule.InputResidue)))
                return new ReactionScope(pending);
            GroundInput(cell, rule.OutputCoating);
            GroundInput(cell, rule.OutputResidue);
            string output = First(rule.OutputCoating, rule.OutputResidue, rule.OutputCloud);
            string input = First(rule.InputCoating, rule.InputResidue, "");
            string energy = rule.InputEnergy ?? "";
            string text = input.Length > 0 && energy.Length > 0 ? input + " + " + energy : input + energy;
            if (!string.IsNullOrEmpty(output)) text += " > " + output;
            if (text.Length > 0)
            {
                impact = Capital(text.Replace('_', ' '));
                Add(CombatChange.Ground, impact, Place(cell));
            }
            return default;
        }

        static string First(string a, string b, string c) =>
            !string.IsNullOrEmpty(a) ? a : !string.IsNullOrEmpty(b) ? b : c ?? "";

        internal readonly struct ReactionScope : IDisposable
        {
            readonly ActionRecord owner;
            internal ReactionScope(ActionRecord current) { owner = current; pending = null; }
            public void Dispose() { if (owner != null && owner.Session == Generation) pending = owner; }
        }
    }
}
