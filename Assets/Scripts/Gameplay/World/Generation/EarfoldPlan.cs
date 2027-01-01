namespace CavesOfOoo.Core
{
    /// <summary>The shelf has one footprint. A letter is an actual home,
    /// a hash is one removable piece of the living wall. North is up.</summary>
    public static class EarfoldPlan
    {
        public const int WorldX = 7, WorldY = 5;
        public const string ZoneID = "Overworld.7.5.0", Profile = "Earfold";

        public static bool At(int x, int y) => x == WorldX && y == WorldY;
        public static bool Matches(string id, PointOfInterest poi) =>
            id == ZoneID && poi?.Type == POIType.Village && poi.Profile == Profile;
        public static bool Present(WorldMap map) => map?.GetBiome(WorldX, WorldY) == BiomeType.Grovelands
            && Matches(ZoneID, map.GetPOI(WorldX, WorldY));
        public static bool IsResident(Entity actor) =>
            actor != null && actor.HasTag("EarfoldResident")
            && actor.GetProperty("SettlementId") == ZoneID && actor.GetProperty("ResidentId") == actor.BlueprintName;

        // A saved floor mark separates the built site from an old Fruiting
        // Wall or a partial preview, even if every resident has gone.
        internal const string FloorKey = "EarfoldFloor";
        public static bool Built(Zone zone)
        {
            if (zone?.ZoneID != ZoneID) return false;
            bool Marked(int x, int y)
            {
                var objects = zone.GetCell(x, y).Objects;
                for (int i = 0; i < objects.Count; i++)
                    if (objects[i].BlueprintName == "Grass" && objects[i].GetProperty(FloorKey) == "1")
                        return true;
                return false;
            }
            return Marked(0, 0) || Marked(Zone.Width - 1, Zone.Height - 1);
        }

        static readonly string[] Rows =
        {
            "................................................................................", // 00
            "................................................................................", // 01
            "................................................................................", // 02
            "......................###############################...........................", // 03
            "...............##########..rrrh..#######.wwhbbbbhI.##########...................", // 04
            "............#####wwfffMff....................gg.........##########..............", // 05
            ".........#####...........................................hbb..########..........", // 06
            ".......####..............................................gg....bbh..####........", // 07
            "......###...................##################..............Tlllgg....####......", // 08
            ".....###................#####......-----#########.......................###.....", // 09
            ".....###wwV..........####..........==D==**=.....###.............................", // 10
            ".....###...........###.............========.......###...........................", // 11
            ".....###..........###...............................###.........................", // 12
            ".....##..........###o....nOn........................###.........................", // 13
            ".....##.ww.......###...............m.m.m......X....####...............#####.....", // 14
            "......###..........###...........##.............####...............#####........", // 15
            ".......###...........###..........###############...............#####...........", // 16
            "........###............##.P..........#######.................#####..............", // 17
            ".......tt####............................................######.................", // 18
            ".......t~.#####......................................######aaaaww...............", // 19
            "..........hh..####.............................########...ssAss.................", // 20
            "..........kkC....#############........W############.........gg..................", // 21
            "................................................................................", // 22
            "................................................................................", // 23
            "................................................................................", // 24
        };

        public static char Mark(int x, int y) =>
            (uint)x < Zone.Width && (uint)y < Zone.Height ? Rows[y][x] : ' ';

        // Order of the independent actor frames at the head of the sheet.
        internal const string Cast = "DPOITVMCAWX";
        internal static string Resident(char mark) => mark switch
        {
            'D' => "EarfoldDema",
            'P' => "EarfoldPell",
            'O' => "EarfoldOrrel",
            'I' => "EarfoldIlt",
            'T' => "EarfoldTav",
            'V' => "EarfoldVett",
            'M' => "EarfoldDrumMaker",
            'C' => "EarfoldCopyist",
            'A' => "EarfoldCook",
            'W' => "EarfoldWarden",
            'X' => "EarfoldPatron",
            _ => null
        };

        internal static EntityVisualFacing Facing(char mark) => mark switch
        {
            'O' or 'P' => EntityVisualFacing.East,
            'V' or 'C' or 'X' or 'I' => EntityVisualFacing.West,
            _ => EntityVisualFacing.South
        };

        // Walkable furnishings remain underneath their occupant if they move.
        public static string Floor(char mark) => mark switch
        {
            '=' or 'D' or '*' => "stage boards",
            'O' or 'n' => "low bench",
            'X' => "turned chair",
            'm' or 'o' => "straw mat",
            'M' or 'I' or 'A' or 'g' => "woven rug",
            _ => null
        };

        internal static string Fixture(int x, int y) => Mark(x, y) switch
        {
            '-' => "linen backdrop",
            '*' => "ivory drum",
            'w' => y switch { 10 => "drying linen", 14 => "patched screen", _ => "hanging cloth" },
            'f' => x >= 23 ? "unfinished drum" : "hide hoop",
            'r' => "prop bench",
            'b' => "recessed bed",
            'l' => x == 62 ? "carrying pole" : "canvas bundle",
            'k' => "copy desk",
            's' => "supper stall",
            'a' => "striped awning",
            'h' => "shelves",
            't' => "seep roots",
            _ => null
        };

        // The whole outer circuit stays open. Trees stand in loose groups
        // beyond the cloth, never on the three-wide neighboring approaches.
        static readonly (int x, int y)[] Fringe =
        {
            (3,4), (6,3), (10,3), (3,9), (3,16), (5,19), (4,21), (6,21),
            (67,3), (72,5), (75,3), (76,6), (76,16), (74,18), (76,21),
            (69,20), (66,21), (54,21)
        };

        internal static bool Plant(GrovelandsCompositionPlan wood, int x, int y)
        {
            if (x < 5 && System.Math.Abs(y - wood.WestY) <= 1 ||
                x > 73 && System.Math.Abs(y - wood.EastY) <= 1 ||
                y < 5 && System.Math.Abs(x - wood.NorthX) <= 1 ||
                y > 19 && System.Math.Abs(x - wood.SouthX) <= 1) return false;
            foreach (var tree in Fringe)
                if (tree.x == x && tree.y == y) return true;
            return false;
        }
    }
}
