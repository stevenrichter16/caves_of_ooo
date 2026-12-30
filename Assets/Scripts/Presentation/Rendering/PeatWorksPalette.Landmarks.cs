using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        // Three branches, three folded centers and a one-cell silhouette
        // per wind pose. The body shares a single fixed tile across poses.
        const int LandmarkPose = 7, LandmarkStride = LandmarkPose * 3 + 1;
        const int LandmarkEnd = GathererEnd + LandmarkStride * (int)GroveLandmark.Alarm;
        static int LandmarkStart(GroveLandmark form) => GathererEnd + ((int)form - 1) * LandmarkStride;

        internal static int LandmarkCrown(GroveLandmark form, int offset, bool west, bool east)
        {
            int trim = (west ? 0 : 1) + (east ? 0 : 2);
            return LandmarkStart(form) + (offset == 0 && trim != 0 ? 2 + trim : 1 + offset);
        }

        internal static int LandmarkBody(GroveLandmark form, bool raised)
            => LandmarkStart(form) + (raised ? LandmarkPose * 3 : 6);

        SeasonalStandTile LandmarkWind(int index)
        {
            var tile = ScriptableObject.CreateInstance<SeasonalStandTile>();
            var still = Frame(page + index);
            var left = Frame(page + index + LandmarkPose);
            var right = Frame(page + index + 2 * LandmarkPose);
            tile.breeze = new[] { still, still, left, still, still, right, still, still };
            tile.speed = 2.75f;
            return tile;
        }

        private sealed partial class Painter
        {
            void DrawLandmarks()
            {
                // Each drawing starts with the full 48 x 24 crown. Below it
                // are the 16 x 24 rooted bole and the independent fog fallback.
                DrawLandmark(GroveLandmark.Hollow, Guest);
                DrawLandmark(GroveLandmark.Yoke, OxBow);
                DrawLandmark(GroveLandmark.Bells, BellFlowers);
                DrawLandmark(GroveLandmark.Gleaner, OldWheel);
                DrawLandmark(GroveLandmark.HighWater, Waterline);
                DrawLandmark(GroveLandmark.Alarm, RaisedBells);
            }

            void DrawLandmark(GroveLandmark form, string[] art)
            {
                int first = LandmarkStart(form);
                Start(first + 3 * LandmarkPose, 0);
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    LandmarkPixel(x, y, art[y + H][x]);

                for (int pose = 0; pose < 3; pose++)
                {
                    int drift = pose == 0 ? 0 : pose == 1 ? -1 : 1;
                    int start = first + pose * LandmarkPose;
                    for (int trim = 0; trim <= 3; trim++)
                    {
                        int width = trim == 0 ? 3 : 1;
                        Start(start + (trim == 0 ? 0 : 2 + trim), 0, width);
                        for (int y = 0; y < H; y++)
                        for (int x = 0; x < W * width; x++)
                        {
                            // Fold a clipped wing into the half above the
                            // trunk. The opposite wing keeps its original edge.
                            int u = trim == 0 ? x : (trim & (x < 8 ? 1 : 2)) == 0
                                ? W + x : 1 + 3 * x;
                            if (u > 0 && u < 3 * W - 1 && MovingTip(form, u, y)) u -= drift;
                            LandmarkPixel(x, y, art[y][u]);
                        }
                    }

                    Start(start + 6, 0);
                    for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        bool soft = form == GroveLandmark.Alarm ? y == 4 && x >= 6 && x <= 9
                            : y < 5 && x > 0 && x < W - 1;
                        int u = soft ? x - drift : x;
                        LandmarkPixel(x, y, art[y + 2 * H][u]);
                    }
                }
            }

            // Only soft growth and the free ends of flowers catch the breeze.
            // Leave the yoke, wheel and every attachment to the bole fixed.
            static bool MovingTip(GroveLandmark form, int x, int y) => form switch
            {
                GroveLandmark.Hollow => y < 7 || (x < 10 && y >= 17),
                GroveLandmark.Yoke => (x > 15 && x < 28 && y < 5) || (x > 35 && x < 40 && y > 13),
                GroveLandmark.Bells => y < 5 || (x < 14 || x > 33) && y >= 17,
                GroveLandmark.Gleaner => x > 38 || (x < 10 && y >= 13),
                GroveLandmark.HighWater => y < 5 || (x > 35 && y >= 14) || (x < 14 && y > 19),
                // Keep the teeth and their one-pixel rim fixed at the edge
                // of the tile. Only the moss between the cups moves.
                GroveLandmark.Alarm => x >= 17 && x <= 30 && y < 9,
                _ => false
            };

            void LandmarkPixel(int x, int y, char code)
            {
                if (code == '.') return;
                int rgb = code switch
                {
                    'i' => dusk ? 0x081525 : 0x0d121c,
                    'a' => dusk ? 0x251d29 : 0x39212a,
                    'b' => dusk ? 0x49323c : 0x73402e,
                    'c' => dusk ? 0x815032 : 0xac6033,
                    'd' => dusk ? 0xa47246 : 0xd9944b,
                    'e' => dusk ? 0xe9b968 : 0xffd678,
                    'o' => dusk ? 0x0b2530 : 0x0a302e,
                    'f' => dusk ? 0x113c39 : 0x1d5537,
                    'G' => dusk ? 0x165447 : 0x297446,
                    'g' => dusk ? 0x43805d : 0x659d3c,
                    'j' => dusk ? 0x88b55f : 0xb6ca50,
                    'L' => dusk ? 0xe3ec87 : 0xf7e876,
                    't' => dusk ? 0x75b3b2 : 0x8abd87,
                    'K' => dusk ? 0x302636 : 0x392b3d,
                    'p' => dusk ? 0x5f4750 : 0x825951,
                    'q' => dusk ? 0x8e7d6b : 0xb1926e,
                    's' => dusk ? 0xd1b486 : 0xecca88,
                    'u' => dusk ? 0xeeeac4 : 0xfff3bb,
                    'v' => dusk ? 0x33364e : 0x45455d,
                    'Q' => dusk ? 0x405867 : 0x4e7477,
                    'w' => dusk ? 0x63948d : 0x7cb199,
                    'x' => dusk ? 0x0a2033 : 0x103039,
                    'y' => dusk ? 0x104153 : 0x155364,
                    'Y' => dusk ? 0x146365 : 0x278075,
                    'A' => dusk ? 0x398f90 : 0x52b6aa,
                    'B' => dusk ? 0x773447 : 0x8e3731,
                    'C' => dusk ? 0xa8483a : 0xcf5b31,
                    'R' => dusk ? 0xe2804a : 0xffa941,
                    'z' => dusk ? 0x5a2c41 : 0x712e44,
                    'N' => dusk ? 0x86d9cf : 0x99ecd7,
                    'h' => dusk ? 0xf44a36 : 0xf63824,
                    'm' => dusk ? 0x962436 : 0x9a1628,
                    'r' => dusk ? 0xce2c40 : 0xda2626,
                    'F' => dusk ? 0xfa8050 : 0xff8024,
                    'M' => dusk ? 0x521631 : 0x590c23,
                    _ => throw new System.ArgumentOutOfRangeException(nameof(code))
                };
                Dot(x, y, rgb);
            }

            static readonly string[] Guest =
            {
                "................................................",
                ".................................ii.i...........",
                "...............................iijLiLii.........",
                "...........i.....i............ibLjjjjjaiii......",
                "......i...ici...iai..........igjggjgLjLLgji.....",
                ".....iciiiLjci.icbai.......iigjgggGggjgjjgii....",
                "....iccjjjjjjiiadbaai.....iaggggGGGgGGjgggGGi...",
                "....idgjjgjgjjiadbaai....icjgfGGfffGfffGooofi...",
                ".....iGgggGggggcdbacdi..iadcfffffofoofooogggi...",
                "....iGgGfGGGGgggbacccdi..iadjooooooooofoGGfgji..",
                "....iGfffGffGGfgdgaLLRi..igjjggjoggojggfGoffi...",
                "....iofffofgGGffGGeRReRiigjggggGGggggGGfGooi....",
                "..iiggooooGGofoGGRCeeRRCggggGGgGGGGfGGgGGoii....",
                ".ijjgfGGGoffoofCRCBBCRCCRfGGGgfffGfffffGGoibi...",
                "..iifffGofGooofBBBCCBBBCBCfffgoffooffffoGobi....",
                "....iooGooGoooBBaaCBBbBBBCCogjooooooofoiioi.....",
                ".....iiGooGooaBabbBbaaBabbCgooadboabaiiibcci....",
                "......iGoiodcaabbacababbbbbgcbcababbcccbaai.....",
                "......iGoiiaddaabaaaaaacddcdcbbaccaaaaaiii......",
                "......iGoiiabdddcadadsdsuuqsdebaaaaiiii.........",
                "......iooi.iabdcdcccqsspiiiqscabbai.............",
                ".......ioi..iadccdbdqsiiiiipdcabbai.............",
                "........i....iadccbdqsiiiiiqcbabai..............",
                ".............iabdccbdsiiiiipbbaai...............",

                "bdccdsqiiiqpcbaa",
                "aacbdqsiiipdcbai",
                "iabbdseiiiisccbi",
                "iacdsqiiiiiispbi",
                "ibcsqiiiiiiiipbi",
                "ibdqiiiiiiiiipai",
                "icdpiaiiiiiiaqai",
                "icdqipiiiiiiapai",
                "ibdpibiiiiiiapai",
                "iccpipaiiiiabpai",
                "iccpaqaiiiaacpai",
                "ibcqadiibiiaqai.",
                "iabdqciiabiapbi.",
                ".ibqsbiiaaiqbai.",
                ".ibcbdaiabqdcbi.",
                "iadscqbadqdcpbi.",
                "iccacdseecbqcai.",
                "ibcsqdcbbpacbai.",
                "idcbbcdcadscbcai",
                "icaaadbccbaacbbi",
                "dcaacdbacbbaabcb",
                "baaacbaibbaiaabb",
                "iiibaaaiibaiiiii",
                "................",

                "................",
                "..........ii....",
                ".........ijLgi..",
                "..ijjg..ijggfgi.",
                ".ijggGG.gGfffoi.",
                ".igfCRRCooffooi.",
                "..ioddceCffoi...",
                "...iadbqqqpai...",
                "....adqiiipa....",
                "....acsiipqa....",
                "....acqiiiqb....",
                "...ibsqiiipbi...",
                "...ibqiiiiipi...",
                "...ibqiiiiipi...",
                "...idpiiiiapai..",
                "...icaaiiiabai..",
                "...icaiaiaabi...",
                "...icbaaiaabi...",
                "...icdbbabbai...",
                "...badcdcdbba...",
                "..cdcabdbcabcb..",
                ".abcaacbaabbbba.",
                "..a..baa....aa..",
                "................",
            };

            static readonly string[] OxBow =
            {
                "......ii......i..ii.i...........................",
                ".....idci....ieiijLiLii.........................",
                ".....icbi...idcjLjjjjjjii.......................",
                "....iscbi...icbjggjggjjggi.....iiiiii...ii......",
                "...iiedeiiiigcbgggGggggGGi...iijgdbLji.idbi.....",
                "..iaaddbaaaadbaGGGjggfoGgGiiijggjggjjjiicbi.....",
                "..ieebcabeeqbKaaaafGfoffGtigGGggGfGggjjicbi.....",
                "..iccpaKacccpvpeeeagoofGfoifffGfffooggggcbiii...",
                "..ibbqqqKbbbqKKdddeaofogofaofooofKaoaaadbaaaai..",
                "..iaasspaaaasvabbbcpppppaoeeeeccpvpdeeebKaeeqi..",
                "...iiqdcaiiiqpaaaabsccqeqpdcccbbqKKbcccpvpdddi..",
                "....iddci..idbaiiaadcccdbabgbbaasvaabGoqKKbbbi..",
                "....iscbi...icbi.iaqdbbbcagGaabaqpaaaGosvaaaai..",
                "....iscbi...icbi.iapqpppqppcbabadbabiGoqpaiii...",
                "....iscbi...icbi.iaqcsqqqsccabaiidcbiGodbai.....",
                "....idcbi...icbi.iaaapKpcbababaiidcbiioiabi.....",
                "....idcbi...icbi.iaabddccbbabai.idcbi.i.ibi.....",
                "....idcbi...idbi.iadccdcdcbabai.idcbi....i......",
                ".....idcbiiidcbi..iadcddccabai...idbbii.........",
                ".....idscbbbdcbi..iadcdbccabai...idscbaii.......",
                "......idssddcbi...iadadbccbaai....idcqdbai......",
                ".......ibcccbi....iadddbbcbaai.....iabibi.......",
                "........iaaai.....iaadcbcbaaai......ii.i........",
                ".........iii......iaadcbcbaaai..................",

                "...iadcbacbaai..",
                "...iaccbacbbai..",
                "...iadccabacai..",
                "...iadccbbdbbai.",
                "....icccbcccbai.",
                "...ifGgbbacccai.",
                "..igjgfcbababai.",
                ".iggfofcbaabbai.",
                ".iffooacbbabai..",
                "..ifoiadccbbai..",
                "...iiicdcbbaai..",
                "....iadcbbbai...",
                "....ibccbaaai...",
                "...iabdcbaabi...",
                "...ibccbaacbai..",
                "...icdcbcabbai..",
                "..iacdccbaabcgi.",
                ".iabcdcbcbbacGfi",
                ".icdcabbacbbaaoi",
                "icdcaacbcabbbai.",
                "cdbbabdccaabccai",
                "baaaacdcbaaaabcb",
                "iiiiabcbaiiiiaai",
                "................",

                "................",
                "......jjL.......",
                ".....gjjjgi.....",
                "..c..gGfGfo.c...",
                "..d.cfofffoac...",
                ".edeeeeddddddda.",
                ".cqbbqcbbbcqsba.",
                "..s..dabbbaac...",
                "..s..daacbabba..",
                "..s..daacbaab...",
                "..dddcadcb..ba..",
                "...ba.adccbabca.",
                ".....idccbb.....",
                ".....ibbcbba....",
                ".....ibcbbba....",
                "......bccba.....",
                "....ggfocba.....",
                "...gfoabccba....",
                "....o.bccaba....",
                ".....adcbabca...",
                "....adcbbabcb...",
                "...adcbbcabbcba.",
                "..abaabcbaaaba..",
                "................",
            };

            static readonly string[] BellFlowers =
            {
                "................................................",
                "..............................i.i...............",
                "...........ii...............iijiLi...i..........",
                "..........iLLii............ijLjjjjiiiaii........",
                ".........ijjjLji.i...i.ii.igjggggjggcbaai.......",
                "........igjgjgjgiaiiiLiLjigjggggggGGccbai.......",
                ".......ioGggGggjcbajjjjjjgggGGGGGfGgGbabai......",
                "......ijoofGGGGgggGjjggjjgfGGffGffffGbbaoi......",
                ".....ibgooffffGGgsGggggGgfffffooofffobbjooi.....",
                "......igoofofffffsqGfGGGGGoofooooofobbbgooi.....",
                ".....igoofoooofousqpffGfffGGoogoGoabaaigooi.....",
                "....iGggfiiiioofusqpfoofoffffffcGobaaGggfi......",
                ".....ijGoi...iiqussqqooooofooocbGoaaiijGoi......",
                "....isspqi....ipzzzppcobaoocdcbaGoaiisspqi......",
                "....iusqKi.....iiCeadccabacdcbabGoi.iusqKi......",
                "....iususqi......iiaadccacdcbabaGoi.iusqKi......",
                "...iqususqi........iaadcadcbabaaooiiusqqppi.....",
                "...isusussi.........iadccabbbaaiGoiquusspqi.....",
                "..isusqqsqqi.........iadcaabaaaiiGoussusqqqi....",
                ".iquussqsqqqi........iaadcbabaaiioqussqssquqi...",
                "..ipzzzzzzpi........iadaabbtaai..ipzzzzzzzpi....",
                "...iizBCBii.........iadcaataaai...iiBccBBii.....",
                ".....iRei...........iadaaatbbai.....iReei.......",
                "......ii............icdaatbbbai......iii........",

                "...iadaaatbbgi..",
                "...iadaatbggbi..",
                "...icdaaagbbi...",
                "..iadGjagbbbai..",
                "..iatjffbbbbai..",
                ".iggfoabbabai...",
                ".iGffabacbbi....",
                "..ioaddcbai.....",
                "...icqcbcaai....",
                "..iapdbabbaii...",
                "..iqdabaicagji..",
                "..icbbbaiagGgfi.",
                "..ibcbabbgfooi..",
                "...ibcadGfoii...",
                "...ibddbcbai....",
                "..iagjcabbbai...",
                "..ifgdbbaabai...",
                ".iggdcbcbacbaii.",
                "ijffcabbaaabcbai",
                "igcdbaabcbaabcbi",
                "iadcaacdbcbaaabb",
                "dbaabcbaacbbaaba",
                "iiiabbaiiibaiiii",
                "................",

                "................",
                ".......jL.......",
                ".....gjjjjgi....",
                "...gjggGgggfi...",
                "..jggGfffffGg...",
                "..fGoooffooof...",
                "..g..acbaba.g...",
                "..s...bcba..s...",
                "..q...acba..q...",
                ".usq..adba.usq..",
                ".qus..bcba.qus..",
                "pzzzpadcbapzzzp.",
                "..e..adcbba.e...",
                ".....gGbbba.....",
                "....goocbba.....",
                "......acbba.....",
                "......bcbbfG....",
                "......bcbgoo....",
                ".....acbaa......",
                ".....bdcbba.....",
                "....acdbabcba...",
                "...cdcaacbacba..",
                "..baa..baaaba...",
                "................",
            };

            static readonly string[] OldWheel =
            {
                "..................iiaaaaaaaii...................",
                "................iiaassdddddaaii.................",
                "...............iasqveeeeeeeddaai.i..............",
                "..............iaseQvbbbbbbbecddaiLi.i...........",
                ".............iaseevpiaaaaabbbccdajjiaii.........",
                "............iavpecaaicbdbiiabbcddvQggaai........",
                "...........iaQqvcaii.ibdbigjgacccvQGGbai........",
                "...........ipQvcadbi.ibdbgggbdaccaqGgGLai.......",
                ".........iiasecaibdbiibdbgfbdbiaccdafGjjjii.....",
                "........iaiasecaiibdbiaaafbdbfiaccdafogjjggi....",
                ".......iaaaseeai..ibdcddsadboi.iaccdaggggGGi....",
                "........iaasecai.iicqdsescaiioigaccdtGGfGGgGi...",
                "........iaasecabibbbdsqvvqbbbbibbactfGfffffGi...",
                ".......iLdasecaddddddcqvKcbddddddLtLjooffffoi...",
                ".....iijjjasccabibbbcbccbbabbbbbjtjjjLooofoi....",
                "....iggjggascbabiaiiaabbaabacdggtggjggjgiii.....",
                "....iGGgggasppvciiabdaaaabdbdcGGgggggggjgi......",
                "...iGgGfGGGaqvKaicbdbibdbcbdbGgGgggGGGggggi.....",
                "...iGffffGfacvabibdbiabdbcibdjgggjGoffGGGoji....",
                "...iofffooofsscbadbaiabdbciagggGjoGoofffGoi.....",
                "....iofoooooadcbbaci.ibdbiitjgfogoGoooooGoi.....",
                ".....iiiioiooaddoobgiabdbcgjgfoocaGoioiiGoi.....",
                ".........i.iiiadgjGfgaaaaajGofodaiGoii..ioi.....",
                "..............iajGofobbbbbbfogdai.ioi....i......",

                "agfoccccccdgGbai",
                "iioodddddddaabi.",
                "..ifaaaaaaabai..",
                "...ibdbccabai...",
                "...icdcbbbai....",
                "..iadbccbaiiii..",
                "..idebbcbigjggi.",
                ".iacdbbcbgjGgffi",
                ".iacbbbcgGgfGooi",
                ".iadcbgGooffooi.",
                ".ibdbjgfacboii..",
                ".icsgfoabcbi....",
                ".ibgfoaacdbai...",
                ".ifcoibaccbai...",
                ".iffiiabbbbbi...",
                ".ifoiiibcabcai..",
                "..iiiaabcdbcbai.",
                "...iabcbdbbcbai.",
                "..iabdcdcaabcbai",
                ".iacdcdbbaabcbai",
                "icdcbaabcbdbcbbi",
                "dbbaaacdcbaabbbc",
                "iiiiiabaaiiiiaai",
                "................",

                "................",
                "......dedc......",
                "....debbbbcc....",
                "...ed.adb..bc...",
                "..ecbb..b.c.bc..",
                "..dc.cdacb..ac..",
                "..d...qsqa...c..",
                "..qddcsvpbbbcgj.",
                "..da..pbab.Gjggf",
                "..ac.cd.bacgGfoo",
                "...cca.abjggfoo.",
                "....bcdcGgfoo...",
                "......cbaba.....",
                ".....jGbcbb.....",
                "....ggGocba.....",
                "....fofocba.....",
                "....o.abcda.....",
                "......acdcba....",
                ".....acdbabca...",
                "....acdbacabca..",
                "...adccbaacbb...",
                "..adcbaabcaacba.",
                "..ba..baa..aaa..",
                "................",
            };

            static readonly string[] Waterline =
            {
                "................................................",
                "..................................i.i...........",
                ".........................iiiiiiiiiNitiii........",
                "........................iYYYYYYLYLjYYYfYi.......",
                ".......................iiyyyyyjjjjjLyyyYii......",
                "......................iyyyNNttjttjttjtyYYYi.....",
                ".....................iywAAAAAYYttYtttjtAyyii....",
                ".....................iAyAANNNAAAYYYYYAAANwAyi...",
                ".................iiiiiyxyAAAwAAANNNNAxxwAAAAYi..",
                "................iYYYYYYYxxxYxyyyAAAAyyYxxYyyxi..",
                "...............iiyyyyyyyyyYxxxoooxxooooYxYxxyi..",
                "...........i..iyyyNNNNyyyyYyyyyYoYboYxiYxxAxxi..",
                ".........iiaiiywAAAwAAAwAANNNAAAyybaxxiYxxAxi...",
                ".....iiiiacbaaAyyyyyyyyyyyyyNAAAAAyyYxiYxxAxi...",
                "....iYYYYYYYYYfYYYfYxYxxxYxyyyywNAAAYxiYxxAxi...",
                "...iiyyyywAAyyYyyyyYYxacYxdxxyxyYYyxAYxYxxAxi...",
                "..iyyyNNAAwwAAAyyyyYYYccYxcYxxyxxYxxyxixxxixi...",
                ".iywAAxxyAAwwAANNAAAyycaYxcYxaAxaxiixAiYxYxi....",
                ".iAyyyxxYxxYYyyyyyyyyyyyxxcYxbAxiAi.ii.iYxxi....",
                ".iyxxYxxxYxxxYxxxYxxAAAAYxcYxbAxii.....ixxi.....",
                ".ixiYxiiYxiiYxadYxxxyyyyAAcYxbxxi.......iAi.....",
                "..iiYxiiYxiiYxaaYxxxxYxxycaxxaAxi........i......",
                "....iAi.iAi.iAiaaAxYxAcbxaaYxaAxi...............",
                ".....i...i...i.iiaxYxxxcbaaYxiAxi...............",

                "iaxYxxccbaaYxiAi",
                ".ixAYxaxcbaxiixi",
                ".iAAyxcacbabaii.",
                "iwNAAQwycbbbai..",
                ".ixyywwAAycbai..",
                ".iAyxxxyAAxbai..",
                ".iAxiyxxxyxbai..",
                ".iyxiyybaxcbai..",
                "..ixiicQYAcbi...",
                "...i.ibAdYaai...",
                "....iaAdcbbai...",
                "...iaAycbaai....",
                "...iAQcbbbAi....",
                "..iAYdcbaaAi....",
                "..iycdbbaayi....",
                ".iaadbcccbbi....",
                ".ibcbccbaabaii..",
                ".iQAcabcaabcbbi.",
                "iANQcaabcbadQAbi",
                "iYxcadcbcbaaxyci",
                "iAaabdcaabbaaYbi",
                "xbaacbbaaaabcbbA",
                "iiiayaaiiiiaabai",
                "................",

                "................",
                "..........gjt...",
                ".......yyggGt...",
                "......yYAANNAy..",
                ".....ywAwwAAAAy.",
                "......yYyyxYxA..",
                "....yyyyAxxYxY..",
                "..yYAAwwAyxYxY..",
                ".yANAAAAAAAAyx..",
                "..YYyyyyyxxx....",
                "..yYAxyabbYx....",
                "..x.yxycaaYx....",
                "....Ayacbax.....",
                "....xxqcba......",
                ".....YACca......",
                ".....Ayacba.....",
                ".....xYdcbA.....",
                ".....adbcby.....",
                "....acdccbaa....",
                "...AAdcabccaa...",
                "..NAbbaacbcYy...",
                "..xbaaaccaabyba.",
                ".....baa..aaba..",
                "................",
            };

            static readonly string[] RaisedBells =
            {
                "..i.............................................",
                ".iui...........i................................",
                ".isui...i....iiui............................i..",
                ".isqi..isi..iuisi...............i...........iui.",
                ".iqsi.isui.iuuisui.............iuii....i...iusi.",
                "..isi.isqiiuspisi......i.i.....isiui..isi..iqsi.",
                "..isuiqpqmmppqqsi....iijiLi...iusiuui.iusi.isqi.",
                "..iqsrmMMMMMmrqsi...ijLjjjjii..isipsuiiqsi.isi..",
                "..irhmMiiiiiiMrri..igjggggjggi.isqqppmmqpqiusi..",
                "..irhMiiMMMiimri.iigjggggggGGi.isqrmMMMMMmrsqi..",
                "...iFmMrmmrmMrhaiGgggGGGGGoGgGiirrMiiiiiiMmhri..",
                "...ihFhhrrmrrFabajgoGGooGooooGi.irmiiMMMiiMhri..",
                "....ierFRhhFqbacfGooooooooooooaiihrMmrmmrMmFi...",
                ".....iqrrhmhrraafogooooooooooggiaaFrrmrrhhFhi...",
                ".....ibcrrmhFrraogfffoooooooofgacrrqFhhRFrei....",
                "......iiiiadcFFrboooooffoooofaccrFFahmhrrqi.....",
                ".........iaadcrFrcrcboofoocdrbcrFrabhmrrcbi.....",
                "..........iaaddrFrarrcfoobcrcdrFrabaaaiiii......",
                "...........iaabdrmabhrabbmrFmamrbbaaii..........",
                "............iaabbrmrmrFmchrmamrbbaai............",
                ".............iiaabbdmmrhmmcaabbaaai.............",
                "...............iiaabbcmrmaabbaaaai..............",
                ".................iiaabarmcbaaaaii...............",
                "...................iaabrmcabaai.................",

                "...iaaabbbaari..",
                "...iaaaabaaabi..",
                "...icdaaaaabi...",
                "..iadmeaabbbai..",
                "..iaFemmbbbbai..",
                ".irrmMabbabai...",
                ".immmabacbbi....",
                "..iMaddcbai.....",
                "...icqcbcaai....",
                "..iapdbabbaii...",
                "..iqdabaicarei..",
                "..icbbbaiarmrmi.",
                "..ibcbabbrmMMi..",
                "...ibcadmmMii...",
                "...ibddbcbai....",
                "..iarecabbbai...",
                "..imrdbbaabai...",
                ".irrdcbcbacbaii.",
                "iemmcabbaaabcbai",
                "ircdbaabcbaabcbi",
                "iadcaacdbcbaaabb",
                "dbaabcbaacbbaaba",
                "iiiabbaiiibaiiii",
                "................",

                "................",
                ".u...u..........",
                ".ss.qs....u...u.",
                ".qmMmq....sq.ss.",
                ".hMiMr.jg.smmms.",
                "..hrrjgGgfrMimF.",
                "...shroffoFrrh..",
                "...cmhraabhhr...",
                "....cmrabhra....",
                ".....crmrra.....",
                ".....abhrba.....",
                ".....cmcbba.....",
                "....arcbaa......",
                "....hcbcba......",
                "....mcabbba.....",
                ".....ccbbaa.....",
                "...rhgcbaba.....",
                "...mbcaaba......",
                "....acba.bca....",
                "...acdbb.abba...",
                "..adbcaba.aca...",
                ".acdabcbaaabca..",
                "..aa.aba...aa...",
                "................",
            };
        }
    }
}
