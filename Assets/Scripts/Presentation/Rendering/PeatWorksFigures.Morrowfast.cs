using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksFigures
    {
        // The eight poses share the existing stride, reaction and attack rows.
        // Use the saved identity even after a walk to the Second Bowl.
        private const int FirstWatcher=Sorter+1, LastGuest=FirstWatcher+7;

        private static readonly string[] CourtNames =
        {
            "MorrowfastNemm", "MorrowfastHesta", "MorrowfastVennit", "MorrowfastPell",
            "MorrowfastOrrit", "MorrowfastSella", "MorrowfastFarra", "MorrowfastEdden"
        };

        private static int CourtBody(Zone zone, Entity owner)
        {
            if (owner?.GetPart<MorrowfastResidentPart>() is not { } person ||
                person.ParentEntity != owner || owner.SpatialZone!=zone ||
                !owner.HasTag("Creature") || owner.HasTag("Corpse") ||
                owner.GetPart<BrainPart>()?.ParentEntity!=owner || owner.GetPart<Body>()?.ParentEntity!=owner ||
                owner.GetStat("Hitpoints") is not { BaseValue:>0 } hp || hp.Owner!=owner ||
                owner.HasTag("Item") || owner.HasTag("Player") ||
                owner.GetPart<MorrowfastPropPart>() is not { } prop || prop.ParentEntity!=owner ||
                prop.ComponentId!=person.ResidentId ||
                owner.GetPart<PhysicsPart>() is not { InInventory:null, Equipped:null, Takeable:false } p ||
                p.ParentEntity!=owner ||
                owner.GetPart<RenderPart>() is not { Visible:true, RenderString:"@", RenderLayer:10 } r ||
                r.ParentEntity!=owner || !string.IsNullOrEmpty(r.VisualVariant) ||
                !string.IsNullOrEmpty(r.BackgroundColor) || !string.IsNullOrEmpty(r.GlyphVariants) ||
                !string.IsNullOrEmpty(r.TileColor) || !string.IsNullOrEmpty(r.DetailColor)) return 0;

            int i = System.Array.IndexOf(MorrowfastContent.ResidentIds,person.ResidentId);
            if ((uint)i>=CourtNames.Length || owner.BlueprintName!=CourtNames[i] ||
                r.ColorString!=(i < 2 ? "&y" : i==2 ? "&C" : "&g")) return 0;
            bool canonical = i switch
            {
                6 => r.VisualID=="actor.morrowfast_farra",
                7 => r.VisualID=="actor.morrowfast_edden",
                _ => string.IsNullOrEmpty(r.VisualID)
            };
            return canonical && MorrowfastSceneRuntime.FindOwner(zone,person.ResidentId)==owner
                ? FirstWatcher+i : 0;
        }

        private static readonly string[][] CourtRows =
        {
            new[] // Nemm · Hushed bell
            {
                "....######......", "...#imnvvm#.....", "..#fiigvnnm#....",
                "..#givgmnvv#....", ".##bggyyyygg#...", ".#mmnnvvvvvm#...",
                "..#n#bshhhk#....", "..#v#h#hh#h#....", "..#tnbtccat#....",
                ".##tccttaat##...", ".#iivnaftnvm#...", "#mmvnnnefitn##..",
                "#nv#ttcaaybiig#.", "#a##nntag#efgc#.", "#t#iggge##gacc#.",
                "#vhbbbge#cgbgg#.", "#n#talct#egbe#..", ".##ttaatnegb#...",
                "..##ttnnb##g#...", "...#eb#.#ebb#...", "...#bk#.#bkb#...",
                "..#ebb#.#bbe#...", "..#####.#####...", "................",
            },
            new[] // Hesta · Spear and slate
            {
                "..#.....###.....", ".#m#...#ory#....", ".#w#..#yyrr#....",
                ".#m#.##kgke##...", "#mv##gmggeev#...", "#mv##yggggygg#..",
                ".#e##vnn#bssh#..", ".#g##vnh#hh#h#..", ".#e##nnkbshhk#..",
                ".#e###mvpmdpm#..", ".#e##imnygrdn##.", ".#e#vvdgg#mnnp#.",
                ".#e#ndggd#giiv#.", "#shebgrrr#gmvn#.", "#ehhbddbb#gni##.",
                ".#e#byggg#gmnh#.", ".#e#npdrdd###e#.", ".#e#nrrdddk###..",
                ".#e#dddnunnn#...", ".#e##eb##be#....", ".#e##bk##kb#....",
                ".#b##eb##bb##...", ".###.##.#####...", "................",
            },
            new[] // Vennit · Quill and paper
            {
                ".......###......", "......#fff#..##.", "......#utn###wf#",
                "......#icc#mwf#.", "....##nittkwf#..", "...#umcmaccg##..",
                "...####gnnvgwg#.", "....#nu#bsfsk#..", "....#ku#h#hh#h#.",
                "...##nuuksshk#..", "...#upnnmcca#...", "..#umupnnciiv##.",
                "..#pnv#n#iffii#.", "..#uunm#ihilfi#.", "..#kvvm#suulfh#.",
                "..#uunbshtuigh#.", "..#pnnu#ssisl#..", "..#uunnca###c#..",
                ".#punnvttcnat#..", ".#uunnvmnactt#..", "#uppunmvnnatt#..",
                "#nn#bbb##ebbe#..", ".###.##..####...", "................",
            },
            new[] // Pell · Boots toe-down
            {
                "................", "......####......", "....##lliw##....",
                "...#nlmiiiil#...", "...#llivnvvm#...", "..#bn#ebshhe#...",
                "..#vl#h#hh#h#...", "..#nl#sehses#...", "..#k#nliiiil#...",
                "..##e#llllv##...", "...#b#nnvvne##..", "..#lliggbybgg#..",
                "..#lvv#eb#v#e#..", "..#vvn#ig#i#h#..", "..#lnnb#gbbbh##.",
                "..#vhhs##e#bee#.", "..##shsebeb#bb#.", "..#vv###kbk###..",
                "..#nnn#ekk#ee#..", "...#be#######...", "...#kb#.#bk#....",
                "..#beb#.#bbe#...", "..#####.#####...", "................",
            },
            new[] // Orrit · Open coil
            {
                "................", "......####......", "....##mllw##....",
                "...#wililmil#...", "..#nlmvimmln#...", "..#lvn#nbshs#...",
                "..#vm#h#hh#h#...", "...#m#swsvvv#...", ".##n#nlliwll#...",
                "#egyg##vvvln#...", "#yfgey#vvk#be#..", "#g##bg#kgggml#..",
                "#g#.#g#ygggnl#..", "#e##eg#geeb#h#..", "#fyshs#egbg#sh#.",
                ".#ggge#bggeesh#.", "..#gg#bggbe#s#..", "..#lb#eebbb###..",
                "..#nb#ebebeb#...", "...#b#eb#bb#....", "...#bk#.#kb#....",
                "..#ebb#.#bbe#...", "..#####.#####...", "................",
            },
            new[] // Sella · Second Bowl
            {
                "................", "....######......", "...#prrorp##....",
                "..#rrooorrdr#...", "..#rofrdddrr#...", ".#d##gggggyg#...",
                "#rd#bkhsshhk#...", "#d#d#hh#hh#h#...", ".#rd#hhshhhk#.#.",
                ".#d#kbshbehk##m#", "..##drkshsk##nv#", "..#rhooitid##mi#",
                "..#rrnifiig##g#.", "..#dd#iwgggogb#.", "..#phhbwiimmmhh#",
                "..#dhhsaaaaatsh#", "..#vrw#ttttt###.", "..#ddili###dg#..",
                "..#rndiiiiird#..", "..#dddllllldd#..", "...#bk#.#bkb#...",
                "..#ebb#.#bbe#...", "..#####.#####...", "................",
            },
            new[] // Farra · Braids and garden blade
            {
                "................", "...##...........", "..#cj#...##.....",
                "..#LjJ###j#.....", "...#Lggyyg#.....", "..#eygiggge##...",
                ".#gyyyyygggee#..", "#ggygggeeegbbg#.", ".##eb#shhhsk##..",
                "...#b#h#hh#h#...", "..#ebjbssse##...", "..#bbjjccjjh#...",
                "..##e#LjfL#e#...", ".#s#b#icLi#b#...", ".#h#y#LLLi#y##..",
                ".#e##jjfjj##s#..", ".#et#LcfLL#hh#..", "#mv#ajgfgja##...",
                "#mn#Lggggjj#....", ".##ajjLijjLg#...", "..##eb#.#be##...",
                "...#bbe##beb#...", "...####.#####...", "................",
            },
            new[] // Edden · Wet hood and rolled pack
            {
                "................", "................", "......#####.....",
                ".....#vvnvv##...", "...##vmnnnuvv#..", "..#uwmnnnvnnn#..",
                "..#inunv#kkkn#..", "..#lnnnkshhhk#..", ".#llvnn#h#hh#h#.",
                ".#n#uvnnkseb#...", ".#v#nupmpnnv#...", "#eb##mpunupip#..",
                "#ig#vvnckgipn#..", "#eb#ununipkpn#..", "#eb#vnpipn#nu#..",
                "#ig#uugpnng#sh#.", "#en#hsuunkg#sh#.", ".###shnnkgu###..",
                "..#p##ukkuun#...", "..#ungb#bbb#....", "..##eb#.#kb#....",
                "..#bkb#.#bbb#...", "..#####.#####...", "................",
            },
        };
    }
}
