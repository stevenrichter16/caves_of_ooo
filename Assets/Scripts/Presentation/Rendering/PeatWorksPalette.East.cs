namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Adder=QuayEnd, ReedFrog=Adder+1, Dew=ReedFrog+1, Log=Dew+1, Bag=Log+1;
        private const int EastEnd=Bag+1;

        private sealed partial class Painter
        {
            // The coiled diagonal, wide low crouch and open fan stay distinct
            // at a distance, even when all three share a wet green bank.
            private void DrawEast()
            {
                Field(Adder,
                    ".........#####..",
                    ".......##mmmgl#.",
                    "......#wgl#hgg#.",
                    "......#hh#ggsl#.",
                    ".......##ccsl#..",
                    "......r..#hlg#..",
                    ".....r.r.#hlg#..",
                    ".........#oggs#.",
                    "....#####.#hhl#.",
                    "...#glhog#.#og#.",
                    "..#mhgshgg#glg#.",
                    "..#ls###ss#mls#.",
                    ".#glggohggmhs#..",
                    ".#ssggoohggs#.#m",
                    "..###sssss##glg#",
                    ".....##ggohgs##.",
                    ".......######...");
                Field(ReedFrog,
                    "...###....###...",
                    "..#mhg#..#mhg#..",
                    "..#h#w####h#w#..",
                    "..#o#ogmmgo#o#..",
                    "..#lmggffggml#..",
                    ".#sgg#gggg#ggs#.",
                    "#mls########slm#",
                    "#glshhwwwchhslg#",
                    "#sgflhcccchlfgs#",
                    ".#gs#ggllgg#sg#.",
                    "..##lg####gl##..",
                    ".mm##m#..#m##mm.");
                Field(Dew,
                    ".........##.....",
                    "........#wr#....",
                    "...##...#rr#....",
                    "..#wr#..#ro#....",
                    "..#rr#...#l#....",
                    "..#ro#..#fl#..#.",
                    "...#fl#.#hg#.#wr",
                    ".##.#lf##hg##rrr",
                    "#wr##lh#lf##oro#",
                    "#rr#.#g#lg#fl##.",
                    "#ro#.#l#lf#hg#..",
                    ".#fl##gfgl#lg#..",
                    ".#lhg#lro#lg#.#m",
                    "..#lg#ror#gm##fg",
                    "mf#gg#rrr#gmflg#",
                    "#lgfm#whro#gg#..",
                    ".###lg#rr#lg#mm#",
                    ".#mgfgg##gfgffs#",
                    "#gg#ssgfgs###s#.",
                    "...##s##s##.....");
                Field(Log,
                    ".........#####..",
                    ".......##fffgl#.",
                    ".....##lmgfglbb#",
                    "...##mfgglbbcds#",
                    "..#fgllbbccbdss#",
                    ".#gglbcbbdbbbs#.",
                    ".#cchc#ddbddds#.",
                    "#hcbbc#bbbbds#..",
                    "#cb###b#ddds#...",
                    "#b##sd#cbbs#....",
                    "#db###b#ss#.....",
                    ".#bdbbd#sg......",
                    ".g####sgf.......");
                // A raised lip of end grain surrounds a dark, broken heart.
                // Stock stays private until someone actually opens the log.
                Field(ChoirLog,
                    "....###.........",
                    "..##lfg##..##...",
                    ".#mffgglf##bg#..",
                    "#lggbclggfgcd#..",
                    "#gbccbbcfggbg##.",
                    "#dcbbdbbbccchc#.",
                    "#bdbbbddchcccbc#",
                    ".#dbddbchd###dc#",
                    ".#sdbbdcb####db#",
                    "..#sddbcb###sdb#",
                    "...##sdcbdsddc#.",
                    "....g##dbbcbb#..",
                    "...lfgg########.",
                    ".....ggs#..gg...");
                Field(Bag,
                    "....##..###.....",
                    "....#b##hc#.....",
                    "....#chcbb#.....",
                    ".....#ddd#......",
                    "....#hwwhh##....",
                    "....#bcbbd#h#...",
                    "...#chcbdb##....",
                    "..#hccbdbbb#....",
                    "..#ccbbbbbbd#...",
                    ".#hccbbbbdbb#...",
                    ".#ccbbbdddbbd#..",
                    ".#hccbbddbbbd#..",
                    ".#bcbbbdbbbdd#..",
                    ".#dbbbbbdddd#...",
                    "..#ddddddss#....",
                    "...########.....");
            }

            private void Field(int slot,params string[] rows)
            {
                Start(slot,0);
                Shadow();
                for (int y=0;y<rows.Length;y++)
                for (int x=0;x<rows[y].Length;x++)
                {
                    char mark=rows[y][x];
                    if (mark=='.') continue;
                    int color=mark switch {
                        'w'=>0xfff8cb, 'h'=>dusk?0xffda82:0xffdf83, 'o'=>0xe08434,
                        'm'=>dusk?0x99ebca:0xb9f58b, 'l'=>dusk?0x52a9a1:0x5ab982,
                        'g'=>dusk?0x29616b:0x306d58, 's'=>dusk?0x1b293f:0x20343a,
                        'f'=>dusk?0x8ab473:0x99c54c, 'r'=>dusk?0xff575b:0xe33849,
                        'c'=>dusk?0xd5925e:0xe4aa62, 'b'=>dusk?0x925450:0xaa633d,
                        'd'=>dusk?0x573341:0x623a35,
                        // Cool iron and worn brass from the interrupted smithy.
                        'H'=>dusk?0xb7d8cd:0xebe8c8, 'I'=>dusk?0x7194a7:0x98a8b5,
                        'G'=>dusk?0x475c77:0x616679, 'S'=>dusk?0x252a43:0x343340,
                        'W'=>dusk?0xb77557:0xcb833e, 'Y'=>dusk?0xd79469:0xedaa57,
                        _=>Ink
                    };
                    Dot(x,H-1-rows.Length+y,color);
                }
            }
        }
    }
}
