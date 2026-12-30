namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Dorsal view, splayed toes, two dark bands and a single tapered
        // tail. Keep the palette of the existing sixteen-pixel animal.
        // The warm mouth opens only on the reach. Face right, north first.
        void Scales(int x,int y,bool down,params string[] rows)
        {
            for(int j=0;j<rows.Length;j++)
            for(int i=0;i<rows[j].Length;i++)
            {
                int ink=rows[j][i] switch
                {
                    '#'=>0x161b18,'b'=>0x605030,'t'=>0x967c40,'g'=>0xe2ba50,
                    '+'=>0xffe598,'r'=>0xd56149,_=>0
                };
                if(ink!=0)P((width-16)/2+x+i,(height-24)/2+(down?23-y-j:y+j),ink);
            }
        }

        internal void SnapAt(int dx,int dy,int phase,bool through)
        {
            Clear();
            bool down=dy>0,closing=phase==2,side=dx!=0;
            if(phase is 0 or 3)
            {
                if(!side)
                {
                    if(phase==0)
                        Scales(0,6,down,
                            ".......##.......",
                            "......#gg#......",
                            ".....#bttb#.....",
                            ".#...#+bb+#...#.",
                            ".##..#tggt#..##.",
                            "..##.#bttb#.##..",
                            "...##tggggt##...",
                            "....#bttttb#....",
                            "..###tggggt###..",
                            ".##..#tbbt#..##.",
                            ".#....#tt#....#.",
                            ".......#tb#.....",
                            "........##t#....",
                            "..........###...");
                    else
                        Scales(0,4,down,
                            ".......##.......",
                            "......#tt#......",
                            ".#....#gb#....#.",
                            ".##..#bttb#..##.",
                            "..###tggggt###..",
                            ".....#bttb#.....",
                            ".....#tggt#.....",
                            "....#bgggb#.....",
                            "..###tbbbt###...",
                            ".##..#tgt#..##..",
                            ".#....#tt#...#..",
                            ".......#tb#.....",
                            "........#tt#....",
                            "..........#t##..",
                            "...........###..");
                    return;
                }
                if(phase==0)
                    Scales(1,6,down,
                        "....#.....##...",
                        "....#....#..##.",
                        "....##.##..###.",
                        "....#t#..##gt##",
                        "....#bg##g+gt##",
                        "..##tggtbgtbrr.",
                        ".##.bttggt#.##.",
                        ".#.#tgbbt##....",
                        "..##tggt##.#...",
                        ".##.#bb#...###.",
                        ".#..#tb#.......",
                        "...#tb#........",
                        "..#tb#.........",
                        ".###...........");
                else
                    Scales(1,4,down,
                        ".........#.....",
                        ".....##..##....",
                        "..#..#..#gt##..",
                        "..##.#.#b+tt#..",
                        "...###tgggt#...",
                        "....#tbttb##...",
                        "...#bgggt#.##..",
                        "...#tgbbt#..##.",
                        ".###tggt##.....",
                        "##..#bb#.##....",
                        "....#tt#..##...",
                        "....#tb#.......",
                        ".....#tb#......",
                        "......#tt##....",
                        "........###....");
                return;
            }

            if(dy==0) SnapAcross(closing,through);
            else if(!side) SnapAhead(down,closing,through);
            else SnapSlant(down,closing,through);
        }

        void SnapAcross(bool close,bool through)
        {
            int d=(through?2:0)-(close?1:0);
            // The hocks push against the same patch of sand. A checked
            // jaw falls short even when the foreleg is fully extended.
            Scales(0,8,false,
                ".....##....",
                "....#..##..",
                "....#.#tt##",
                ".....#btggt",
                "....#ttgbbt",
                "...#tb#tggt",
                "..#tb#.#bt#",
                ".#b#..##...",
                ".##..##....",
                "....##.....");
            Scales(5+d,6,false,
                ".....#..##...",
                ".....##.#....",
                "......###....",
                "....###..###.",
                "..##tgg##ggg#",
                "#tggbttb+gtt#",
                "gtbbtgggb##..",
                "bggtbtt##....",
                "#tb###.##....",
                ".##.....#....",
                "........###..");
            if(close)Scales(12+d,12,false,"bttt##","####..");
            else Scales(12+d,12,false,"brrrr.","t#..+#",".####.");
        }

        void SnapAhead(bool down,bool close,bool through)
        {
            int y=(through?-4:-1)+(close?1:0);
            Scales(1,y,down,
                ".....####.....",
                "....#bggb#....",
                "....#tggt#....",
                "....#+tt+#....",
                "....#tggt#....",
                ".#...#bb#...#.",
                ".##.#gggg#.##.",
                "..##tgbbgt##..",
                "....#tggt#....",
                "....#bggb#....",
                "...##tbbt##...",
                "..##.#gg#.##..",
                ".##..#tt#..##.",
                ".#....#bt#..#.",
                "......#ttb#...",
                ".......##tb#..",
                ".........#t##.",
                "..........###.");
            if(!close)Scales(4,y,down,".##..##.","#g+##+g#","#trrrrt#",".#tbbt#.");
        }

        void SnapSlant(bool down,bool close,bool through)
        {
            // Break the long diagonal twice. A bent tail and broad head
            // keep the extended animal distinct from a blade or sting.
            if(through)
            {
                int x=3, top=close ? -3 : -4;
                Scales(x,top,down,
                    ".............###...",
                    "............#tgg#..",
                    "...........#ggtt##.",
                    "...........#+gbbt##",
                    "......##...#tggg##.",
                    "......#...#gbbt##..",
                    "......##.#ggtg##...",
                    ".......##tgbbt#....",
                    ".......#gggtg####..",
                    "......#btbgg#...##.",
                    "...###tggtb#....##.",
                    "..##.#gtgt##.......",
                    "..#..#bbt#.##......",
                    "..#.#btg##..##.....",
                    "...#ttb##....###...",
                    "..#tb##............",
                    "..#bt#.............",
                    "...#tt##...........",
                    "....##tb###........",
                    "......####.........");
                if(!close)
                    Scales(x+12,top,down,
                        ".###..#",
                        "#tg+.#t",
                        "bbtrr+#",
                        "+t#rrt#",
                        "gtbtt#.",
                        ".####..");
                return;
            }
            int d=close?-1:0;
            int y=close?1:-1;
            Scales(3+d,y,down,
                "...........###.",
                "..........#gt##",
                ".........#+ggt#",
                "....##...#gbbt#",
                "....#...#tgb##.",
                "....##.#tbt#...",
                ".....##ggg##...",
                ".....#tbgt#.#..",
                "....#ggtb#..###",
                "...#tgbg#......",
                ".###tggt#......",
                "##.#bbt##......",
                "..#tgt#.##.....",
                "..#tt#...##....",
                ".#tb#..........",
                "#tb#...........",
                "###............");
            if(!close)Scales(14+d,y+2,down,".#g#","b#rr","g#+#",".##.");
        }
    }
}
