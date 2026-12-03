using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _freightLiveCost;
        const string FreightLiveCostMode = "ordinary-bridge-freight-live-cost";
        const string FreightLiveCostIntent = "Spend the early bridge boards on a working camp. Return to read the loading sign and see what became of the same fish and its unpaid delivery.";
        const string FreightLiveCostLimits = "This continuation selects the previously earned, funded order after the early lift. Camp and town advance under ordinary play. The sign quotes the seller's share; the observer also records Sella's total escrow and Mira's purse.";
        const string LiveCostArm = "livecost", LiveCostOrder = "7f698bb7899f480eb1db76a350278d6b", LiveCostFish = "0ed6f45487c1465bb03e6b1e38226312";
        static readonly string[] FreightLiveCostChecks = { "ordinary_start", "freight_cost_source", "freight_cost_box", "west_bridge_livecost_camp_return",
            "freight_cost_returned", "freight_cost_signed_ui", "freight_cost_reload" };
        bool FreightLiveCostEvidence => new[] { "west-bridge-livecost-camp-return", "freight-cost-sign", "freight-cost-bridge",
            "freight-cost-reloaded-sign", "freight-cost-reloaded-bridge" }.All(HasYardCapture);

        public void InitializeFreightLiveCost(ScenarioContext context)
        {
            _freightLiveCost = true;
            InitializeWestBridge(context);
        }

        bool LiveCostStillOwed() => FreightPending(LiveCostOrder, LiveCostFish, 8) && FreightOrder.Units == 1
            && FreightOrder.Price == 2 && FreightOrder.Fare == 6 && FreightOrder.Worker.ID == "morrowfast-owner:west-bank-courier"
            && FreightOrder.LoadingPost.ID == "morrowfast-west-bridge-loading-point" && Zone.GetEntityPosition(FreightOrder.LoadingPost) == (26, 15)
            && TradeSystem.GetDrams(Player) == 0 && TradeSystem.GetDrams(FreightBuyer) == 192 && TradeSystem.GetDrams(FreightOrder.Worker) == 0;

        bool LiveCostCamp(string stage, string id, (int x, int y) site, int placed)
        {
            var address = WorldMap.ToZoneID(4, 5, 0);
            Manager.CachedZones.TryGetValue(address, out var camp);
            var box = camp?.GetReadOnlyEntities().SingleOrDefault(e => e.ID == id);
            var at = box == null ? ((int x, int y)?)null : camp.GetEntityPosition(box);
            var fixture = box?.GetPart<PackableFixturePart>();
            bool current = at == site && fixture?.PlacementSerial == placed && box.GetPart<InstallablePart>()?.State == InstallablePart.Installed
                && !box.GetPart<ContainerPart>().Contents.Any(e => e.ID == "10179")
                && WestBridgeCarried("10179")?.BlueprintName == "Hatchet" && Packed("CampBox") == 0 && Packed("SalvagedTimber") == 0;
            _observations.Add(new { phase = "freight-cost-camp", stage, tick = Tick, camp = address, campBox = box?.ID,
                campAt = at?.ToString(), placement = fixture?.PlacementSerial, installed = box?.GetPart<InstallablePart>()?.State,
                tool = WestBridgeCarried("10179")?.ID, currentTraveler = Player.ID, current, timber = Packed("SalvagedTimber") });
            WriteReport();
            return current;
        }

        bool _liveCostMenus;
        IEnumerator LiveCostRead(string stage)
        {
            var post = FreightOrder.LoadingPost;
            int tick = Tick, energy = Energy;
            yield return AllotmentMenu(post);
            var signRows = DeliveryRows();
            var lines = ((List<string>)Field(_input.WorldActionMenuUI, "_statusLines")).ToArray();
            string text = NormalizeText(string.Join(" ", lines)).ToLowerInvariant();
            bool DescribesLot(string value) => value.Contains("reserved") && value.Contains("loading point") && value.Contains("payment held")
                && value.Contains("2 drams");
            bool cancelAvailable = signRows.Any(a => a.Command == "MerchantPickupCancel|" + LiveCostOrder && !a.IsDisabled);
            yield return Capture(stage + "-sign");
            // A pile can suppress the short status text. Open the targeted sign's complete ordinary reader in that case.
            string reader = null;
            if (!DescribesLot(text))
            {
                yield return MenuAction("Examine");
                yield return CutbankReadAndClose(stage + "-sign-reader");
                reader = NormalizeText(_readerText).ToLowerInvariant();
            }
            else yield return CloseNormal();
            bool signed = cancelAvailable && (DescribesLot(text) || reader != null && DescribesLot(reader));
            _observations.Add(new { phase = "freight-cost-menu", stage, target = post.ID, status = lines, reader,
                rows = signRows.Select(a => new { a.Name, a.Display, a.Command, a.DisabledReason }).ToArray(), tick = Tick, playerAt = (At.X,At.Y).ToString(), supported = signed });
            yield return AllotmentMenu(BayDeck);
            var deckRows = DeliveryRows();
            int index = Array.FindIndex(deckRows, a => a.Name == MorrowfastBridgeBay.RelayCommand);
            var relay = index < 0 ? null : deckRows[index];
            if (relay != null)
            {
                var ui = _input.WorldActionMenuUI;
                for (int i = 0; i < deckRows.Length && (int)Field(ui,"_cursorIndex") != index; i++)
                    yield return Tap((int)Field(ui, "_cursorIndex") < index ? Key.DownArrow : Key.UpArrow);
            }
            bool noBoards = relay?.IsDisabled == true && relay.DisabledReason.Contains("three sound salvaged timber")
                && relay.DisabledReason.Contains("You have 0") && (int)Field(_input.WorldActionMenuUI, "_cursorIndex") == index;
            _observations.Add(new { phase = "freight-cost-menu", stage, target = BayDeck.ID,
                status = ((List<string>)Field(_input.WorldActionMenuUI, "_statusLines")).ToArray(),
                rows = deckRows.Select(a => new { a.Name, a.Display, a.Command, a.DisabledReason }).ToArray(), tick = Tick, playerAt = (At.X,At.Y).ToString(), supported = noBoards });
            yield return Capture(stage + "-bridge");
            yield return CloseNormal();
            _liveCostMenus = signed && noBoards && Tick == tick && Energy == energy;
            FreightObserve(stage + " examined the public sign and the bridge");
        }

        IEnumerator FreightLiveCostJourney()
        {
            yield return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-west-bridge/freight/earned-order",
                "campaign-west-bridge-freight-open-held", HydroGame, "1ba8d40dfc937e9ceba5bb02d3ed87598fd8707a55783d626ed476489c405237",
                "f273fefd6dcfab7f7c859cac799e1f1024ddedd5de2ba8a679be7e6f9bd00a41");
            bool original = Manager.WorldSeed == 65 && Player.ID == "2699" && Tick == 9990 && At.X == 25 && At.Y == 14
                && BayMatches(true) && LiveCostStillOwed() && Packed("SalvagedTimber") == 4 && Packed("CampBox") == 0 && WestBridgeCarried("10179") != null;
            FreightObserve("original held-order fork before spending");
            Check("freight_cost_source", original);
            if (!original) yield break;
            string water = RiverReceipt();
            yield return WestBridgeCraftBox(LiveCostArm);
            bool spent = _westBridgeStop == null && WestBridgeCarried(_westBridgeBoxId)?.BlueprintName == "CampBox"
                && Packed("SalvagedTimber") == 0 && BayMatches(true) && LiveCostStillOwed();
            FreightObserve("first three deck boards and the traveler’s board now make the box");
            Check("freight_cost_box", spent);
            if (!spent) yield break;
            yield return WestBridgeCampReturn(LiveCostArm);
            if (_westBridgeStop != null) yield break;
            var installed = Zone.GetReadOnlyEntities().Single(e => e.ID == _westBridgeBoxId);
            var site = Zone.GetEntityPosition(installed);
            int placed = installed.GetPart<PackableFixturePart>().PlacementSerial;
            yield return TravelSurface(MorrowfastSceneRuntime.ZoneID);
            yield return WestBridgeWalk(25, 14, "livecost-return-to-both-owners");
            FreightObserve("back on the east planks after using the new box at camp");
            bool returned = _westBridgeStop == null && PeatNear(FreightOrder.LoadingPost) && PeatNear(BayDeck) && BayMatches(true)
                && RiverReceipt() == water && LiveCostStillOwed() && LiveCostCamp("returned", _westBridgeBoxId, site, placed);
            Check("freight_cost_returned", returned);
            if (!returned) yield break;
            yield return LiveCostRead("freight-cost");
            Check("freight_cost_signed_ui", _liveCostMenus);
            if (!_liveCostMenus) yield break;
            yield return WestBridgeBank("livecost-unpaid");
            string saved = _cutbankComparisonSave; int savedTick = Tick;
            yield return RestoreAcidFork(saved, _checkpointHash, HashFile(HydroMetadataPath(saved)));
            bool restored = Tick == savedTick && At.X == 25 && At.Y == 14 && LiveCostStillOwed() && BayMatches(true)
                && RiverReceipt() == water && LiveCostCamp("after F6", _westBridgeBoxId, site, placed);
            if (restored) yield return LiveCostRead("freight-cost-reloaded");
            FreightObserve("after reloading the earned unpaid return");
            Check("freight_cost_reload", restored && _liveCostMenus);
        }
    }
}
