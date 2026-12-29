from pathlib import Path
r=Path(__file__).parent
t,registry,fx,pl,pk,reader,obj,data,sill,cat=map(Path,(r/'owned').read_text().splitlines())
s={p:p.read_text() for p in (t,registry,fx,pl,pk,reader,obj,data,sill,cat)}
def edit(p,a,b,count=1):
 assert s[p].count(a)==count,(p,a,s[p].count(a))
 s[p]=s[p].replace(a,b)
def before(p,a,b):edit(p,a,b+a)
def after(p,a,b):edit(p,a,a+b)
before(t,'        // Matched wild surface, same movement and occlusion queries as actual play.',(r/'first-tests.cs.txt').read_text())
edit(t,'CampBlueprints.Concat(new[] { "TimberWallPanel" })','CampBlueprints.Concat(new[] { "TimberWallPanel", "HingedTimberDoor" })')
edit(t,'if (blueprint == "TimberWallPanel")','if (blueprint is "TimberWallPanel" or "HingedTimberDoor")',2)
edit(t,'                Assert.True(Zone.GetCell(AX + 1, AY + 1).IsWall());','''                Assert.AreEqual(blueprint == "TimberWallPanel", Zone.GetCell(AX + 1, AY + 1).IsWall());''')
edit(registry,'CampKinds.Chest, CampKinds.Wall }','CampKinds.Chest, CampKinds.Wall, CampKinds.Door }')
a=s[obj].index('    {\n      "Name": "TimberWallPanel"')
b=s[obj].index('\n    },',a)+7
door=s[obj][a:b].replace("TimberWallPanel","HingedTimberDoor").replace("timber wall panel","hinged timber door").replace('timber-wall','timber-door').replace('Split boards pegged to two short feet. The pegs pull free with a twist.', 'Two wooden uprights hold a door on braided cord hinges.').replace('"Value": "#"','"Value": "]"').replace('"Key": "Weight", "Value": "1"', '"Key": "Weight", "Value": "2"')
s[obj]=s[obj][:a]+door+'\n'+s[obj][a:]
before(data,'    {\n      "Kind": "timber-wall"', '''    {
      "Kind": "timber-door",
      "Class": "Carried",
      "Blueprint": "HingedTimberDoor",
      "Solid": false,
      "Structure": true,
      "Doorway": true,
      "GroundClass": "OpenGround",
      "Rounds": 1
    },
''')
edit(pk,'public bool Solid, ShelteredDrying, Structure;', 'public bool Solid, ShelteredDrying, Structure, Doorway;')
after(pk,'public bool Structure { get; }','\n        public bool Doorway { get; }')
after(pk,'Structure = row.Structure;', ' Doorway = row.Doorway;')
before(pk,'                if (def.Class == PackableFixtureDefinition.Carried && def.Solid', '''                if (def.Doorway && (!def.Structure || def.Solid || def.Class != PackableFixtureDefinition.Carried
                    || probe?.GetPart<PhysicsPart>() is not { Takeable: true, Solid: false }
                    || probe.HasPart<DoorPart>() || probe.HasTag("Wall") || probe.HasTag("Solid")))
                    errors.Add("P11 " + def.Kind + ": a doorway requires a loose, nonblocking structural kit");
''')
after(pk,'public const string Wall = "timber-wall";','\n        public const string Door = "timber-door";')
before(pk,'        public string Kind = "";','''        internal static bool IsDoorway(Entity item) => IsStructure(item)
            && PackableFixtureRegistry.Get(item.GetPart<PackableFixturePart>().Kind).Doorway;

''')
before(pk,'            if (def.Structure)\n            {\n                guide.How', '''            if (def.Doorway)
            {
                guide.How.Add(installed ? "Stand beside the door and press C to open or close it. Clear the doorway before moving it."
                    : "Set it down on clear ground with a path through both sides. It starts open.");
                guide.Limits.Add("A closed door blocks movement and sight. Remove any brace before taking it up.");
                return;
            }
''')
before(reader,'            if (def.Structure)\n', '''            if (def.Doorway)
                return fixture.GetPart<DoorPart>() is DoorPart door
                    ? (door.IsClosed ? "Closed. Blocks movement and sight." : "Open. Keep the doorway clear to close it.")
                    : "Loose door. Set it down to fit the frame.";
''')
edit(fx,'Walls stay up.', 'Walls and doors stay up.')
before(fx,'                case PlacementCheck.PoiZone:', '''                case PlacementCheck.DoorAccess: return "Leave a clear way through both sides of the door.";
                case DoorBusy: return "Clear the doorway and remove any brace first.";
''')
before(fx,'        public static string Reason(string code)\n','''        const string DoorBusy = "occupied-doorway";
        static bool ObstructedDoor(Entity fixture, Zone zone, Cell cell)
            => PackableFixturePart.IsDoorway(fixture) && (cell == null
                || fixture.GetPart<DoorPart>() is not DoorPart door || !string.IsNullOrEmpty(door.OwnerId)
                || fixture.HasPart<LockPart>() || DoorBraceActions.Blocked(fixture, zone)
                || cell.Occupants.Any(e => e != fixture && !DoorPart.IsBareGround(e)));

''')
before(fx,'            bool reserved = IsReservedCampBox(fixture);','''            if (ObstructedDoor(fixture, zone, cell))
            {
                actions.AddDisabled("TakeUpFixture", "take up", DoorBusy, Reason(DoorBusy), '\\0', 22);
                actions.AddDisabled("MoveFixture", "move", DoorBusy, Reason(DoorBusy), 'm', 2);
                return;
            }
''')
before(fx,'            if (IsReservedCampBox(fixture)) { code = PickupReserved;', '''            if (ObstructedDoor(fixture, zone, cell)) { code = DoorBusy; return false; }
''')
edit(fx,'            physics.Takeable = false; physics.Solid = def.Solid; kit.SetTag(OwnedTag, "true");','''            physics.Takeable = false; physics.Solid = def.Solid; kit.SetTag(OwnedTag, "true");
            DoorPart fitted = null;''')
edit(fx,'''                tx.Do(() => { kit.SetTag("Solid"); kit.SetTag("Wall"); },
                    () => { kit.Tags.Remove("Wall"); kit.Tags.Remove("Solid"); });''','''                if (def.Doorway)
                {
                    if (def.Solid || kit.HasPart<DoorPart>() || kit.HasPart<LockPart>() || kit.GetPart<RenderPart>() is not RenderPart render)
                        return Reject(actor, kit, command, PlacementCheck.State);
                    string looseGlyph = render.RenderString;
                    fitted = new DoorPart { IsOpen = true, QuarterTurns = PlacementCheck.DoorAxis(zone, target, kit, origin) };
                    tx.Do(() => kit.AddPart(fitted), () => { kit.RemovePart(fitted); render.RenderString = looseGlyph; });
                }
                else
                    tx.Do(() => { kit.SetTag("Solid"); kit.SetTag("Wall"); },
                        () => { kit.Tags.Remove("Wall"); kit.Tags.Remove("Solid"); });''')
edit(fx,'zone.GetEntityCell(kit) == target && kit.HasTag("Solid") && kit.HasTag("Wall")','''zone.GetEntityCell(kit) == target
                    && (def.Doorway ? kit.GetPart<DoorPart>() == fitted && !fitted.IsClosed && !physics.Solid
                            && !kit.HasTag("Wall") && !kit.HasTag("Solid") && !ObstructedDoor(kit, zone, target)
                        : kit.HasTag("Solid") && kit.HasTag("Wall"))''')
before(fx,'            WatchCampBoxReservation(fixture, tx);\n            if (CarriedStorage.', '''            if (ObstructedDoor(fixture, zone, cell)) return Reject(actor, fixture, command, DoorBusy);
''')
edit(fx,'''                if (!fixture.HasTag("Solid") || !fixture.HasTag("Wall")) return Reject(actor, fixture, command, PlacementCheck.State);
                string solid = fixture.GetTag("Solid"), wall = fixture.GetTag("Wall");
                tx.Do(() => { fixture.Tags.Remove("Solid"); fixture.Tags.Remove("Wall"); },
                    () => { fixture.SetTag("Solid", solid); fixture.SetTag("Wall", wall); });''','''                if (def.Doorway)
                {
                    var door = fixture.GetPart<DoorPart>();
                    var render = fixture.GetPart<RenderPart>();
                    if (door == null || render == null) return Reject(actor, fixture, command, PlacementCheck.State);
                    string oldGlyph = render.RenderString;
                    tx.Do(() => { fixture.RemovePart(door); render.RenderString = "]"; },
                        () => { fixture.AddPart(door); render.RenderString = oldGlyph; });
                }
                else
                {
                    if (!fixture.HasTag("Solid") || !fixture.HasTag("Wall")) return Reject(actor, fixture, command, PlacementCheck.State);
                    string solid = fixture.GetTag("Solid"), wall = fixture.GetTag("Wall");
                    tx.Do(() => { fixture.Tags.Remove("Solid"); fixture.Tags.Remove("Wall"); },
                        () => { fixture.SetTag("Solid", solid); fixture.SetTag("Wall", wall); });
                }''')
after(pl,'        public const string Passage =', '') 
before(pl,'        public const string Passage =','        public const string DoorAccess = "door-access";\n')
edit(pl,'''                        if (result.Ok && !KeepsAccess(zone, cell, fixture)) result.Reasons.Add(Passage);''','''                        if (result.Ok && PackableFixturePart.IsDoorway(fixture))
                        {
                            if (!FitsDoor(zone, cell, fixture)) result.Reasons.Add(DoorAccess);
                        }
                        else if (result.Ok && !KeepsAccess(zone, cell, fixture)) result.Reasons.Add(Passage);''')
edit(pl,'if (NearStairsDoorsWell(zone, x, y))','if (NearStairsDoorsWell(zone, x, y, panel || Compact(fixture)))')
edit(pl,'static bool NearStairsDoorsWell(Zone zone, int x, int y)','static bool NearStairsDoorsWell(Zone zone, int x, int y, bool allowHomeDoor)')
edit(pl,'if (e.HasPart<DoorPart>() || e.HasPart<StairsUpPart>() || e.HasPart<StairsDownPart>() || e.HasPart<WellPart>()) return true;', '''if (e.HasPart<StairsUpPart>() || e.HasPart<StairsDownPart>() || e.HasPart<WellPart>()
                            || e.HasPart<DoorPart>() && !(allowHomeDoor && HomeDoor(e))) return true;''')
edit(pl,'bool compact = self?.GetPart<PackableFixturePart>()?.Kind is CampKinds.Box or CampKinds.Chest or CampKinds.Bench or CampKinds.Awning;', 'bool compact = Compact(self);')
before(pl,'        static bool NeighboursOpen(','''        static bool Compact(Entity item) => item?.GetPart<PackableFixturePart>()?.Kind
            is CampKinds.Box or CampKinds.Chest or CampKinds.Bench or CampKinds.Awning;

        static bool HomeDoor(Entity item) => PackableFixturePart.IsDoorway(item) && IsHeld(item)
            && item.GetPart<DoorPart>() is { } door && string.IsNullOrEmpty(door.OwnerId)
            && !item.HasPart<LockPart>() && !item.HasPart<MorrowfastDoorPart>() && !item.HasPart<SealedLibraryBarrierPart>();

        // Fitting an open frame keeps the threshold traversable. A wall would
        // remove the square entirely, so its detour test is inappropriate here.
        static bool Approach(Zone zone, int x, int y, Entity self, Cell excluded)
        {
            var cell = zone.GetCell(x, y);
            return cell != excluded && RouteWorkMenu.Visible(cell) && !BlocksWithoutCreatures(cell, self)
                && !Hazard(zone, cell, self, groundPreview: true);
        }

        static bool AxisFree(Zone zone, Cell cell, int axis, Entity self, Cell excluded = null)
        {
            int dx = axis & 1, dy = 1 - dx;
            return Approach(zone, cell.X + dx, cell.Y + dy, self, excluded)
                && Approach(zone, cell.X - dx, cell.Y - dy, self, excluded);
        }

        internal static int DoorAxis(Zone zone, Cell cell, Entity self, Cell from)
        {
            int preferred = from.Y == cell.Y ? 1 : 0;
            return AxisFree(zone, cell, preferred, self) ? preferred : 1 - preferred;
        }

        static bool FitsDoor(Zone zone, Cell cell, Entity self)
        {
            if (cell.Occupants.Any(e => e != self && !DoorPart.IsBareGround(e))) return false;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                var neighbour = zone.GetCell(cell.X + dx, cell.Y + dy);
                if (Hazard(zone, neighbour, self) || neighbour.Occupants.Any(o => o != self && LocalPorterReservationPart.Blocks(o)))
                    return false;
            }
            return AxisFree(zone, cell, 0, self) || AxisFree(zone, cell, 1, self);
        }

''')
after(pl,'                    if (LocalPorterReservationPart.Blocks(other)) return false;','''
                    if (HomeDoor(other) && !AxisFree(zone, cell, 0, fixture, target)
                        && !AxisFree(zone, cell, 1, fixture, target)) return false;''')
before(sill,'        public bool TryResolveForeground(Zone zone, int x, int y, Entity owner, out Tile tile)', '''        internal Tile HomeDoorTile(DoorPart door)
            => !disposed && envelope != null && door != null
                ? envelope[16 + (door.QuarterTurns & 1) * 2 + (door.IsClosed ? 0 : 1)] : null;

''')
edit(cat,'''            if (!FlatPixelSillEnvelopeCatalog.IsSupportedZone(zone)) return null;''','''            if (!FlatPixelSillEnvelopeCatalog.IsSupportedZone(zone)) return null;
            return EnvelopeArt();
        }

        private FlatPixelSillEnvelopeCatalog EnvelopeArt()
        {''')
after(cat,'''            if (wildNative) art = wildArt;''','''
            if (!fallback.Remembered && cell.IsVisible && owner?.GetPart<DoorPart>() is DoorPart hinge
                && owner.SpatialZone == zone && owner.GetPart<RenderPart>()?.Visible == true
                && PackableFixturePart.IsDoorway(owner) && EnvelopeArt()?.HomeDoorTile(hinge) is Tile homeDoor)
            {
                art = homeDoor;
                wildNative = true;
            }''')
import json
for p in (obj,data):json.loads(s[p])
for p,x in s.items():p.write_text(x)
