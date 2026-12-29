using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>A drawing contains relative positions, never an inventory or a claim on a site.</summary>
    public sealed class ShelterPlanPart : Part, IDescribeState, IDescribeUse
    {
        public override string Name => "ShelterPlan";
        public ReaderScope Scope => ReaderScope.Full;
        public int Order => 20;

        // North is up. Rotate the same footprint for the second entrance.
        static readonly string[] Hut = { "#D##", "#oA#", "#oB#", "####" };
        static readonly string[] Workroom = { "##D##", "#ooo#", "#Boo#", "#oWo#", "#####" };
        string[] Layout => ParentEntity?.BlueprintName switch
        {
            "TrailHutPlan" => Hut,
            "WorkroomPlan" => Workroom,
            _ => null
        };

        internal int Size => Layout?.Length ?? 0;

        // Invert a clockwise turn in local coordinates. The footprint stays
        // fixed even for the even-sized hut, which has no single centre tile.
        internal char At(int x, int y, int turns)
        {
            var layout = Layout;
            for (int i = 0; i < turns; i++) (x, y) = (y, layout.Length - 1 - x);
            return layout[y][x];
        }

        internal bool Known => Layout != null;
        public string Dimensions => Known ? $"{Layout.Length} by {Layout.Length}" : "unknown";
        internal static int WallCount => Hut.Sum(row => row.Count(c => c == '#'));
        static readonly (char mark, string kind, string label)[] Materials =
        {
            ('#', CampKinds.Wall, "Timber wall panels"), ('D', CampKinds.Door, "Hinged timber door"),
            ('B', CampKinds.Box, "Camp box"), ('A', CampKinds.Awning, "Shade awning"),
            ('W', CampKinds.Bench, "Camp bench")
        };

        static bool Packed(Entity owner, Entity item, PackableFixtureDefinition def)
        {
            if (item == null || item.BlueprintName != def.Blueprint || item.SpatialZone != null || item.HasPart<InstallationMarkerPart>()
                || item.GetPart<PhysicsPart>() is not { Equipped: null } body || body.InInventory != owner
                || item.GetPart<PackableFixturePart>() is not { } kit || kit.ParentEntity != item || kit.Kind != def.Kind
                || kit.SetTick != -1 || item.GetPart<InstallablePart>()?.IsLoose == false
                || LocalPorterReservationPart.Blocks(item) || (item.GetPart<StackerPart>()?.StackCount ?? 1) != 1)
                return false;
            return def.Kind != CampKinds.Bench
                || (item.HasPart<ForgePart>() && !item.HasEffect<BrokenEffect>() && LooseStock.IsFree(item));
        }

        // The counter and the drawing count the same loose pieces. Describe
        // exceptions without looking inside a box or visiting any camp.
        internal readonly struct Requirement
        {
            internal readonly char Mark;
            internal readonly string Blueprint, Label, Note;
            internal readonly int Needed, Packed;
            internal int Missing => System.Math.Max(0, Needed - Packed);

            internal Requirement(char mark, string blueprint, string label, int needed, int packed, string note)
            { Mark = mark; Blueprint = blueprint; Label = label; Needed = needed; Packed = packed; Note = note; }
        }

        internal IEnumerable<Requirement> Requirements(Entity viewer)
        {
            var layout = Layout;
            if (layout == null) yield break;
            var pack = viewer.GetPart<InventoryPart>();
            foreach (var (mark, kind, label) in Materials)
            {
                int needed = layout.Sum(row => row.Count(c => c == mark));
                if (needed == 0) continue;
                var def = PackableFixtureRegistry.Get(kind);
                var pieces = pack.Objects.Where(item => def != null && Packed(viewer, item, def)).ToList();
                string note = "";
                if (pieces.Count > 0)
                {
                    if (kind == CampKinds.Awning && !pieces.Any(a => a.GetPart<ShadePart>()?.IntactCanopy() == true))
                        note = "shade only";
                    else if (kind == CampKinds.Box && pieces.All(i => i.GetPart<ContainerPart>()?.Contents?.Count > 0))
                        note = "loaded";
                    else if (pieces.Any(i => i.GetPart<DestructiblePart>() is {} wood && wood.HP < wood.MaxHP))
                        note = "damaged";
                }
                yield return new Requirement(mark, def?.Blueprint, label, needed, pieces.Count, note);
            }
        }

        // Never create sample items, disturb the ID sequence, or open a container to quote a plan.
        public string PackingList(Entity viewer)
        {
            if (!Known) return "The parts list is incomplete.";
            var pack = viewer?.GetPart<InventoryPart>();
            var factory = WorldLocationContext.For(viewer?.SpatialZone)?.Factory ?? HarvestablePart.Factory;
            if (pack == null || factory == null) return "Use the drawing with your pack to check the parts.";
            var lines = new List<string>();
            long load = 0, missing = 0;
            foreach (var part in Requirements(viewer))
            {
                if (part.Blueprint == null || !factory.Blueprints.TryGetValue(part.Blueprint, out var bp)
                    || !bp.Parts.TryGetValue("Physics", out var physics)
                    || !physics.TryGetValue("Weight", out var shell) || !int.TryParse(shell, out int weight) || weight < 1)
                    return "The parts list is incomplete.";
                load += (long)weight * part.Needed;
                missing += (long)weight * part.Missing;
                lines.Add($"{part.Label}   {part.Packed} of {part.Needed}" + (part.Note == "" ? "" : $"   ({part.Note})"));
            }
            lines.Insert(0, $"{load} lb empty. Excludes parts already placed.");
            if (missing == 0) lines.Add("All parts in your pack.");
            else
            {
                int capacity = CarriedStorage.CombinedWeightLimit(pack);
                long free = capacity < 0 ? long.MaxValue : (long)capacity - pack.GetCarriedWeight();
                string limit = missing > free ? $"   ·   {missing - free} lb short" : "";
                lines.Add($"Missing from pack  {missing} lb{limit}");
            }
            return string.Join("\n", lines);
        }

        public string DescribeState(DescribeContext context) => PackingList(context.Viewer);

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            var layout = Layout;
            if (layout == null) return;
            // Keep both complete footprints on the first page, before the instructions.
            string fitting = layout == Workroom ? "W bench" : "A awning";
            guide.How.Add($"# wall   D door   B box   {fitting}   o floor");
            guide.How.Add("\nDoor north          Door east");
            for (int y = 0; y < layout.Length; y++)
            {
                string Row(bool east) => string.Join("  ", Enumerable.Range(0, layout.Length)
                    .Select(x => At(x, y, east ? 1 : 0)));
                guide.How.Add("\n" + Row(false) + "          " + Row(true));
            }
            guide.How.Add($"\nStand inside a {Dimensions} square. Press C.");
            guide.How.Add("\nSet the back row first. Keep the doorway clear.");
            if (layout == Workroom)
                guide.How.Add("\nAn extra box beside the door can hold finished tools.");
        }
    }
}
