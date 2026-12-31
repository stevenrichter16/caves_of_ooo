namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Pipe = LandmarkEnd, PipeEnd = Pipe + 3 * 2 * PulseFrames;

        // Two live, independently targetable columns. Each keeps its own root
        // and stepping cell. Draw them together only along a disclosed joint.
        internal static int PipeFrame(int form, bool south)
            => Pipe + (2 * form + (south ? 1 : 0)) * PulseFrames;

        private sealed partial class Painter
        {
            // Pore at the top of a curved, hollow horn.
            static readonly string[] Crook =
            {
                ".......xxxx",
                ".....xxwwwwxx",
                "....xwwppppbmx",
                "...xwpbbbpppbmx",
                "..xwpbrvrpwpbrx",
                "..xwbrxrvbwpbrx",
                "..xprx.xxvbpbmx",
                "..xwmx..xvbbmrx",
                "...xpx..xvbpmrx",
                "...xx..xbvppmx",
                ".......xwvpbmx",
                "......xwpvpmrx",
                ".....xwpbvpmx",
                ".....xwbvbbrx",
                "....xwpvbbmx",
                "....xwpvbmmx",
                "...xwpvbbmx",
                "...xwpvbmmx..xx",
                "...xwbvbmmx.xpx",
                "..xwpbvbmmxxbx",
                "..xppbvbmbbmx",
                ".xwbmbvbvbmx",
                "xxmrxbbvbmmxx",
                "xx..xpbvbmmrrxx"
            };

            static readonly string[] Mouth =
            {
                "............xxx",
                "...........xwpx",
                "..xx.....xxwprx",
                ".xwwxxxxxwpbmx",
                ".xwppppppbbmrx",
                "..xpbrrrrrmrx",
                "..xwprrxrrmx",
                "...xwppvbmmx",
                "...xwppvbbmx",
                "....xwpvbbmx",
                "....xwpbvmmx",
                ".....xwpvmmx",
                ".....xwpvbmx",
                ".....xwpvbrx",
                ".....xppvbrx",
                ".....xwpvbrx",
                "...xxxwpvbmx",
                "..xwpxwpvmmx",
                "..xpwppbvmmrx",
                "...xppppvbmmx",
                "..xpbvbpbvmmx",
                ".xpbmxpbvbmmrx",
                "xpbmrxpbvbmmrmx",
                "xmx..xpbvbmmx.xx"
            };

            static readonly string[] Antler =
            {
                "..........xxx",
                ".........xwpx",
                "........xwpmx",
                ".......xwpmx",
                "..xx..xwpmx",
                ".xwpxxwpbmx",
                ".xwpbwpbmx",
                "..xwpvbbmx",
                "..xwpvvbmx",
                "..xwpvbmmx...xx",
                "..xppvbmmx..xwx",
                "...xpvbbmx.xwpx",
                "...xwbvbmmxwpx",
                "...xwpvbbbpbrx",
                "....xwpvbbbrx",
                "....xwpvbmmx",
                ".....xwpvmmx",
                ".....xwpvbmx",
                ".....xwpvbmx",
                ".....xwpvbmx",
                "....xppbvmmrx",
                "...xpbpbvbmmrx",
                "..xwmxpbvbmmrrx",
                ".xmx.xpbvbmmx.xx"
            };

            static readonly string[] Flute =
            {
                ".....xpbvbmmx",
                ".....xwpvbmx",
                ".....xwpvbmx",
                "......xwpvbmx",
                "......xwpvbmx",
                "......xwpvbmx",
                ".......xwpvmrx",
                ".......xwpvbmx",
                "..xx...xwpvbmx",
                "..xpx..xwpvbmx",
                "...xwpxxwpvmmx",
                "....xwpwpvbmmx",
                ".....xwpvbmmx",
                "....xwpbvbmmx",
                "....xwpbvpbmx",
                "....xwpbvmbmx",
                "...xwpbvbmbbrx",
                "...xwpbvbbmpmx",
                "..xppbvppmbbmx",
                ".xwpmpvbbmbbprx",
                "xwpmmpvpmrmbbprx",
                "xpmxpbvbrxxmbmmx",
                "xrxpbrxpmx.xbrrx",
                "..xx...xx...xx"
            };

            void DrawPipes()
            {
                for (int v = 0; v < 3; v++)
                for (int pose = 0; pose < PulseFrames; pose++)
                for (int tile = 0; tile < 2; tile++)
                {
                    Start(PipeFrame(v, tile != 0) + pose, v);
                    var rows = tile != 0 ? Flute : v == 0 ? Crook : v == 1 ? Mouth : Antler;
                    int head = 44 - 5 * ((pose + v * 3) % PulseFrames);
                    for (int y = 0; y < rows.Length; ++y)
                    {
                        var row = rows[y];
                        // Light runs upward. The leading edge arrives first and
                        // the last bead drains more slowly through the old stem.
                        int trail = y + tile * H - head;
                        int distance = trail >= 0 ? (trail+1)/2 : -trail*2;
                        for (int x = 0; x < row.Length; ++x)
                        {
                            int tone = row[x] switch
                            {
                                'x' => dusk ? 0x12192d : 0x221e32,
                                'r' => dusk ? 0x272036 : 0x39273e,
                                'm' => dusk ? 0x4a395e : 0x674361,
                                'b' => dusk ? 0x7c6595 : 0xa37a87,
                                'p' => dusk ? 0x9cabbf : 0xe4c4a3,
                                'w' => dusk ? 0xe3e8db : 0xffefc4,
                                'v' => distance switch
                                {
                                    0 => 0xf7ffd6, 1 => 0x99ffd1, 2 => 0x4fd6bb,
                                    3 => 0x58adad, _ => dusk ? 0xb787dd : 0xa457a1
                                },
                                _ => -1
                            };
                            if (tone < 0) continue;
                            int shift = tile == 0 || y < 2 || y > 17 ? 0 :
                                v == 1 ? -1 : v == 2 ? -System.Math.Min(3, System.Math.Min(y / 2, (19-y) / 2)) : 0;
                            Dot(x + shift, y, tone);
                        }
                    }
                }
            }
        }
    }
}
