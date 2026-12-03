using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _westBridge;
        string _westBridgeStop, _westBridgeBoxId;
        const string WestBridgeIntent = "Bring the earned Tine traveler to Morrowfast's west landing. Compare buying boards with cutting a fallen field frame, and use the resulting box to store and recover a real tool away from freight.";
        const string WestBridgeLimits = "The guide knows the site, seller and frame. The forks restore the same traveler and town, then ordinary time and actors advance independently. A camp deposit and retrieval do not establish a freight sale.";
        static readonly string[] WestBridgeChecks = { "ordinary_start", "west_bridge_source", "west_bridge_common",
            "west_bridge_shop_settled", "west_bridge_shop_boxed_return", "west_bridge_shop_camp_return", "west_bridge_common_restored",
            "west_bridge_field_original_harvest", "west_bridge_field_boxed_return", "west_bridge_field_camp_return" };
        bool WestBridgeEvidence => new[] { "west-bridge-common", "west-bridge-shop-deal", "west-bridge-shop-boxed",
            "west-bridge-field-boards", "west-bridge-field-boxed-return", "west-bridge-shop-camp-return", "west-bridge-field-camp-return" }.All(HasYardCapture);

        public void InitializeWestBridge(ScenarioContext context)
        {
            _westBridge = true;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild: "duelist");
        }

        Entity WestBridgeCarried(string id) => Player.GetPart<InventoryPart>().Objects
            .Concat(Player.GetPart<InventoryPart>().GetAllEquipped()).Distinct().FirstOrDefault(e => e.ID == id && Owns(Player, e));

        void WestBridgeObserve(string stage)
        {
            Manager.CachedZones.TryGetValue(MorrowfastSceneRuntime.ZoneID, out var town);
            var seller = MorrowfastSceneRuntime.FindOwner(town, "southwest-craftsperson");
            var buyer = MorrowfastSceneRuntime.FindOwner(town, "southern-food-vendor");
            var pickup = buyer?.GetPart<MerchantPickupPart>();
            var counter = town?.GetCell(22,14).Objects.FirstOrDefault(e => e.ID == WestBankProduceOrderPart.PostID);
            var produce = counter?.GetPart<WestBankProduceOrderPart>();
            var pack = Player.GetPart<InventoryPart>();
            _observations.Add(new { phase = "west-bridge-outing", stage, tick = Tick, worldTick = WorldClock.CurrentTick,
                zone = Zone.ZoneID, position = (At.X, At.Y).ToString(), player = Player.ID, hp = Player.GetStatValue("Hitpoints"),
                drams = TradeSystem.GetDrams(Player), sp = Player.GetStatValue("SP"), localInputs = _localInputs, atlasSteps = _mapSteps,
                weight = pack.GetCarriedWeight(), carried = pack.Objects.Concat(pack.GetAllEquipped()).Distinct()
                    .Select(e => new { e.ID, e.BlueprintName, quantity = Units(e) }).ToArray(),
                seller = seller?.ID, merchantBoards = seller?.GetPart<InventoryPart>()?.Objects.Where(e => e.BlueprintName == "SalvagedTimber").Sum(Units),
                buyer = buyer?.ID, buyerPurse = buyer == null ? 0 : TradeSystem.GetDrams(buyer), worker = pickup?.Worker?.ID,
                workerPosition = pickup?.Worker == null || town.GetEntityCell(pickup.Worker) == null ? null : town.GetEntityPosition(pickup.Worker).ToString(),
                fishBlueprint = pickup?.MaterialBlueprint, maxFish = pickup?.MaxUnits, fishForSale = Packed("LakePerch"),
                produceCounter = counter?.ID, fundedProduce = produce?.Budget, carriedBulbs = Packed("Hearthbulb"), produceInTransit = produce?.PendingCrop?.ID,
                deliveredProduce = produce?.ReceivedCrop?.ID, produceWorker = produce?.Courier?.ID, produceSeller = produce?.PaidSeller?.ID,
                order = pickup?.OrderID, orderPhase = pickup?.Phase.ToString(), escrow = pickup?.Escrow, availablePay = pickup?.Payout,
                landing = town?.GetCell(26,15).Objects.Select(e => e.ID).ToArray(),
                bridge = town == null ? null : Enumerable.Range(23,3).Select(x => new { x, deck = MorrowfastSceneRuntime.BridgeDeckAt(town.GetCell(x,14))?.ID,
                    occupants = town.GetCell(x,14).Occupants.Where(e => e.HasTag("Creature")).Select(e => e.ID).ToArray() }).ToArray(),
                nearby = Threats(Zone).Where(e => SpatialQuery.Distance(Zone,Player,e) <= 6)
                    .Select(e => new { e.ID, e.BlueprintName, position = Zone.GetEntityPosition(e).ToString() }).ToArray(),
                stop = _westBridgeStop });
            WriteReport();
        }

        IEnumerator WestBridgeWalk(int x, int y, string label) => WestBridgeWalkTo(c => c.X == x && c.Y == y, label);

        IEnumerator WestBridgeApproach(Entity target, string label) => WestBridgeWalkTo(
            c => Zone.GetEntityCell(target) != null && SpatialQuery.DistanceToCell(Zone,target,c.X,c.Y) <= 1, label);

        IEnumerator WestBridgeWalkTo(Func<Cell,bool> reached, string label)
        {
            int interruptions = 0;
            for (int i = 0; !reached(At) && i < 100; i++)
            {
                if (Player.GetStatValue("Hitpoints") <= 12) { _westBridgeStop = "Withdrew hurt on " + label; yield break; }
                bool hurtNearEnemy = Player.GetStatValue("Hitpoints") <= 23 && Threats(Zone).Any(e =>
                    Zone.GetEntityCell(e)?.IsVisible == true && SpatialQuery.Distance(Zone,Player,e) <= 3);
                var route = PathTo(reached, clearance: hurtNearEnemy ? 2 : 0, requireOpenShoulder: false);
                if (hurtNearEnemy && route == null) route = PathTo(reached, clearance: 1, requireOpenShoulder: false);
                if (route == null || route.Count == 0)
                {
                    _westBridgeStop = hurtNearEnemy ? "Withdrew hurt near a visible enemy without room to pass on " + label
                        : "No open walking route on " + label;
                    yield break;
                }
                var next = route[0];
                var door = Zone.GetOccupiedCells(Player,next.x,next.y).SelectMany(c => c.Occupants)
                    .FirstOrDefault(e => e.GetPart<DoorPart>()?.IsClosed == true);
                if (door != null && door.GetPart<DoorPart>().CanOperate(Player,Zone))
                { yield return Paid(WorldAction(door, DoorPart.OpenCommand), "local", "west-bridge-door-" + label); continue; }
                if (!Zone.CanPlaceFootprint(Player,next.x,next.y)) { _westBridgeStop = "Obstructed on " + label; yield break; }
                yield return Paid(Tap(Direction(next.x-At.X,next.y-At.Y)), "local", "west-bridge-walk-" + label);
                if (At.X != next.x || At.Y != next.y)
                {
                    interruptions++;
                    WestBridgeObserve(label + " input interrupted, replanning from the actual square (attempt " + interruptions + ")");
                    if (interruptions >= 3) { _westBridgeStop = "Three movement attempts interrupted on " + label; yield break; }
                }
            }
            if (!reached(At)) _westBridgeStop = "Walking limit on " + label;
        }

        IEnumerator WestBridgeCraftBox(string arm)
        {
            var pack = Player.GetPart<InventoryPart>();
            var timber = pack.Objects.FirstOrDefault(e => e.BlueprintName == "SalvagedTimber" && Owns(Player,e)
                && InventorySystem.GetActions(Player,e).Any(a => a.Command == "PrepareRecipe|make_camp_box" && !a.IsDisabled));
            int before = Packed("SalvagedTimber");
            var original = pack.Objects.Where(e => e.BlueprintName == "CampBox").Select(e => e.ID).ToArray();
            if (timber == null) { _westBridgeStop = "No payable camp-box recipe on the carried timber"; yield break; }
            yield return Paid(ItemAction(timber,"PrepareRecipe|make_camp_box"), "local", "west-bridge-craft-" + arm);
            var box = pack.Objects.SingleOrDefault(e => e.BlueprintName == "CampBox" && !original.Contains(e.ID) && Owns(Player,e));
            if (box == null || Packed("SalvagedTimber") != before-4) { _westBridgeStop = "The four-board recipe did not leave a new packed box"; yield break; }
            _westBridgeBoxId = box.ID;
        }

        IEnumerator WestBridgeBank(string stage)
        {
            yield return CutbankSave();
            string copy = CopyEarnedCheckpoint("west-bridge-" + stage), meta = HydroMetadataPath(copy);
            File.Copy(HydroMetadataPath(SaveFile()), meta, false);
            Require(HashFile(copy) == _checkpointHash && HashFile(meta) == HashFile(HydroMetadataPath(SaveFile())), "the west bridge field save pair matches Quick");
            _cutbankComparisonSave = copy;
            _observations.Add(new { phase = "west-bridge-save", stage, binary = Path.GetFileName(copy), metadata = Path.GetFileName(meta),
                binaryHash = _checkpointHash, metadataHash = HashFile(meta), game = SaveGameService.GetSaveInfo("Quick").GameID, tick = Tick, zone = Zone.ZoneID });
            WriteReport();
        }

        void WestBridgeCampStopped(string arm, string reason, Entity box = null)
        {
            _westBridgeStop = reason;
            _observations.Add(new { phase = "west-bridge-camp-refusal", arm, reason, tick = Tick, zone = Zone.ZoneID,
                at = (At.X,At.Y).ToString(), classification = HeldPlaceZones.Classify(Manager,Zone.ZoneID).ToString(),
                box = box?.ID, actions = box == null ? null : InventorySystem.GetActions(Player,box).Select(a =>
                    new { a.Name, a.Display, a.Command, a.DisabledCode, a.DisabledReason }).ToArray() });
            WestBridgeObserve(arm + " camp stopped");
            Check("west_bridge_" + arm + "_camp_return",false);
        }

        IEnumerator WestBridgeFindCamp(Entity box, string arm)
        {
            var spec = PackableFixtureRegistry.Get(box.GetPart<PackableFixturePart>().Kind).Spec;
            var start = At;
            var placement = new PlacementCheck.PlacementBatch(Manager,Zone);
            bool NearbyPatch(Cell c) => c.IsVisible && Math.Max(Math.Abs(c.X-start.X),Math.Abs(c.Y-start.Y)) <= 12
                && Steps.Any(d => placement.Evaluate(c.X+d.x,c.Y+d.y,spec,box,requireVisibleIntake:true).Ok);
            yield return WestBridgeWalkTo(NearbyPatch,arm + "-camp-ground");
        }

        IEnumerator WestBridgeCampReturn(string arm)
        {
            string check = "west_bridge_" + arm + "_camp_return";
            WestBridgeObserve(arm + " at the loading square before camp");
            if (_westBridgeStop != null)
            {
                if (Player.GetStatValue("Hitpoints") > 0 && State == "Normal") yield return WestBridgeBank(arm + "-withdrawal");
                WestBridgeCampStopped(arm,_westBridgeStop);
                yield break;
            }
            var box = WestBridgeCarried(_westBridgeBoxId);
            var hatchet = WestBridgeCarried("10179");
            if (box == null || hatchet == null) { WestBridgeCampStopped(arm,"Box or original hatchet is unavailable",box); yield break; }
            yield return WestBridgeBank(arm + "-packed");
            string campZone = WorldMap.ToZoneID(4,5,0);
            yield return TravelSurface(campZone);
            var row = InventorySystem.GetActions(Player,box).FirstOrDefault(a => a.Name == "SetDownFixture" && !a.IsDisabled);
            if (row == null)
            {
                yield return WestBridgeFindCamp(box,arm);
                row = InventorySystem.GetActions(Player,box).FirstOrDefault(a => a.Name == "SetDownFixture" && !a.IsDisabled);
                if (_westBridgeStop != null || row == null)
                { WestBridgeCampStopped(arm,_westBridgeStop ?? "No set-down row on reachable open camp ground",box); yield break; }
            }
            yield return Paid(ItemAction(box,row.Command), "local", arm + "-set-down-camp");
            var containers = InventorySystem.GetDepositContainers(Player,Zone);
            if (Zone.GetEntityCell(box) == null || containers.Count == 0 || !ReferenceEquals(containers[0],box))
            { WestBridgeCampStopped(arm,"The first ordinary deposit destination is not this camp box",box); yield break; }
            int before = Player.GetPart<InventoryPart>().GetCarriedWeight();
            int depositTick = Tick, depositEnergy = Energy;
            yield return ItemAction(hatchet,"put_container");
            yield return CloseNormal();
            Require(Tick == depositTick && Energy == depositEnergy, "the camp box pack transfer leaves the native clock unchanged");
            var hold = box.GetPart<ContainerPart>();
            int cached = Player.GetPart<InventoryPart>().GetCarriedWeight();
            bool stored = hold.Contents.Contains(hatchet) && !Owns(Player,hatchet) && cached < before;
            if (!stored) { WestBridgeCampStopped(arm,"The issued camp deposit did not store the original tool",box); yield break; }
            var site = Zone.GetEntityPosition(box);
            WestBridgeObserve(arm + " left original hatchet in its camp box");
            yield return TravelSurface(MorrowfastSceneRuntime.ZoneID);
            WestBridgeObserve(arm + " returned to town without its hatchet");
            yield return TravelSurface(campZone);
            yield return WestBridgeBank(arm + "-cache");
            string fork = _cutbankComparisonSave, hash = _checkpointHash, meta = HashFile(HydroMetadataPath(fork));
            yield return RestoreAcidFork(fork,hash,meta);
            box = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == _westBridgeBoxId);
            hatchet = box?.GetPart<ContainerPart>()?.Contents.SingleOrDefault(e => e.ID == "10179");
            if (hatchet == null || Zone.GetEntityPosition(box) != site || Owns(Player,hatchet))
            { WestBridgeCampStopped(arm,"Original camp installation or tool missing after the trip and F6",box); yield break; }
            yield return WestBridgeApproach(box,arm + "-recover");
            if (_westBridgeStop != null) { WestBridgeCampStopped(arm,_westBridgeStop,box); yield break; }
            yield return Paid(PeatTakeOnly(box,hatchet,"west-bridge-" + arm + "-camp-contents"), "local", arm + "-retrieve-earned-hatchet");
            bool recovered = WestBridgeCarried("10179") == hatchet && !box.GetPart<ContainerPart>().Contents.Contains(hatchet)
                && Player.GetPart<InventoryPart>().GetCarriedWeight() == before;
            _observations.Add(new { phase = "west-bridge-recovered",arm,box = box.ID,site = site.ToString(),tool = hatchet.ID, before, cached,
                after = Player.GetPart<InventoryPart>().GetCarriedWeight(), recovered });
            WestBridgeObserve(arm + " recovered the cached tool");
            yield return Capture("west-bridge-" + arm + "-camp-return");
            yield return WestBridgeBank(arm + "-return");
            if (!recovered) WestBridgeCampStopped(arm,"Recovery failed tool identity, custody or carried weight",box);
            else Check(check,true);
        }

        string WestBridgeForkState() => string.Join("|", Zone.ZoneID,At.X,At.Y,Player.ID,Tick,WorldClock.CurrentTick,
            Player.GetStatValue("Hitpoints"),Player.GetStatValue("SP"),TradeSystem.GetDrams(Player),Gear(Player),
            WestBridgeCarried("10179")?.ID,WestBridgeCarried("28420")?.ID,Packed("SalvagedTimber"),Packed("ChoirIron"));

        IEnumerator WestBridgeJourney()
        {
            yield return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-waterworks/peat-to-tine","campaign-cutbank-tine-weir-field",HydroGame,
                "8773b04b77900d3242d725f76e5ef8c4d03772eb28cc0527747725acc9dcffc1","a2ff346cb59d04932f06fb0950dc9cfc15eb0e2aac6d0b7c985eac5d26f1c36c");
            bool source = Manager.WorldSeed == 65 && Tick == 8500 && Zone.ZoneID == WorldMap.ToZoneID(13,7,0)
                && Player.GetStatValue("Hitpoints") == 41 && Player.GetStatValue("SP") == 2 && TradeSystem.GetDrams(Player) == 5
                && WestBridgeCarried("10179") != null && WestBridgeCarried("28420") != null && Packed("SalvagedTimber") == 1;
            WestBridgeObserve("original Tine departure");
            Check("west_bridge_source",source);
            if (!source) yield break;
            yield return TravelSurface(MorrowfastSceneRuntime.ZoneID);
            yield return WestBridgeWalk(21,14,"common-landing");
            WestBridgeObserve("town west loading approach");
            Check("west_bridge_common",_westBridgeStop == null && At.X == 21 && At.Y == 14);
            if (_westBridgeStop != null) yield break;
            var counter = Zone.GetCell(22,14).Objects.FirstOrDefault(e => e.ID == WestBankProduceOrderPart.PostID);
            if (counter != null && PeatNear(counter))
            {
                yield return WorldAction(counter,"Examine");
                yield return Capture("west-bridge-common");
                yield return CloseNormal();
            }
            else yield return Capture("west-bridge-common");
            yield return WestBridgeBank("common");
            string fork = _cutbankComparisonSave, hash = _checkpointHash, meta = HashFile(HydroMetadataPath(fork)), state = WestBridgeForkState();
            yield return WestBridgeShopArm();
            yield return WestBridgeCampReturn("shop");
            yield return RestoreAcidFork(fork,hash,meta);
            bool same = state == WestBridgeForkState();
            _westBridgeStop = null; _westBridgeBoxId = null;
            WestBridgeObserve("restored common town fork before the field option");
            Check("west_bridge_common_restored",same);
            if (!same) yield break;
            yield return WestBridgeFieldArm();
            yield return WestBridgeCampReturn("field");
        }
    }
}
