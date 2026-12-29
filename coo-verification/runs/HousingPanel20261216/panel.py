import sys,pathlib
h=pathlib.Path(__file__).parent
files=[pathlib.Path(f) for f in (h/'owned').read_text().splitlines()]
test,pl,fx,pk,pp,obj,data,reader,effects,grey,art=files
src={f:f.read_text() for f in files}
def sub(f,a,b,n=1):
 assert src[f].count(a)>=n,(f,a)
 src[f]=src[f].replace(a,b,n)
def before(f,a,b):sub(f,a,b+a)
def after(f,a,b):sub(f,a,a+b)
cases=(h/'first-tests.cs.txt').read_text().replace('            var panel = Carry("TimberWallPanel");','            RevealPanelSite();\n            var panel = Carry("TimberWallPanel");').replace('            var box = Standing("CampBox", "west");','            RevealPanelSite();\n            var box = Standing("CampBox", "west");')
before(test,'        // ── placement hints', cases+'''        void RevealPanelSite()
        {
            foreach (var c in Zone.Cells) c.IsVisible = c.Explored = true;
        }

''')
before(obj,'    {\n      "Name": "CampGuard",','''    {
      "Name": "TimberWallPanel",
      "Inherits": "PhysicalObject",
      "Parts": [
        { "Name": "Render", "Params": [
          { "Key": "DisplayName", "Value": "timber wall panel" },
          { "Key": "RenderString", "Value": "#" },
          { "Key": "ColorString", "Value": "&y" },
          { "Key": "RenderLayer", "Value": "5" }
        ] },
        { "Name": "Physics", "Params": [
          { "Key": "Takeable", "Value": "true" },
          { "Key": "Solid", "Value": "false" },
          { "Key": "Weight", "Value": "1" }
        ] },
        { "Name": "Examinable", "Params": [
          { "Key": "Description", "Value": "Split boards pegged to two short feet. The pegs pull free with a twist." }
        ] },
        { "Name": "PackableFixture", "Params": [
          { "Key": "Kind", "Value": "timber-wall" }
        ] },
        { "Name": "Material", "Params": [
          { "Key": "MaterialID", "Value": "Wood" },
          { "Key": "Combustibility", "Value": "0.7" },
          { "Key": "MaterialTagsRaw", "Value": "Solid,Organic,Combustible" }
        ] },
        { "Name": "Thermal", "Params": [
          { "Key": "FlameTemperature", "Value": "400" },
          { "Key": "HeatCapacity", "Value": "1.5" }
        ] },
        { "Name": "Destructible", "Params": [
          { "Key": "HP", "Value": "12" },
          { "Key": "MaxHP", "Value": "12" }
        ] }
      ],
      "Stats": [],
      "Tags": [
        { "Key": "Item", "Value": "true" },
        { "Key": "Tier", "Value": "1" }
      ]
    },
''')
before(data,'    {\n      "Kind": "camp-bench",','''    {
      "Kind": "timber-wall",
      "Class": "Carried",
      "Blueprint": "TimberWallPanel",
      "Solid": true,
      "Structure": true,
      "GroundClass": "OpenGround",
      "Rounds": 1
    },
''')
before(pp,'        internal const string WoodenHoeRecipe','        internal const string PanelRecipe = "make_timber_wall";\n')
before(pp,'            new Recipe(WoodenHoeRecipe','            new Recipe(PanelRecipe, "SalvagedTimber", "TimberWallPanel", 1, false, "make timber wall panel · 1 timber", PackRecipeCategory.FieldSupplies),\n')
before(pp,'                    WoodenHoeRecipe => product.HasPart<HoePart>(),','''                    PanelRecipe => PackableFixturePart.IsStructure(product)
                        && product.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Weight: 1 }
                        && product.GetPart<DestructiblePart>() is { Gone: false, HP: > 0 }
                        && !product.HasTag("Solid") && !product.HasTag("Wall")
                        && !product.HasPart<InstallationMarkerPart>() && !product.HasPart<StackerPart>(),
''')
sub(pp,'id is GuardRecipe or','id is PanelRecipe or GuardRecipe or')
before(effects,'                "CampGuard" =>','                "TimberWallPanel" => "Set it down to block movement and sight. Take it up to carry it again.",\n')
sub(pk,'public bool Solid, ShelteredDrying;', 'public bool Solid, ShelteredDrying, Structure;')
after(pk,'        public bool Solid { get; }','\n        public bool Structure { get; }')
sub(pk,'Solid = row.Solid;', 'Solid = row.Solid; Structure = row.Structure;')
after(pk,'        public const string Guard = "camp-guard";','\n        public const string Wall = "timber-wall";')
before(pk,'        public string Kind = "";','''        // Physical structure is a capability of a fixture definition. A loose
        // panel never inherits the blocking tags of the standing structure.
        internal static bool IsStructure(Entity item)
            => item?.GetPart<PackableFixturePart>() is { } part
                && PackableFixtureRegistry.Get(part.Kind) is { Structure: true } def
                && def.Blueprint == item.BlueprintName;

''')
after(pk,'            bool pumpIntake = Kind == CampKinds.PumpIntake;','''
            if (def.Structure)
            {
                guide.How.Add(installed ? "Stand beside the wall and use Move or Take up. Pack up camp leaves it standing."
                    : "Use Set down on clear ground beside you. Dropping it leaves it loose.");
                guide.Limits.Add("Blocks movement and sight when standing. Leave a way around it.");
                return;
            }''')
before(reader,'                var marker = owners[i].GetPart<InstallationMarkerPart>();','                if (PackableFixturePart.IsStructure(owners[i])) continue;\n')
before(fx,'                case PlacementCheck.OpenNeighbours:', '''                case PlacementCheck.Passage: return "Leave a way around the wall and space to use nearby equipment.";
                case PlacementCheck.PanelLimit: return "Take up another wall panel before placing more here.";
                case PlacementCheck.OutOfSight: return "Choose a visible square beside you.";
''')
before(fx,'            // The label states the consequence plainly', '''            if (PackableFixturePart.IsStructure(fixture))
            {
                AddMoveRows(actor, fixture, zone, part, cell, actions);
                return;
            }
''')
sub(fx,'if (def == null || def.Class != PackableFixtureDefinition.Carried) continue;', 'if (def == null || def.Structure || def.Class != PackableFixtureDefinition.Carried) continue;',2)
sub(fx,'            var kits = CarriedKits(actor);','            if (def.Structure) return;\n            var kits = CarriedKits(actor);')
sub(fx,'cells. One action. All or none.";','cells. Walls stay up. One action. All or none.";')
after(fx,'            physics.Takeable = false; physics.Solid = def.Solid; kit.SetTag(OwnedTag, "true");','''
            if (def.Structure)
            {
                if (kit.HasTag("Solid") || kit.HasTag("Wall")) return Reject(actor, kit, command, PlacementCheck.State);
                tx.Do(() => { kit.SetTag("Solid"); kit.SetTag("Wall"); },
                    () => { kit.Tags.Remove("Wall"); kit.Tags.Remove("Solid"); });
                tx.AfterCommit(() => RefreshBoundary(zone));
            }''')
after(fx,'            tx.BeforeCommit(() => zone.GetEntityCell(kit) != target || !PlacementCheck.GroundReserved(target, kit));','''
            if (def.Structure)
                tx.BeforeCommit(() => zone.GetEntityCell(kit) == target && kit.HasTag("Solid") && kit.HasTag("Wall")
                    && IsPlayerHeld(kit) && zone.GetEntityCell(actor) == origin
                    && new PlacementCheck.PlacementBatch(WorldLocationContext.For(zone), zone, kit)
                        .Evaluate(x, y, def.Spec, kit).Ok);''')
before(fx,'        static bool TakeUp(Entity actor,', '''        static void RefreshBoundary(Zone zone)
        {
            zone.MarkDoorOcclusionChanged();
            ZoneRenderHooks.MarkFullDirty("Housing.Boundary");
        }

''')
after(fx,'            physics.Takeable = true; physics.Solid = false; fixture.Tags.Remove(OwnedTag);','''
            if (def.Structure)
            {
                if (!fixture.HasTag("Solid") || !fixture.HasTag("Wall")) return Reject(actor, fixture, command, PlacementCheck.State);
                string solid = fixture.GetTag("Solid"), wall = fixture.GetTag("Wall");
                tx.Do(() => { fixture.Tags.Remove("Solid"); fixture.Tags.Remove("Wall"); },
                    () => { fixture.SetTag("Solid", solid); fixture.SetTag("Wall", wall); });
                tx.AfterCommit(() => RefreshBoundary(zone));
            }''')
sub(fx,'            if (reserved)\\n                actions.AddDisabled'.replace('\\n','\n'), '            if (reserved)\n                actions.AddDisabled')
after(fx,'        static bool HandOver(Entity actor, Entity fixture, PackableFixturePart part, Zone zone, string command, InventoryTransaction tx)\n        {','\n            if (PackableFixturePart.IsStructure(fixture)) return Reject(actor, fixture, command, "stale-selection");')
before(fx,'            var camp = HeldWithin(zone, origin, PackUpReach); if (camp.Count < 2)', '            if (PackableFixturePart.IsStructure(trigger)) return Reject(actor, trigger, command, "stale-selection");\n')
before(art,'        internal bool TryResolveRememberedGantryWall(','''        // Reuse the existing planks illustration without assigning a town
        // identity or requiring the wall to have the town prop's other Parts.
        internal bool TryPanel(Zone zone, Entity owner, out Tile tile)
        {
            tile = null;
            if (disposed || owner?.SpatialZone != zone || !PackableFixturePart.IsStructure(owner)
                || owner.GetPart<RenderPart>()?.Visible != true || !owner.HasTag("Wall")
                || !Props.TryGet(GantryTimberBlueprint, "", out var row)) return false;
            tile = PropTile(row, VariantAt(zone, owner, row.Variants));
            return tile != null;
        }

''')
after(grey,'            bool wildNative = wild != null && wild.TryResolve(zone, owner, out wildArt);','''
            if (!fallback.Remembered && cell.IsVisible && owner?.HasTag("Wall") == true
                && PackableFixturePart.IsStructure(owner) && WildFaunaArt() is { } panels)
                wildNative = panels.TryPanel(zone, owner, out wildArt);''')
after(pl,'        public const int ZoneCap = 8, WorldCap = 32;', '''
        public const int PanelZoneCap = 48, PanelWorldCap = 192;
        public const string Passage = "keep-passage", PanelLimit = "panel-limit", OutOfSight = "out-of-sight";''')
after(pl,'            readonly Zone zone; readonly string zoneCode; readonly int zoneCount; readonly int worldCount;', '''
            readonly OverworldZoneManager world;
            readonly Entity stagedOwner;
            int? localPanels, totalPanels;
            bool AtPanelLimit(Entity panel)
            {
                localPanels ??= CountPanels(zone);
                totalPanels ??= world?.CachedZones.Values.Sum(CountPanels) ?? 0;
                int occupied = zone.GetEntityCell(panel) != null && IsHeld(panel) ? 1 : 0;
                return localPanels.Value - occupied >= PanelZoneCap || totalPanels.Value - occupied >= PanelWorldCap;
            }'''.replace('            readonly Entity stagedOwner;\n',''))
after(pl,'                this.zone = zone;','\n                world = manager;')
sub(pl,'zone.GetEntityCell(stagedFixture) != null && IsHeld(stagedFixture);','zone.GetEntityCell(stagedFixture) != null && IsHeld(stagedFixture) && !PackableFixturePart.IsStructure(stagedFixture);')
after(pl,'                var cell = zone.GetCell(x, y);\n                bool intake = spec.GroundClass == IntakeGround;', '''
                bool panel = PackableFixturePart.IsStructure(fixture);
                if (panel && !RouteWorkMenu.Visible(cell)) { result.Reasons.Add(OutOfSight); return result; }''')
sub(pl,'                    if (!NeighboursOpen(zone, x, y, spec.Solid, fixture, spec.GroundClass == ShoreGround, null)) result.Reasons.Add(OpenNeighbours);','''                    if (panel)
                    {
                        if (result.Ok && !KeepsAccess(zone, cell, fixture)) result.Reasons.Add(Passage);
                    }
                    else if (!NeighboursOpen(zone, x, y, spec.Solid, fixture, spec.GroundClass == ShoreGround, null))
                        result.Reasons.Add(OpenNeighbours);''')
sub(pl,'''                if (zoneCount >= ZoneCap) result.Reasons.Add(CapZone);
                if (worldCount >= WorldCap) result.Reasons.Add(CapWorld);''','''                if (panel)
                {
                    if (AtPanelLimit(fixture)) result.Reasons.Add(PanelLimit);
                }
                else
                {
                    if (zoneCount >= ZoneCap) result.Reasons.Add(CapZone);
                    if (worldCount >= WorldCap) result.Reasons.Add(CapWorld);
                }''')
sub(pl,'static bool BlocksWithoutCreatures(Cell cell, Entity self = null)','static bool BlocksWithoutCreatures(Cell cell, Entity self = null, bool besideWall = false)')
after(pl,'                if (o == null || o == self || o.HasTag("Creature")) continue;','\n                if (besideWall && PackableFixturePart.IsStructure(o) && IsHeld(o)) continue;')
sub(pl,'                    if (BlocksWithoutCreatures(n, self) || Hazard(zone, n, self)) return false;', '''                    bool compact = self?.GetPart<PackableFixturePart>()?.Kind is CampKinds.Box or CampKinds.Bench or CampKinds.Awning;
                    if (BlocksWithoutCreatures(n, self, compact) || Hazard(zone, n, self)) return false;
                    if (compact && n.Occupants.Any(o => PackableFixturePart.IsStructure(o)) && solid)
                        return KeepsAccess(zone, zone.GetCell(x, y), self) && NeighboursClearAroundBox(zone, x, y, self);''')
# Preserve every existing check for all neighbours including hazards and shore exceptions.
sub(pl,'''            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    // A non-solid fixture''','''            bool compact = self?.GetPart<PackableFixturePart>()?.Kind is CampKinds.Box or CampKinds.Bench or CampKinds.Awning;
            bool byPanel = false;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    // A non-solid fixture''')
sub(pl,'                    bool compact = self?.GetPart<PackableFixturePart>()?.Kind is CampKinds.Box or CampKinds.Bench or CampKinds.Awning;\n','')
sub(pl,'''                    if (compact && n.Occupants.Any(o => PackableFixturePart.IsStructure(o)) && solid)
                        return KeepsAccess(zone, zone.GetCell(x, y), self) && NeighboursClearAroundBox(zone, x, y, self);
                }
            return true;''','''                    if (compact && solid && n.Occupants.Any(PackableFixturePart.IsStructure)) byPanel = true;
                }
            return !byPanel || KeepsAccess(zone, zone.GetCell(x, y), self);''')
before(pl,'        internal static Entity FindPumpIntakeSource(','''        // Removing a traversable square must not split the paths that used it.
        // Treat the moved object as absent at its old site. Bound the search to
        // this work area and fail conservatively if the detour would leave it.
        static bool KeepsAccess(Zone zone, Cell target, Entity fixture)
        {
            const int radius = 8;
            bool Open(Cell cell) => cell != null && cell != target && !BlocksWithoutCreatures(cell, fixture)
                && !Hazard(zone, cell, fixture);
            var neighbours = new HashSet<Cell>();
            foreach (var (dx,dy) in Cardinal)
            {
                var cell = zone.GetCell(target.X + dx, target.Y + dy);
                if (Open(cell)) neighbours.Add(cell);
            }
            // A diagonal pocket can be a reachable exit too. Preserve each
            // approach, but require a walk around rather than a corner squeeze.
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                var cell = zone.GetCell(target.X + dx, target.Y + dy);
                if (cell == null || Hazard(zone, cell, fixture)) return false;
                foreach (var other in cell.Occupants)
                {
                    if (other == fixture) continue;
                    if (LocalPorterReservationPart.Blocks(other)) return false;
                    if (other.HasPart<PackableFixturePart>() && IsHeld(other)
                        && !PackableFixturePart.IsStructure(other)
                        && !Cardinal.Any(d => Open(zone.GetCell(cell.X + d.dx, cell.Y + d.dy)))) return false;
                }
                if (Open(cell)) neighbours.Add(cell);
            }
            if (neighbours.Count == 0) return false;
            var queue = new Queue<Cell>();
            var visited = new HashSet<Cell>();
            var start = neighbours.First();
            visited.Add(start);
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                neighbours.Remove(cell);
                if (neighbours.Count == 0) return true;
                foreach (var (dx, dy) in Cardinal)
                {
                    int x = cell.X + dx, y = cell.Y + dy;
                    if (Math.Abs(x - target.X) > radius || Math.Abs(y - target.Y) > radius) continue;
                    var next = zone.GetCell(x, y);
                    if (next != null && visited.Add(next) && Open(next)) queue.Enqueue(next);
                }
            }
            return false;
        }

''')
before(pl,'        /// <summary>Standing fixtures the player holds in one zone', '''        static int CountPanels(Zone zone)
            => zone.GetReadOnlyEntitiesWithPart<InstallationMarkerPart>().Count(e => IsHeld(e) && PackableFixturePart.IsStructure(e));

''')
sub(pl,'if (IsHeld(owners[i])) n++;','if (IsHeld(owners[i]) && !PackableFixturePart.IsStructure(owners[i])) n++;')
for f in files:
 assert src[f]!=f.read_text(),f
for f in files: f.write_text(src[f])
