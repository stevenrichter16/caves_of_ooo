using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Organizes the C menu's live offers without changing the underlying commands.</summary>
    public static class WorldMenuLayout
    {
        public const string Process = "process mire and brine";
        public const string DistilBrine = "distil brine";
        public const string LacquerGear = "lacquer gear";
        public const string SetBowerSign = "set a Bower sign";
        public const string Brew = "brew";
        public const string PickupPlan = "pickup plan";
        public const string ArrangePickup = "arrange pickup";
        public const string PumpLiquid = "pump liquid";
        public const string ManageStill = "manage still";
        public const string ManageBox = "manage box";
        public const string ManageFitting = "manage fitting";
        public const string PorterMeal = "set aside a porter meal";
        public const string FuelFire = "fuel fire";
        public const string DryGear = "dry gear";
        public const string Carried = "use a carried item";
        const string Give = "give to companion";
        const string Retrieve = "retrieve from companion";
        const string Gear = "companion gear";

        internal static bool IsMenuGroup(string heading) =>
            heading is Process or DistilBrine or LacquerGear or SetBowerSign or Brew or PickupPlan or ArrangePickup or PumpLiquid
                or ManageStill or ManageBox or ManageFitting or FuelFire or DryGear or Carried or PorterMeal
                or Give or Retrieve or Gear;

        internal static bool IsCampStill(Entity target) =>
            target?.GetPart<PackableFixturePart>() is { Kind: CampKinds.Still }
            && !PackableFixturePart.IsInertKit(target);

        public static List<InventoryAction> Target(Entity target, Cell cell, Entity actor)
        {
            var rows = WorldInteractionSystem.GatherCellActions(target, cell, actor);
            ConsolidateSingleVessel(rows);
            var stillRecipes = TakeStillRecipes(rows, target);
            string management = ManagementHeading(target);
            bool still = management == ManageStill;
            bool box = management == ManageBox;
            if (!still && !box)
            {
                if (target?.HasPart<SettingBenchPart>() == true)
                {
                    GroupBenchRows(rows, LacquerGear);
                    GroupBenchRows(rows, SetBowerSign);
                }
                GroupRepeatedRows(rows, management, DistilBrine, countDisabled: false);
                GroupRepeatedRows(rows, management, FuelFire);
                GroupRepeatedRows(rows, management, DryGear);
                GroupRepeatedRows(rows, management, PickupPlan);
                GroupRepeatedRows(rows, management, ArrangePickup);
                GroupRepeatedRows(rows, management, PumpLiquid);
                GroupRepeatedRows(rows, management, ManageFitting);
                if (target?.HasEffect<RecruitedEffect>() == true)
                {
                    GroupRepeatedRows(rows, management, Give);
                    GroupRepeatedRows(rows, management, Retrieve);
                    // One item may have multiple legal slots. Keep its direct choices.
                    if (rows.Count(row => row.Command?.StartsWith("CompanionCompare|", StringComparison.Ordinal) == true) > 1)
                        GroupRepeatedRows(rows, management, Gear);
                }
                if (stillRecipes.Count > 0)
                {
                    int brew = rows.FindLastIndex(row => row.Name is "Brew" or "BrewBatch");
                    rows.InsertRange(brew + 1, stillRecipes);
                }
                return rows;
            }

            var result = new List<InventoryAction>();
            if (box)
            {
                result.AddRange(rows.Where(row => row.Command == "OpenContainer" || row is { Name: "Open", IsDisabled: true }));
                result.AddRange(rows.Where(IsBoxWork));
            }
            if (still)
            {
                AddGroup(Process, "Settle mire, bake fire clay, or distil brine.");
                AddGroup(Brew, "Choose your reagents and brew one mix or a full batch.");
                result.AddRange(stillRecipes);
            }
            AddGroup(PickupPlan, GroupHint(PickupPlan));
            AddGroup(ArrangePickup, GroupHint(ArrangePickup), allowSingle: false);
            if (box) AddGroup(PorterMeal, GroupHint(PorterMeal), allowSingle: false);
            AddGroup(PumpLiquid, GroupHint(PumpLiquid), allowSingle: false);
            AddGroup(FuelFire, GroupHint(FuelFire), allowSingle: false);
            AddGroup(DryGear, GroupHint(DryGear), allowSingle: false);
            AddGroup(management, GroupHint(management));
            result.AddRange(rows.Where(row => row.Name == "PackUpCamp"));
            AddGroup(Carried, "Choose how to use something from your pack or hands.", allowSingle: false);
            result.AddRange(rows.Where(row => row.Command == "Examine"));
            var consumed = new HashSet<InventoryAction>(result);
            foreach (var row in rows)
            {
                if (consumed.Contains(row) || Section(row, management) != null) continue;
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
                var members = rows.Where(row => Section(row, management) == heading).ToList();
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
            {
                var choices = WorldInteractionSystem.BuildToolGroupActions(cell, actor, heading, target, pile);
                if (heading == ToolGroups.Cook)
                    DescribeCookingChoices(cell, choices);
                if (heading == ToolGroups.Condense)
                    choices = choices.OrderBy(row => string.IsNullOrEmpty(StorageLabels.MarkText(row.WorldMenuInput))).ToList();
                NameItemChoices(choices);
                return choices;
            }

            List<InventoryAction> rows;
            if (heading == ToolGroups.Pour)
            {
                var offered = WorldInteractionSystem.BuildToolGroupActions(cell, actor, heading, target, pile);
                rows = new List<InventoryAction>();
                // The raw action text includes the amount. Sorting by that text
                // swaps shortcuts after a partial pour from just one vessel.
                var vessels = offered.Where(row => row.Via != null).GroupBy(row => row.Via)
                    .OrderBy(group => WaterVesselService.CarrierName(group.Key), StringComparer.OrdinalIgnoreCase)
                    .ThenBy(group => group.Key.ID, StringComparer.Ordinal);
                foreach (var vessel in vessels)
                    AddVessel(rows, vessel.Key, vessel.ToList(), grouped: true);
            }
            else
            {
                var offered = WorldInteractionSystem.GatherGroupedCellActions(target, cell, actor);
                ConsolidateSingleVessel(offered);
                string management = ManagementHeading(target);
                rows = heading is LacquerGear or SetBowerSign
                    ? BenchGroupMembers(offered, heading)
                    : offered.Where(row => Section(row, management) == heading
                        && (heading != Carried || !IsCampStill(target) || !IsReadyStillRecipe(row))).ToList();
            }
            if (heading == Process) CombineBakeDestinations(rows);
            else if (heading is Give or Retrieve or Gear)
            {
                if (cell == null || !cell.Occupants.Contains(target)) rows.Clear();
                else NameCompanionChoices(rows, heading, heading == Give ? actor : target);
            }
            else NameItemChoices(rows);
            rows.Add(new InventoryAction("ToolGroupBack", "<< back", WorldInteractionSystem.ToolGroupBackPrefix + heading, '\0', 0));
            return rows;
        }

        private static IReadOnlyList<InventoryAction> TakeStillRecipes(List<InventoryAction> rows, Entity target)
        {
            if (target?.HasPart<AlchemyStillPart>() != true) return Array.Empty<InventoryAction>();
            // Keep the original carried source and quoted station. Another
            // still can share this tile without supplying this target's row.
            var bound = rows.Where(row => IsReadyStillRecipe(row) && row.VisibleWorldTarget == target).ToList();
            rows.RemoveAll(IsReadyStillRecipe);
            return bound;
        }

        private static bool IsReadyStillRecipe(InventoryAction row)
            => !row.IsDisabled && row.Via != null && row.VisibleWorldTarget != null
                && MaterialProcessInputPart.IsCommand(row.Command)
                && MaterialProcessRegistry.Get(row.RecipeId)?.WorkKind == AlchemyStillPart.WorkKind;

        private static void DescribeCookingChoices(Cell cell, List<InventoryAction> rows)
        {
            var foods = rows.Where(row => row.Group == ToolGroups.Cook && row.Via != null);
            bool mixed = foods.Any(StoredCooking.UsesBox);
            bool severalFires = foods.Where(row => !StoredCooking.UsesBox(row))
                .Select(row => row.Command).Distinct().Skip(1).Any();
            foreach (var row in foods)
            {
                if (StoredCooking.UsesBox(row))
                {
                    int available = WorldInteractionSystem.CookCount(row.WorldMenuInput);
                    row.WorldMenuAside = available == 1 ? "x1" : $"1 of {available}";
                    continue;
                }
                row.WorldMenuItemAside = $"x{WorldInteractionSystem.CookCount(row.Via)}";
                if (mixed)
                {
                    row.WorldMenuItemAside += " · pack";
                    int count = WorldInteractionSystem.CookCount(row.Via);
                    var recipe = row.Via.GetPart<CookablePart>();
                    string result = MaterialProcessActions.Label(MaterialReactionResolver.Factory, recipe?.Into);
                    row.Hint = $"Cook {count} from your pack. Keep {count} {result} in your pack. One turn.";
                }
                if (!severalFires) continue;
                // Burning scenery targets a cell. Match only the already
                // offered command rather than guessing from the top object.
                var fire = row.VisibleWorldTarget ?? cell.Occupants.FirstOrDefault(owner =>
                    owner.HasEffect<BurningEffect>() && CookingService.CookAt(cell.ParentZone, owner) == row.Command);
                if (fire != null) row.WorldMenuItemAside += " · " + fire.GetDisplayName();
            }
        }

        // Keep command, quantity, gear slot and paid dispatch on the original
        // rows. In a transfer list the heading already says who gets the stack.
        private static void NameCompanionChoices(List<InventoryAction> rows, string heading, Entity owner)
        {
            if (heading != Gear)
                foreach (var row in rows)
                {
                    string[] fields = row.Command.Split('|');
                    if (fields.Length != 3 || WorldResourceActions.ExactCarried(owner, fields[1]) is not Entity item) continue;
                    if (string.IsNullOrEmpty(row.Hint)) row.Hint = row.Display;
                    row.Display = StorageLabels.WithMark(item, item.GetDisplayName());
                }
            foreach (var ties in rows.GroupBy(row => row.Display).Where(group => group.Skip(1).Any()))
            {
                int number = 0;
                foreach (var row in ties.OrderBy(r => r.Command, StringComparer.Ordinal))
                    row.WorldMenuAside = $"#{++number}";
            }
        }

        private static void NameItemChoices(List<InventoryAction> rows)
        {
            var items = new List<(InventoryAction row, Entity item)>();
            foreach (var row in rows)
            {
                var item = row.WorldMenuInput ?? row.IgnitionSource ?? row.Via;
                if (item == null || row.Shared || !string.IsNullOrEmpty(row.WorldMenuChoice)) continue;
                if (string.IsNullOrWhiteSpace(row.Hint)) row.Hint = row.Display;
                string name = InventoryPart.GetUnitDisplayName(item);
                row.Display = row.Group is ToolGroups.Condense or ToolGroups.Cook or ToolGroups.Fill or ToolGroups.Extinguish
                    or ToolGroups.ShareMeal ? StorageLabels.WithMark(item, name) : name;
                if (row.Group == ToolGroups.ShareMeal && row.VisibleWorldTarget != null)
                    row.Display += " · " + row.VisibleWorldTarget.GetDisplayName();
                if (StoredCooking.UsesBox(row))
                    row.Display += " · " + row.WorldMenuItemAside;
                else if (row.Group != ToolGroups.Ignite)
                    row.WorldMenuAside = row.WorldMenuItemAside ?? row.WorldMenuAside;
                if (row.Group == ToolGroups.Fill)
                    row.WorldMenuAside ??= item.GetPart<WaterskinPart>()?.ToolMenuState()
                        ?? item.GetPart<LiquidVesselPart>()?.ToolMenuState();
                items.Add((row, item));
            }

            // Names have room for the recipient and fill. Keep the narrow
            // aside for the cost and whether the choice will leave them wet.
            var fires = items.Where(choice => choice.row.Group == ToolGroups.Extinguish).ToList();
            if (fires.Count > 1)
            {
                // Repeating an identical name adds no information. The
                // usual tie numbering below still binds each distinct body.
                bool several = fires.Select(choice => choice.row.VisibleWorldTarget?.GetDisplayName())
                    .Distinct().Skip(1).Any();
                foreach (var group in fires.GroupBy(choice => choice.row.Display))
                {
                    bool compare = group.Select(choice => choice.item).Distinct().Skip(1).Any();
                    foreach (var (row, item) in group)
                    {
                        if (compare && item.Parts.OfType<IToolMenuState>().FirstOrDefault()?.ToolMenuState() is string fill)
                            row.Display += " (" + fill + ")";
                        if (several && row.VisibleWorldTarget != null)
                            row.Display += " - " + row.VisibleWorldTarget.GetDisplayName();
                    }
                }
            }

            // Similar vessels, loaded traps and other same-named choices can
            // still show their state next to the item name.
            foreach (var group in items.GroupBy(choice => choice.row.Display).Where(group => group.Skip(1).Any()))
            {
                foreach (var (row, item) in group)
                    row.WorldMenuAside ??= row.WorldMenuItemAside ?? item.Parts.OfType<IToolMenuState>()
                        .Select(state => state.ToolMenuState()).FirstOrDefault(state => !string.IsNullOrEmpty(state));
                foreach (var ties in group.GroupBy(choice => choice.row.WorldMenuAside).Where(ties => ties.Skip(1).Any()))
                {
                    int index = 0;
                    foreach (var (row, _) in ties)
                        row.WorldMenuAside = $"{row.WorldMenuAside} #{++index}".TrimStart();
                }
            }
        }

        internal static string Title(string heading) => heading == ToolGroups.Pour
            ? "Pour onto this tile" : WorldInteractionSystem.ToolGroupTitle(heading);

        private static string ManagementHeading(Entity target)
        {
            if (IsCampStill(target)) return ManageStill;
            if (target?.GetPart<PackableFixturePart>() is { Kind: CampKinds.Box }
                && !PackableFixturePart.IsInertKit(target)) return ManageBox;
            return ManageFitting;
        }

        private static bool IsBoxWork(InventoryAction row) => StoredCooking.UsesBox(row)
            || row.Command == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Cook
            || StoredWaterTransfer.IsCommand(row.Command)
            || row.Command == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Fill;

        private static string Section(InventoryAction row, string management)
        {
            if (management == ManageBox && IsBoxWork(row)) return null;
            if (row.Via != null || WorldInteractionSystem.IsToolGroupCommand(row.Command)) return Carried;
            if (row.Command?.StartsWith("Companion", StringComparison.Ordinal) == true)
            {
                if (row.Command.StartsWith("CompanionGive|", StringComparison.Ordinal)) return Give;
                if (row.Command.StartsWith("CompanionTake|", StringComparison.Ordinal)) return Retrieve;
                if (row.Command.StartsWith("CompanionCompare|", StringComparison.Ordinal)
                    || row.Command.StartsWith("CompanionEquip|", StringComparison.Ordinal)
                    || row.Command.StartsWith("CompanionUnequip|", StringComparison.Ordinal)) return Gear;
            }
            if (row.Name is "TakeUpFixture" or "MoveFixture" or "HandOverFixture" or "NameCamp")
                return management;
            if (row.Name is "PlanFieldPickup" or "ClearFieldPickup" or "SetPickupGuard" or "MoveBookedPickup") return PickupPlan;
            if (row.Name is "Book merchant pickup" or "Schedule merchant pickup" or "Hand off merchant delivery") return ArrangePickup;
            if (row.Command?.StartsWith("PumpLiquid|", StringComparison.Ordinal) == true) return PumpLiquid;
            if (row.Name == "Set aside porter meal") return PorterMeal;
            if (row.Name == "DryGear") return DryGear;
            if (row.Name is "FeedCookingFire" or "FeedCookingFireFull" or "StokeCookingFire" or "FeedReagentFuel"
                || StoredTimberFeed.IsCommand(row.Command) || LiquidHearthFuel.IsCommand(row.Command)) return FuelFire;
            if (row.Name is "DistillBrine" or "DistillBrineKeepCrust")
                return management == ManageStill ? Process : DistilBrine;
            if (management != ManageStill) return null;
            return row.Name switch
            {
                "SettleLiquid" or "SettleAll" or "BakeClay" or "BakeClayToPickupBox" => Process,
                "Brew" or "BrewBatch" or "CraftToggle" => Brew,
                _ => null
            };
        }

        private static void GroupRepeatedRows(List<InventoryAction> rows, string management, string heading, bool countDisabled = true)
        {
            bool InSection(InventoryAction row) => Section(row, management) == heading;
            int first = rows.FindIndex(InSection);
            if (first < 0) return;
            int count = rows.Count(row => InSection(row) && (countDisabled || !row.IsDisabled));
            if (count < 2) return;
            // A private bed can name the camp, but like a wall it cannot be handed over.
            string hint = GroupHint(heading);
            if (heading == ManageFitting && !rows.Any(row => InSection(row) && row.Name == "HandOverFixture"))
                hint = rows.Any(row => InSection(row) && row.Name == "NameCamp")
                    ? "Take it up, move it, or name this camp." : "Take it up or move it.";
            rows.RemoveAll(InSection);
            var group = Group(heading, hint);
            if (heading is Give or Retrieve or Gear) group.Display = $"{heading} ({count}) >>";
            rows.Insert(first, group);
        }

        private static List<InventoryAction> BenchGroupMembers(List<InventoryAction> rows, string heading)
        {
            var members = rows.FindAll(row => row.Name == "SetPiece" && row.Group == heading);
            if (members.Count(row => !row.IsDisabled) == 1)
                members.RemoveAll(row => !row.IsDisabled);
            return members;
        }

        private static void GroupBenchRows(List<InventoryAction> rows, string heading)
        {
            var members = BenchGroupMembers(rows, heading);
            if (members.Count < 2) return;
            int first = rows.IndexOf(members[0]);
            var grouped = new HashSet<InventoryAction>(members);
            rows.RemoveAll(grouped.Contains);
            var group = Group(heading, GroupHint(heading));
            group.Key = members[0].Key;
            rows.Insert(first, group);
        }

        private static string GroupHint(string heading) => heading switch
        {
            Give => "Choose a whole stack from your pack.",
            Retrieve => "Choose a whole stack to take back.",
            Gear => "Compare equipment or change what your companion wears.",
            FuelFire => "Choose which fuel to add and how much.",
            DistilBrine => "Choose the flasks and whether to keep the brine crust.",
            LacquerGear => "Each tier uses one pitchpod resin and adds one armor while worn.",
            SetBowerSign => "Use one glow-quartz to mark a piece. It gives +5 Bower regard while worn.",
            DryGear => "Choose a wet item to dry beside the fire.",
            PorterMeal => "Choose one serving from the box for a porter.",
            PickupPlan => "Choose where a buyer will collect the output.",
            ArrangePickup => "See the available deliveries and pickup terms.",
            PumpLiquid => "Choose where the liquid will go.",
            _ => "Take it up, move it, hand it over, or name this camp."
        };

        private static InventoryAction Group(string heading, string hint) =>
            new InventoryAction("ToolGroup", heading + " >>", WorldInteractionSystem.ToolGroupPrefix + heading, '\0', 0) { Hint = hint };

        private static void ConsolidateSingleVessel(List<InventoryAction> rows)
        {
            int first = rows.FindIndex(row => row.Group == ToolGroups.Pour);
            if (first < 0) return;
            var pours = rows.Where(row => row.Group == ToolGroups.Pour).ToList();
            var vessel = pours[0].Via;
            if (!LiquidVesselService.PourSource.Read(vessel, out var part) || pours.Any(row => row.Via != vessel)) return;
            rows.RemoveAll(row => row.Group == ToolGroups.Pour);
            if (part.Volume == 1)
            {
                var only = new List<InventoryAction>();
                AddVessel(only, vessel, pours);
                if (only.Count == 1) only[0].Key = 'p';
                rows.InsertRange(first, only);
            }
            else
                rows.Insert(first, WorldInteractionSystem.PourGroupRow(0));
        }

        private static void AddVessel(List<InventoryAction> rows, Entity vessel, List<InventoryAction> commands, bool grouped = false)
        {
            if (!LiquidVesselService.PourSource.Read(vessel, out var liquid))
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
            all.WorldMenuAside = grouped ? $"{name} · {liquid.Volume}/{liquid.Capacity}" : $"{liquid.Volume}/{liquid.Capacity}";
            if (liquid.Volume > 1)
                all.WorldMenuOptions = new[] { ($"All {liquid.Volume} measures", all), ("1 measure", one) };
            all.Display = liquid.Volume > 1
                ? $"{name} in {vessel.GetDisplayName()}" : $"pour {name} from {vessel.GetDisplayName()}";
            rows.Add(all);
        }

        private static string PourHint(string consequence, int amount, string name, int remaining)
        {
            string preview = $"Pour {LiquidVesselService.Measures(amount)} of {name} onto this tile. "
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
