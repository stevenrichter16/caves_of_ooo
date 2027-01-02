namespace CavesOfOoo.Core
{
    /// <summary>Four families, four lengths of living cloth. A plank, a
    /// winding bench and a person have different collision even under one cover.</summary>
    internal sealed class LooseEndPlan : GroveVillage
    {
        internal const int WorldX=4, WorldY=8;
        internal const string ZoneID="Overworld.4.8.0", Site="LooseEnd";
        internal LooseEndPlan() : base(WorldX,WorldY,ZoneID,Site,"loose-end","EWYCFBPNHG") { }

        // Positions are also the key to Tools/Towns/loose-end.mjs.
        static readonly string[] Rows =
        {
            "................................................................................", // 00
            "................................................................................", // 01
            "................................................................................", // 02
            "................................................................................", // 03
            ".......aaaaaaaaaaaaaaaa....................F....................................", // 04
            ".......pbb=~..jEkk.bq=pssssssssssssssssssssssssssstttttt....rrrrrrrrrrrrr.......", // 05
            "................................................................................", // 06
            "................................................................................", // 07
            "............................................B.cccc..............................", // 08
            ".....aaaaaaaaaaaaaa.................................ooP.........................", // 09
            ".....pbq.ggj.Wll~.pssssssssssssssssssssssssssssssssssstttt.....rrrrrrrrrrrr.....", // 10
            "................................................................................", // 11
            "................................................................G...............", // 12
            "................................................................................", // 13
            "........aaaaaaaaaaaaaaa.........................................................", // 14
            "........p=~.bbg..Yjkk=pssssssssssssssssssssssssstttttt..N.rrrrrrrrrrrrrrr.......", // 15
            "................................................................................", // 16
            "................................................................................", // 17
            "......................................................H.........................", // 18
            "......aaaaaaaaaaaaaaaa..........................................................", // 19
            "......pjbb.=q~.Cdd.l.pssssssssssssssssssssssssssssstttttttttrrrrrrrrrrrrr.......", // 20
            "................................................................................", // 21
            "................................................................................", // 22
            "................................................................................", // 23
            "................................................................................", // 24
        };
        internal override char Mark(int x,int y) =>
            (uint)x<Zone.Width && (uint)y<Zone.Height ? Rows[y][x] : ' ';

        internal override string Resident(char key) => key switch
        {
            'E' => "LooseEndEska",
            'W' => "LooseEndWeaver",
            'Y' => "LooseEndOutfitter",
            'C' => "LooseEndCopyist",
            'F' => "LooseEndApprentice",
            'B' => "LooseEndCarter",
            'P' => "LooseEndWinder",
            'N' => "LooseEndNima",
            'H' => "LooseEndWrapper",
            'G' => "LooseEndWarden",
            _ => null
        };

        internal override string Floor(char key) => key switch
        {
            't' => "loose root lace",
            's' => "russet seam",
            '=' or 'E' or 'W' or 'C' or 'Y' => "woven rush mat",
            _ => null
        };

        internal override string Fixture(int x,int y) => Mark(x,y) switch
        {
            'a' => "striped loom shed",
            'p' => "bent ash post",
            'b' => "rolled bedding",
            'j' => "basket of hanks",
            'q' => "lentil bowls",
            'g' => "dye crock",
            'k' => y == 5 ? "mending bench" : "shears and chitin comb",
            'l' => "treadle loom",
            'd' => "pattern desk",
            'r' => "stretching frame",
            'o' => "upright bobbin",
            'c' => "yarn cart",
            _ => null
        };

        internal override bool Tall(char key) => key is 'a' or 'p' or 'r';
        internal override bool Overhang(int x,int y) =>
            Mark(x,y)=='.' && Mark(x,y+1) is 'a' or 'r' or 'c';
        internal override EntityVisualFacing Facing(char key) => key switch
        {
            'B' or 'N' or 'C' or 'E' or 'Y' or 'W' => EntityVisualFacing.East,
            'P' or 'H' or 'G' => EntityVisualFacing.West,
            _ => EntityVisualFacing.South
        };

        internal override (int x,int y) Lamp(int x,int y) => (x,y) switch
        {
            (16,4) or (14,9) or (19,14) or (16,19) => (8,17),
            _ => default
        };

        // Only forest at the corners. Leave room for any actual arrival.
        internal override bool Plant(GrovelandsCompositionPlan wood,int x,int y)
        {
            if (x<6 && System.Math.Abs(y-wood.WestY)<=1 ||
                x>73 && System.Math.Abs(y-wood.EastY)<=1 ||
                y<5 && System.Math.Abs(x-wood.NorthX)<=1 ||
                y>19 && System.Math.Abs(x-wood.SouthX)<=1) return false;
            return (x,y) is (4,3) or (8,2) or (15,2) or (24,3) or (3,6)
                or (66,2) or (73,3) or (76,4) or (58,2) or (3,14)
                or (6,22) or (12,22) or (17,22) or (3,21) or (24,21)
                or (61,22) or (71,22) or (75,20) or (76,16) or (76,11);
        }
    }
}
