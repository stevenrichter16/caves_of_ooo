using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Organizes the C menu's live offers without changing the underlying commands.</summary>
    public static class WorldMenuLayout
    {
        public const string Process = "process mire and brine";
        public const string Brew = "brew";
        public const string PickupPlan = "pickup plan";
        public const string ManageStill = "manage still";
        public const string ManageBox = "manage box";
        public const string Carried = "use a carried item";

        internal static bool IsMenuGroup(string heading) =>
            heading is Process or Brew or PickupPlan or ManageStill or ManageBox or Carried;

        internal static bool IsCampStill(Entity target) =>
            target?.GetPart<PackableFixturePart>() is { Kind: CampKinds.Still }
            && !PackableFixturePart.IsInertKit(target);

        public static List<InventoryAction> Target(Entity target, Cell cell, Entity actor)
        {
            var rows = WorldInteractionSystem.GatherCellActions(target, cell, actor);
            ConsolidateSingleVessel(rows);
            bool still = IsCampStill(target);
            bool box = target?.GetPart<PackableFixturePart>() is { Kind: CampKinds.Box }
                && !PackableFixturePart.IsInertKit(target);
            if (!still && !box) return rows;

            var result = new List<InventoryAction>();
            if (box) result.AddRange(rows.Where(row => row.Command == "OpenContainer"));
            if (still)
            {
                AddGroup(Process, "Settle mire, bake fire clay, or distil brine.");
                AddGroup(Brew, "Choose your reagents and brew one mix or a full batch.");
                AddGroup(PickupPlan, "Choose where a buyer will collect the output.");
            }
            AddGroup(still ? ManageStill : ManageBox, "Take it up, move it, hand it over, or name this camp.");
            result.AddRange(rows.Where(row => row.Name == "PackUpCamp"));
            AddGroup(Carried, "Choose how to use something from your pack or hands.", allowSingle: false);
            result.AddRange(rows.Where(row => row.Command == "Examine"));
            var consumed = new HashSet<InventoryAction>(result);
            foreach (var row in rows)
            {
                if (consumed.Contains(row) || Section(row, still) != null) continue;
                if (box && row.Command == DestructiblePart.BreakCommand)
                {
                    row.Display = "break box";
                    row.Hint = "Strike the box. Its contents fall to the ground if it breaks.";
                }
                result.Add(row);
            }
            return result;

            void AddGroup(string heading, string hint, bool allowSingle = true)
            {
                var members = rows.Where(row => Section(row, still) == heading).ToList();
                if (members.Count == 0) return;
                result.Add(members.Count == 1 && !allowSingle ? members[0] : Group(heading, hint));
            }
        }

        internal static List<InventoryAction> Pile(Cell cell, Entity actor)
        {
            var rows = WorldInteractionSystem.BuildPileSummaryActions(cell, actor);
            ConsolidateSingleVessel(rows);
            return rows;
        }

        public static List<InventoryAction> Children(Cell cell, Entity actor, string heading, Entity target, bool pile)
        {
            if (!IsMenuGroup(heading) && heading != ToolGroups.Pour)
                return WorldInteractionSystem.BuildToolGroupActions(cell, actor, heading, target, pile);

            List<InventoryAction> rows;
            if (heading == ToolGroups.Pour)
            {
                var offered = WorldInteractionSystem.BuildToolGroupActions(cell, actor, heading, target, pile);
                rows = new List<InventoryAction>();
                foreach (var vessel in offered.Where(row => row.Via != null).GroupBy(row => row.Via))
                    AddVessel(rows, vessel.Key, vessel.ToList());
            }
            else
            {
                var offered = WorldInteractionSystem.GatherCellActions(target, cell, actor);
                ConsolidateSingleVessel(offered);
                rows = offered.Where(row => Section(row, IsCampStill(target)) == heading).ToList();
                if (heading == Process) CombineBakeDestinations(rows);
            }
            rows.Add(new InventoryAction("ToolGroupBack", "<< back", WorldInteractionSystem.ToolGroupBackPrefix + heading, '\0', 0));
            return rows;
        }

        internal static string Title(string heading) => heading == ToolGroups.Pour
            ? "Pour onto this tile" : WorldInteractionSystem.ToolGroupTitle(heading);

        private static string Section(InventoryAction row, bool still)
        {
            if (row.Via != null || WorldInteractionSystem.IsToolGroupCommand(row.Command)) return Carried;
            if (row.Name is "TakeUpFixture" or "MoveFixture" or "HandOverFixture" or "NameCamp")
                return still ? ManageStill : ManageBox;
            if (!still) return null;
            return row.Name switch
            {
                "SettleLiquid" or "SettleAll" or "BakeClay" or "BakeClayToPickupBox"
                    or "DistillBrine" or "DistillBrineKeepCrust" => Process,
                "Brew" or "BrewBatch" or "CraftToggle" => Brew,
                "PlanFieldPickup" or "ClearFieldPickup" or "SetPickupGuard" or "MoveBookedPickup" => PickupPlan,
                _ => null
            };
        }

        private static InventoryAction Group(string heading, string hint) =>
            new InventoryAction("ToolGroup", heading + " >>", WorldInteractionSystem.ToolGroupPrefix + heading, '\0', 0) { Hint = hint };

        private static void ConsolidateSingleVessel(List<InventoryAction> rows)
        {
            int first = rows.FindIndex(row => row.Group == ToolGroups.Pour);
            if (first < 0) return;
            var pours = rows.Where(row => row.Group == ToolGroups.Pour).ToList();
            var vessel = pours[0].Via;
            var part = vessel?.GetPart<LiquidVesselPart>();
            if (part == null || pours.Any(row => row.Via != vessel)) return;
            rows.RemoveAll(row => row.Group == ToolGroups.Pour);
            if (part.Volume == 1)
            {
                var only = new List<InventoryAction>();
                AddVessel(only, vessel, pours);
                rows.InsertRange(first, only);
            }
            else
                rows.Insert(first, Group(ToolGroups.Pour, "Choose which liquid to pour and how much."));
        }

        private static void AddVessel(List<InventoryAction> rows, Entity vessel, List<InventoryAction> commands)
        {
            if (vessel.GetPart<LiquidVesselPart>() is not { } liquid)
            {
                rows.AddRange(commands);
                return;
            }
            var all = commands.Find(row => row.Name == "PourLiquid");
            var one = commands.Find(row => row.Name == "PourOneLiquid");
            if (all == null || one == null)
            {
                rows.AddRange(commands);
                return;
            }
            string name = LiquidRegistry.Get(liquid.LiquidId)?.DisplayName ?? liquid.LiquidId;
            all.Hint = PourHint(all.Hint, liquid.Volume, name, 0);
            one.Hint = PourHint(one.Hint, 1, name, liquid.Volume - 1);
            all.WorldMenuAside = $"{liquid.Volume}/{liquid.Capacity}";
            if (liquid.Volume > 1)
                all.WorldMenuOptions = new[] { ($"All {liquid.Volume} measures", all), ("1 measure", one) };
            all.Display = liquid.Volume > 1
                ? $"{name} in {vessel.GetDisplayName()}" : $"pour {name} from {vessel.GetDisplayName()}";
            rows.Add(all);
        }

        private static string PourHint(string consequence, int amount, string name, int remaining)
        {
            string preview = $"Pour {amount} {name} onto this tile. "
                + (remaining == 0 ? "You keep the empty vessel." : $"{remaining} left in the vessel.");
            return string.IsNullOrWhiteSpace(consequence) ? preview : preview + " " + consequence;
        }

        private static void CombineBakeDestinations(List<InventoryAction> rows)
        {
            var linked = rows.Where(row => row.Name == "BakeClayToPickupBox" && row.WorldMenuInput != null).ToList();
            foreach (var box in linked)
            {
                var pack = rows.Find(row => row.Name == "BakeClay" && row.WorldMenuInput == box.WorldMenuInput);
                if (pack == null) continue;
                pack.WorldMenuOptions = new[] { ("Pack", pack), ("Linked camp box", box) };
                rows.Remove(box);
            }
        }
    }
}
