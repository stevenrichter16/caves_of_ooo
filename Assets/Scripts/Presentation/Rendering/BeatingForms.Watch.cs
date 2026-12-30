namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        const int Hollow=0x241c31, Socket=0x45293b, OldBone=0xb07457, DryBone=0xf4c482,
            Fang=0xfff3c2, DuskIron=0x393451, LakeIron=0x456078, WornIron=0x769296,
            SkyIron=0xbee1c4, Oxide=0xae4b35, Nail=0xf59540;

        // Stencils share a low anchor and are drawn into the atlas at native scale.
        void Relic(int x,int y,params string[] lines)
        {
            for(int j=0;j<lines.Length;j++)
            for(int i=0;i<lines[j].Length;i++)
            {
                int ink=lines[j][i] switch
                {
                    '#' => Hollow, 'o' => Socket, 'b' => OldBone, 'd' => DryBone, 'w' => Fang,
                    'x' => DuskIron, 's' => LakeIron, 'a' => WornIron, 'i' => SkyIron,
                    'r' => Oxide, 'n' => Nail, '+' => 0xa1f1e6, _ => 0
                };
                if(ink!=0) P(x+i,y+j,ink);
            }
        }

        void IronBrow(int x,int y,bool helm)
        {
            Relic(x,y,
                "...#####...",
                "..#iaaas#..",
                ".#aassxrx#.",
                ".#sxsnssa#.",
                "#iasaxxsxx#",
                ".#x#dwwwwd#",
                ".#sbd##w###",
                ".#x#b#+d#+#",
                "..##dwboow#",
                "....#bwdw#.",
                ".....####..");
            if (!helm)
            {
                Rect(x,y,11,9,0);
                Relic(x+2,y+2,
                    "..#####..",
                    ".#wwwdd#.",
                    "#dwbdwwd#",
                    "#wd#dwwd#",
                    "#db##w###",
                    ".#b#+d#+#",
                    "..#dwboow",
                    "...#bwdw#",
                    "....####.");
            }
        }

        void GateKeeper(int x,int y,bool helm)
        {
            Relic(x,y+9,
                "...######.....",
                "..#dd#bod#....",
                ".#wwddwdbb#...",
                ".#b#oo#obdo#..",
                "#do#bwdwb#b##.",
                "#d#.#o#oo#dbo#",
                "#b#.#bdd#.#do#",
                "#dbo#woo#..##.",
                ".###db#wb#....",
                "...#bo#obd#...",
                "..#wd#..#db#..",
                "..#b#...#bo#..",
                ".#ddb#..#bdw#.",
                ".#####..#####.");
            IronBrow(x,y,helm);
            Relic(x+10,y+2,
                "....#.",
                "...#w#",
                "..#ww#",
                "..#wd#",
                "..#wd#",
                "..#wd#",
                "..#wb#",
                ".#wdo#",
                ".#db#.",
                "..#b#.",
                ".#dbb#",
                ".#wwd#",
                ".#dbo#",
                "..#b#.",
                "...#..");
        }

        internal void Sentry(bool helm=true,bool west=false)
        {
            Clear();
            GateKeeper(0,0,helm);
            if(west)
                for(int i=0;i<height;i++) System.Array.Reverse(Pixels,i*width,width);
        }
    }
}
