namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        // Keep the wild_brittle_hound palette. The pink inside the ear
        // leads into an open jaw, with one square of glass at the tip.
        // Draw right first. The sheet mirrors the whole load and release.
        void Hound(int left,int top,params string[] pose)
        {
            for(int j=0;j<pose.Length;j++)
            for(int i=0;i<pose[j].Length;i++)
            {
                int pigment=pose[j][i] switch
                {
                    '#'=>0x171821,'b'=>0x353445,'c'=>0x525464,'e'=>0x71798c,
                    'f'=>0xafb9c3,'g'=>0xd4e2de,'i'=>0xfffdf1,
                    '*'=>0x69f1fe,'r'=>0xf69981,_=>0
                };
                if(pigment!=0)P((width-16)/2+left+i,(height-24)/2+top+j,pigment);
            }
        }

        internal void BiteAt(int dx,int dy,int pose,bool through)
        {
            Clear();
            if(dx==0 && (pose==0 || pose==3))
            {
                FaceBite(dy,pose==3);
                return;
            }
            // Gather. The chest drops to the wrists and the ears lay back.
            if(pose==0)
            {
                Hound(0,7,
                    ".##.............",
                    "#i#.............",
                    "#e..##.##..#....",
                    ".#.#ig##g##i#...",
                    ".##iffg#rf#c##..",
                    "..#gfce##g#*#gi#",
                    "..#ec##cfgbfg###",
                    ".#ef#c##eg#r#i..",
                    ".##b##..#fc###..",
                    "..#e#.##.#f#.##.",
                    ".#g##.###.#gi##.",
                    ".##........###..");
                return;
            }
            // Land on the forward legs. The high tail follows the jaw.
            if(pose==3)
            {
                Hound(0,6,
                    "........#..#....",
                    "........####....",
                    "..#....#rg#i#...",
                    ".#i#..#igf#c##..",
                    "#e#..#ggg#*#ig#.",
                    "#c###iffebbf###.",
                    ".#igffcccfgg#r#.",
                    "..#ec###bf#b##..",
                    "..#f##..#g##c#..",
                    "..#c#c#.#e#.#c#.",
                    ".#e#.##..#f#.#g#",
                    ".##..##..#gi###.",
                    "..........##....");
                return;
            }
            bool shut=pose==2;
            if(dy==0)
                LongBite(through,shut);
            else if(dx==0)
                StraightBite(dy,through,shut);
            else
                LeapingBite(dy,through,shut);
        }

        void FaceBite(int dy,bool land)
        {
            // On a straight approach the paired ears stay on the same axis
            // from gather to landing. Shift weight back onto the hind feet.
            if(dy<0)
            {
                Hound(1,land?4:6,
                    "...##....##...",
                    "..#gi####ig#..",
                    "..#rgfiifgr#..",
                    "...##ggff##...",
                    ".##ggffefgc##.",
                    ".#if#fgfc#eg#.",
                    ".#fb#igec#cf#.",
                    ".##.#gfcf#.##.",
                    "..##ggifgc##..",
                    ".#feccfceec#..",
                    ".#b###g####b#.",
                    ".#e#..#ec#.f#.",
                    ".###...#i####.");
                if(land)Hound(2,15,"#g#......#f#","##.......##.");
            }
            else
            {
                Hound(1,land?7:5,
                    "......#i#.....",
                    "......#e#.....",
                    "..#####c##....",
                    ".#fgfiffge##..",
                    ".###cffe####..",
                    "..#i#gg#i#....",
                    ".#gr#ig#rg#...",
                    ".#fg#fe#ff##..",
                    "..#*bggb*#eg#.",
                    ".#e#cgge#b#f#.",
                    ".#f#igif#.##..",
                    ".###b##b##....",
                    "....#rr#......",
                    ".....##.......");
                if(land)Hound(5,17,"#gigi#",".####.","..##..");
            }
        }

        void LongBite(bool through,bool shut)
        {
            // A check folds the foreleg under the shoulder. Even the
            // longest tooth stays clear of the adjacent silhouette.
            if(!through)
            {
                Hound(0,shut?6:5,
                    ".......#..#.....",
                    "......#i##i#....",
                    ".....##rg#c##...",
                    "....#igff#*#gi##",
                    "##.#gfceccfg####",
                    "#i#ggfcb#gg#....",
                    "#egfc##c#f##....",
                    ".#gc#b#.#e#c#...",
                    ".#ec##..#f#i#...",
                    ".#f#.#b#.#g##...",
                    ".#e#..##.##.....",
                    "#g#.............",
                    "##..............");
                if(shut)Hound(11,10,"#ff##","#ci##","###..");
                else Hound(11,9,"#i##","#r..","#re#",".###");
                return;
            }
            int x=1,y=shut?7:5;
            Hound(x,y,
                "...........#..........",
                "..........#i##.#......",
                "........###gr###i#....",
                ".......#igg##ff#c###..",
                "....###gffec#ig#*#gi##",
                ".###igifbecc#cffg#####",
                "#e##ffcc#c#bgff#......",
                "#i.#gc#######eg##.....",
                ".###e#b#....#f##c##...",
                "..#f#.#b#...#e#.#ci#..",
                ".#f#..#i#..#c#...##...",
                "###....#...#g#........",
                "............##........");
            if(shut)
                Hound(x+15,y+5,"#fgg##","#c#ii#",".####.");
            else
                Hound(x+15,y+5,"#####.","#r#i#.","#rb...",".#re##","..###.");
        }

        // Foreshorten the back in the axial views. In the forward view
        // the forepaws are on either side of the jaw. Above, the nearer
        // hip overlaps the trailing hind leg.
        void StraightBite(int dy,bool through,bool shut)
        {
            if(dy<0)
            {
                int y=through?(shut?-7:-6):(shut?1:2);
                Hound(1,y,
                    ".....####.....",
                    "....#i##i#....",
                    "....#gggf#....",
                    "...#fgifgc#...",
                    "..##igfgig##..",
                    "..#g#ffef#g#..",
                    ".#i#igigeg#i#.",
                    ".#f##gfef##f#.",
                    "..#.#igcf#.#..",
                    "....#ffce#....",
                    "....#fgbb#....",
                    "...##ifgc##...",
                    "..#ffgfecce#..",
                    "..#c##ff##c#..",
                    "..#b#.#f#.#b#.",
                    ".#f#..#c#..#f#",
                    ".##...#e#..##.",
                    "......#f#.....",
                    ".......#i#....",
                    "........#.....");
                if(!shut) Hound(6,y,"#rr#","i##i");
            }
            else
            {
                int y=through?(shut?13:12):(shut?5:4);
                Hound(1,y,
                    "......#i#.....",
                    "......#e#.....",
                    ".....#c#......",
                    "....##f##.....",
                    "..##giiff##...",
                    ".#fecfffce#...",
                    ".#b##ceb##f#..",
                    ".##.#fec#.##..",
                    "....#ifee#....",
                    "..###ggff###..",
                    ".#gf#igfg#eg#.",
                    ".#f##fgfe##e#.",
                    ".#c#r#gg#r#c#.",
                    ".#i##fbbfg#i#.",
                    "..#.#*gg*#.#..",
                    "....#fggf#....",
                    ".....#ig#.....",
                    ".....####.....");
                if(shut)Hound(6,y+16,"#ii#",".##.");
                else Hound(5,y+16,"#iggi#","#irri#",".####.");
            }
        }

        void LeapingBite(int dy,bool through,bool shut)
        {
            if(dy<0)
            {
                if(!through && !shut)
                {
                    // The pack can still be crossing this row on the first
                    // bite. Pull the wrist and open jaw back together. Keep
                    // two pixels of air at the edge and the rear foot fixed.
                    Hound(0,1,
                        "...........###",
                        "..........#gi#",
                        ".......#.##g#.",
                        "......#i#*gr.#",
                        "......#r#efi##",
                        ".....##iggb#..",
                        "....#igfec#.##",
                        "...#ifgefc##i#",
                        "...#gfece#cf#.",
                        "...#fc##efc#..",
                        "..##ge#.#c#...",
                        ".#igffc#.#....",
                        ".#gffgec#.....",
                        "##gec#ccb#....",
                        "#cei##.##f#...",
                        "#g#e#...#i#...",
                        "#i#f#...##....",
                        ".##f#.........",
                        "...#gi#.......",
                        "....##........");
                    return;
                }
                int x=through?4:0,y=through?(shut?-6:-5):0;
                Hound(x,y,
                    "..............###.",
                    ".............#gi#.",
                    ".........#..#gg#..",
                    "........#i##*gc#..",
                    ".......#rf#gefb#..",
                    "......##igggfb#...",
                    ".....#gi#fec##.##.",
                    "....#ifgefc#..#ig#",
                    "....#gfecbe###cf#.",
                    "....#fc##effcc##..",
                    "..###ge#.#c###....",
                    ".#igffcc#.#.......",
                    ".#gffgec#.........",
                    "##gec#ccb#........",
                    "#cei##.##f#.......",
                    "#g#e#...#i#.......",
                    "#i#f#...##........",
                    ".##f#.............",
                    "...#gi#...........",
                    "....##............");
                if(shut)Hound(x+13,y+2,"#gi#","#cf#","###.");
                else Hound(x+14,y+1,"#i...", "r..##", "#r#i#", ".###.");
            }
            else
            {
                int x=through?4:0,y=through?(shut?14:13):(shut?7:6);
                Hound(x,y,
                    "..##..............",
                    ".#ig#.....##......",
                    ".#b#..##.#gi#.....",
                    "#c#..#ge#.#f#.....",
                    "#e###ifc#.#c#.....",
                    ".#igffef##e#......",
                    ".#gfcecfge#.......",
                    ".#fc##cfgff#......",
                    "#ee#..#eggi###....",
                    "#i#...#cffeggr#...",
                    ".#...#bc#fgff##...",
                    ".....#e#.#igrf##..",
                    "....#if#..#g#*gf#.",
                    "....###...#e#cggg#",
                    ".........#i#.##fi#",
                    ".........##...###.");
                if(shut)Hound(x+12,y+14,"#giii#",".####.");
                else Hound(x+12,y+14,"#r#ii#","#rb##.",".#gi#.","..##..");
            }
        }
    }
}
