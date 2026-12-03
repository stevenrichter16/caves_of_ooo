using System.Collections;
using System.Linq;
using CavesOfOoo.Core;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _bridgeBay;
        const string BridgeBayIntent = "Lift the west bridge’s middle planks, then compare spending them on a camp box with laying them back down and crossing the original river.";
        const string BridgeBayLimits = "This guided run uses a previously earned west-bank save. Its traveler has one board, five drams, no perch and no booked cargo. Loaded courier behavior has its own comparison.";
        static readonly string[] BridgeBayChecks = { "ordinary_start", "bay_original_landing", "bay_lifted", "bay_saved_gap", "bay_relaid", "bay_walked_restored_deck", "bay_restored_gap_fork", "bay_box_crafted", "west_bridge_bay_camp_return", "bay_returned_to_gap" };
        bool BridgeBayEvidence => new[] { "bay-lift-offer", "bay-gap", "bay-relay-offer", "bay-restored-crossing", "west-bridge-bay-camp-return", "bay-returned-gap" }.All(HasYardCapture);

        public void InitializeBridgeBay(ScenarioContext context)
        {
            _bridgeBay = true;
            InitializeWestBridge(context);
        }

        Entity BayDeck => MorrowfastSceneRuntime.FindOwner(Zone,"western-footbridge");

        bool BayMatches(bool lifted)
        {
            var deck = BayDeck;
            if (deck == null || deck.GetPart<MorrowfastPropPart>().MiddleBayLifted != lifted) return false;
            for (int x = 23; x <= 25; x++)
                for (int y = 13; y <= 14; y++)
                {
                    var cell = Zone.GetCell(x,y);
                    if (MorrowfastSceneRuntime.BridgeDeckAt(cell) != ((lifted && x == 24) ? null : deck)) return false;
                }
            return true;
        }

        string RiverReceipt() => string.Join("|", Enumerable.Range(23,3).SelectMany(x => Enumerable.Range(13,2).Select(y => {
            var pool = Zone.GetCell(x,y).Objects.Single(e => e.ID == $"morrowfast-terrain:{x}:{y}");
            return pool.ID + "=" + pool.GetPart<LiquidPoolPart>().Volume;
        })));

        void RecordBay(string stage)
        {
            _observations.Add(new { phase = "bridge-bay", stage, tick = Tick, hp = Player.GetStatValue("Hitpoints"),
                at = (At.X,At.Y).ToString(), timber = Packed("SalvagedTimber"), boxes = Packed("CampBox"), money = TradeSystem.GetDrams(Player),
                bayLifted = BayDeck.GetPart<MorrowfastPropPart>().MiddleBayLifted, river = RiverReceipt(),
                surface = Enumerable.Range(23,3).SelectMany(x=>Enumerable.Range(13,2).Select(y=>new {x,y,deck=MorrowfastSceneRuntime.BridgeDeckAt(Zone.GetCell(x,y))?.ID})).ToArray() });
            WriteReport();
        }

        IEnumerator BayAction(string command, string capture)
        {
            yield return AllotmentMenu(BayDeck);
            var row = DeliveryRows().Single(a=>a.Command==command && !a.IsDisabled);
            _observations.Add(new {phase="bridge-bay-offer",command,row.Display,row.Hint,at=(At.X,At.Y).ToString(),tick=Tick});
            yield return Capture(capture);
            yield return Paid(MenuAction(command), "local", command);
        }

        IEnumerator BridgeBayJourney()
        {
            yield return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-west-bridge/bay-source", "Quick", HydroGame,
                "19e398513552fb00dea24024c30ee5a5c712629904cd287af61b656f5abf22ae", "01a09ac3bf6b9bd828149e04e4b6b8212015d3122da69599d28ea520af963738");
            bool source = Tick==8900 && At.X==21 && At.Y==14 && BayMatches(false) && Packed("SalvagedTimber")==1 && Packed("CampBox")==0;
            Check("bay_original_landing", source);
            if (!source) yield break;
            string water = RiverReceipt();
            yield return WestBridgeWalk(23,14,"observe-middle-deck");
            Require(_westBridgeStop==null,"west planks reachable");
            yield return BayAction(MorrowfastBridgeBay.LiftCommand,"bay-lift-offer");
            bool lifted = BayMatches(true) && Packed("SalvagedTimber")==4 && RiverReceipt()==water;
            RecordBay("three boards removed above the same six river pools");
            Check("bay_lifted",lifted);
            if (!lifted) yield break;
            yield return Capture("bay-gap");
            yield return WestBridgeBank("open-bay");
            string fork = _cutbankComparisonSave, hash = _checkpointHash, meta = HashFile(HydroMetadataPath(fork));
            yield return RestoreAcidFork(fork,hash,meta);
            Check("bay_saved_gap", BayMatches(true) && RiverReceipt()==water && Packed("SalvagedTimber")==4);
            yield return BayAction(MorrowfastBridgeBay.RelayCommand,"bay-relay-offer");
            Check("bay_relaid", BayMatches(false) && RiverReceipt()==water && Packed("SalvagedTimber")==1);
            yield return WestBridgeWalk(24,14,"cross-relaid-deck");
            Require(_westBridgeStop==null,"ordinary walk onto the relaid center");
            RecordBay("standing on the original center after relaying");
            yield return Capture("bay-restored-crossing");
            yield return WestBridgeBank("relaid");
            string relaid = _cutbankComparisonSave;
            yield return RestoreAcidFork(relaid,_checkpointHash,HashFile(HydroMetadataPath(relaid)));
            Check("bay_walked_restored_deck", At.X==24 && At.Y==14 && BayMatches(false) && Packed("SalvagedTimber")==1 && RiverReceipt()==water);
            yield return RestoreAcidFork(fork,hash,meta);
            Check("bay_restored_gap_fork", At.X==23 && At.Y==14 && BayMatches(true) && Packed("SalvagedTimber")==4);
            yield return WestBridgeCraftBox("bay");
            bool boxed = _westBridgeStop==null && WestBridgeCarried(_westBridgeBoxId)!=null && Packed("SalvagedTimber")==0 && BayMatches(true);
            Check("bay_box_crafted",boxed);
            if (!boxed) yield break;
            RecordBay("the original board and three deck boards made a portable box");
            yield return WestBridgeCampReturn("bay");
            if (_westBridgeStop!=null) yield break;
            yield return TravelSurface(MorrowfastSceneRuntime.ZoneID);
            yield return WestBridgeWalk(25,14,"east-bank-return");
            Require(_westBridgeStop==null,"return from camp to east side of the gap");
            RecordBay("returned from camp to the remaining east planks");
            yield return Capture("bay-returned-gap");
            yield return WestBridgeBank("camp-and-gap");
            string returned = _cutbankComparisonSave;
            yield return RestoreAcidFork(returned,_checkpointHash,HashFile(HydroMetadataPath(returned)));
            Check("bay_returned_to_gap", At.X==25 && At.Y==14 && BayMatches(true) && RiverReceipt()==water && Packed("SalvagedTimber")==0 && WestBridgeCarried("10179")!=null);
        }
    }
}
