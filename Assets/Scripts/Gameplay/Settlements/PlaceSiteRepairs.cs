using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// What it takes to repair one of a place's data-defined working structures (<see cref="PlaceSiteData"/>), read without changing anything: whether a repair would be refused and why,
    /// and what the player still lacks. <see cref="SettlementManager.RepairPlaceSite"/> validates through <see cref="Check"/>, so the refusal a menu shows and the refusal the repair gives
    /// are one rule; a world object for a site (see <see cref="PlaceSiteObjectPart"/>) reads the same.
    /// </summary>
    public static class PlaceSiteRepairs
    {
        public const string UnknownSite = "unknown_site", AlreadyRepaired = "already_repaired", NoPatch = "no_patch", AlreadyPatched = "already_patched", MissingMaterials = "missing_materials", MissingTool = "missing_tool", MissingPlayer = "missing_player";

        /// <summary>Null when the repair could be made now; otherwise the refusal code. The order is the one the repair has always used.</summary>
        public static string Check(PlaceSiteData data, RepairableSiteState site, bool lasting, Entity player)
        {
            if (player == null) return MissingPlayer;
            if (data == null || site == null) return UnknownSite;
            if (site.Stage >= RepairStage.StableRepair) return AlreadyRepaired;
            var fix = lasting ? data.Lasting : data.Patch;
            if (!lasting && !data.HasPatch) return NoPatch;
            if (!lasting && site.Stage == RepairStage.TemporarilyPurified) return AlreadyPatched;
            if (!HasMaterials(player, fix)) return MissingMaterials;
            if (!HasTool(player, fix)) return MissingTool;
            return null;
        }

        /// <summary>A material or tool in plain words with what the player carries: "iron spike x2 (you have 1)".</summary>
        public static string Line(string blueprint, int need, int have)
            => NameOf(blueprint) + (need > 1 ? " x" + need : "") + " (you have " + have + ")";

        internal static string MaterialName(PlaceSiteMaterial material) =>
            string.IsNullOrEmpty(material.SubstituteBlueprint) ? NameOf(material.Blueprint)
                : "sound " + NameOf(material.Blueprint) + " or " + NameOf(material.SubstituteBlueprint);

        internal static bool AllowsMix(PlaceSiteMaterial material) => material.Count > 1 && !string.IsNullOrEmpty(material.SubstituteBlueprint);

        internal static string MaterialRequirement(PlaceSiteMaterial material) => AllowsMix(material)
            ? $"{material.Count} {MixedUnits(material, material.Count)}, in any mix"
            : $"{material.Count} {MaterialName(material)}";

        private static string MixedUnits(PlaceSiteMaterial material, int count)
        {
            string plural = count == 1 ? "" : "s";
            string name = MaterialName(material);
            return string.IsNullOrEmpty(material.MixUnit) ? $"measure{plural} of {name}" : $"{material.MixUnit}{plural} ({name})";
        }

        internal static bool HasTool(Entity actor, PlaceSiteFixData fix) =>
            string.IsNullOrEmpty(fix.Tool) || ConcernItems.CountCarried(actor, fix.Tool) > 0;

        internal static bool HasMaterials(Entity actor, PlaceSiteFixData fix) => fix.HasSubstitutes
            ? PlanPayment(actor, fix) != null : fix.Materials.All(material => CarriedAmount(actor, material) >= material.Count);

        internal static int CarriedAmount(Entity actor, PlaceSiteMaterial material)
        {
            if (string.IsNullOrEmpty(material.SubstituteBlueprint))
                return ConcernItems.CountCarried(actor, material.Blueprint);
            return PayableUnits(actor, material).Sum(choice => choice.item.GetPart<StackerPart>()?.StackCount ?? 1);
        }

        private static IEnumerable<(Entity item, MaterialProcessItemState payload)> PayableUnits(Entity actor, PlaceSiteMaterial material)
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (pack == null) yield break;
            var zone = actor.SpatialZone;
            var factory = WorldLocationContext.For(zone)?.Factory ?? HarvestablePart.Factory;
            bool comparePayload = !string.IsNullOrEmpty(material.SubstituteBlueprint);
            foreach (string blueprint in new[] { material.Blueprint, material.SubstituteBlueprint })
            {
                if (string.IsNullOrEmpty(blueprint)) continue;
                var template = comparePayload ? MaterialProcessTemplate.Capture(factory, blueprint) : null;
                if (comparePayload && template == null) continue;
                foreach (var item in pack.Objects)
                {
                    if (item?.BlueprintName != blueprint || !WorldResourceActions.Carried(actor, item, single: false)
                        || !pack.CanConsumeOne(item) || zone?.GetReadOnlyEntities().Any(other => other.ID == item.ID) == true
                        || item.GetPart<StackerPart>() is { } stack && stack.StackCount > stack.MaxStack) continue;
                    var payload = template?.Snapshot(item);
                    if (!comparePayload || payload != null) yield return (item, payload);
                }
            }
        }

        // Menus can outlive a label change or Continue. Keep the quoted terms on the
        // live item: a new entity with the same saved ID must receive a fresh choice.
        private sealed class ClothItemQuote
        {
            internal (string id, string blueprint, string markedName, int count) Terms;
            internal string Token;
        }

        private static readonly ConditionalWeakTable<Entity, ClothItemQuote> ClothQuotes = new();
        private static string MarkedName(Entity item) => StorageLabels.WithMark(item, InventoryPart.GetUnitDisplayName(item));

        private static string ClothItemToken(Entity item)
        {
            var quote = ClothQuotes.GetValue(item, _ => new ClothItemQuote());
            var terms = (item.ID, item.BlueprintName, MarkedName(item), item.GetPart<StackerPart>()?.StackCount ?? 1);
            if (quote.Token == null || quote.Terms != terms)
            {
                quote.Terms = terms;
                quote.Token = System.Guid.NewGuid().ToString("N");
            }
            return quote.Token;
        }

        /// <summary>The guest-cloth uses one garment and one peg. Each choice binds both
        /// physical items and the names and counts shown when it was offered.</summary>
        internal static IEnumerable<(string items, string label)> GuestClothChoices(Entity actor, PlaceSiteFixData fix)
        {
            if (fix.Materials.Count != 2 || fix.Materials.Any(material => material.Count != 1)) yield break;
            IEnumerable<(string id, string label)> Choices(PlaceSiteMaterial material)
            {
                var units = PayableUnits(actor, material).Select(pair => pair.item)
                    .GroupBy(MarkedName);
                foreach (var group in units)
                {
                    int index = 0, total = group.Count();
                    foreach (var item in group)
                    {
                        string label = group.Key;
                        if (total > 1) label += $" ({++index} of {total} stacks)";
                        if (item.GetPart<StackerPart>() is { StackCount: > 1 } stack) label += $" (one of {stack.StackCount})";
                        yield return (ClothItemToken(item), label);
                    }
                }
            }
            var pegs = Choices(fix.Materials[1]).ToArray();
            foreach (var garment in Choices(fix.Materials[0]))
                foreach (var peg in pegs)
                    yield return (garment.id + "," + peg.id, garment.label + " and " + peg.label);
        }

        internal static string WornClothHint(Entity actor, PlaceSiteFixData fix)
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (pack == null || fix.Materials.Count == 0) return null;
            var garment = pack.GetAllEquipped().Find(item => item?.BlueprintName == fix.Materials[0].Blueprint
                && item.GetPart<PhysicsPart>()?.Equipped == actor);
            if (garment == null) return null;
            string name = StorageLabels.WithMark(garment, InventoryPart.GetUnitDisplayName(garment));
            var armor = garment.GetPart<ArmorPart>();
            string protection = armor == null ? "" : $" (AV {armor.AV}, DV {armor.DV})";
            return $"You are wearing {name}{protection}. To give it, take it off in Equipment first. You lose its protection, and the cloth uses it up.";
        }

        private static Dictionary<Entity, (MaterialProcessItemState payload, int count)> PlanPayment(Entity actor, PlaceSiteFixData fix, string exactItems = null)
        {
            var plan = new Dictionary<Entity, (MaterialProcessItemState payload, int count)>();
            string[] tokens = exactItems?.Split(',');
            if (tokens != null && tokens.Length != fix.Materials.Count) return null;
            for (int index = 0; index < fix.Materials.Count; index++)
            {
                var material = fix.Materials[index];
                int remaining = material.Count;
                foreach (var (item, payload) in PayableUnits(actor, material))
                {
                    if (tokens != null && tokens[index] != ClothItemToken(item)) continue;
                    plan.TryGetValue(item, out var prior);
                    int unused = (item.GetPart<StackerPart>()?.StackCount ?? 1) - prior.count;
                    int take = System.Math.Min(remaining, unused);
                    if (take <= 0) continue;
                    plan[item] = (prior.payload ?? payload, prior.count + take);
                    remaining -= take;
                    if (remaining == 0) break;
                }
                if (remaining != 0) return null;
            }
            return plan;
        }

        internal static bool TryPaySubstituteBill(Entity actor, Zone zone, PlaceSiteFixData fix, InventoryTransaction tx, string exactItems = null)
        {
            var pack = actor.GetPart<InventoryPart>();
            var plan = PlanPayment(actor, fix, exactItems);
            if (pack == null || plan == null) return false;
            var quoted = exactItems == null ? null : plan.Keys.ToDictionary(item => item,
                item => (token: ClothItemToken(item), name: MarkedName(item)));
            foreach (var item in plan.Keys)
                if (!tx.TryClaim(item, actor, "PlaceSiteRepair") || !MaterialProcessService.ReserveInput(item, tx)) return false;
            foreach (var pair in plan)
            {
                var item = pair.Key;
                var (payload, count) = pair.Value;
                string id = item.ID, blueprint = item.BlueprintName;
                if (quoted != null && quoted[item].token != ClothItemToken(item)) return false;
                var physics = item.GetPart<PhysicsPart>();
                var stack = item.GetPart<StackerPart>();
                int remaining = (stack?.StackCount ?? 1) - count;
                bool PayloadCurrent() => item.ID == id && item.BlueprintName == blueprint
                    && item.GetPart<PhysicsPart>() == physics && item.GetPart<StackerPart>() == stack
                    && (payload == null || payload.Matches());
                bool HasUniqueGroundIdentity() => !zone.GetReadOnlyEntities().Any(other => other?.ID == id);
                bool RefundCanUseOriginal() => !zone.GetReadOnlyEntities().Any(other => other != item && other?.ID == id);
                if (!HasUniqueGroundIdentity()) return false;
                for (int i = 0; i < count; i++)
                    if (!MaterialProcessPayment.Spend(actor, item, actor, zone, tx, PayloadCurrent,
                        refundAllowed: RefundCanUseOriginal)) return false;
                // A changed mark cancels the quoted contribution. Rollback still returns
                // that physical item with its independent, newer mark intact.
                tx.BeforeCommit(() => (quoted == null || quoted[item].name == MarkedName(item))
                    && PayloadCurrent() && HasUniqueGroundIdentity() && actor.GetPart<InventoryPart>() == pack
                    && (remaining > 0 ? stack.StackCount == remaining && WorldResourceActions.Carried(actor, item, single: false)
                        : item.SpatialZone == null && physics.InInventory == null && physics.Equipped == null && (stack?.StackCount ?? 1) == 1
                            && !pack.Objects.Any(other => other?.ID == id)));
            }
            return true;
        }

        /// <summary>Everything one fix asks for, each with the player's count: "iron spike x2 (you have 1), oak haft (you have 0); tool: hatchet (you have 1)".</summary>
        public static string Needs(PlaceSiteFixData fix, Entity player)
        {
            var b = new StringBuilder();
            foreach (var m in fix.Materials)
            {
                if (b.Length > 0) b.Append(", ");
                b.Append(AllowsMix(m) ? MaterialRequirement(m) : MaterialName(m) + (m.Count > 1 ? " x" + m.Count : ""));
                b.Append(" (you have ").Append(CarriedAmount(player, m)).Append(")");
            }
            if (!string.IsNullOrEmpty(fix.Tool)) b.Append(b.Length > 0 ? "; tool: " : "tool: ").Append(Line(fix.Tool, 1, ConcernItems.CountCarried(player, fix.Tool)));
            return b.ToString();
        }

        /// <summary>What a fix asks for, without counts: "2 iron spike, 1 oak haft, 1 leather binding (and a hatchet to work with)".</summary>
        public static string NeedsPlain(PlaceSiteFixData fix)
        {
            var parts = new List<string>();
            foreach (var m in fix.Materials) parts.Add(MaterialRequirement(m));
            string text = string.Join(", ", parts);
            if (!string.IsNullOrEmpty(fix.Tool)) text += (text == "" ? "" : " ") + "(and a " + NameOf(fix.Tool) + " to work with)";
            return text;
        }

        /// <summary>What is still missing, as one sentence: "You still need 1 more iron spike and 1 oak haft." Empty when nothing is.</summary>
        public static string Missing(PlaceSiteFixData fix, Entity player)
        {
            var parts = new List<string>();
            foreach (var m in fix.Materials)
            {
                int short_ = m.Count - CarriedAmount(player, m);
                if (short_ > 0)
                {
                    string material = AllowsMix(m) ? MixedUnits(m, short_) : MaterialName(m);
                    parts.Add(short_ + (short_ == m.Count ? " " : " more ") + material);
                }
            }
            if (!HasTool(player, fix)) parts.Add("a " + NameOf(fix.Tool) + " to work with (it is not used up)");
            if (parts.Count == 0) return "";
            string joined = parts.Count == 1 ? parts[0] : string.Join(", ", parts.GetRange(0, parts.Count - 1)) + " and " + parts[parts.Count - 1];
            return "You still need " + joined + ".";
        }

        /// <summary>"IronSpikeComponent" as "iron spike": split on capitals, lower case, a trailing "component" dropped.</summary>
        public static string NameOf(string blueprint)
        {
            if (string.IsNullOrEmpty(blueprint)) return "";
            if (blueprint == "FieldHaftComponent") return "rough field haft";
            var b = new StringBuilder();
            for (int i = 0; i < blueprint.Length; i++) { if (i > 0 && char.IsUpper(blueprint[i])) b.Append(' '); b.Append(char.ToLowerInvariant(blueprint[i])); }
            string text = b.ToString(); return text.EndsWith(" component") ? text.Substring(0, text.Length - " component".Length) : text;
        }
    }
}
