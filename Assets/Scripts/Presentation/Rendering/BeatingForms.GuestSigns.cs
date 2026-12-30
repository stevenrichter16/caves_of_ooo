namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // All three signs share the same low baseline. The cloth
        // on the pole repeats the three stitches in the host's sash.
        internal void GuestSign(int n)
        {
            Clear();
            string[] pixels=n switch
            {
                // Cross staff and heavy goats' hair. The straight warp at
                // x=3 and both copper ties are rigid. Only the cut end flies.
                0 => new[]
                {
                    "...#............",
                    "..#w#...........",
                    "..#b#...........",
                    ".##w#########...",
                    "..#kHHHHHkk##...",
                    ".#w#SSSBBSSBB#..",
                    "..#kBBDDBBBBD#..",
                    "..#bDBDDDBBDDD#.",
                    "..#bDDDDDDDD##..",
                    "..#kDDkDkDkD#...",
                    "..#bDBDDDDDDD#..",
                    "..#bDBDDBBDDD#..",
                    ".#kwDDDBBDBD###.",
                    "..#b#DDDD###.##.",
                    "..#k#D###..#..#.",
                    "..#b##..........",
                    "..#b#...........",
                    "..#b#...........",
                    "..#k#...........",
                    "..#b#...........",
                    ".##b##..........",
                    "..####oo........",
                    "................",
                    "................"
                },
                // Cap and scarf, cup carried open. Eyes match the town
                // host at (6,7) and (10,7) for the shared blink.
                1 => new[]
                {
                    "................",
                    ".....######.....",
                    "....#kkbbbb#....",
                    "...#kbbboobo#...",
                    "...#booooooo#...",
                    "..#wwkkwkkkwk#..",
                    "..#k#ooooooo#...",
                    "..#k#owbbowb#...",
                    ".#kH#bbHbbbo#...",
                    ".#HDD#ooboo#....",
                    ".#DBSS####BD#...",
                    "..##BSkkSBD##...",
                    "..#H#BSB##wwwk#.",
                    ".#wk#kBDDb#H##..",
                    ".#kHDH#kDkbb#...",
                    ".#kH#HkDBB##....",
                    "..###BkBDD#.....",
                    "..#DBSSkBBD#....",
                    "..#kBBDBBDS#....",
                    "..##kk#DDkk#....",
                    "...#bb####b#....",
                    "..#bo#..#obH#...",
                    "..####..#####...",
                    "................"
                },
                // One crooked hauling beam. Show the stone collar in front
                // of the rope and the visible water low down the shaft.
                _ => new[]
                {
                    "................",
                    "................",
                    "................",
                    "..........###...",
                    "..########bk#...",
                    ".#HkkkwwHHoo#...",
                    ".#booo##o##b#...",
                    ".#b#..#H#.......",
                    ".#b#..#H#.......",
                    ".#b####k#####...",
                    "##H#kw#H#kwkk#..",
                    "#b#k###H####kH#.",
                    "#b##dd#H#ddd#k#.",
                    "#bo#dt#b#ttd#H#.",
                    "#kH##taaaat##kH#",
                    "#bHkk######kwkk#",
                    ".#bkkkwkkwwkkH#.",
                    ".#H#bbH#bbHb#b#.",
                    ".#bbbbo#Hbbbbb#.",
                    "..#booHbbbooH#..",
                    "...##booob###...",
                    "....######oo....",
                    "................",
                    "................"
                }
            };
            for(int y=0;y<pixels.Length;y++)
            for(int x=0;x<pixels[y].Length;x++)
                P(x,y,pixels[y][x] switch
                {
                    '#'=>Hair,'D'=>Fold,'B'=>Warp,'S'=>Slate,
                    'w'=>0xfff0c8,'k'=>0xe6b272,'H'=>0xb77949,
                    'b'=>0x905038,'o'=>0x64342d,
                    'd'=>0x122338,'t'=>0x246474,'a'=>0x62c2b6,_=>0
                });
        }
    }
}
