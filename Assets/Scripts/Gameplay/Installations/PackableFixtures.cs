using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using UnityEngine;

namespace CavesOfOoo.Core
{
    [Serializable] internal sealed class PackableFixtureRow
    {
        public string Kind, Class, Blueprint, GroundClass, Voice;
        public bool Solid, ShelteredDrying, Structure, Doorway;
        public int Rounds;
        public string[] Protects, Manifest;
    }
    [Serializable] internal sealed class PackableFixtureFile { public int Version; public PackableFixtureRow[] Fixtures; }

    /// <summary>
    /// One validated kind of set-down fixture (Docs/HOME-BASE-DESIGN.md section 5.1). Definitions are data and are never saved per instance.
    /// </summary>
    public sealed class PackableFixtureDefinition
    {
        public const string Carried = "Carried", Hauled = "Hauled";
        public string Kind { get; }
        /// <summary><see cref="Carried"/> (a kit set down with the verbs) or <see cref="Hauled"/> (the rig: not installable here).</summary>
        public string Class { get; }
        public string Blueprint { get; }
        public bool Solid { get; }
        public bool Structure { get; }
        public bool Doorway { get; }
        public bool ShelteredDrying { get; }
        public string GroundClass { get; }
        public int Rounds { get; }
        /// <summary>Dormant until protection tags exist (design 7.3); stored so a later slice needs no data migration.</summary>
        public IReadOnlyList<string> Protects { get; }
        /// <summary>Dormant: an explicit finite salvage manifest for a reclaim verb; empty by default.</summary>
        public IReadOnlyList<string> Manifest { get; }
        /// <summary>An intent-card id for strings, never the strings themselves.</summary>
        public string Voice { get; }
        public PlacementSpec Spec => new PlacementSpec { Solid = Solid, GroundClass = GroundClass };

        internal PackableFixtureDefinition(PackableFixtureRow row)
        {
            Kind = row.Kind; Class = row.Class; Blueprint = row.Blueprint; Solid = row.Solid; Structure = row.Structure; Doorway = row.Doorway; GroundClass = string.IsNullOrEmpty(row.GroundClass) ? PlacementCheck.OpenGround : row.GroundClass;
            ShelteredDrying = row.ShelteredDrying;
            Rounds = row.Rounds > 0 ? row.Rounds : 1; Voice = row.Voice ?? "";
            Protects = (row.Protects ?? new string[0]).ToList().AsReadOnly(); Manifest = (row.Manifest ?? new string[0]).ToList().AsReadOnly();
        }
    }

    /// <summary>
    /// The set-down fixture definitions (data: <c>Content/Data/PackableFixtures.json</c>). A bad row is dropped and reported; it never disables another row or the game.
    /// A saved kind that no longer resolves leaves its fixture inert but retrievable (take-up refuses with <c>unknown-kind</c>; hand-over works).
    /// </summary>
    public static class PackableFixtureRegistry
    {
        static readonly Dictionary<string, PackableFixtureDefinition> Kinds = new Dictionary<string, PackableFixtureDefinition>(StringComparer.Ordinal);
        static bool loaded;

        public static IReadOnlyCollection<PackableFixtureDefinition> All { get { LoadDefaults(); return Kinds.Values; } }

        public static void LoadDefaults()
        {
            if (loaded) return; loaded = true;
            var asset = Resources.Load<TextAsset>("Content/Data/PackableFixtures");
            if (asset != null) InitializeFromJson(asset.text);
        }

        public static void ResetForTests() { Kinds.Clear(); loaded = false; }

        public static PackableFixtureDefinition Get(string kind)
        {
            LoadDefaults();
            return !string.IsNullOrEmpty(kind) && Kinds.TryGetValue(kind, out var def) ? def : null;
        }

        /// <summary>Loads rows from JSON text, replacing any loaded rows. Returns one error line per dropped row (code, kind, reason); malformed JSON drops everything.</summary>
        public static IReadOnlyList<string> InitializeFromJson(string json)
        {
            loaded = true; Kinds.Clear(); var errors = new List<string>();
            PackableFixtureFile file;
            try { file = JsonUtility.FromJson<PackableFixtureFile>(json); }
            catch (Exception) { errors.Add("P00 <file>: malformed JSON"); return errors; }
            if (file?.Fixtures == null) return errors;
            foreach (var row in file.Fixtures)
            {
                string kind = row?.Kind ?? "<null>";
                if (row == null || string.IsNullOrWhiteSpace(row.Kind)) { errors.Add("P01 " + kind + ": missing Kind"); continue; }
                if (Kinds.ContainsKey(row.Kind)) { errors.Add("P02 " + row.Kind + ": duplicate Kind"); continue; }
                if (row.Class != PackableFixtureDefinition.Carried && row.Class != PackableFixtureDefinition.Hauled) { errors.Add("P03 " + row.Kind + ": unknown Class '" + row.Class + "'"); continue; }
                if (row.Rounds < 0) { errors.Add("P04 " + row.Kind + ": negative Rounds"); continue; }
                string ground = string.IsNullOrEmpty(row.GroundClass) ? PlacementCheck.OpenGround : row.GroundClass;
                if (ground != PlacementCheck.OpenGround && ground != PlacementCheck.BareGround && ground != PlacementCheck.ShoreGround && ground != PlacementCheck.IntakeGround) { errors.Add("P05 " + row.Kind + ": unknown GroundClass '" + ground + "'"); continue; }
                if (string.IsNullOrWhiteSpace(row.Blueprint)) { errors.Add("P06 " + row.Kind + ": missing Blueprint"); continue; }
                Kinds[row.Kind] = new PackableFixtureDefinition(row);
            }
            return errors;
        }

        /// <summary>Blueprint-level consistency of every loaded row (the structural checks ran at load). A row whose blueprint is missing is skipped by reduced content packs.</summary>
        public static IReadOnlyList<string> Validate(EntityFactory factory)
        {
            LoadDefaults(); var errors = new List<string>();
            foreach (var def in Kinds.Values)
            {
                if (factory == null || !factory.Blueprints.ContainsKey(def.Blueprint)) { errors.Add("P07 " + def.Kind + ": blueprint '" + def.Blueprint + "' does not exist"); continue; }
                var probe = factory.CreateEntity(def.Blueprint);
                var physics = probe?.GetPart<PhysicsPart>();
                if (def.Class == PackableFixtureDefinition.Carried && (physics == null || !physics.Takeable)) errors.Add("P08 " + def.Kind + ": a Carried kit's blueprint must be Takeable");
                if (def.Class == PackableFixtureDefinition.Hauled && physics != null && physics.Takeable) errors.Add("P09 " + def.Kind + ": a Hauled fixture's blueprint must not be Takeable");
                if (def.Doorway && (!def.Structure || def.Solid || def.Class != PackableFixtureDefinition.Carried
                    || probe?.GetPart<PhysicsPart>() is not { Takeable: true, Solid: false }
                    || probe.HasPart<DoorPart>() || probe.HasTag("Wall") || probe.HasTag("Solid")))
                    errors.Add("P11 " + def.Kind + ": a doorway requires a loose, nonblocking structural kit");
                if (def.Class == PackableFixtureDefinition.Carried && def.Solid && probe?.GetPart<PhysicsPart>() == null) errors.Add("P10 " + def.Kind + ": a solid fixture needs a PhysicsPart");
                if (def.Class == PackableFixtureDefinition.Carried && probe != null && probe.HasPart<ContainerPart>() && !probe.HasPart<ContainerLoadPart>())
                    errors.Add("P13 " + def.Kind + ": a container kit without ContainerLoad would launder its contents' weight");
                if (probe != null && probe.GetPart<PackableFixturePart>() == null) errors.Add("P11 " + def.Kind + ": blueprint carries no PackableFixture Part");
                else if (probe != null && probe.GetPart<PackableFixturePart>().Kind != def.Kind) errors.Add("P12 " + def.Kind + ": blueprint's PackableFixture Kind is '" + probe.GetPart<PackableFixturePart>().Kind + "'");
            }
            return errors;
        }
    }

    /// <summary>The kinds the camp verbs know by name ("make camp" lays them out in this order, the readers say what a hearth or box holds). Data in PackableFixtures.json; named once here.</summary>
    public static class CampKinds
    {
        public const string Bedroll = "camp-bedroll";
        public const string Hearth = "camp-hearth", Still = "camp-still", Bench = "camp-bench", Box = "camp-box", FishTrap = "camp-fishtrap", Awning = "camp-awning", Tray = "camp-tray";
        public const string Guard = "camp-guard";
        public const string Wall = "timber-wall";
        public const string Door = "timber-door";
        public const string PumpIntake = "camp-pump-intake";
        public const string WovenFishTrap = "camp-woven-fishtrap";
        public const string Trough = "camp-trough";
        public const string Chest = "base-chest";
    }

    /// <summary>
    /// The only Part home/base owns (design 5.2): the definition key and the one timestamp readers need. Primitives and strings only. It hosts the verbs:
    /// a carried kit offers "set down" in the pack menu, a standing fixture offers "take up" and "hand over" in the world menu.
    /// </summary>
    public sealed class PackableFixturePart : Part, IDescribeQuickWorldState, IMenuStatus, IStationReadinessGuard, IDescribeUse, IDescribeUseRows, IInventoryActionReceiptOwner
    {
        // Physical structure is a capability of a fixture definition. A loose
        // panel never inherits the blocking tags of the standing structure.
        internal static bool IsStructure(Entity item)
            => item?.GetPart<PackableFixturePart>() is { } part
                && PackableFixtureRegistry.Get(part.Kind) is { Structure: true } def
                && def.Blueprint == item.BlueprintName;

        internal static bool IsDoorway(Entity item) => IsStructure(item)
            && PackableFixtureRegistry.Get(item.GetPart<PackableFixturePart>().Kind).Doorway;

        public string Kind = "";

        private bool SupportsGuardAssignment => Kind is CampKinds.Box or CampKinds.PumpIntake;
        private bool SupportsPickupPlan => Kind is CampKinds.PumpIntake or CampKinds.Still;
        private bool SupportsShelteredDrying => PackableFixtureRegistry.Get(Kind) is { ShelteredDrying: true } def
            && ParentEntity?.BlueprintName == def.Blueprint;
        private bool IsDryingCommand(string command) => SupportsShelteredDrying
            && command?.StartsWith(FairWeatherDryingPart.AwningPrefix, StringComparison.Ordinal) == true;
        public bool OwnsInventoryReceipt(string command) => SupportsGuardAssignment && FieldSiteAssignments.IsCommand(command)
            || SupportsPickupPlan && FieldPickupPlanPart.IsCommand(command)
            || Kind == CampKinds.Bench && FreightBoxWork.IsCommand(command)
            || Kind == CampKinds.Box && (PeatWorksClayOrderPart.IsSupplyCommand(command)
                || PeatWorksClayOrderPart.IsBoxPayout(command) || PorterMealCache.IsCommand(command)
                || RoadsideActions.IsCommand(command))
            || IsDryingCommand(command);

        /// <summary>
        /// A carried-class kit that is not set down is inert: carried, dropped, or taken up it is no station and offers no work rows. Only the set-down state (and a handed-over
        /// fixture, which stays installed) makes it a station. A kind that no longer resolves is not treated as a kit, so old data cannot brick an object.
        /// </summary>
        public static bool IsInertKit(Entity owner)
        {
            var part = owner?.GetPart<PackableFixturePart>(); if (part == null) return false;
            var def = PackableFixtureRegistry.Get(part.Kind); if (def == null || def.Class != PackableFixtureDefinition.Carried) return false;
            return owner.GetPart<InstallablePart>()?.State != InstallablePart.Installed;
        }

        /// <summary>A traveler can remove goods already collected by a loose kit.
        /// This never authorizes operating a station from the pack.</summary>
        internal static bool CanUnload<T>(Entity actor, Zone zone, T contents) where T : Part
        {
            var owner = contents?.ParentEntity;
            var kit = owner?.GetPart<PackableFixturePart>();
            return kit != null && kit.ParentEntity == owner && kit.SetTick == -1
                && owner.GetPart<T>() == contents && owner.Parts.Count(p => p is T) == 1
                && owner.Parts.Count(p => p is PackableFixturePart) == 1 && owner.Parts.Count(p => p is PhysicsPart) == 1
                && owner.Parts.OfType<InstallablePart>().All(p => p.State == InstallablePart.Loose)
                && !owner.HasPart<InstallationMarkerPart>() && IsInertKit(owner)
                && PackableFixtureRegistry.Get(kit.Kind)?.Blueprint == owner.BlueprintName
                && WorldResourceActions.ActorCurrent(actor, zone) && !string.IsNullOrEmpty(actor.ID)
                && WorldResourceActions.Carried(actor, owner) && actor.GetPart<InventoryPart>().Objects.Contains(owner)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;
        }

        public bool TryBlock(Entity station, Zone zone, out string code)
        { code = IsInertKit(station) ? "loose" : null; return code != null; }
        /// <summary>The turn tick of the set-down; -1 while carried.</summary>
        public int SetTick = -1;
        /// <summary>Distinguishes separate placements that occur in the same game tick.</summary>
        public int PlacementSerial;

        /// <summary>
        /// The name the player gave the camp this fixture stands in ("Home", "Lookout"), or empty. It is only a label for the readers and notes: no rule reads it. "Name this camp"
        /// writes the same name onto every fixture of the camp (the same cluster the arrival note and map notes use), so the camp keeps its name if one piece is taken up and set
        /// down elsewhere within reach. Additive saved field: a save without it loads as unnamed.
        /// </summary>
        public string CampName = "";

        // ── reader contract (Docs/MACHINE-READERS.md): one state line in both the quick and the full Examine ──
        /// <summary>
        /// Either trap. A woven trap and a bought one share the fishing capability
        /// (<see cref="FishTrapPart"/>), so everything said about one as a fixture is said
        /// about the other: how it is placed, what taking it up keeps, what its reader
        /// previews. The readers used to test for the bought kind alone.
        /// </summary>
        private bool FishingKind => Kind is CampKinds.FishTrap or CampKinds.WovenFishTrap;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 80;
        public string DescribeState(DescribeContext context)
        {
            if ((context.Full && Kind == CampKinds.PumpIntake
                && ParentEntity?.GetPart<InstallablePart>()?.State == InstallablePart.Installed)
                || ((FishingKind || Kind == CampKinds.Trough) && ParentEntity?.SpatialZone == null)) return null;
            string fixture = HeldFixtureReader.Describe(ParentEntity, this);
            if (Kind == CampKinds.Bench && context?.Full == true
                && RoadsideActions.TimberAtBench(context.Viewer, ParentEntity, context.Zone))
                fixture = (fixture == null ? "" : fixture + "\n") + "The camp box holds a sound pair of timbers you can offer to passing porters.";
            if (Kind != CampKinds.Box)
            {
                if (context?.Full == true && HeldFixtureReader.Boundary(context, ParentEntity) is string line)
                    return fixture == null ? line : line + "\n" + fixture;
                return fixture;
            }
            var rows = new List<string>();
            AppendMenuStatus(context, rows);
            if (rows.Count == 0) return fixture;
            if (fixture != null) rows.Add(fixture);
            return string.Join("\n", rows);
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            var box = ParentEntity;
            if (HeldFixtureReader.Boundary(context, box) is string line) lines.Add(line);
            var zone = context.Zone;
            if (Kind != CampKinds.Box || context.Viewer?.HasTag("Player") != true || !FieldSitePart.StandingBox(box, zone)) return;
            if (PorterMealCache.Describe(context.Viewer, box, zone) is string meal) lines.Add(meal);
            RoadsideActions.Describe(box, lines);
            PeatWorksClayOrderPart.At(zone)?.AppendPickupStatus(context, lines, box);
            foreach (var buyer in zone.GetReadOnlyEntitiesWithPart<MerchantPickupPart>())
                buyer.GetPart<MerchantPickupPart>()?.AppendPickupStatus(context, lines, box);
        }

        /// <summary>A kit being carried explains how to set it down first; a standing one explains what it does first and how to move it last.</summary>
        int IDescribeUse.Order => HeldFixtureActions.IsPlayerHeld(ParentEntity) ? 100 : 0;

        /// <summary>
        /// The kit's own how-to (the owner, 2026-11-21): how to set it down, what ground it needs, and how to take it up, move it or hand it over. What the kit does once it stands is its own Parts' guide. The "right
        /// now" line is built from <see cref="HeldFixtureActions.AddActions"/>'s rows, so it names the cells that would take it or the one reason none will.
        /// </summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            var def = PackableFixtureRegistry.Get(Kind); if (def == null || def.Class != PackableFixtureDefinition.Carried) return;
            var installable = ParentEntity?.GetPart<InstallablePart>();
            bool installed = installable != null && installable.State == InstallablePart.Installed;
            if (installed && Kind == CampKinds.Bedroll)
            {
                guide.How.Add("Stand on the bedroll and press C to sleep.");
                if (HeldFixtureActions.IsPlayerHeld(ParentEntity))
                    guide.Notes.Add("Press C and choose Manage fitting to take it up, move it or name this camp. Wait if someone else is using it.");
                return;
            }
            bool pumpIntake = Kind == CampKinds.PumpIntake;
            if (def.Doorway)
            {
                guide.How.Add(installed ? "Stand beside the door and press C to open or close it. Clear the doorway before moving it."
                    : "Set it down on clear ground with a path through both sides. It starts open.");
                guide.Limits.Add("A closed door blocks movement and sight. Remove any brace before taking it up.");
            }
            else if (def.Structure)
            {
                guide.How.Add(installed ? "Stand beside the wall and use Move or Take up. Pack up camp leaves it standing."
                    : "Use Set down on clear ground beside you. Dropping it leaves it loose.");
                guide.Limits.Add("Blocks movement and sight when standing. Leave a way around it.");
            }
            if (def.Structure)
            {
                if (installed) guide.Notes.Add("Use C beside it, then Manage fitting to move it or take it up.");
                else
                {
                    guide.Notes.Add("Placement needs visible, safe ground away from roads, wells, stairs and village doors.");
                    guide.Notes.Add($"Walls and doors share a limit of {PlacementCheck.PanelZoneCap} in one area and {PlacementCheck.PanelWorldCap} in the world.");
                }
                return;
            }
            if (SupportsShelteredDrying)
            {
                guide.How.Add("During a shower, stand on dry ground directly beside the set-down awning. Choose Air out for a damp item in your pack.");
                guide.Limits.Add("One action removes up to 15 points of moisture. Frozen gear must thaw first.");
            }
            if (installed && (pumpIntake || !HeldFixtureActions.IsPlayerHeld(ParentEntity))) return;
            if (!installed)
            {
                if (Kind == CampKinds.Guard)
                {
                    guide.How.Add($"Set it down within {FieldSiteAssignments.MaximumFrameOffset} cells of your camp box or braced pump intake.");
                    guide.How.Add(GuardAssignmentInstructions);
                    guide.Notes.Add("Once set down, fit a longer spar with one sound salvaged timber.");
                }
                else if (Kind == CampKinds.Bedroll)
                    guide.How.Add(ParentEntity?.SpatialZone != null ? "Pick it up, then choose Set down to unroll it."
                        : "Choose Set down on open ground. Dropping it leaves it rolled up.");
                else if (!pumpIntake && Kind != CampKinds.Tray && !FishingKind && Kind != CampKinds.Trough)
                    guide.How.Add("Press C toward open ground beside you and choose set down, or set it down from your pack.");
                guide.Notes.Add("Placement needs " + GroundNeeds(def) + ".");
                guide.Notes.Add($"You can keep {PlacementCheck.ZoneCap} standing in one area and {PlacementCheck.WorldCap} in the world.");
                guide.Notes.Add("With two or more kits, make camp here sets down those with room.");
                if (ParentEntity?.SpatialZone != null) guide.WhyNot = "it lies on the ground: pick it up first";
                return;
            }
            if (Kind == CampKinds.Guard)
            {
                guide.How.Add($"It can cover your camp box or braced pump intake within {FieldSiteAssignments.MaximumFrameOffset} cells.");
                guide.How.Add(GuardAssignmentInstructions);
                if (ParentEntity.GetPart<FieldSiteDefensePart>()?.Extended == false)
                    guide.Notes.Add("Use Fit guard spar from this frame's C menu. It takes one salvaged timber and one action.");
            }
            if (ParentEntity.GetPart<ContainerPart>() is ContainerPart box) guide.How.Add("Open it from its menu to put things in or take them out" + (box.MaxItems >= 0 ? " (it takes up to " + box.MaxItems + " separate things; a stack counts as one)." : "."));
            if (Kind == CampKinds.Bench)
                guide.How.Add("Carry eight salvaged timber and four knotflax cord. Press C at the bench to build a light freight box on open ground.");
            if (Kind == CampKinds.Box && ParentEntity.BlueprintName == "CampBox")
            {
                guide.How.Add("Press C beside the box to work with its direct contents. A sieve can stay in the box with its packets. Carry other required tools. Forge work needs a nearby working forge.");
                guide.How.Add("Choose Offer roadside to let one passing worker use a specific supply. You can withdraw each offer separately.");
                guide.How.Add("An oil flask stored here can refill an unlit torch in your pack. The flask stays in the box.");
                guide.Limits.Add("Each shown work action spends its declared materials and one action.");
            }
            guide.Notes.Add("Press C, then point toward the fixture to take it up, move it, name the camp or hand it over.");
            guide.Notes.Add($"With two or more nearby kits, pack up camp takes up yours within {HeldFixtureActions.PackUpReach} cells in one action.");
            if (!FishingKind && Kind != CampKinds.Trough) guide.Notes.Add("Taking it up keeps its contents and fuel.");
            guide.Notes.Add("Handing it over leaves it standing and gives up the right to take it up.");
            guide.WhyNot = "you are not beside it";
        }

        const string GuardAssignmentInstructions = "Open that fixture's C menu. Check the coverage on Assign camp guard frame before choosing it.";

        /// <summary>What the ground must be, from the placement rules' own constants.</summary>
        static string GroundNeeds(PackableFixtureDefinition def)
        {
            var biomes = HeldPlaceZones.AllowedBiomes.Select(b => "the " + b).ToArray();
            string country = string.Join(", ", biomes.Take(biomes.Length - 1)) + " or " + biomes.Last();
            string location = $"Use unprotected surface ground in {country}. Stay off roads, at least {PlacementCheck.EdgeCells} cells from the area edge and more than {PlacementCheck.DoorStairReach} cells from doors, stairs and wells";
            if (def.GroundClass == PlacementCheck.IntakeGround)
                return "one mire pool with the other sides clear. You need to see the bank and all four sides. " + location;
            if (def.GroundClass == PlacementCheck.ShoreGround)
                return "open ground right beside water it can fish, such as a cascade basin. Keep the other sides clear. " + location;
            string ground = def.GroundClass == PlacementCheck.BareGround ? "bare ground with nothing growing on it" : "an empty spot on open ground";
            string sides = def.Solid ? "all eight surrounding cells" : "the four cells beside it";
            if (PlacementCheck.CompactKind(def.Kind))
                return ground + ". Check " + sides + " for obstacles. You can build against your panels or three visible stone walls in a row. Leave a working side open. "
                    + location + ". Your own doors can be closer. Leave the entrance clear";
            return ground + " with " + sides + " clear of solids and hazards. " + location;
        }

        void IDescribeUseRows.AddUseRows(Entity actor, Zone zone, InventoryActionList rows)
        {
            // These installed tools preview their work. The actual menu still offers camp actions.
            if ((Kind == CampKinds.PumpIntake || FishingKind || Kind == CampKinds.Trough)
                && ParentEntity?.GetPart<InstallablePart>()?.State == InstallablePart.Installed) return;
            AddActions(actor, zone, rows, retain: false);
            if (Kind == CampKinds.Guard) ParentEntity?.GetPart<FieldSiteDefensePart>()?.AddSparAction(actor, zone, rows);
        }

        void AddActions(Entity actor, Zone zone, InventoryActionList rows, bool retain, Cell worldToolCell = null)
        {
            HeldFixtureActions.AddActions(actor, ParentEntity, rows, worldToolCell);
            if (SupportsGuardAssignment) FieldSiteAssignments.AddActions(actor, ParentEntity, actor?.SpatialZone, rows);
            if (SupportsPickupPlan) FieldPickupPlanPart.AddActions(actor, ParentEntity, actor?.SpatialZone, rows);
            if (Kind == CampKinds.Bench)
                RouteWorkMenu.Rows(ParentEntity, actor, zone, rows, FreightBoxWork.Choices(this, actor, zone),
                    retain, producer: this);
            if (Kind == CampKinds.Box)
            {
                PeatWorksClayOrderPart.AddSupplyActions(actor, ParentEntity, actor?.SpatialZone, rows);
                PeatWorksClayOrderPart.At(zone)?.AddBoxPayment(actor, ParentEntity, zone, rows);
                PorterMealCache.AddActions(actor, ParentEntity, zone, rows);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, rows, RoadsideActions.Choices(actor, ParentEntity, zone),
                    retain, priority: 16, producer: this);
            }
            if (SupportsShelteredDrying)
                RouteWorkMenu.Rows(ParentEntity, actor, zone, rows, DryingChoices(actor, zone), retain);
        }

        internal IEnumerable<RouteWorkMenu.Entry> DryingChoices(Entity actor, Zone zone, Entity selected = null)
        {
            var owner = ParentEntity;
            var installation = owner.GetPart<InstallablePart>();
            var shade = owner.GetPart<ShadePart>();
            var render = owner.GetPart<RenderPart>();
            int installedAt = SetTick, placement = PlacementSerial;
            bool Ready() => owner.GetPart<PackableFixturePart>() == this && SupportsShelteredDrying
                && installation is { State: InstallablePart.Installed, Mode: InstallablePart.Portable }
                && installation.ParentEntity == owner && owner.GetPart<InstallablePart>() == installation
                && shade?.ParentEntity == owner && owner.GetPart<ShadePart>() == shade && shade.Radius >= 1
                && shade.Shading && shade.IntactCanopy()
                && render is { Visible: true } && render.ParentEntity == owner && owner.GetPart<RenderPart>() == render
                && installedAt >= 0 && SetTick == installedAt && PlacementSerial == placement
                && WorldResourceActions.Ground(owner, zone) && owner.GetPart<PhysicsPart>()?.Takeable == false
                && FairWeatherDryingPart.DryFooting(zone.GetEntityCell(owner), zone);
            return FairWeatherDryingPart.ChoicesAt(owner, actor, zone, Ready, underCover: true,
                coverName: "the awning", coveredPrefix: FairWeatherDryingPart.AwningPrefix, selected: selected);
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                AddActions(actor, PreparationActions.ZoneFor(e, actor), e.GetParameter<InventoryActionList>("Actions"),
                    retain: true, worldToolCell: e.GetParameter<Cell>("WorldToolCell"));
                return true;
            }
            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                var actor = e.GetParameter<Entity>("Actor"); var zone = e.GetParameter<Zone>("Zone");
                var transaction = e.GetParameter<InventoryTransaction>("InventoryTransaction");
                if (IsDryingCommand(command))
                {
                    e.Handled = RouteWorkMenu.Act(ParentEntity, e);
                    return !e.Handled;
                }
                if (Kind == CampKinds.Box && RoadsideActions.IsCommand(command)
                    || Kind == CampKinds.Bench && FreightBoxWork.IsCommand(command))
                {
                    e.Handled = RouteWorkMenu.Act(ParentEntity, e, producer: this);
                    return !e.Handled;
                }
                if (Kind == CampKinds.Box && PorterMealCache.IsCommand(command))
                {
                    e.Handled = PorterMealCache.TryAct(actor, ParentEntity, zone, command, transaction);
                    return !e.Handled;
                }
                if (Kind == CampKinds.Box && PeatWorksClayOrderPart.IsBoxPayout(command))
                {
                    e.Handled = PeatWorksClayOrderPart.At(zone)?.TakeBoxPayment(actor, ParentEntity, zone, command, transaction) == true;
                    return !e.Handled;
                }
                if (OwnsInventoryReceipt(command))
                {
                    e.Handled = FieldPickupPlanPart.IsCommand(command)
                        ? FieldPickupPlanPart.TryAct(actor, ParentEntity, zone, command, transaction)
                        : PeatWorksClayOrderPart.IsSupplyCommand(command)
                            ? PeatWorksClayOrderPart.TrySetSupply(actor, ParentEntity, zone, command, transaction)
                            : FieldSiteAssignments.TryAct(actor, ParentEntity, zone, command, transaction);
                    return !e.Handled;
                }
                if (!HeldFixtureActions.IsCommand(command)) return true;
                if (HeldFixtureActions.TryAct(actor, ParentEntity, this, zone, command, transaction)) { e.Handled = true; return false; }
                return true;
            }
            return true;
        }
    }
}
