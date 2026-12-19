namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        enum Place { Field, Shop, Cave, Shore, Camp }

        internal enum Tool
        {
            Hatchet,
            WoodenHoe,
            Dagger,
            ShortSword,
            HandSieve,
            SeedFrame,
            Scraper,
            CampSettlingTray,
            KnotflaxCastNet,
            CampFishTrap,
            WovenFishTrap,
            Waterskin,
            DrawgourdShell,
            RaingourdCup,
            SunbladderShell,
            LiquidFlask,
            ClayFlask,
            GreybladderCup,
            TonicFlask,
            HandPump,
            CampPumpIntake,
            SteamCondenser,
            SmithAnvil,
            Warhammer,
            PeatMallet,
            TinkersForge,
            CampBench,
            AbandonedFieldWorkRig,
            AlchemyStill,
            CampStill,
            CampTrough,
            InkVial,
            WritingInkVial,
            FlintStriker,
            Torch,
            WickrushCandle,
            CampHearth,
            HearthNozzle,
            PeatlanternCup,
            GlowQuartz,
            CampBedroll,
            CampAwning,
            CampBox,
            BaseChest,
            CampGuard,
            TimberWallPanel,
            HingedTimberDoor,
            IronSpikeComponent,
            FieldHaftComponent,
            CargoSled,
            SoundingRod,
            SilverSand,
            HandBellows,
            LampveinFan,
            DischargeRod,
            GroundwireScreen,
            GripfrondWrap,
            IronshodBoots,
            HushStrip,
            SpringTrap,
            Magic,
        }

        readonly struct Lesson
        {
            internal readonly Place Setting;
            internal readonly Tool Tool;
            internal readonly string Name, Prepare, Action, Result;
            internal Lesson(Place setting, Tool tool, string name, string prepare, string action, string result)
            {
                Setting=setting;
                Tool=tool;
                Name=name;
                Prepare=prepare;
                Action=action;
                Result=result;
            }
        }

        // Three beats, each limited to one 30-character HUD line. The editor exports
        // this same sequence as chapter metadata when recording the study.
        static readonly Lesson[] Lessons =
        {
            new(Place.Field, Tool.Hatchet, "Hatchet", "Find a dry fallen branch", "Chop through the dry wood", "1 salvaged timber"),
            new(Place.Field, Tool.WoodenHoe, "Wooden hoe", "Stand beside grass", "Till the grass with the hoe", "Soil ready for planting"),
            new(Place.Shop, Tool.Dagger, "Dagger", "Lay out cured leather", "Cut a strap from the offcut", "1 leather binding"),
            new(Place.Shop, Tool.ShortSword, "Short sword", "Take spare leather armor", "Cut away the worn panels", "1 cured leather offcut"),
            new(Place.Field, Tool.HandSieve, "Hand sieve", "Load dry quarry sweepings", "Shake the mesh over a tray", "1 pale salt and 2 silver sand"),
            new(Place.Field, Tool.SeedFrame, "Public seed frame", "Bring knotflax seed heads", "Winnow in dry, fair weather", "1 seed and chaff for fuel"),
            new(Place.Cave, Tool.Scraper, "Scraper", "Find a stocked frost vent", "Scrape frost from the rim", "1 rime flake"),
            new(Place.Cave, Tool.CampSettlingTray, "Settling tray", "Set within 2 cells of brine", "Wait about half a day", "Gather 1 brine crust"),
            new(Place.Shore, Tool.KnotflaxCastNet, "Knotflax cast net", "Watch for rings by the bank", "Cast at the rising fish", "1 fish, shoal dives for a day"),
            new(Place.Shore, Tool.CampFishTrap, "Fish trap", "Pick a bank with fish", "Set the weir on dry shore", "Half a day later, 1 of 4 fish"),
            new(Place.Shore, Tool.WovenFishTrap, "Woven fish trap", "Find fish beside open shore", "Set the woven net on land", "Half a day later, 1 of 2 fish"),
            new(Place.Shore, Tool.Waterskin, "Waterskin", "Stand beside fresh water", "Fill the empty skin", "3 drinks to carry"),
            new(Place.Shore, Tool.DrawgourdShell, "Drawgourd shell", "Bring a hollow drawgourd", "Fill it from a fresh pool", "3 drinks in the shell"),
            new(Place.Shore, Tool.RaingourdCup, "Raingourd cup", "Stand by a fresh pool", "Dip the cup into fresh water", "4 drinks in the cup"),
            new(Place.Field, Tool.SunbladderShell, "Sunbladder shell", "Start parched with 1 drink", "Drink from the shell", "1 less parch, shell reusable"),
            new(Place.Shore, Tool.LiquidFlask, "Liquid flask", "Find a deep brine pool", "Fill a single empty flask", "12 units of brine"),
            new(Place.Shore, Tool.ClayFlask, "Clay flask", "Take a flask to a mire pool", "Fill it with bog mire", "12 mire for the still"),
            new(Place.Shore, Tool.GreybladderCup, "Greybladder cup", "Carry fresh water in the cup", "Pour 1 unit onto dry ground", "A wet patch underfoot"),
            new(Place.Shore, Tool.TonicFlask, "Tonic flask", "Use one empty tonic flask", "Fill from a fresh pool", "4 units of fresh water"),
            new(Place.Shore, Tool.HandPump, "Hand pump", "Stand by pool and outlet", "Pump from pool to clear land", "Same liquid at the outlet"),
            new(Place.Shore, Tool.CampPumpIntake, "Braced pump intake", "Set intake on dry mire bank", "Use a hand pump beside it", "Mire flows to a clear outlet"),
            new(Place.Cave, Tool.SteamCondenser, "Steam condenser", "Stand by a stocked steam vent", "Catch steam in an empty flask", "1 water, 1 vent catch spent"),
            new(Place.Shop, Tool.SmithAnvil, "Anvil", "Bring a recovered iron blank", "Dress it with a warhammer", "1 iron spike"),
            new(Place.Shop, Tool.Warhammer, "Warhammer", "Stand beside a sound anvil", "Strike a recovered iron blank", "Iron spike, hammer kept"),
            new(Place.Shop, Tool.PeatMallet, "Peat-packing mallet", "Use an assembled mallet", "Dress an iron blank at anvil", "1 iron spike"),
            new(Place.Shop, Tool.TinkersForge, "Tinker's forge", "Bring 1 spike and 2 fire clay", "Shape a nozzle at the forge", "1 reusable hearth nozzle"),
            new(Place.Shop, Tool.CampBench, "Camp bench", "Set down the folding bench", "Work 1 spike and 1 cord", "1 empty discharge rod"),
            new(Place.Field, Tool.AbandonedFieldWorkRig, "Field work rig", "Release the damaged rig", "Patch it with 2 fire clay", "Workshop services restored"),
            new(Place.Shop, Tool.AlchemyStill, "Alchemy still", "Lamp oil, fire moss, pale salt", "Process all three at the still", "1 ward oil"),
            new(Place.Camp, Tool.CampStill, "Camp still", "Bring 4 mire near a lit fire", "Spend 5 fuel to settle water", "1 water in the same flask"),
            new(Place.Camp, Tool.CampTrough, "Proofing trough", "4 heat-proofing, 2 fire clay", "Steep an untreated garment", "+25 heat resistance when worn"),
            new(Place.Shop, Tool.InkVial, "Ink vial", "Choose a sealed ink vial", "Bottle it for writing", "25 blots in a writing vial"),
            new(Place.Shop, Tool.WritingInkVial, "Writing ink vial", "Grimoire missing 1 charge", "Re-ink with 5 blots", "1 charge restored"),
            new(Place.Camp, Tool.FlintStriker, "Flint striker", "Stand beside an oil slick", "Strike dry flint over oil", "Oil ignites, 1 strike spent"),
            new(Place.Camp, Tool.Torch, "Torch", "Equip a fueled torch", "Light it beside a live flame", "A portable light"),
            new(Place.Camp, Tool.WickrushCandle, "Wickrush candle", "Hold the unlit candle", "Light it beside a campfire", "A burning wick casts light"),
            new(Place.Camp, Tool.CampHearth, "Camp hearth", "Use a fueled, burning hearth", "Cook a cutlass perch", "1 roasted cutlass perch"),
            new(Place.Camp, Tool.HearthNozzle, "Hearth nozzle", "Stand by your burning hearth", "Aim at adjacent icy ground", "Ice thaws, 5 fuel spent"),
            new(Place.Cave, Tool.PeatlanternCup, "Peatlantern cup", "Take the cup from your pack", "Set it down in the dark", "A pool of light on the floor"),
            new(Place.Cave, Tool.GlowQuartz, "Glow quartz", "Choose a nearby dark tile", "Crack 1 quartz on the ground", "Light for 30 world turns"),
            new(Place.Field, Tool.CampBedroll, "Woven bedroll", "Set it on safe open ground", "Stand on the mat to sleep", "Rest on the bedroll"),
            new(Place.Field, Tool.CampAwning, "Shade awning", "Place it in open sunlight", "Step under the raised cloth", "Glare exposure pauses"),
            new(Place.Field, Tool.CampBox, "Camp box", "Set down the camp box", "Store a coil of cord", "Cord stored in the box"),
            new(Place.Shop, Tool.BaseChest, "Wooden chest", "Stand beside the chest", "Stow a spare iron spike", "Spike stored in the chest"),
            new(Place.Field, Tool.CampGuard, "Camp guard frame", "Set near your camp box", "Assign guard from the box", "Guard covers the camp box"),
            new(Place.Field, Tool.TimberWallPanel, "Timber wall panel", "Choose clear building ground", "Stand the pegged boards up", "A wall blocks passage"),
            new(Place.Field, Tool.HingedTimberDoor, "Hinged timber door", "Stand by the closed door", "Open the door from beside it", "The doorway is passable"),
            new(Place.Field, Tool.IronSpikeComponent, "Iron spike", "Find a closed door", "Brace it with an iron spike", "Door held shut until unbraced"),
            new(Place.Field, Tool.FieldHaftComponent, "Rough field haft", "Use a closed door", "Brace it with the field haft", "Door held shut until unbraced"),
            new(Place.Field, Tool.CargoSled, "Cargo sled", "Choose a load you can haul", "Fit sled beneath, then haul", "The load moves on runners"),
            new(Place.Cave, Tool.SoundingRod, "Sounding rod", "Stand on a dry cave floor", "Strike the stone at your feet", "Survey bearing logged"),
            new(Place.Cave, Tool.SilverSand, "Silver sand", "Stand on dry bare floor", "Mark east with 1 silver sand", "A local arrow remains"),
            new(Place.Cave, Tool.HandBellows, "Hand bellows", "Line up a thin passing cloud", "Push toward a clear cell", "Same cloud, 1 cell farther"),
            new(Place.Cave, Tool.LampveinFan, "Lampvein fan", "Hold near a passing cloud", "Fan away up to 5 density", "The gas cloud thins"),
            new(Place.Cave, Tool.DischargeRod, "Discharge rod", "Load 1 spark root", "Fire at water 2 cells away", "Water conducts, rod empty"),
            new(Place.Cave, Tool.GroundwireScreen, "Groundwire screen", "Hold while electrified", "Ground the charge nearby", "Current charge discharged"),
            new(Place.Cave, Tool.GripfrondWrap, "Gripfrond wraps", "Wear wraps beside a wall", "Brace against solid stone", "Guard 1 shove for 3 turns"),
            new(Place.Cave, Tool.IronshodBoots, "Ironshod boots", "Wear boots on firm dry ground", "Plant both feet", "Guard 1 pull for 3 turns"),
            new(Place.Cave, Tool.HushStrip, "Hush strip", "Lay felt on a clear cell", "Step onto the laid strip", "Footfalls quiet on the strip"),
            new(Place.Cave, Tool.SpringTrap, "Spring trap", "Load 1 frost lichen", "Lay on a water-coated tile", "A step springs it into ice"),
        };
        public static int Count => Lessons.Length;
        public static string Chapter(int index)
        {
            var entry=Lessons[index];
            return string.Join("\t",entry.Tool.ToString(),entry.Name,entry.Prepare,entry.Action,entry.Result);
        }
    }
}
