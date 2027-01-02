using System;
using CavesOfOoo.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // These small, hand-authored poses use the same 16 x 24 cell and baseline as
    // the opening actors. The player's hood stays gold at every light level.
    internal sealed partial class PeatWorksFigures : IDisposable
    {
        private static readonly string[] Hood =
        {
            "......####......",
            ".....#fffg##....",
            "....#fyygyyg#...",
            "...#gyyggfffg#..",
            "...#gyge#####g#.",
            "..#ege##kkkk##..",
            "..#eg#kkkfkfk#..",
            "..#ee#kkkfkfk#..",
            ".#gee##kkkk##...",
            ".#beergffffg#...",
            "..#brroooorr#...",
            ".#bb#grrregg#...",
            ".#fb#gyge#yg#...",
            ".#bb#ege#gyg##..",
            ".#bb#ee#fyyg#b#.",
            "..##ege#bbbfb#..",
            "..#egg#fg#g#e#..",
            "..#ege#yygge##..",
            ".#eeg#ggbeeg#...",
            ".####bbb#bb##...",
            "....#kb#.#bk#...",
            "....#eb#.#be##..",
            "....####.#####..",
            "................"
        };

        // Weight on the near foot, then the far foot. Arm and cape lift together.
        private static readonly string[] Stride =
        {
            "..#eg#gyygeg#...",
            ".#egg#ggbege#...",
            ".#eb#b##bbb##...",
            ".###bk#.##bb#...",
            "...#bb#...#eb##.",
            "..####....#####.",
            "................"
        };
        private static readonly string[] Step =
        {
            "...#ee#yyge##...",
            "..#ee#gggee#....",
            "..###bbb#bb#....",
            ".....#kb#b#.....",
            ".....#bb###.....",
            ".....#####......",
            "................"
        };

        private static readonly string[] Maw =
        {
            "...###....###...",
            "..#oor####roo#..",
            "..#f#fgooogf#f#.",
            ".#rg#grorryg#g#.",
            ".#borrrbbrroob#.",
            ".#rbkkk##kkkbr#.",
            "#oo#fkkffkkf#oo#",
            "#or#kdkddkdk#ro#",
            "#rb#dfddddfd#br#",
            "#bo#rrroorrr#ob#",
            "#orbgffyyffgbrb#",
            ".#r#gggeeegg#r#.",
            ".#b#b######b#b#.",
            "#yrr#......#rry#",
            ".#.#........#.#."
        };

        private static readonly string[] Bands =
        {
            "........####....",
            ".......#ooyr#...",
            "......#rgrfo##..",
            "......#bobkkk#..",
            "......#erfff#rr.",
            "......#gg##...r.",
            ".....#foe#......",
            ".....#ffb#......",
            ".....#ro#.......",
            "..###borb###....",
            ".#ogr#ff#rro##..",
            "#rrfo#brbgfyoo#.",
            "#bgfooorgfrrbo#.",
            ".##berrrbe##eb#.",
            "...######...##.."
        };

        // Distinct outlines first. The watcher's swept cap, the keeper's
        // knotted linen and the merchant's pack remain visible at walking zoom.
        private static readonly string[] Watcher =
        {
            "..###...........",
            ".#roo#######....",
            "#ro##bgffggb#...",
            ".##.#gnvvvng#...",
            "...#bgmvvvnn#...",
            "..#bgfffyyyyg##.",
            "..#enb#########.",
            "..#en#kkhkhk#...",
            "...#n#kkhkhk#...",
            "..#brroggbeb#...",
            ".#orrroooorr#...",
            "#rr#nrrrrrnvm#..",
            ".##gvmmvgbnvv#..",
            "..#gfnnvbgnne#..",
            "..#nvvnbbg#eg#..",
            "..#bgge#yge#b#..",
            "..#kbh#bbbg##...",
            "..#nbrrogrrb#...",
            ".#bnnvn#nnbb#...",
            ".####b#.#bb##...",
            "...#eb#.#be#....",
            "...#kk#.#kkb#...",
            "...####.#####...",
            "................"
        };
        private static readonly string[] Keeper =
        {
            "....######......",
            "..##iwwwwi##....",
            ".#wiwiillwwi#...",
            ".#liiwiwwwwll#..",
            "..#taccciaatt#..",
            ".#a#ll#####ll#..",
            ".#w#bshshshb#...",
            ".#i#bskhskhb#...",
            "#il#besssssb#...",
            ".#t#beesheb#....",
            ".#a#taaiwwac#...",
            ".##acccaiiac#...",
            ".#wi#caaca#iw#..",
            ".#il#waaaaw#i#..",
            "..#s#taaaat#s#..",
            "..#h#eiwwig#e#..",
            "...#ageiibta#...",
            "..#tccattaca#...",
            "..#taiwwwwia#...",
            ".#ttttaaaattt#..",
            "..##eb###be##...",
            "...#bb#.#bbe#...",
            "...####.#####...",
            "................"
        };
        private static readonly string[] Wayfarer =
        {
            ".....######.....",
            "....#aiccca#....",
            "...#attcctta#...",
            ".###eyyyyyge#...",
            "#fff#eg#######..",
            "#gey#kkkhkhk#...",
            "#bbg#kekhkhk#...",
            "#geg#bessseb#...",
            "#bbg#belili#....",
            "#geb#ggiliig#...",
            "#beg#pggggpp#...",
            "#feb#uvppegup#..",
            "#geg#uvpppgup#..",
            "#ge#gvuepp#gg#..",
            "#bb#hppgpp#bh#..",
            ".###bgggbge##...",
            "..#u#bbg#bug#...",
            "..#upgggpppu#...",
            ".#uuvpuuppuu#...",
            ".###eb###be##...",
            "...#bk#.#kb#....",
            "...#eb#.#bbe#...",
            "...####.#####...",
            "................"
        };

        // A sloped waxed cap, an oilskin shoulder cape and a peat spade.
        private static readonly string[] Cutter =
        {
            "................",
            "......#####.....",
            ".....#ggygg#....",
            "....#gyeeggg#...",
            "...#ggegggyyg#..",
            "..#fyyyyyggggg#.",
            ".#gggggeeeebb##.",
            "..####bshhhh#...",
            "....#ebh#hs##...",
            "..#m#ksshhh#....",
            "..#v#tbbssb##...",
            "..#n#cccaattt#..",
            "...##aactttaa#..",
            "...#ettnnnetn#..",
            "...#snvbbebhs#..",
            "...#h#nbebbn#...",
            "...#e#nnvnvn#...",
            "..#mv#ttnaat#...",
            "..#lv##tttt##...",
            "..####eb##be#...",
            ".....#bk##bk#...",
            "....#ee###ee##..",
            "....####.#####..",
            "................"
        };

        // The local counter merchant wears an indigo mantle with a brass clasp.
        // Only a traveler should have the tall load on their back.
        private static readonly string[] Shopkeeper =
        {
            "................",
            "......#####.....",
            ".....#ppppp##...",
            "....#pupppupu#..",
            "....#ppfgggee#..",
            "...#puueghhhh#..",
            "...#uuebhs#hs#..",
            "...#ukbsshhhs#..",
            "....#kbhsshs#...",
            "...##uuubbeb#...",
            "..#upppuyfupu#..",
            "..#upuuugupup#..",
            "..#uuvnmgvnpu#..",
            "..#vnsbbgybhs#..",
            "..#nh#eggeb#h#..",
            "...##pnvvnnu#...",
            "....#uunvnnp#...",
            "...#uppupupu#...",
            "...#uugggggu#...",
            "....##eb#be##...",
            ".....#bk#kb#....",
            "....#ebb#bbe#...",
            "....####.####...",
            "................"
        };

        internal const int Watch = 3, Dress = 4, Trade = 5, Dig = 6, Shop = 7;
        private const int Herbalist=LocalBraid+1;
        private const int Reader=Herbalist+1, Sorter=Reader+1;
        internal const int TellChild=TeodraBody+1;
        internal const int Courier=TellChild+1;
        internal const int ResidentCount = Courier-Watch+1;

        // Green fingers, a tied bundle of medicinal leaves and a wide woven hat.
        private static readonly string[] Gatherer =
        {
            ".......##.......",
            "......#if#......",
            "....##iggig#....",
            "...#igyigegi#...",
            "..#gggeeggeb##..",
            ".#iiiggggggge##.",
            "##bbkkkkkkkkbb#.",
            "..#akssshshk#...",
            "..#tksksgskk#...",
            ".#ct#mmshhm#....",
            ".#aa#iwimml#.#..",
            "#taat#imml#a#c#.",
            "#tcaat#ll#tt#t#.",
            "#tattatbbta#ct#.",
            ".#tnatgbgtt#a#..",
            ".#ntkggebb#ta#..",
            ".#ttg#eeeb#ts#..",
            ".#agtt#bb#tt#...",
            ".#ttnnnttttn#...",
            "..##bb####b##...",
            "...#ek#..#ek#...",
            "..#geb#..#beg#..",
            "..####...#####..",
            "................"
        };

        // Let gameplay parts and custom names change without replacing the
        // body. A changed glyph or explicit visual is a different appearance.
        internal static bool IsOilStrainer(Entity owner) =>
            owner?.BlueprintName == "Creature" && owner.HasTag("Creature") && !owner.HasTag("Player")
            && owner.GetPart<LocalProducerPart>()?.Goods == "LampOil"
            && owner.GetPart<RenderPart>() is { Visible: true, RenderString: "@", ColorString: "&c", RenderLayer: 10 } render
            && string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant)
            && string.IsNullOrEmpty(render.GlyphVariants);

        internal static bool IsMarketWorker(Entity owner) =>
            owner?.BlueprintName == "Creature" && owner.HasTag("Creature") && !owner.HasTag("Player")
            && (owner.HasTag("MeatCurer") || owner.HasTag("SaltPanWorker") || owner.HasTag("FieldCook")
                || owner.HasTag("InkMaker") || owner.HasTag("IntakeProvisioner"))
            && owner.GetPart<RenderPart>() is { Visible: true, RenderString: "@", ColorString: "&g", RenderLayer: 10 } render
            && string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant)
            && string.IsNullOrEmpty(render.GlyphVariants);

        internal static int LocalBody(Zone zone, Entity owner)
        {
            if (zone?.ZoneID==MorrowfastSceneRuntime.ZoneID) return CourtBody(zone,owner);
            if (owner==null || !owner.HasTag("Creature") || owner.HasTag("Player") || owner.HasTag("Item")) return 0;
            bool settled=PeatWorksRelief.TownAt(zone)!=TownStyle.None || BeatingRelief.HasShelters(zone);
            bool quay = zone?.ZoneID==SumpholdCompositionPlan.ZoneID;
            bool herbs=owner?.BlueprintName=="JungleHermit" && !quay && PeatWorksRelief.Supports(zone);
            bool camp=zone?.ZoneID is DrownedLedgerCompositionPlan.ZoneID or PeatWorksRelief.QuietDoor;
            if ((!settled && !quay && !herbs && !camp && !SoddenDistrictPlan.IsSupportedZone(zone?.ZoneID))
                || owner.SpatialZone != zone
                || owner.GetPart<RenderPart>() is not { Visible:true } render
                || render.ParentEntity != owner || !string.IsNullOrEmpty(render.VisualID)
                || !string.IsNullOrEmpty(render.VisualVariant) || !string.IsNullOrEmpty(render.GlyphVariants)
                || owner.GetPart<PhysicsPart>() is not { Takeable:false, InInventory:null, Equipped:null } physics
                || physics.ParentEntity!=owner) return 0;
            if(settled && !quay && zone.ZoneID!=DrownedLedgerCompositionPlan.ZoneID)
            {
                if(render.RenderLayer!=10 || !string.IsNullOrEmpty(render.BackgroundColor))return 0;
                if(zone.ZoneID==StillleafSaltVault.ZoneId &&
                    owner.BlueprintName==StillleafSaltVault.IndexerBlueprint && owner.ID==StillleafSaltVault.IndexerId &&
                    render.RenderString=="@" && render.ColorString=="&W" &&
                    owner.GetPart<StillleafResidentPart>() is { ResidentId:"indexer" } file && file.ParentEntity==owner)
                    return TeodraBody;
                if(zone.ZoneID==LastCounterCompositionPlan.ZoneID && render.RenderString=="@" &&
                    owner.BlueprintName=="SaccharineEnvoy" && render.ColorString=="&Y")return Courier;
                if(zone.ZoneID==FirstTentCompositionPlan.ZoneID && render.RenderString=="@")
                {
                    if(owner.BlueprintName=="TentRightHost" && render.ColorString=="&y")
                    {
                        // Both hosts serve the same office. The robe opens
                        // into a two-handed greeting on the gathering mat.
                        return BeatingRelief.OnOathMat(zone,owner)?OathBody:ThresholdBody;
                    }
                    if(owner.BlueprintName=="SaltMaster" && render.ColorString=="&W")return SaltLedgerBody;
                }
                if(zone.ZoneID==WellmeetCompositionPlan.ZoneID)
                {
                    if(owner.BlueprintName=="Villager" && render.RenderString=="f" && render.ColorString=="&w" &&
                        owner.GetPart<ConversationPart>() is { ConversationID:"Warren_Quest" } villager &&
                        villager.ParentEntity==owner &&
                        owner.GetPart<CavesOfOoo.Storylets.QuestBeaconPart>() is {Quest:"ClearTheWarren"} appeal &&
                        appeal.ParentEntity==owner)return LoamBody;
                    if(owner.BlueprintName=="DirtGnome" && render.RenderString=="g" && render.ColorString=="&y" &&
                        owner.GetPart<CavesOfOoo.Storylets.AddFactWhenSlain>() is { Fact:"warren_gnomes_routed" } grub &&
                        grub.ParentEntity==owner)return ScrabbleBody;
                }
                if(zone.ZoneID==WellmeetCompositionPlan.ZoneID && render.RenderString=="@")
                {
                    if(owner.BlueprintName=="TentRightHost" && render.ColorString=="&y")return OfferBody;
                    if(owner.BlueprintName=="SaltMaster" && render.ColorString=="&W")return SteelyardBody;
                    if(owner.BlueprintName=="WellKeeper" && render.ColorString=="&C")return DrawPotBody;
                    if(owner.HasTag("SaltPanWorker") && IsMarketWorker(owner))return ScraperBody;
                }
                if(zone.ZoneID==TallyCompositionPlan.ZoneID && render.RenderString=="@")
                {
                    if(owner.BlueprintName=="GleanersPorter" && render.ColorString=="&Y" &&
                        owner.GetPart<LocalPorterPart>()?.ParentEntity==owner)return RoadCoilBody;
                    if(owner.BlueprintName=="Quartermaster" && render.ColorString=="&Y")return RoadMasterBody;
                    if(owner.BlueprintName=="Merchant" && render.ColorString=="&W")return CaravanCoatBody;
                }
                if(zone.ZoneID==QuillholdCompositionPlan.ZoneID)
                {
                    if(owner.BlueprintName==StillleafArchiveContent.SearcherBlueprint &&
                        owner.ID==StillleafArchiveContent.SearcherId &&
                        render.RenderString=="@" && render.ColorString=="&C" &&
                        owner.GetPart<StillleafResidentPart>() is { ResidentId:"searcher" } searcher &&
                        searcher.ParentEntity==owner)return MapSleeveBody;
                    if(render.RenderString=="@" && owner.BlueprintName=="Scribe" && render.ColorString=="&M")
                        return FanCoifBody;
                    if(owner.HasTag("InkMaker") && IsMarketWorker(owner))return InkThresherBody;
                    if(render.RenderString=="p" && owner.BlueprintName=="Villager" && render.ColorString=="&w"
                        && owner.GetPart<ConversationPart>() is { ConversationID:"Pilgrim_Quest" } pilgrim
                        && pilgrim.ParentEntity==owner
                        && owner.GetPart<CavesOfOoo.Storylets.QuestBeaconPart>() is { Quest:"HiddenShrine" } quest
                        && quest.ParentEntity==owner)return ShrineWrapBody;
                }
                if(zone.ZoneID==MarrowstyeCompositionPlan.ZoneID)
                {
                    if(owner.BlueprintName=="FilerClerk" && render.ColorString=="&C" &&
                        render.RenderString=="@")return ClerkSealBody;
                    if(owner.BlueprintName is "CurationIntakeFiler" or "CurationJuniorIndexer" or "CurationHalfSet" &&
                        CurationYard3DLibrary.ResolveModel(zone,owner)!=null)
                        return owner.BlueprintName switch
                        {
                            "CurationIntakeFiler"=>KeeperOfSaltBody,
                            "CurationJuniorIndexer"=>CounterfoilBody,
                            _=>CureSplitBody
                        };
                }
                if(zone.ZoneID=="Overworld.5.9.0" && render.RenderString=="@")
                {
                    // The hermit and the baker own different marks and retain
                    // their authored quest appearances.
                    switch(owner.BlueprintName,render.ColorString)
                    {
                        case ("Elder","&M"): return CalyxBody;
                        case ("Scribe","&M"): return PlumeBody;
                        case ("Merchant","&W"): return PaletteBody;
                        case ("Villager","&g"): return GarlanderBody;
                    }
                }
                if(zone.ZoneID==CinderholdCompositionPlan.ZoneID && owner.BlueprintName=="Creature" &&
                    render.RenderString=="@" && render.ColorString=="&c" && owner.HasPart<BrainPart>() &&
                    owner.GetPart<LocalProducerPart>() is {Goods:"IronSpikeComponent"} job &&
                    job.ParentEntity==owner)return PointSmithBody;
                if(zone.ZoneID==CinderholdCompositionPlan.ZoneID && render.RenderString=="@")
                {
                    if(owner.BlueprintName=="ConcordFactor" && render.ColorString=="&W" &&
                        owner.HasPart<BrainPart>())return MeasureBody;
                    if(owner.BlueprintName==CinderholdCompositionPlan.WorkshopPorter &&
                        render.ColorString=="&Y" && owner.GetPart<LocalPorterPart>()?.ParentEntity==owner)
                        return FoundryHandBody;
                    if(owner.BlueprintName=="Villager" && render.ColorString=="&g" && Alternate(owner))return SlagCapBody;
                }
                if(zone.ZoneID==WorldMap.StartingZoneID && owner.BlueprintName=="Villager" &&
                    render.RenderString=="b" && render.ColorString=="&c" &&
                    owner.GetPart<ConversationPart>() is { ConversationID:"BMO_Quest" } teller && teller.ParentEntity==owner &&
                    owner.GetPart<CavesOfOoo.Storylets.QuestBeaconPart>() is { Quest:"BmoCartridge" } pin &&
                    pin.ParentEntity==owner)return TellChild;
                if(owner.BlueprintName=="Villager" && render.RenderString=="c" && render.ColorString=="&w" &&
                    owner.GetPart<ConversationPart>() is {ConversationID:"Crunchy_Quest"} belis &&
                    belis.ParentEntity==owner)return ShoreBody;
                if(owner.BlueprintName=="Villager" && render.RenderString=="c" && render.ColorString=="&m" &&
                    owner.GetPart<ConversationPart>() is {ConversationID:"CandyCitizen"} citizen &&
                    citizen.ParentEntity==owner)
                    return FormationSelector.StableIndex(owner.ID,3) switch
                    {
                        0=>Local,1=>LocalWrap,_=>LocalBraid
                    };
                if(owner.BlueprintName=="Villager" && render.RenderString=="P" && render.ColorString=="&W" &&
                    owner.GetPart<ConversationPart>() is {ConversationID:"CandyTax_Quest"} factor &&
                    factor.ParentEntity==owner)return ClerkCoif;
                if(owner.BlueprintName=="Villager" && render.RenderString=="r" && render.ColorString=="&r")
                    return LocalWrap;
                if(owner.BlueprintName=="SootGremlin" && render.RenderString=="s" && render.ColorString=="&K")
                    return AshImp;
                if(render.RenderString=="@")
                {
                    switch(owner.BlueprintName)
                    {
                        case "GantryRegistrar" when render.ColorString=="&w": return RecordBody;
                        case "TentRightHost" when render.ColorString=="&y": return ClothBody;
                        case "Weaponsmith" when render.ColorString=="&r": return Smith;
                        case "Armorer" when render.ColorString=="&w": return Plater;
                        case "Apothecary" when render.ColorString=="&G": return Herbalist;
                        case "Provisioner" when render.ColorString=="&Y": return Dealer;
                        case "Warden": return Watch;
                        case "WellKeeper": return Dress;
                        case "Farmer": return Herbalist;
                        case "Tinker": return Dig;
                        case "GleanersPorter": return Trade;
                    }
                }
                return TownBody(owner,render);
            }
            if (camp && !herbs)
            {
                if (render.RenderLayer!=10 || !string.IsNullOrEmpty(render.BackgroundColor)) return 0;
                if ((owner.BlueprintName,render.ColorString) is ("Innkeeper","&B") or ("VillageChild","&Y"))
                    return TownBody(owner,render);
                if (zone.ZoneID==PeatWorksRelief.QuietDoor || render.RenderString!="@") return 0;
                return (owner.BlueprintName,render.ColorString) switch
                {
                    ("RecensionScribe","&c") => Reader,
                    ("CurationSorter","&C") => Sorter,
                    ("Scribe" or "Elder","&M") or ("Villager","&g") or ("Merchant","&W")
                        or ("Quartermaster","&Y") => TownBody(owner,render),
                    _ => 0
                };
            }
            if (render.RenderString=="@")
            {
                if (herbs) return render.ColorString=="&G" && render.RenderLayer==10 ? Herbalist : 0;
                if (owner.BlueprintName=="SoddenPassageGuard" && !quay) return Watch;
                if (quay && settled && owner.BlueprintName=="Warden" && render.ColorString=="&r" &&
                    render.RenderLayer==10 && string.IsNullOrEmpty(render.BackgroundColor))return Watch;
                if (owner.BlueprintName=="PeatCutter") return quay ? Dig : Dress;
                if (owner.BlueprintName=="Merchant" && !string.IsNullOrEmpty(owner.GetProperty(WorldTravellers.OriginProperty)))
                    return Trade;
            }
            return quay ? TownBody(owner,render) : 0;
        }

        private static readonly string[] WideStep =
        {
            "..#eb#....#be#..",
            ".#bk#......#kb#.",
            ".#eb#......#bb#.",
            ".####......####."
        };
        private static readonly string[] CloseStep =
        {
            ".....#eb#be#....",
            ".....#kb#b#.....",
            ".....#ebb#......",
            ".....#####......"
        };

        private static Color32 Ink(char symbol)
        {
            int color = symbol switch
            {
                '#' => 0x10111d, 'k' => 0x221829, 'b' => 0x55302a,
                'e' => 0x95522d, 'g' => 0xd78a30, 'y' => 0xffca48,
                'f' => 0xffedac, 'o' => 0xf05d2f, 'r' => 0xb22f2c,
                'd' => 0x702038, 'n' => 0x293344, 'v' => 0x53637a,
                'm' => 0xabbcc4, 's' => 0xc87e53, 'h' => 0xffca88,
                'w' => 0xffefc8, 'i' => 0xd4c6a1, 'l' => 0x8e8781,
                't' => 0x12454e, 'a' => 0x138476, 'c' => 0x5cd3ac,
                'p' => 0x995784, 'u' => 0x482d53,
                'L' => 0x617235, 'j' => 0x38492f, 'J' => 0xbed258, _ => 0
            };
            return new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
        }

        internal static void Draw(Color32[] pixels,int width,int slot,int body,int pose)
        {
            int columns=width/16, left=(slot%columns)*16, bottom=slot/columns*24;
            void Dot(int x,int y,char c)
            {
                if ((uint)x<16 && (uint)y<24 && c!='.')
                    pixels[(bottom+23-y)*width+left+x]=Ink(c);
            }
            var rows=body switch { 1=>Maw, 2=>Bands, Watch=>Watcher, Dress=>Keeper, Trade=>Wayfarer,
                Dig=>Cutter, Shop=>Shopkeeper, Herbalist=>Gatherer, Reader=>Copyist, Sorter=>Custodian,
                MeasureBody=>MeasureArt, FoundryHandBody=>FoundryHandArt, SlagCapBody=>SlagCapArt,
                PointSmithBody=>PointSmithArt,
                CalyxBody=>CalyxArt, PlumeBody=>PlumeArt, PaletteBody=>PaletteArt, GarlanderBody=>GarlanderArt,
                KeeperOfSaltBody=>KeeperOfSaltArt, CounterfoilBody=>CounterfoilArt, ClerkSealBody=>ClerkSealArt, CureSplitBody=>CureSplitArt,
                FanCoifBody=>FanCoifArt, InkThresherBody=>InkThresherArt, ShrineWrapBody=>ShrineWrapArt,
                MapSleeveBody=>MapSleeveArt,
                RoadCoilBody=>RoadCoilArt, RoadMasterBody=>RoadMasterArt, CaravanCoatBody=>CaravanCoatArt,
                OfferBody=>OfferArt, SteelyardBody=>SteelyardArt, DrawPotBody=>DrawPotArt, ScraperBody=>ScraperArt,
                LoamBody=>LoamArt, ScrabbleBody=>ScrabbleArt,
                ThresholdBody=>ThresholdArt, OathBody=>OathArt, SaltLedgerBody=>SaltLedgerArt, TeodraBody=>TeodraArt, TellChild=>Ellun, Courier=>CourierCoat,
                ShoreBody=>ShoreArt, RecordBody=>RecordArt, ClothBody=>HostClothArt,
                AshImp=>AshArt, Smith=>SmithArt, Plater=>PlaterArt,
                >=FirstWatcher and <=LastGuest => CourtRows[body-FirstWatcher],
                _=>HouseholdRows(body) };
            for(int row=0;row<rows.Length;row++)
            {
                int y=row+(body==1 || body==2 ? 23-rows.Length : 0);
                var line=rows[row];
                int dx=0;
                if(body==0)
                {
                    if(pose==1 && row>=17) line=Stride[row-17];
                    if(pose==2)
                    {
                        if(row>=17) line=Step[row-17];
                        else y++;
                    }
                    if(pose==3) dx=row<12?1:row>=18?-1:0;
                    if(pose==4 && row<15) { dx=-1; y+=2; }
                }
                if (body==AshImp)
                {
                    if (pose==1 && row>=20) dx=row==22?1:0;
                    if (pose==2 && row<19) y++;
                    if (pose==3) dx=row<18?2:1;
                    if (pose==4 && row<18) { dx=-1; y++; }
                }
                else if (body>=Watch)
                {
                    if(body==ScrabbleBody)
                    {
                        // Feet stay under the squat body. Reach low with the
                        // root-pulling hand, clear of the human shoulder poses.
                        if(pose==1 && row>=20)dx=row==22?-1:1;
                        if(pose==2 && row>=20)dx=row==22?1:-1;
                        if(pose==3 && row<20){dx=1; y++;}
                        if(pose==4 && row<19){dx=-1;y++;}
                        for(int j=0;j<line.Length;j++)Dot(j+dx,y,line[j]);
                        continue;
                    }
                    if ((pose==1 || pose==2) && row>=19 && row<23)
                        line=(pose==1 ? WideStep : CloseStep)[row-19];
                    if (pose==2 && row<19) y++;
                    if (pose==3) dx=row<13?1:row>=19?-1:0;
                    if (pose==4 && row<15) { dx=-1; y+=2; }
                }
                for(int x=0;x<line.Length;x++) Dot(x+dx,y,line[x]);
            }
            if(body==ScrabbleBody)
            {
                if(pose==3)for(int j=11;j<16;j++)
                {
                    Dot(j,15,'#');Dot(j,16,j<14?'g':'w');
                    Dot(j,17,j<14?'e':'#');Dot(j,18,j<14?'b':'w');
                }
                return;
            }
            bool small=body==Youth || body==YouthCap || body==TellChild;
            if (body>=Watch && pose==3)
            {
                int lift=body==AshImp?6:small?4:0;
                for (int x=9;x<16;x++)
                {
                    Dot(x,11+lift,'#'); Dot(x,14+lift,'#');
                    Dot(x,12+lift,x>=13?'h':body==Dress?'w':body==Trade?'p':'m');
                    Dot(x,13+lift,x>=13?'e':'n');
                }
                Dot(14,11+lift,'s'); Dot(15,13+lift,'b');
            }
            if(body==0 && pose==3)
            {
                for(int x=9;x<=15;x++)
                {
                    Dot(x,11,'#');Dot(x,12,x<12?'g':'b');Dot(x,13,'#');
                }
                Dot(13,11,'y');Dot(14,11,'f');Dot(15,11,'f');
                Dot(1,8,'r');Dot(2,9,'o');Dot(3,9,'o');
            }
            if((body==0 || body>=Watch) && pose==4)
            {
                int spark=body==AshImp?6:small?8:0;
                Dot(10,3+spark,'o');Dot(12,5+spark,'f');Dot(14,4+spark,'r');
            }
        }

        private readonly Texture2D sheet;
        private const int PoseCount=5;
        private readonly Sprite[] poses = new Sprite[PoseCount*StairRow+4];
        private readonly EntityVisualAsset[] assets = new EntityVisualAsset[ResidentCount+1];
        internal EntityVisualAsset Traveler => assets[0];
        internal EntityVisualAsset LocalAsset(int body) => assets[body-Watch+1];

        internal PeatWorksFigures()
        {
            const int width=16*PoseCount;
            var pixels=new Color32[width*24*(StairRow+1)];
            for (int i=0;i<StairRow*PoseCount;i++)
                Draw(pixels,width,i,i<PoseCount ? 0 : Watch-1+i/PoseCount,i%PoseCount);
            DrawStairs(pixels,width);
            sheet=new Texture2D(width,24*(StairRow+1),TextureFormat.RGBA32,false)
            {
                name="Peat Works traveler", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
            BuildStairs();
            Build(0,"Player");
            Build(1,"SoddenPassageGuard");
            Build(2,"PeatCutter");
            Build(3,"Merchant");
            Build(4,"PeatCutter");
            Build(5,"Merchant");
            BuildHouseholds();
            Build(Herbalist-Watch+1,"JungleHermit");
            Build(Reader-Watch+1,"RecensionScribe");
            Build(Sorter-Watch+1,"CurationSorter");
            for (int i=0;i<CourtNames.Length;i++) Build(FirstWatcher+i-Watch+1,CourtNames[i]);
            Build(Smith-Watch+1,"Weaponsmith");
            Build(Plater-Watch+1,"Armorer");
            Build(AshImp-Watch+1,"SootGremlin");
            Build(RecordBody-Watch+1,"GantryRegistrar");
            Build(ClothBody-Watch+1,"TentRightHost");
            Build(ShoreBody-Watch+1,"Villager");
            Build(ThresholdBody-Watch+1,"TentRightHost");
            Build(OathBody-Watch+1,"TentRightHost");
            Build(SaltLedgerBody-Watch+1,"SaltMaster");
            Build(TeodraBody-Watch+1,StillleafSaltVault.IndexerBlueprint);
            Build(TellChild-Watch+1,"Villager");
            Build(Courier-Watch+1,"SaccharineEnvoy");
            Build(LoamBody-Watch+1,"Villager");
            Build(ScrabbleBody-Watch+1,"DirtGnome");
            Build(OfferBody-Watch+1,"TentRightHost");
            Build(SteelyardBody-Watch+1,"SaltMaster");
            Build(DrawPotBody-Watch+1,"WellKeeper");
            Build(ScraperBody-Watch+1,"Creature");
            Build(RoadCoilBody-Watch+1,"GleanersPorter");
            Build(RoadMasterBody-Watch+1,"Quartermaster");
            Build(CaravanCoatBody-Watch+1,"Merchant");
            Build(MapSleeveBody-Watch+1,"StillleafSearcher");
            Build(FanCoifBody-Watch+1,"Scribe");
            Build(InkThresherBody-Watch+1,"Creature");
            Build(ShrineWrapBody-Watch+1,"Villager");
            Build(KeeperOfSaltBody-Watch+1,"CurationIntakeFiler");
            Build(CounterfoilBody-Watch+1,"CurationJuniorIndexer");
            Build(ClerkSealBody-Watch+1,"FilerClerk");
            Build(CureSplitBody-Watch+1,"CurationHalfSet");
            Build(CalyxBody-Watch+1,"Elder");
            Build(PlumeBody-Watch+1,"Scribe");
            Build(PaletteBody-Watch+1,"Merchant");
            Build(GarlanderBody-Watch+1,"Villager");
            Build(PointSmithBody-Watch+1,"Creature");
            Build(MeasureBody-Watch+1,"ConcordFactor");
            Build(FoundryHandBody-Watch+1,"CinderholdWorkshopPorter");
            Build(SlagCapBody-Watch+1,"Villager");
        }

        private void Build(int row,string name)
        {
            int start=row*PoseCount;
            for(int i=0;i<PoseCount;i++)
            {
                var sprite=Sprite.Create(sheet,new Rect(16*i,24*row,16,24),new Vector2(.5f,0),
                    16,0,SpriteMeshType.FullRect);
                sprite.hideFlags=HideFlags.HideAndDontSave;
                sprite.name=(row==0?"Peat Works traveler ":name+" ")+i;
                poses[start+i]=sprite;
            }
            assets[row]=new EntityVisualAsset(new EntityVisualDefinition
            {
                ID="peatworks.motion."+name, Blueprints=new[]{name},
                FrameWidth=16, FrameHeight=24, PixelsPerUnit=16, PivotX=.5f, PivotY=0,
                IdleFrames=1, WalkFrames=2, AttackFrames=2, HurtFrames=2, CastFrames=0,
                MoveDuration=.10f, AttackDuration=.16f, HurtDuration=.14f
            },poses[start],poses[start+1],poses[start+2],poses[start+3],poses[start+4]);
        }

        public void Dispose()
        {
            foreach(var pose in poses) Release(pose);
            Release(sheet);
        }

        private static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
