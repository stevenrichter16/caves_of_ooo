using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>The surveyed strip is empty. Fixtures are lifted onto the
    /// two banks before anyone takes up their position beside a cart.</summary>
    internal sealed class BroadstepPlan : GroveVillage
    {
        internal const int WorldX = 1, WorldY = 7;
        internal const string ZoneID = "Overworld.1.7.0", Site = "Broadstep";
        internal BroadstepPlan() : base(WorldX,WorldY,ZoneID,Site,"broadstep","TRLGPNSCFD") { }

        static readonly string[] Rows =
        {
            "................................................................................", // 00
            "................................................................................", // 01
            "................................................................................", // 02
            "........................................................o.......................", // 03
            "..............................mmmmmmmm........o.................................", // 04
            "................................................................................", // 05
            "..............................q..T.....Lfff.....................................", // 06
            "......a........bbbb..mmmmmmmmm..................................................", // 07
            ".....w~w..bbbb.====.....R.......................................................", // 08
            "....a.....====.....P.jj.........................................................", // 09
            "..............G.hh.........N............................................o.......", // 10
            "................................................................................", // 11
            "....o...........................................................................", // 12
            "...............o.....................................................a..........", // 13
            "......................................................o............a............", // 14
            "................................................................kkk.............", // 15
            ".......................................................llllllll.................", // 16
            "............................................S.............C....Duu..............", // 17
            ".......................................o......llllllllu.........................", // 18
            "..................................................F.............................", // 19
            "............................o..............................rrr..................", // 20
            "......................................................rrr.......................", // 21
            "...................o............................................................", // 22
            "................................................................................", // 23
            "................................................................................", // 24
        };
        internal override char Mark(int x, int y) =>
            (uint)x < Zone.Width && (uint)y < Zone.Height ? Rows[y][x] : ' ';

        internal override string Resident(char key) => key switch
        {
            'T' => "BroadstepTovvi",
            'R' => "BroadstepRusk",
            'L' => "BroadstepLethi",
            'G' => "BroadstepGuest",
            'P' => "BroadstepPorter",
            'N' => "BroadstepNorth",
            'S' => "BroadstepSouth",
            'C' => "BroadstepCopyist",
            'F' => "BroadstepCook",
            'D' => "BroadstepTrader",
            _ => null
        };

        internal override string Floor(char key) => key == '=' ? "guest rug" : null;
        internal override string Fixture(int x, int y) => Mark(x,y) switch
        {
            'a' => "clump of folded moss",
            'b' => "turf sleeping alcove",
            'h' => "folded stretchers",
            'w' => "spring stone",
            'm' => y == 7 ? "axle repair barrow" : "sailmaker’s cart",
            'l' => y == 18 ? "wafer cart" : "pattern cart",
            'j' => "wheel jig",
            'q' => "cloth roll",
            'f' => "clearance rake",
            'o' => "broken column",
            'k' => "bearing barrow",
            'u' => "tied pack",
            'r' => "furled sail",
            _ => null
        };

        internal override bool Tall(char key) => key == 'o';
        internal override bool Overhang(int x,int y) => Mark(x,y) == '.' && Tall(Mark(x,y+1));
        internal override bool RaisedCanopy(char key) => key is 'b' or 'm' or 'l';
        internal override EntityVisualFacing Facing(char key) => key switch
        {
            'N' or 'R' or 'F' or 'L' => EntityVisualFacing.East,
            'S' or 'P' or 'C' or 'T' => EntityVisualFacing.West,
            _ => EntityVisualFacing.South
        };

        // Pixel centres in the lower 16 by 24 slice. The lantern hangs
        // two pixels above it. The renderer applies the deck lift.
        internal override (int x,int y) Lamp(int x,int y) => (x,y) switch
        {
            (28,7) or (31,4) or (52,18) or (56,16) => (8,-2),
            _ => default
        };

        internal override bool Plant(GrovelandsCompositionPlan wood, int x, int y)
        {
            return (x,y) is (3,4) or (6,3) or (8,5) or (11,3) or (15,3) or (20,2)
                or (3,10) or (6,12) or (9,14) or (24,2) or (42,2) or (50,2)
                or (75,11) or (72,13) or (76,14) or (74,17) or (71,18) or (68,20)
                or (64,21) or (57,22) or (35,21) or (33,22) or (24,22) or (41,22);
        }

        internal override bool Finish(Zone zone, EntityFactory factory) => zone.OpenBroadstep();
    }
}
