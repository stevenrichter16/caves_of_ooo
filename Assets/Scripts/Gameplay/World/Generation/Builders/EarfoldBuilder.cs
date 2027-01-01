using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>One ground-level stage. The shelf and all the fittings are
    /// individual world owners. Removing one never uncovers a ghost barrier.</summary>
    internal sealed class EarfoldBuilder : IZoneBuilder
    {
        readonly int seed;
        public string Name => "Earfold";
        public int Priority => 1000;
        public EarfoldBuilder(int seed) => this.seed = seed;

        public bool BuildZone(Zone zone, EntityFactory factory, System.Random rng)
        {
            if (zone?.ZoneID != EarfoldPlan.ZoneID || zone.EntityCount != 0 || factory == null) return false;
            var wood = GrovelandsCompositionPlan.ForFloor(zone, seed);
            for (int y = 0; y < Zone.Height; y++)
            for (int x = 0; x < Zone.Width; x++)
            {
                var ground = BuilderSpawn.TryPlace(zone, factory, "Grass", x, y);
                if (ground == null) return false;
                if (x == 0 && y == 0 || x == Zone.Width - 1 && y == Zone.Height - 1)
                    ground.Properties[EarfoldPlan.FloorKey] = "1";

                char mark = EarfoldPlan.Mark(x, y);
                if (mark != '.' || x == 40 && y == 12 || x < 2 || x >= Zone.Width - 2 || y < 2 || y >= Zone.Height - 2)
                    zone.GenReservedCells.Add((x, y));

                if (mark == '.')
                {
                    if (EarfoldPlan.Plant(wood, x, y) && BuilderSpawn.TryPlace(zone, factory, "Tree", x, y) == null)
                        return false;
                    continue;
                }
                if (mark == '~')
                {
                    var source = BuilderSpawn.TryPlace(zone, factory, "GroveSeep", x, y);
                    if (source == null) return false;
                    // The forest source describes its sign. There isn't
                    // one here. Retain the well's ordinary volume readout.
                    if (source.GetPart<ExaminablePart>() is { } examine) examine.Text = "";
                    continue;
                }
                if (mark == '#')
                {
                    var lip = BuilderSpawn.TryPlace(zone, factory, "EarfoldShelf", x, y);
                    if (lip == null) return false;
                    // The gills provide small pools of light. Leave the
                    // intervening stretches, especially the east gate, dark.
                    if ((x,y) is (19,13) or (23,4) or (29,3) or (43,3) or (57,5)
                        or (64,6) or (11,19) or (58,18) or (39,21) or (43,9))
                        lip.AddPart(new LightSourcePart { Radius = 3, LightColor = "&Y", Intensity = 0.42f });
                    continue;
                }

                string floor = EarfoldPlan.Floor(mark);
                if (floor != null)
                {
                    var furnishing = BuilderSpawn.TryPlace(zone, factory, "EarfoldFloor", x, y);
                    if (furnishing == null) return false;
                    var render = furnishing.GetPart<RenderPart>();
                    render.DisplayName = floor;
                    if (mark is 'm' or 'o') render.RenderString = "o";
                    if (y == 11 && x is 35 or 42)
                        furnishing.AddPart(new LightSourcePart { Radius = 3, LightColor = "&C", Intensity = 0.28f });
                }
                string item = EarfoldPlan.Fixture(x, y);
                if (item != null)
                {
                    var prop = BuilderSpawn.TryPlace(zone, factory, "EarfoldFixture", x, y);
                    if (prop == null) return false;
                    var render = prop.GetPart<RenderPart>();
                    render.DisplayName = item;
                    if (mark == '*') { render.RenderString = "O"; render.ColorString = "&Y"; }
                    // A pair of gill tips on the crossbar, out of the cook's
                    // way. This is the awning's light and goes away with it.
                    if (mark == 'a' && x == 60 && y == 19)
                        prop.AddPart(new LightSourcePart { Radius = 3, LightColor = "&Y", Intensity = .36f });
                }
            }

            // Delay the cast until the entire set is installed. Nothing
            // random can occupy a seat, bed or the bare mat by the gill.
            int placed = 0;
            for (int y = 0; y < Zone.Height; y++)
            for (int x = 0; x < Zone.Width; x++)
            {
                char key = EarfoldPlan.Mark(x, y);
                string id = EarfoldPlan.Resident(key);
                if (id == null) continue;
                var home = zone.GetCell(x, y);
                if (home.BlocksMovement() || home.HasObjectWithTag("Creature")
                    || !(Free(x - 1, y) || Free(x + 1, y) || Free(x, y - 1) || Free(x, y + 1))) return false;
                var actor = BuilderSpawn.TryPlace(zone, factory, id, x, y);
                if (actor?.GetPart<BrainPart>() is not BrainPart brain || actor.HasPart<ConversationPart>()
                    || actor.HasPart<TraderPart>() || actor.HasPart<Storylets.QuestBeaconPart>()) return false;
                actor.Properties["SettlementId"] = zone.ZoneID;
                actor.Properties["ResidentId"] = id;
                actor.GetPart<RenderPart>().VisualFacing = EarfoldPlan.Facing(key);
                brain.Stay(x, y);
                ++placed;
            }
            return placed == 11;

            bool Free(int x, int y) => EarfoldPlan.Resident(EarfoldPlan.Mark(x, y)) == null &&
                zone.GetCell(x, y) is Cell c && !c.BlocksMovement() && !c.HasObjectWithPart<LiquidPoolPart>();
        }
    }
}
