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
        internal static int WallCount => Hut.Sum(row => row.Count(c => c == '#'));
        static readonly (char mark, string kind, string label)[] Materials =
        {
            ('#', CampKinds.Wall, "Timber wall panels"), ('D', CampKinds.Door, "Hinged timber door"),
            ('B', CampKinds.Box, "Camp box"), ('A', CampKinds.Awning, "Shade awning")
        };

        static bool Packed(Entity owner, Entity item, PackableFixtureDefinition def)
        {
            if (item == null || item.BlueprintName != def.Blueprint || item.SpatialZone != null || item.HasPart<InstallationMarkerPart>()
                || item.GetPart<PhysicsPart>() is not { Equipped: null } body || body.InInventory != owner
                || item.GetPart<PackableFixturePart>() is not { } kit || kit.ParentEntity != item || kit.Kind != def.Kind
                || kit.SetTick != -1 || item.GetPart<InstallablePart>()?.IsLoose == false
                || LocalPorterReservationPart.Blocks(item) || (item.GetPart<StackerPart>()?.StackCount ?? 1) != 1)
                return false;
            return true;
        }

        // Never create sample items, disturb the ID sequence, or open a container to quote a plan.
        public string PackingList(Entity viewer)
        {
            var pack = viewer?.GetPart<InventoryPart>();
            var factory = WorldLocationContext.For(viewer?.SpatialZone)?.Factory ?? HarvestablePart.Factory;
            if (pack == null || factory == null) return "Use the drawing with your pack to check the parts.";
            var lines = new List<string>();
            long load = 0, missing = 0;
            foreach (var (mark, kind, label) in Materials)
            {
                var def = PackableFixtureRegistry.Get(kind);
                if (def == null || !factory.Blueprints.TryGetValue(def.Blueprint, out var bp)
                    || !bp.Parts.TryGetValue("Physics", out var physics)
                    || !physics.TryGetValue("Weight", out var shell) || !int.TryParse(shell, out int weight) || weight < 1)
                    return "The parts list is incomplete.";
                int needed = Hut.Sum(row => row.Count(c => c == mark));
                var packed = pack.Objects.Where(item => Packed(viewer, item, def)).ToList();
                int have = packed.Count;
                bool shadeOnly = kind == CampKinds.Awning && have > 0
                    && !packed.Any(a => a.GetPart<ShadePart>()?.IntactCanopy() == true);
                load += (long)weight * needed;
                missing += (long)weight * System.Math.Max(0, needed - have);
                lines.Add($"{label}   {have} of {needed}" + (shadeOnly ? "   (shade only)" : ""));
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
            guide.How.Add("Stand inside a clear 4 by 4 square. Use C to set the back row, sides, front and door.");
            guide.How.Add("Keep the doorway clear.");
            guide.How.Add("\n# wall   D door   B box   A awning   o floor");
            guide.How.Add("\nDoor north        Door east");
            for (int y = 0; y < Hut.Length; y++)
            {
                string Row(bool east) => string.Join("  ", Enumerable.Range(0, Hut.Length)
                    .Select(x => east ? Hut[Hut.Length - 1 - x][y] : Hut[y][x]));
                guide.How.Add("\n" + Row(false) + "          " + Row(true));
            }
        }
    }
}
