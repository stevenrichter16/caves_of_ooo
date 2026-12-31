namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int MossHulk=SeepEnd, Lasher=MossHulk+1, Listener=Lasher+1,
            Offering=Listener+2*VoiceFrames, LivingEnd=Offering+2*VoiceFrames;

        private sealed partial class Painter
        {
            void DrawLiving()
            {
                Start(MossHulk,51);
                Figure(BoleBody);
                Start(Lasher,51);
                Figure(StrawBody);
                for (int group=0;group<4;group++)
                for (int pose=0;pose<VoiceFrames;pose++)
                {
                    Start(Listener+group*VoiceFrames+pose,51);
                    Hear(pose,(group&1)!=0,group>=2);
                }
            }

            // The spine holds its S bend. The cap opens before
            // the greeting. Hold eye contact through the lift.
            void Hear(int pose, bool wet, bool holding)
            {
                if (!wet) Shadow();
                Figure(Rooted,12,rows:wet ? 8 : 12);
                Figure(pose switch { 0 or 7 => Hush, 2 or 3 or 4 => Chorus, _ => Answer });
                if (pose is 3 or 4)
                {
                    Dot(10,2,LivingInk('p'));
                    Dot(11,3,LivingInk('i'));
                    if (pose==4)
                    {
                        Dot(12,1,LivingInk('p'));
                        Dot(13,1,LivingInk('q'));
                    }
                }
                if (pose==5)
                {
                    Dot(13,0,LivingInk('q'));
                    Dot(12,2,LivingInk('j'));
                }
                if (pose==6)
                {
                    Dot(4,6,LivingInk('a'));
                    Dot(8,6,LivingInk('a'));
                }
                if (pose==7) Dot(13,1,LivingInk('q'));
                if (holding)
                {
                    bool lift=pose is 3 or 4 or 5;
                    Figure(Held,lift ? 12 : 13,6);
                    if (lift) Dot(4,17,LivingInk('k'));
                }
                else Figure(Resting,13,6);
                if (!wet) return;
                // The meniscus stays at the same row for both states.
                Span(2,20,12,water[2]);
                Span(4,21,7,water[4]);
                Span(2,20,3,water[5]);
                Span(10,20,3,water[5]);
                Span(4+(pose<4?pose:7-pose),21,3,water[6]);
            }

            void Figure(string pattern,int top=0,int width=W,int rows=H)
            {
                for (int i=0;i<pattern.Length && i<width*rows;i++)
                    if (pattern[i]!='.') Dot(i%width,top+i/width,LivingInk(pattern[i]));
            }

            int LivingInk(char value) => value switch
            {
                '#' => 0x171221,
                'a' => dusk ? 0x322239 : 0x362235,
                'b' => dusk ? 0x512e48 : 0x5b3044,
                'c' => dusk ? 0x774762 : 0x854751,
                'e' => dusk ? 0xb16566 : 0xb26958,
                't' => dusk ? 0xd18b63 : 0xdf985e,
                'p' => dusk ? 0xecb57c : 0xf7c57e,
                'i' => dusk ? 0xffe69d : 0xfff0b9,
                'n' => dusk ? 0x173137 : 0x253037,
                'd' => dusk ? 0x284242 : 0x354736,
                'm' => dusk ? 0x46624b : 0x576833,
                'o' => dusk ? 0x76904c : 0x839837,
                'l' => dusk ? 0xa1bd59 : 0xb2cb49,
                's' => dusk ? 0xd7de82 : 0xe3eb71,
                'f' => dusk ? 0xaa3c55 : 0xc04547,
                'r' => dusk ? 0xe76868 : 0xef745b,
                'g' => dusk ? 0xf99984 : 0xffac7e,
                'h' => dusk ? 0x8a3e6c : 0xa14a68,
                'u' => dusk ? 0x6e4770 : 0x6f496a,
                'v' => dusk ? 0x975c84 : 0xae627f,
                'w' => dusk ? 0xda8ba5 : 0xec98a0,
                'x' => dusk ? 0xffbdb1 : 0xffc4a8,
                'E' => 0xf9ff65,
                'z' => dusk ? 0x204664 : 0x245551,
                'k' => dusk ? 0x347178 : 0x36856b,
                'j' => dusk ? 0x62a890 : 0x72b97d,
                'q' => dusk ? 0xafdaa5 : 0xb5e7a0,
                _ => throw new System.ArgumentOutOfRangeException(nameof(value))
            };

            // Native 16 x 24. The uncovered eyes stay at (6,9), (9,9)
            // and (11,8) across both palettes. Keep FlatBlinkAtlas in step.
            const string BoleBody=
                "................"+
                ".............sl#"+
                ".........#l.#o#."+
                "....##ss#.#ec#.."+
                "..###sllol#c###."+
                ".#pptiollmomcba#"+
                "#ptcctmolommbec#"+
                "#tcepbomdmndacc#"+
                "#ptccanmnnna#bc#"+
                ".#eca#E##E##.cc#"+
                ".cbca###a#ab#bc#"+
                "#ecb#bdmbad#.#ec"+
                "#cb#.mdccbd#.#ce"+
                "#cb#.cemda##.#be"+
                "cec#.#abma#.#ecb"+
                "etb#.#cabb#.ctec"+
                "eaca.bcb#ca.cbab"+
                "#ba##ec#.#bb#ba#"+
                ".#.#eca#.#ec#.#."+
                "...#cab#.#bca#.."+
                "..ceba##.acbec#."+
                ".#cacb#..#aaab#."+
                ".#a#aa#...##.##."+
                "..#.#...........";

            const string StrawBody=
                "#ip#............"+
                ".#vx#..........."+
                "..#vx#.........."+
                "...#aw#..#pi#..."+
                "...#iw..#prrre#."+
                "..#xv#..#tpgrrf#"+
                ".#vw.....#cccf#."+
                ".v#......#a#ca#."+
                "x#....#tcc#i#e.."+
                "i#..#gpticac#..."+
                ".vxvipuba#bvh#.."+
                "...#vgtb#.cbh#.."+
                "....#ppa#..#uv#."+
                "....#eb#...#uc#."+
                "....eghb#..#gv#."+
                "...#pu#va#.#hcv#"+
                "...#wu.#ec.#a.#a"+
                "...av#.#cu#.#.#."+
                "..#ev...#h#...#."+
                "..#v#..#av#....."+
                "..#v#..#c#......"+
                ".#ev...#ecb#...."+
                ".#aab#..###....."+
                "..###...........";

            const string Rooted=
                "......#qpipjz#.."+
                "......#pjkjpjk#."+
                ".....#jkzkzpqk#."+
                ".....#kjzz#pjz#."+
                "....#kjpkkpjz#.."+
                ".....#jkkpqz#..."+
                ".....#pkkz##j#.."+
                "....#pjkz#..#q#."+
                "....#ijkz##..q#."+
                "...#jkjzjkj###.."+
                "..kkjz#z#jkzz..."+
                "...##.....##....";

            const string Held=
                "..#i#."+
                "q#pge#"+
                "jkirqp"+
                ".jipij"+
                "..#kkj";

            const string Resting=
                "......"+
                "......"+
                "......"+
                "..#jiq"+
                "..#jkk"+
                "...##p"+
                ".....#"+
                "......";

            const string Hush=
                "................"+
                "......##....ip#."+
                ".....#gpig#.#kt."+
                "...#pgggrrpqpe#."+
                "..#pprecrrrpej#."+
                ".#ipippqppjjpk#."+
                "..#aba##baqpkz#."+
                "..#aiaa#iaepkz#."+
                "..#aiaa#iacqjz#."+
                "..#bcbcbbazjk#.."+
                "...#pipiq#qkz#.."+
                "....##qpipjk#...";

            const string Answer=
                ".............p#."+
                ".....#ppig#.iqe."+
                "...#pgrrjgipp#e."+
                "..#iprrccgkjqke."+
                ".#ippiippppkjt#."+
                "..#acb##aa#kjz#."+
                "..#aiaa#iaeqjz#."+
                "..#aiaa#iaepjz#."+
                "..#bccaabbzqjz#."+
                "...#pqpepcjkk#.."+
                "....#ipqjipkz#.."+
                ".....#qpipjk#...";

            const string Chorus=
                ".....#piip..#i.."+
                "....#pgrrip#jp#."+
                "..#pggrrcgip.kp."+
                ".#igrphregrqpke#"+
                "#piiippqipijkjt#"+
                ".#acb##abaekjjz#"+
                "..#aiaa#iaeqpjz#"+
                "..#aiaa#iaepkkz#"+
                "..#bcbabbazqjk#."+
                "...#ppccpcjkkz#."+
                "....#pipqipkz#.."+
                ".....#qpipjk#...";
        }
    }
}
