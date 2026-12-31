using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Two complete growths. A second and third copy have a torn left
        // or right edge where an adjoining body was harvested or disappears.
        internal const int Corbel = GillEnd, CorbelEnd = Corbel + (4+6)*2*3;
        internal static int CorbelFrame(int wide, int panel, bool upper, int tear)
            => Corbel + (wide == 6 ? 24 : 0) + wide*(2*tear+(upper ? 0 : 1)) + panel;

        private sealed partial class Painter
        {
            void DrawCorbels()
            {
                for (int w = 4; w <= 6; w += 2)
                for (int cut = 0; cut <= 2; ++cut)
                {
                    Start(CorbelFrame(w,0,true,cut), 563+w,w,2);
                    Oyster(w,cut);
                }
            }

            // All coordinates run across the whole flush. A heavy, drooping
            // side, a shorter upturned ear and a second lobe half behind it.
            void Oyster(int cells, int cut)
            {
                int size = W*cells, baseX = cells == 6 ? 55 : 23;
                int black = dusk ? 0x100e20 : 0x231327, hollow = dusk ? 0x181329 : 0x351a33;
                int plum = dusk ? 0x35213c : 0x542344, damson = dusk ? 0x552551 : 0x743562;
                int wine = dusk ? 0x77345d : 0x9e4770, pink = dusk ? 0xaa5c78 : 0xd27888;
                int cream = dusk ? 0xeac08e : 0xffe4a2, peach = dusk ? 0xd08464 : 0xffb567;
                int bronze = dusk ? 0x8c4f46 : 0xc46132, cuticle = dusk ? 0x643044 : 0x973e38;
                int lilac = dusk ? 0x986988 : 0xc9828a, vein = dusk ? 0x644362 : 0x885061;

                // A low, weight-bearing raft. The big pleats meet at one
                // attachment, with only a few pale struts running to the sides.
                for (int i=0; i<size; ++i)
                {
                    int shoulder = Abs(i-baseX);
                    int y = 42-Min(7,shoulder/6);
                    for (int j=33;j<=y;++j) Dot(i,j,j==y ? black : hollow);
                    Dot(i,y+1,black,152);
                    Dot(i,y+2,black,78);
                }
                void Lobe(int left,int width,int middle,int high,int roll,int root,int bottom,int lift)
                {
                    for (int i=0;i<width;++i)
                    {
                        int x = left+i;
                        int side = i-middle;
                        float t = side/(float)(side<0 ? middle : width-1-middle);
                        int end = Min(i,width-i-1);
                        int bow = (int)Round(t*t*lift);
                        int tooth = (x+4)%19;
                        int nick = (tooth==0 && x%5<2 ? 2 : tooth==1 || tooth==18 ? 1 : 0);
                        int crest = high + bow + (int)Round(1.6*Sin(t*6+high)) + nick;
                        int mouth = roll + (int)Round(1.4*Sin(t*5+high)+t*t*(lift*.46f)+t*2) + Min(1,nick);
                        int flare = Min(4,end);
                        crest = Min(crest+4-flare,mouth-3);
                        int toe = bottom - (int)Round(Abs(x-root)*.16) + (int)Round(Sin(x*.28));
                        toe = Max(mouth+1,toe);

                        for(int y=mouth+1; y<=toe; ++y)
                        {
                            float f = (y-mouth)/(float)(toe-mouth);
                            // Unequal lengths. Gills bend inward in pairs,
                            // disappearing under the next lobe without a seam.
                            float blade = (x-root+2*f*f)/(1-.46f*f);
                            int k = (int)Floor(256+blade*1.3f);
                            int c = (k%11) switch
                            {
                                0 or 7 => f<.55f ? lilac : vein,
                                1 or 6 or 8 => f<.74f ? vein : plum,
                                2 or 9 => plum, 3 or 5 => hollow, _ => black
                            };
                            if (y==toe || end<1 || y==mouth+1) c=black;
                            Dot(x,y,c);
                        }
                        for(int y=crest; y<=mouth; ++y)
                        {
                            int band=y-crest, low=mouth-y;
                            int ink = band==0 || end==0 ? black
                                : band==1 ? (t < .35 ? pink : wine)
                                : low>3 && (band==3 || band==4) ? wine
                                : low>3 && band==5 ? damson
                                : low>3 ? plum : low==3 ? cuticle : low==2 ? bronze
                                : low==1 || t>.84 ? peach : cream;
                            if (low>4 && band>1 && band<4 && (x+2*y)%29==4) ink=lilac;
                            Dot(x,y,ink);
                        }
                        if (end>3 && ((x*13+high)%27==0 || x==root-6))
                            Dot(x,mouth+1,bronze);
                    }
                }
                if (cells==6)
                {
                    Lobe(41,55,35,17,25,64,42,8);
                    Lobe(0,73,34,8,21,51,45,14);
                    Lobe(55,41,28,25,33,59,44,6);
                    Lobe(0,19,7,31,35,11,41,4);
                    Lobe(4,27,10,24,30,21,44,7);
                }
                else
                {
                    Lobe(0,34,10,21,28,24,42,6);
                    Lobe(9,55,24,12,24,22,44,11);
                    Lobe(0,35,16,28,34,26,43,6);
                }
                if (cut==0) return;
                // The bevel is local to an exposed end. Never draw a visible
                // slice of a cut or undisclosed neighbour in the empty column.
                for (int panel=0; panel<cells; ++panel)
                for (int y=0;y<48;++y)
                {
                    int edge = panel*W + (cut==1 ? 0 : 15), dir=cut==1 ? 1 : -1;
                    int bevel = (y+panel*3)%7<2 ? 2 : 1;
                    for (int i=0;i<=bevel+1;++i)
                    {
                        int x=edge+dir*i;
                        int slot=frame+y/H*cells+panel;
                        int k=(slot/Columns*H+H-1-y%H)*Width+slot%Columns*W+x%W;
                        if(pixels[k].a<255) continue;
                        if (i<bevel) Dot(x,y,0,0);
                        else Dot(x,y,i==bevel ? black : y%5<3 ? vein : bronze);
                    }
                }
            }
        }
    }
}
