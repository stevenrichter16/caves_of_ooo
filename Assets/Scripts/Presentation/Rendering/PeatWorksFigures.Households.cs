using CavesOfOoo.Core;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksFigures
    {
        // A stable, sparse set of poses shared by the map, motion and Examine.
        // Use saved identity alone for the second outfit. Jobs, fatigue, stock,
        // movement and renamed characters cannot cause costume changes.
        private const int Quarter=Shop+1,
            Host=Quarter+1,
            Senior=Host+1,
            SeniorWrap=Senior+1,
            Clerk=SeniorWrap+1,
            ClerkCoif=Clerk+1,
            Local=ClerkCoif+1,
            LocalWrap=Local+1,
            Youth=LocalWrap+1,
            YouthCap=Youth+1,
            Alarm=YouthCap+1,
            Dealer=Alarm+1,
            LocalBraid=Dealer+1;

        private static bool Alternate(Entity owner)
        {
            // Use an odd prime before taking parity. The low bit of the raw
            // FNV hash correlates strongly with consecutive numeric IDs.
            const int buckets=41;
            return (FormationSelector.StableIndex(owner.ID,buckets)&1)!=0;
        }

        private static int TownBody(Entity owner, RenderPart render)
        {
            if (owner.BlueprintName=="VillageChild" && render.RenderString=="c")
                return Alternate(owner) ? YouthCap : Youth;
            if (owner.BlueprintName=="Villager" && render.RenderString=="p" && render.ColorString=="&R"
                && owner.GetPart<ConversationPart>() is { ConversationID:"Strongman_Quest" } talk
                && talk.ParentEntity==owner
                && owner.GetPart<QuestBeaconPart>() is { Quest:"StrongestInOoo" } giver && giver.ParentEntity==owner)
                return Alarm;
            if (render.RenderString!="@") return 0;
            return owner.BlueprintName switch
            {
                "Merchant" => Alternate(owner) ? Dealer : Shop,
                "Scribe" => Alternate(owner) ? ClerkCoif : Clerk,
                "Quartermaster" => Quarter,
                "Innkeeper" => Host,
                "Elder" => Alternate(owner) ? SeniorWrap : Senior,
                "Villager" => FormationSelector.StableIndex(owner.ID,3) switch
                {
                    0 => Local, 1 => LocalWrap, _ => LocalBraid
                },
                _ => 0
            };
        }

        private void BuildHouseholds()
        {
            Build(Quarter-Watch+1,"Quartermaster");
            Build(Host-Watch+1,"Innkeeper");
            Build(Senior-Watch+1,"Elder");
            Build(SeniorWrap-Watch+1,"Elder");
            Build(Clerk-Watch+1,"Scribe");
            Build(ClerkCoif-Watch+1,"Scribe");
            Build(Local-Watch+1,"Villager");
            Build(LocalWrap-Watch+1,"Villager");
            Build(Youth-Watch+1,"VillageChild");
            Build(YouthCap-Watch+1,"VillageChild");
            Build(Alarm-Watch+1,"Villager");
            Build(Dealer-Watch+1,"Merchant");
            Build(LocalBraid-Watch+1,"Villager");
        }

        private static string[] HouseholdRows(int body) => body switch
        {
            Quarter => QuarterArt,
            Host => HostArt,
            Senior => SeniorArt,
            SeniorWrap => SeniorWrapArt,
            Clerk => ClerkArt,
            ClerkCoif => ClerkCoifArt,
            Local => LocalArt,
            LocalWrap => LocalWrapArt,
            Youth => YouthArt,
            YouthCap => YouthCapArt,
            Alarm => AlarmArt,
            Dealer => DealerArt,
            LocalBraid => LocalBraidArt,
            _ => Hood
        };

        private static readonly string[] QuarterArt =
        {
            ".....######.....",
            "....#immmvi#....",
            "...#iwwiimmv#...",
            "...#mmvbebbv#...",
            "...#vbsshhhh#...",
            "...#vshh#hh##...",
            "...#nbssshhs#...",
            "...#bmiwmwim#...",
            "..#drbmmimm##...",
            ".#drrodbmm#rn#..",
            ".#rroyrdddrvn#..",
            ".#drvwyrdnvyy##.",
            ".#dnn#rgyn#iif#.",
            ".#snv#drvg#wwi#.",
            ".#hsb#bkeg#hhs#.",
            "..##benngn####..",
            "...#ndrvnvnd#...",
            "...#nrdngvnr#...",
            "...#dbbgbbed#...",
            "....#nk##nn#....",
            "....#bk##kb#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] HostArt =
        {
            "......###.......",
            "....##sgh##.....",
            "...#bgeeggg#....",
            "..#ebbbbegge#...",
            "..#bbshshbbg#...",
            "..#ebhh#hs#b#...",
            "..#ebbshhhsh#...",
            "..#bgebsessb#...",
            "..##b#ehh#b##...",
            "..#ttcwwiwtca#..",
            ".#taawwwiiwtta#.",
            ".#ta#wwfifi#tt#.",
            ".#sh#wwwwii#sh#.",
            ".#hs#wisgbw#hs#.",
            "..###wiggbw###..",
            "....#wwhiiw#....",
            "...#twwwwiiat#..",
            "...#tciiiiaat#..",
            "...##ttttttt##..",
            "....#bn##nb#....",
            "....#kb##bk#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] SeniorArt =
        {
            ".....######.....",
            "....#miiwwi#....",
            "...#vwiwwiww#...",
            "...#mibeesmi#...",
            "...#vhishhwi#...",
            "...#mh#sh#hm#...",
            "...#vbsshhsm#...",
            "..#miwwiwmww#...",
            "..#vmiwmwwi##...",
            ".#nntmiiwmtt##..",
            ".#vaatimmtty#y#.",
            ".#taatcwtctt#e#.",
            ".#v#tttcttashe#.",
            ".#h#nttattt#sb#.",
            ".#s#ttttctt##b#.",
            "..##nntaatt#eb#.",
            "...#nttattt#eb#.",
            "...#nacccaa#eb#.",
            "...#ntttttn#eb#.",
            "....#nk##nn#eb#.",
            "....#kb##kn#eb#.",
            "...#vvb##bvv#b#.",
            "...####..######."
        };

        private static readonly string[] SeniorWrapArt =
        {
            ".....#####......",
            "....#iuuup##....",
            "...#mippuffp#...",
            "...#mlffpeep#...",
            "...#mebsshsb#...",
            "...#vsh#hh#h#...",
            "..#gvhsbshshg#..",
            "..#umibshssiu#..",
            "..#vmimbgbmmp#..",
            ".#pumvvywymuup#.",
            ".#puuvpbgbpuu#..",
            ".#upupuuypupg#..",
            ".#nn#ppyfuppsh#.",
            ".#sh#npuuupuhs#.",
            ".#hs#vupypu###..",
            "..###ppuupuu#...",
            "...#upppypupu#..",
            "..#puuupypupu#..",
            "..#uugggfgggu#..",
            "...##uu##uu##...",
            "....#bb##bb#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] ClerkArt =
        {
            "............##..",
            ".....######wif#.",
            "....#inuun#wi#..",
            "...#iupppv#w#...",
            "...#vugggfm#....",
            "...#msbhhhh#....",
            "...#vhh#hh##....",
            "...#bshhhsh#....",
            "....#bbsssb#....",
            "...#puiiwip##...",
            "..#ppuumiupu#...",
            "..#uupuuuuyup#..",
            "..#up#########..",
            "..#ss#wwifwih#..",
            "..#hh#wiiffhs#..",
            "...#b#iiifiib#..",
            "...#upbbgbbu#...",
            "...#upugggup#...",
            "...#nuuuuuun#...",
            "....#nk##nk#....",
            "....#kb##bk#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] ClerkCoifArt =
        {
            "...##...........",
            "..#wi######.....",
            "..#imwwiwiw#....",
            "...#vvmmifii#...",
            "...#pvmbbbmm#...",
            "...#vvbhhhhm#...",
            "...#pms#hh#v#...",
            "...#mmssbshm#...",
            "...#impbssvi#...",
            "..#puuiibguvp#..",
            "..#ppvumybpvup#.",
            "..#uuvbmmugpu#..",
            "..#pv#bbgpp###..",
            "..#sh#wwggwsh#..",
            "..#hh#iieeihs#..",
            "...###wwggw##...",
            "...#upbbgbpu#...",
            "...#uuuggppu#...",
            "...#nupuuupn#...",
            "....#nk##nk#....",
            "....#kb##bk#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] LocalBraidArt =
        {
            "....#####.......",
            "...#egggg##.....",
            "..#egyeeeeg#....",
            "..#eebshshb#....",
            "..#bee#hh#s#....",
            "..#egbshhhs#....",
            "...#ebsshs#.....",
            "..#gebtebt##....",
            "..#bgbiaaitv#...",
            ".#egbieaaciiv#..",
            ".#eb#wtaaatiw#..",
            "..#g#htaaat#s#..",
            "..#b#shbat#hh#..",
            "..##bebgyebb#...",
            "...#itttaatv#...",
            "...#ittaatav#...",
            "...#mtatataa#...",
            "..#vincaaacnv#..",
            "..#vvnnnnnnvv#..",
            "...##bb##bb##...",
            "....#kb##bk#....",
            "...#eeb##bee#...",
            "...####..####...",
            "................"
        };

        private static readonly string[] LocalArt =
        {
            ".....######.....",
            "....#begeeg#....",
            "...#eeebbbbe#...",
            "...#bebshshb#...",
            "...#bbshhhhb#...",
            "...#bsh#hh#b#...",
            "...#besshshb#...",
            "....#bbshsb#....",
            "...#gggyeeyg#...",
            "..#nteeegyta#...",
            "..#vaatyetta#...",
            "..#ta#teatt#a#..",
            "..#vs#statn#s#..",
            "..#sh#bgbbb#h#..",
            "...###taatt##...",
            "....#nttatt#....",
            "....#taattat#...",
            "...#tccaaacc#...",
            "...#nttttttn#...",
            "....#nn##nn#....",
            "....#bk##kb#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] LocalWrapArt =
        {
            "....######......",
            "...#ntacaa##....",
            "..#vtttaaat#....",
            "..#taaccttvt#...",
            "..#nttbeebtb#...",
            "...#tsh#sh#h#...",
            "...#ebhssshs#...",
            "...#bssbheb#....",
            "....#tggfhg#....",
            "...#itebgttv#...",
            "..#vmiibbiimv#..",
            "..#vm#iibii#v#..",
            "..#nh#vibii#h#..",
            "..#hs#bbgyb#s#..",
            "...##nimvmi##...",
            "....#nimvvv#....",
            "...#nmiivmmv#...",
            "...#vvvmmvvn#...",
            "...#bbbegbbb#...",
            "....#nn##nn#....",
            "....#kb##bk#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] YouthArt =
        {
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "......###.......",
            "....##org##.....",
            "...#rorgorr#....",
            "...#ddrogrrd#...",
            "...#eehhhheb#...",
            "...#bhh#hh#h#...",
            "...#bbshhhsb#...",
            "....#dbyyyb#....",
            "...#roggyyro#...",
            "...#rdrygrrd#...",
            "...#hsrorrsh#...",
            "....#beeeeb#....",
            "....#kb##bk#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        // The short point of the cap leans left. A small wooden tell is
        // held close, below the scarf, clear of the shared walk cycle.
        private static readonly string[] Ellun =
        {
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            ".....##.........",
            "....#cc##.......",
            "....#acc####....",
            "...#aattaaca#...",
            "..#tcaaacccca#..",
            "..#bbbbeeeeeeb#.",
            "...#bbhhshsh#...",
            "...#esh#hh#h#...",
            "...#bbhshhhb#...",
            "...#taccfcat#...",
            "..#tethggses#...",
            "..#tathbibtt#...",
            "...#ttaabbtt#...",
            "....#bk##kb#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] YouthCapArt =
        {
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            ".....######.....",
            "....#bcaaat#....",
            "...#taaccaaa#...",
            "..#tattteebb#...",
            "...#tehsbhsh#...",
            "...#bhh#sh#h#...",
            "...#bbhshhhb#...",
            "....#ggfyeeb#...",
            "...#aacggyaa#...",
            "...#tttgattt#...",
            "...#shcgachs#...",
            "....#baaaab#....",
            "....#bk##kb#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] AlarmArt =
        {
            "....#...##......",
            "...#b###ge##....",
            "...#ggeeebeg#...",
            "...#eehshheb#...",
            "...#b#mhsh#h#...",
            "...#sh#hh#hh#...",
            "..##sbhsshhb##..",
            ".#hhbeskkbeshh#.",
            ".#shbbshhssbhs#.",
            ".#rrygggggyrdr#.",
            "..#orddrrrdrr#..",
            "..##roroorr##...",
            "...#rddgdrd#....",
            "...#rbbgbbb#....",
            "...#rdorrrd#....",
            "...#rdrroor#....",
            "...#rodrrdr#....",
            "...#rdoyyrr#....",
            "...##ddrrdd#....",
            "....#nn##nn#....",
            "....#kb##bk#....",
            "...#eeb##bee#...",
            "...####..####..."
        };

        private static readonly string[] DealerArt =
        {
            ".....#####......",
            "....#bbebb#.....",
            "...#egbgggb#....",
            "..#bbbyyyebb#...",
            "..#keshhhhsb#...",
            "..#bbs#sh#sb#...",
            "..#bgsshhssh#...",
            "..#bbgeebbg##...",
            "..#pkbgggbup#...",
            ".#ppyypppyypu#..",
            ".#upuugfgpuuu#..",
            ".#nun#byupu#p#..",
            ".#msn#gbpup#s#..",
            ".#hhbbgbyybhh#..",
            "..####yfggi##...",
            "...#uugwfgbu#...",
            "...#uppyggup#...",
            "...#upppppup#...",
            "...#gyggyggg#...",
            "....#uu##uu#....",
            "....#kb##bk#....",
            "...#eeb##bee#...",
            "...####..####..."
        };
    }
}
