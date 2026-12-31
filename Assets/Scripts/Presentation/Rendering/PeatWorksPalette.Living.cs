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

            // The spine holds its S bend. The ribs open in two unequal
            // arcs. The smallest growth lifts after the lip, then rests.
            void Hear(int pose, bool wet, bool holding)
            {
                if (!wet) Shadow();
                Figure(Rooted,12,rows:wet ? 8 : 12);
                Figure(pose switch { 0 or 7 => Hush, 2 or 3 or 4 => Chorus, _ => Answer });
                if (pose is 3 or 4)
                {
                    Dot(5,6,LivingInk('g'));
                    Dot(6,6,LivingInk('p'));
                    Dot(7,6,LivingInk('r'));
                    if (pose==4) Dot(8,7,LivingInk('e'));
                }
                if (pose is 5 or 6)
                {
                    Dot(12,1,LivingInk('t'));
                    Dot(13,2,LivingInk('p'));
                    Dot(14,3,LivingInk('i'));
                    if (pose==5) Dot(14,2,LivingInk('e'));
                }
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
                ".....wi#........"+
                "...ixxaax#......"+
                "..xv#..#x#......"+
                ".iwa....v#......"+
                "#w#.....#......."+
                "ix#.......#rf#.."+
                "#w#......#grrf#."+
                ".va....#t#cccef#"+
                ".x#..#tpca#i#a#."+
                ".#wc#ptcc#aab#.."+
                "..avvcba#.##vb.."+
                "....#eva...#hu#."+
                "....#ta#...#au#."+
                "....#ea#...#vh#."+
                "....cucb#..#ua#."+
                "...#bc#ua#.#bav#"+
                "...#ua.#ca.#a.#a"+
                "...au#.#ab#.#.#."+
                "..#ca...#u#...#."+
                "..#v#..#au#....."+
                "..#b#..#b#......"+
                ".#ua...#ucb#...."+
                ".#aab#..###....."+
                "..###...........";

            const string Rooted=
                ".......#qjkkz#.."+
                ".......pkkzz#..."+
                ".......pqkz#...."+
                "......#qjkz#...."+
                "......qjkz#....."+
                "....#jkkz#pqq#.."+
                "....#jkkzjk##p#."+
                "....#qkzjk#..k#."+
                "...#pjkkz#...#.."+
                "..kjjzkzkjz#...."+
                ".#kzk##z##zk#..."+
                "..##......##....";

            const string Held=
                "..##.."+
                ".#gr#."+
                "q#fr#q"+
                ".jppi#"+
                "..#zkj";

            const string Resting=
                "......"+
                "......"+
                "......"+
                "...#i#"+
                "..#jq#"+
                "..#pk#"+
                "...#z#"+
                "....##";

            const string Hush=
                "................"+
                "............#..."+
                "......###..pi#.."+
                ".....#iip#.#ep#."+
                "....#pgceqip.t#."+
                "...#iheraqj#p#e."+
                "...#geherpqpkte."+
                "....#ercbbepjz#."+
                "....#pgrcbaezz#."+
                ".....#pptebcjk#."+
                "......###iqpjz#."+
                "........#qojkz#.";

            const string Answer=
                "................"+
                ".....###...pi..."+
                "....#iip#..#ep.."+
                "...#pgceq#p..t#."+
                "..#iheraqj#t.#t."+
                ".#pebgerqk##p#e."+
                ".#rccecrpqqjkte."+
                "..#grrrcbbepjz#."+
                "...#egrrcbaejz#."+
                "...#ppgptebcjk#."+
                "....##.##iqpjz#."+
                "........#qojkz#.";

            const string Chorus=
                "....####...ip#.."+
                "...#ippi#..#pt.."+
                "..#pevehp#p..e#."+
                ".#ihrceaqj#p.#t."+
                "#pebchcrpj##ptc."+
                "#gechcrcgqpjkze."+
                "#prrccrcberpkz#."+
                ".#egggrcccbekz#."+
                "...#pereebaepk#."+
                "...#ippppteckj#."+
                "....##..#iqpjz#."+
                "........#qojkz#.";
        }
    }
}
