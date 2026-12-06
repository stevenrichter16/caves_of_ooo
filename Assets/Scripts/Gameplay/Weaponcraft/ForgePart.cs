using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Furniture part marking a tinker's forge - the weaponcraft station.
    /// Per M3-L3 (Docs/CRAFTING-ALCHEMY-SYSTEM.md), forging, re-forging and
    /// quenching all happen where the metal is worked: the forge/temper
    /// commands gate on this adjacency the same way brewing gates on
    /// <see cref="AlchemyStillPart"/>. Same furniture shape as
    /// ChairPart/BedPart: a marker part on a PhysicalObject blueprint.
    ///
    /// The forge is also the crafting VERB surface: it declares Forge /
    /// Re-forge / Quench rows on the look-mode world-action menu and, on
    /// selection, resolves the player's set-aside items
    /// (<see cref="CraftingMarkPart"/>) into command executions. Selection-
    /// count problems reject legibly here; everything else (gating,
    /// atomicity, stat math) lives in the commands and services.
    /// </summary>
    public class ForgePart : Part, IStationCapability, IStationReadinessGuard, IDescribeState, IDescribeUse, IDescribeUseRows, IInventoryActionReceiptOwner
    {
        public override string Name => "Forge";
        private const string FireFlaskCommand = "ForgeTonicFlask|";
        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(FireFlaskCommand, System.StringComparison.Ordinal) == true;

        private static string FlaskCommandAt(Cell cell) => FireFlaskCommand + cell.X + "," + cell.Y + "|";

        private void AddFlaskAction(InventoryActionList actions, Entity actor)
        {
            var zone = actor.SpatialZone;
            var cell = zone?.GetEntityCell(ParentEntity);
            if (!ForgeWorkReceipt.Near(actor, ParentEntity, zone) || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)) return;
            var clay = PreparationRecipeService.FindTonicFlaskClay(actor);
            var recipe = PreparationRecipeService.TonicFlask;
            if (clay == null || !StationAccess.Allowed(actor, ParentEntity, zone, ForgeWorkReceipt.Kind, "PrepareRecipe|" + recipe.Id, out _, out _)) return;
            var row = actions.AddActionWithHint("FireTonicFlask", recipe.Text, FlaskCommandAt(cell) + PreparationActions.Escaped(clay),
                "Makes one empty tonic flask for a brew.", 'f', 30, time: ActionTime.OneAction);
            row.AtVisibleEntity(zone, ParentEntity);
            row.WorldMenuInput = clay;
        }

        private bool FireTonicFlask(GameEvent e, string command)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = PreparationActions.ZoneFor(e, actor);
            var cell = zone?.GetEntityCell(ParentEntity);
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (tx == null || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)) return false;
            string prefix = FlaskCommandAt(cell);
            if (!command.StartsWith(prefix, System.StringComparison.Ordinal)) return false;
            var clay = WorldResourceActions.ExactCarried(actor, command.Substring(prefix.Length));
            if (!PreparationRecipeService.IsTonicFlaskClay(actor, clay)) return false;
            tx.BeforeCommit(() => WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell));
            return PreparationRecipeService.TryPrepare(actor, clay.GetPart<PreparationRecipePart>(), PreparationRecipeService.TonicFlask.Id,
                zone, tx, ParentEntity);
        }

        // ── station capability (Docs/MACHINE-STATIONS.md): found by capability, not by this concrete type ──
        static readonly string[] StationKinds = { "forge", "cold-work" };
        public System.Collections.Generic.IReadOnlyList<string> Kinds => StationKinds;
        public int Reach => 1;
        public ReadinessMode Readiness => ReadinessMode.Strict;
        /// <summary>The field work rig is only a working station while its exact payload holds (moved here from ForgeWorkReceipt.Ready).</summary>
        public bool TryBlock(Entity station, Zone zone, out string code)
        {
            code = null;
            if (FieldWorkRigRules.IsRig(station) && !FieldWorkRigRules.Payload(station)) { code = "rig-payload"; return true; }
            return false;
        }

        /// <summary>
        /// EntityFactory for weapon/component creation. Wired at bootstrap
        /// (mirrors CorpsePart.Factory); when unwired the forge rows degrade
        /// to a message instead of crashing mid-event.
        /// </summary>
        public static EntityFactory Factory;

        /// <summary>Stable readiness code to the one sentence a player reads on the disabled "work at the rig" row. Unknown codes fall back to a generic sentence.</summary>
        public static string RigUnavailableReason(string code)
        {
            switch (code)
            {
                case StationReadiness.Faulted: return "The rig is not sound. Repair it before working at it.";
                case StationReadiness.Hauled: return "The rig cannot be worked while it is being dragged.";
                case StationReadiness.Harvested: return "The rig has been taken apart.";
                case StationReadiness.Destroyed: return "The rig is wrecked.";
                default: return "The rig cannot be worked right now.";
            }
        }

        void AddRigUnavailableRow(InventoryActionList actions, Entity actor)
        {
            var zone = actor?.SpatialZone;
            if (actions == null || actor == null || zone == null || SpatialQuery.Distance(zone, actor, ParentEntity) > 1) return;
            if (StationReadiness.Evaluate(ParentEntity, zone, "forge", out string code)) return; // ready: nothing to explain
            // Low priority on purpose: the menu opens on its first row, which should be something usable (repair, haul), not the explanation.
            actions.AddDisabled("RigUnavailable", "work at the rig", code ?? "unavailable", RigUnavailableReason(code), '\0', 5);
        }

        // Only the field rig has a changing workshop state to report.
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 90;
        public string DescribeState(DescribeContext context)
        {
            if (!FieldWorkRigRules.IsRig(ParentEntity)) return null;
            if (StationReadiness.Evaluate(ParentEntity, context.Zone, "forge", out string code)) return "The rig is ready to use.";
            if (code == StationReadiness.Faulted) return null; // The repair warning already gives the diagnosis and materials.
            return code == StationReadiness.Hauled ? "Release the rig before working." : RigUnavailableReason(code);
        }

        /// <summary>How to use a forge, bench or field rig. The fixed workshop preview uses the menu's own pick and craft rows.</summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            if (FieldWorkRigRules.IsRig(ParentEntity))
            {
                if (FieldWorkRigRules.Payload(ParentEntity)) DescribeFieldRig(context, guide);
                return;
            }
            if (IsPacked())
            {
                guide.How.Add("Set the bench down before using it to forge, re-forge or temper weapons.");
                return;
            }
            guide.How.Add("Stand beside it and press C toward it. Pick supplies from your pack, then choose Craft.");
            guide.Choices.Add("Forge a weapon with a blade, a haft and a binding.");
            guide.Choices.Add("Re-forge a weapon made from parts with one replacement part.");
            guide.Choices.Add("Temper a melee weapon with one quench brew that has an effect.");
            guide.Limits.Add("Re-forging returns the old part and removes any temper.");
            guide.Limits.Add("Tempering uses up the brew and lowers weapon durability. Brew effects can trigger on hit.");
            guide.WhyNot = "you are not beside it";
            guide.Notes.Add("Pick a quench brew with the parts to temper the new weapon while you forge it.");
            guide.Notes.Add($"Each weapon can hold up to {WeaponTemperingService.MaxTempers} tempers.");
            guide.Notes.Add("You can assemble one weapon from parts in your pack anywhere. For batches, open Crafting → Forge beside the station.");
            if (ParentEntity.HasPart<PackableFixturePart>()) guide.Notes.Add("The bench works without a fire.");
            if (AddColdWorkRecipes(guide))
                guide.Choices.Add("To make tools or reclaim materials, choose an action on the item in your pack.");
        }

        void DescribeFieldRig(DescribeContext context, UseGuide guide)
        {
            StationReadiness.Evaluate(ParentEntity, context.Zone, "forge", out string code);
            string start = code switch
            {
                StationReadiness.Faulted => "After repair, press",
                StationReadiness.Hauled => "Once released, press",
                _ => "Press"
            };
            guide.How.Add(start + " C beside the rig to forge, re-forge or temper weapons. To make tools or recover parts, select the item in your pack.");
            int timber = ParentEntity.GetPart<HarvestablePart>().YieldMin;
            guide.Limits.Add($"Dismantling yields {timber} salvaged timber and permanently removes the rig. Repair clay stays spent.");
            guide.Notes.Add("Use Crafting → Forge for batches beside the rig. You can assemble a single weapon from carried parts anywhere.");
            AddColdWorkRecipes(guide);
        }

        static bool AddColdWorkRecipes(UseGuide guide)
        {
            var recipes = MaterialProcessRegistry.ForWorkKind("ForgeCold");
            string Label(string blueprint) => MaterialProcessActions.Label(Factory, blueprint);
            foreach (var recipe in recipes)
            {
                var inputs = recipe.AdditionalInputBlueprints
                    .Select((blueprint, index) => $"{recipe.AdditionalInputCounts[index]} {Label(blueprint)}")
                    .Prepend($"{recipe.InputCount} {Label(recipe.SourceBlueprint)}");
                string loss = string.IsNullOrEmpty(recipe.LossText) ? "" : " · " + recipe.LossText;
                guide.Notes.Add($"{recipe.ActionText} · {string.Join(" + ", inputs)} → {MaterialProcessActions.Outputs(Factory, recipe)}{loss}");
            }
            return recipes.Count > 0;
        }

        bool IsPacked() => ParentEntity?.GetPart<PhysicsPart>()?.InInventory != null || PackableFixturePart.IsInertKit(ParentEntity);

        /// <summary>The Craft row is always in the menu but only works with a valid pick (the same three cases <see cref="HandleCraftKit"/> tells apart), so describing states it that way and says what is missing.</summary>
        public void AddUseRows(Entity actor, Zone zone, InventoryActionList rows)
        {
            if (rows == null || actor == null || FieldWorkRigRules.IsRig(ParentEntity) || IsPacked()) return;
            var marked = CraftingMarkPart.CollectMarked(actor); bool blade = false, haft = false, binding = false;
            foreach (var component in marked.Components) { string slot = component?.GetPart<WeaponComponentPart>()?.Slot; blade |= slot == "Blade"; haft |= slot == "Haft"; binding |= slot == "Binding"; }
            if (blade && haft && binding) rows.AddAction("Craft", marked.Coatings.Count == 1 ? "Craft: forge a weapon and temper it" : "Craft: forge a weapon", "CraftKit");
            else if (marked.Weapons.Count == 1 && marked.Components.Count == 1) rows.AddAction("Craft", "Craft: re-forge the picked weapon", "CraftKit");
            else if (marked.Weapons.Count == 1 && marked.Coatings.Count == 1) rows.AddAction("Craft", "Craft: temper the picked weapon", "CraftKit");
            else rows.AddDisabled("Craft", "Craft", "nothing-picked", "Pick a complete set of supplies first.");
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                if (FieldWorkRigRules.IsRig(ParentEntity) && !ForgeWorkReceipt.Near(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Entity>("Actor")?.SpatialZone))
                {
                    // A rig that is not ready lists no craft rows. Someone standing beside it is told why instead of seeing nothing (spec S3/S4).
                    AddRigUnavailableRow(e.GetParameter<InventoryActionList>("Actions"), e.GetParameter<Entity>("Actor"));
                    return true;
                }
                // A bench that is carried, dropped or taken up is a kit, not a station: its fire-and-anvil rows belong to the set-down bench.
                if (ParentEntity.GetPart<PhysicsPart>()?.InInventory != null || PackableFixturePart.IsInertKit(ParentEntity)) return true;
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (actions != null)
                {
                    var actor = e.GetParameter<Entity>("Actor");
                    if (actor != null)
                    {
                        AddFlaskAction(actions, actor);
                        // Sectioned picker (forge redesign, user spec): one
                        // section per part kind, each listing the carried
                        // items with pick-marks, and ONE Craft button at the
                        // bottom. Headers are inert (CraftNoop).
                        AddSection(actions, actor, "Heads / blades", 200,
                            item => item.GetPart<WeaponComponentPart>()?.Slot == "Blade");
                        AddSection(actions, actor, "Hafts", 170,
                            item => item.GetPart<WeaponComponentPart>()?.Slot == "Haft");
                        AddSection(actions, actor, "Bindings", 140,
                            item => item.GetPart<WeaponComponentPart>()?.Slot == "Binding");
                        // Any effect-carrying brew is a quench medium
                        // (user-directed change, 2026-07-19: coatings,
                        // tonics, and throwable flasks all quench).
                        // Effect-less brews stay hidden — TryTemper would
                        // reject them as carrying nothing.
                        AddSection(actions, actor, "Quenches (brews with effects)", 110,
                            item =>
                            {
                                var brewItem = item.GetPart<BrewItemPart>();
                                return brewItem != null && brewItem.GetEffects().Count > 0;
                            });
                        AddSection(actions, actor, "Weapon (re-forge / temper)", 80,
                            item => item.HasPart<MeleeWeaponPart>()
                                && !item.HasPart<WeaponComponentPart>());

                        actions.AddAction("Craft", ">> Craft <<", "CraftKit", 'c', 1);
                    }
                    else
                    {
                        // Actor-less gather (non-menu callers): the flat verb
                        // rows remain the stable programmatic surface.
                        actions.AddAction("Forge", "forge the kit (blade+haft+binding)", "ForgeWeapon", 'f', 20);
                        actions.AddAction("ForgeBatch", "forge a full batch", "ForgeWeaponBatch", 'F', 19);
                        actions.AddAction("Reforge", "re-forge weapon with component", "ReforgeWeapon", 'r', 18);
                        actions.AddAction("Quench", "quench one weapon in coating", "QuenchWeapon", 'q', 17);
                    }
                }
                return true;
            }

            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (OwnsInventoryReceipt(command))
                {
                    if (!FireTonicFlask(e, command)) return true;
                    e.Handled = true;
                    return false;
                }
                if (command != "ForgeWeapon" && command != "ForgeWeaponBatch"
                    && command != "ReforgeWeapon" && command != "QuenchWeapon"
                    && command != "CraftKit")
                {
                    return true;
                }

                var actor = e.GetParameter<Entity>("Actor");
                if (actor == null)
                    return true;

                var zone = e.GetParameter<Zone>("Zone");
                if (FieldWorkRigRules.IsRig(ParentEntity))
                {
                    if (!FieldWorkRigRules.Workshop(actor, ParentEntity, zone, command, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
                    e.Handled = true; return false;
                }
                e.Handled = true;

                switch (command)
                {
                    case "CraftKit":
                        HandleCraftKit(actor, zone);
                        break;
                    case "ForgeWeapon":
                        HandleForge(actor, zone, batch: false);
                        break;
                    case "ForgeWeaponBatch":
                        HandleForge(actor, zone, batch: true);
                        break;
                    case "ReforgeWeapon":
                        HandleReforge(actor, zone);
                        break;
                    case "QuenchWeapon":
                        HandleQuench(actor, zone);
                        break;
                }

                return false;
            }

            return true;
        }

        /// <summary>
        /// One menu section: an inert header row, then a toggle row per
        /// carried item matching <paramref name="eligible"/> (or a dim
        /// "(none carried)" row so the section still teaches the concept).
        /// </summary>
        private static void AddSection(InventoryActionList actions, Entity actor,
            string title, int basePriority, System.Predicate<Entity> eligible)
        {
            actions.AddAction("Section", "== " + title + " ==", "CraftNoop", '\0', basePriority);

            int before = actions.Actions.Count;
            CraftingMarkPart.AddToggleRows(actions, actor, eligible, basePriority - 1);
            if (actions.Actions.Count == before)
                actions.AddAction("SectionEmpty", "    (none carried)", "CraftNoop", '\0', basePriority - 1);
        }

        /// <summary>
        /// The one-button Craft dispatch (forge redesign): a full kit forges
        /// (and quenches the fresh weapon when a quench is picked); a picked
        /// weapon plus ONE component re-forges; a picked weapon plus a
        /// quench tempers it. Anything else explains what Craft needs.
        /// </summary>
        private static void HandleCraftKit(Entity actor, Zone zone)
        {
            if (Factory == null)
            {
                MessageLog.Add("The forge is cold. (Forging is not wired to a factory.)");
                return;
            }

            var marked = CraftingMarkPart.CollectMarked(actor);

            Entity blade = null, haft = null, binding = null;
            for (int i = 0; i < marked.Components.Count; i++)
            {
                var part = marked.Components[i].GetPart<WeaponComponentPart>();
                if (part == null) continue;
                if (part.Slot == "Blade") blade = marked.Components[i];
                else if (part.Slot == "Haft") haft = marked.Components[i];
                else if (part.Slot == "Binding") binding = marked.Components[i];
            }

            if (blade != null && haft != null && binding != null)
            {
                var forgeCommand = new ForgeWeaponCommand(blade, haft, binding, Factory);
                var result = InventorySystem.ExecuteCommand(forgeCommand, actor, zone);
                if (!result.Success)
                {
                    if (!string.IsNullOrEmpty(result.ErrorMessage))
                        MessageLog.Add(result.ErrorMessage);
                    return;
                }

                if (marked.Coatings.Count == 1 && forgeCommand.ForgedWeapons.Count > 0)
                {
                    var quenchResult = InventorySystem.ExecuteCommand(
                        new TemperWeaponCommand(forgeCommand.ForgedWeapons[0], marked.Coatings[0]),
                        actor, zone);
                    if (!quenchResult.Success && !string.IsNullOrEmpty(quenchResult.ErrorMessage))
                        MessageLog.Add(quenchResult.ErrorMessage);
                }
                return;
            }

            if (marked.Weapons.Count == 1 && marked.Components.Count == 1)
            {
                HandleReforge(actor, zone);
                return;
            }

            if (marked.Weapons.Count == 1 && marked.Coatings.Count == 1)
            {
                HandleQuench(actor, zone);
                return;
            }

            MessageLog.Add("Craft needs a blade, a haft, and a binding picked (add a quench to "
                + "temper the fresh weapon) - or pick a weapon plus one part to re-forge, "
                + "or a weapon plus a quench to temper it.");
        }

        private static void HandleForge(Entity actor, Zone zone, bool batch)
        {
            if (Factory == null)
            {
                MessageLog.Add("The forge is cold. (Forging is not wired to a factory.)");
                return;
            }

            var marked = CraftingMarkPart.CollectMarked(actor);
            if (!TrySelectComponents(marked, out Entity blade, out Entity haft, out Entity binding))
                return;

            int count = 1;
            if (batch)
            {
                count = WeaponForgingService.GetMaxBatchCount(blade, haft, binding);
                if (count < 1)
                    count = 1;
            }

            var result = InventorySystem.ExecuteCommand(
                new ForgeWeaponCommand(blade, haft, binding, Factory, count), actor, zone);

            if (!result.Success && !string.IsNullOrEmpty(result.ErrorMessage))
                MessageLog.Add(result.ErrorMessage);
        }

        private static void HandleReforge(Entity actor, Zone zone)
        {
            if (Factory == null)
            {
                MessageLog.Add("The forge is cold. (Forging is not wired to a factory.)");
                return;
            }

            var marked = CraftingMarkPart.CollectMarked(actor);
            if (marked.Weapons.Count != 1)
            {
                MessageLog.Add("Set aside exactly one weapon to re-forge. (Set aside: "
                    + marked.Weapons.Count + " weapons.)");
                return;
            }

            if (marked.Components.Count != 1)
            {
                MessageLog.Add("Set aside exactly one replacement component to re-forge with. (Set aside: "
                    + marked.Components.Count + " components.)");
                return;
            }

            var result = InventorySystem.ExecuteCommand(
                new ReforgeWeaponCommand(marked.Weapons[0], marked.Components[0], Factory), actor, zone);

            if (!result.Success && !string.IsNullOrEmpty(result.ErrorMessage))
                MessageLog.Add(result.ErrorMessage);
        }

        private static void HandleQuench(Entity actor, Zone zone)
        {
            var marked = CraftingMarkPart.CollectMarked(actor);
            if (marked.Weapons.Count != 1)
            {
                MessageLog.Add("Set aside exactly one weapon to quench. (Set aside: "
                    + marked.Weapons.Count + " weapons.)");
                return;
            }

            if (marked.Coatings.Count != 1)
            {
                MessageLog.Add("Set aside one brewed coating to quench in. (Set aside: "
                    + marked.Coatings.Count + " coatings.)");
                return;
            }

            var result = InventorySystem.ExecuteCommand(
                new TemperWeaponCommand(marked.Weapons[0], marked.Coatings[0]), actor, zone);

            if (!result.Success && !string.IsNullOrEmpty(result.ErrorMessage))
                MessageLog.Add(result.ErrorMessage);
        }

        /// <summary>
        /// True when <paramref name="actor"/> stands on or orthogonally/
        /// diagonally adjacent to (3×3 box) a cell containing an entity
        /// with a ForgePart. False when the zone is null or the actor
        /// isn't placed in it.
        /// </summary>
        public static bool IsNearForge(Entity actor, Zone zone) => ForgeWorkReceipt.Resolve(actor, zone) != null;

        /// <summary>
        /// Resolve the marked components into exactly one blade + haft +
        /// binding; on any other shape, report what IS set aside (naming
        /// each slot) and return false with nothing consumed.
        /// </summary>
        private static bool TrySelectComponents(CraftingMarkPart.MarkedSelection marked,
            out Entity blade, out Entity haft, out Entity binding)
        {
            blade = null;
            haft = null;
            binding = null;
            int blades = 0, hafts = 0, bindings = 0;

            List<Entity> components = marked.Components;
            for (int i = 0; i < components.Count; i++)
            {
                var part = components[i].GetPart<WeaponComponentPart>();
                if (part == null)
                    continue;

                if (part.Slot == "Blade") { blade = components[i]; blades++; }
                else if (part.Slot == "Haft") { haft = components[i]; hafts++; }
                else if (part.Slot == "Binding") { binding = components[i]; bindings++; }
            }

            if (blades != 1 || hafts != 1 || bindings != 1)
            {
                MessageLog.Add("Forging needs exactly one blade, one haft, and one binding set aside. (Set aside: "
                    + blades + " blade(s), " + hafts + " haft(s), " + bindings + " binding(s).)");
                return false;
            }

            return true;
        }
    }
}
