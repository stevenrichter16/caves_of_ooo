using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string GantrySplit = "GantrySplitSand", GantryBond = "GantrySand:bond", GantryWithdraw = "GantrySand:withdraw";
        Entity GantryPans() => Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "PanScales");
        RepairableSiteState GantryScales => Manager.SettlementManager.GetSite(WellmeetCompositionPlan.ZoneID, "Scales");
        bool GantryFlag(string flag) => Manager.SettlementManager.HasExistingCondition(GantryCompositionPlan.ZoneID, "Gantry." + flag);
        int GantryNow => Manager.SettlementManager.GetCurrentTurn();
        int GantryMoney => TradeSystem.GetDrams(Player);
        bool GantryCargoInPack => Player.GetPart<InventoryPart>().Objects.Any(e => e.ID == DeliveryCargo && Owns(Player, e));

        void GantryInterruption(string reason, Entity target = null)
        {
            _observations.Add(new { phase = "gantry-interruption", reason, zone = Zone?.ZoneID, tick = Tick,
                traveler = Player.ID, health = Player.GetStatValue("Hitpoints"), dead = WetHurlerDead(Player),
                currentActor = _input.TurnManager.CurrentActor?.ID, waiting = _input.TurnManager.WaitingForInput,
                state = State, energy = Energy, target = target?.ID, targetAt = target?.SpatialZone?.GetEntityPosition(target).ToString(),
                at = At?.X + "," + At?.Y, threats = At == null ? null : SaltNearbyThreats(), messages = MessageLog.GetRecent(7).ToArray() });
            WriteReport();
        }

        IEnumerator GantryWatchArm()
        {
            // F6 replaces the player graph, so follow the current actor through the whole outing.
            var stack = new Stack<IEnumerator>();
            stack.Push(GantryFilterArm());
            try
            {
                while (stack.Count > 0 && !WetHurlerDead(Player))
                {
                    var step = stack.Peek();
                    bool ongoing;
                    try { ongoing = step.MoveNext(); }
                    catch (Exception error)
                    {
                        GantryInterruption(error.Message);
                        throw;
                    }
                    if (!ongoing) (stack.Pop() as IDisposable)?.Dispose();
                    else if (step.Current is IEnumerator child) stack.Push(child);
                    else yield return step.Current;
                }
            }
            finally
            {
                while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
            }
            if (!WetHurlerDead(Player)) yield break;
            InputSystem.QueueStateEvent(_keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            GantryInterruption("traveler died during the outing");
            yield return Capture("gantry-traveler-fell");
            Require(false, "traveler died during the outing at " + Tick);
        }

        IEnumerator GantryReady()
        {
            yield return CloseNormal();
            double deadline = UnityEngine.Time.realtimeSinceStartupAsDouble + 8;
            while (!_input.TurnManager.WaitingForInput || _input.TurnManager.CurrentActor != Player || _input.ZoneRenderer?.HasBlockingFx == true)
            {
                Require(UnityEngine.Time.realtimeSinceStartupAsDouble < deadline, "waiting for the traveler's live input turn");
                yield return null;
            }
        }

        IEnumerator GantryTravelInput(string label, params Key[] keys)
        {
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                yield return GantryReady();
                var actor = Player; var origin = Zone; var cell = At;
                int tick = Tick, energy = Energy;
                string cursor = Diag.Snapshot(1).Single().TraceId;
                yield return Tap(keys);
                yield return GantryReady();
                var rows = Window(cursor).Skip(1).ToArray();
                // Any game event or changed state goes to Paid for authoritative clock validation.
                // Retry only a key with no gameplay effect, from the very same traveler and tile.
                if (Player != actor || Zone != origin || At != cell || Tick != tick || Energy != energy
                    || rows.Any(row => row.Category != "scenario")) yield break;
                _observations.Add(new { phase = "gantry-unacknowledged-travel-input", label, attempt, keys = string.Join(",", keys),
                    zone = origin.ZoneID, x = cell.X, y = cell.Y, tick, energy, hp = actor.GetStatValue("Hitpoints"),
                    state = State, rows, recent = MessageLog.GetRecent(4).ToArray() });
                WriteReport();
            }
            Require(false, "three unacknowledged travel inputs at " + Zone.ZoneID + " " + At.X + "," + At.Y + " for " + label);
        }

        IEnumerator GantryTravel(string destination)
        {
            Require(State == "Normal" && WorldMap.FromZoneID(Zone.ZoneID).z == 0, "surface departure for " + destination);
            if (Zone.ZoneID == destination) yield break;
            _connectedVisitedSurfaces.Add(Zone.ZoneID);
            yield return Paid(GantryTravelInput("ascend", Key.LeftShift, Key.Comma), "local", "native-map-ascend");
            Require(WorldMap.IsWorldMapZoneID(Zone.ZoneID), "entered the native atlas");
            var (worldX, worldY, _) = WorldMap.FromZoneID(destination);
            var (targetX, targetY) = WorldMap.WorldCellToZoneCell(worldX, worldY);
            while (At.X != targetX || At.Y != targetY)
            {
                int dx = Math.Sign(targetX - At.X), dy = Math.Sign(targetY - At.Y);
                int nextX = At.X + dx, nextY = At.Y + dy;
                yield return Paid(GantryTravelInput("atlas step", Direction(dx, dy)), "map", "native-worldmap-step");
                Require(WorldMap.IsWorldMapZoneID(Zone.ZoneID) && At.X == nextX && At.Y == nextY, "paid atlas input reached its requested cell");
            }
            yield return Paid(GantryTravelInput("descend", Key.LeftShift, Key.Period), "local", "native-map-descend");
            Require(Zone.ZoneID == destination, "entered the requested surface " + destination);
            _connectedVisitedSurfaces.Add(destination);
        }

        IEnumerator GantryOpenMenu(Entity target)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                yield return GantryReady();
                Require(PeatNear(target) && Zone.GetEntityCell(target) != null, "original interaction target still present and adjacent");
                int before = Tick, energy = Energy;
                yield return Tap(Key.C);
                if (State == "AwaitingTalkDirection") break;
                GantryInterruption("interaction prompt interrupted before target selection", target);
                Require(Tick == before && Energy == energy && (State == "Normal" || State == "AnnouncementOpen" || State == "WaitingForFxResolution"),
                    "unexpected turn or UI transition while opening interaction: " + State);
            }
            Require(State == "AwaitingTalkDirection", "interaction prompt still unavailable after three free attempts");
            var to = SpatialQuery.ClosestCell(Zone, target, At.X, At.Y);
            yield return Tap(to == At ? Key.Period : Direction(to.X - At.X, to.Y - At.Y));
            Require(State == "WorldActionMenuOpen", "ordinary interaction menu for the reached target");
            string pick = WorldInteractionSystem.PickTargetCommandPrefix + target.ID;
            var menu = _input.WorldActionMenuUI;
            var offered = DeliveryRows();
            if ((menu.SelectedCellIsPile || menu.SelectedTarget != target) && !offered.Any(r => r.Command == pick)
                && offered.Any(r => r.Command == WorldInteractionSystem.PickCellCommand))
                yield return MenuAction(WorldInteractionSystem.PickCellCommand);
            if (menu.SelectedTarget != target || DeliveryRows().Any(r => r.Command == pick)) yield return MenuAction(pick);
            Require(menu.SelectedTarget == target, "ordinary pile selector reached the same original object");
        }

        IEnumerator GantrySpeak(Entity resident)
        {
            yield return GantryOpenMenu(resident);
            yield return MenuAction("Chat");
            Require(ConversationManager.IsActive && ConversationManager.Speaker == resident && ConversationManager.Listener == Player,
                "reached original resident is speaking with this traveler");
        }

        IEnumerator GantryChooseCount()
        {
            int purse = GantryMoney;
            yield return GantryNode("pitch");
            yield return Capture("gantry-selected-count");
            yield return SaltDialogue(GantryFive || GantrySix ? ConcernConversation.AcceptAction : ConcernConversation.RefuseAction, GantryConcern);
            yield return CloseNormal();
            if (GantrySix)
            {
                var manifest = Zone.GetReadOnlyEntities().Single(e => e.GetPart<ReadableDocumentPart>()?.DocumentId == "gantry-manifest");
                yield return PosyWalkTo(manifest, "read posted manifest");
                yield return GantryOpenMenu(manifest);
                yield return MenuAction("ReadDocument");
                yield return CutbankReadAndClose("gantry-posted-manifest");
                _observations.Add(new {phase = "gantry-posted-count", manifest = manifest.ID, text = _readerText, tick = Tick});
            }
            if (GantryFive)
            {
                yield return GantryNode("status");
                Require(SaltOffered(ConcernConversation.OfferAction, GantryConcern + "|sign"), "the exchange's countersignature is offered");
                yield return Capture("gantry-five-signature");
                yield return SaltDialogue(ConcernConversation.OfferAction, GantryConcern + "|sign");
                yield return CloseNormal();
            }
            if (GantrySix || GantryFive)
            {
                for (int i = 0; i < 2 && GantryManifestState == ConcernConversation.State.Working; i++)
                    yield return Paid(Tap(Key.Period), "local", "wait for entered count");
                yield return GantryNode("report");
                yield return SaltDialogue(ConcernConversation.ReportAction, GantryConcern);
                yield return CloseNormal();
            }
            bool result = GantryFlag("ManifestEntered") == GantrySix && GantryFlag("ShortCountSigned") == GantryFive
                && GantryMoney == purse + (GantryFive || GantrySix ? 10 : 0)
                && GantryManifestState == (GantryFive || GantrySix ? ConcernConversation.State.Done : ConcernConversation.State.Hidden);
            GantryRecord("reported count or declined");
            Check("gantry_selected_count", result);
            Require(result, "the selected count and its own original payout");
        }

        IEnumerator GantryRow(Entity target, string command, string label)
        {
            yield return PosyWalkTo(target, label);
            yield return GantryOpenMenu(target);
            var rows = DeliveryRows();
            var row = rows.SingleOrDefault(r => r.Command == command);
            _observations.Add(new {phase = "gantry-work-menu", label, owner = target.ID, command, tick = Tick,
                rows = rows.Select(r => new {r.Name, r.Display, r.Command, r.IsDisabled, r.DisabledReason, r.Hint}).ToArray()});
            WriteReport();
            Require(row != null && !row.IsDisabled, "enabled " + command + " on the reached original " + target.ID);
            yield return CargoHighlight(row);
            yield return Capture(label);
            int tick = Tick, energy = Energy;
            if (command == GantrySplit || command == GantryBond || command == GantryWithdraw || command == "Take" || command == "PlaceSiteRepair|Patch")
                yield return Paid(MenuAction(command), "local", label);
            else
                yield return MenuAction(command);
            yield return CloseNormal();
            _observations.Add(new {phase = "gantry-work-input", label, command, tick, energy, afterTick = Tick, afterEnergy = Energy,
                messages = MessageLog.GetRecent(8).ToArray()});
            WriteReport();
        }

        IEnumerator GantryHearJob()
        {
            yield return GantryTravel(WellmeetCompositionPlan.ZoneID);
            var seller = DeliveryGiver();
            Require(seller != null, "the actual Wellmeet regional request owner");
            _deliverySeller = seller.ID;
            var job = seller.GetPart<RegionalRequestPart>();
            Require(job.InstanceId == DeliveryJob && job.RecipientId == seller.ID && !job.Accepted && !job.Completed,
                "open original filter request");
            yield return GantryRow(seller, "RegionalRequest:read", "gantry-job-terms");
            yield return GantryRow(seller, "RegionalRequest:accept", "gantry-accept-request");
            Check("gantry_actual_job", job.Accepted && !job.Completed);
            Require(job.Accepted && !job.Completed, "the trader accepted this traveler's help");
            GantryRecord("accepted original job");
        }

        IEnumerator GantryFieldBank()
        {
            // The consignment sits at the north lip of the adjoining pan. Crossing there avoids
            // traversing its exposed center, using the same ground boundary available to a traveler.
            int y = Zone.Height - 1;
            yield return WheelWalk(c => c.Y == y && Math.Abs(c.X - 3) <= 2, "south road to filter bank");
            Require(CartAlive && At.Y == y, "reached the southern ground border toward the sand");
            if (Math.Abs(At.X - 3) > 2) GantryInterruption("using the reached southern border after the western approach was interrupted");
            yield return Paid(Tap(Direction(0, 1)), "local", "ground crossing to filter bank");
            Require(Zone.ZoneID == DeliveryField, "ordinary entry into the real filter-sand field");
            var parcel = DeliveryLooseCargo();
            Require(parcel?.GetPart<RegionalCargoPart>() != null && parcel.GetProperty(RegionalSituations.CargoInstance) == DeliveryJob
                && CountGraphId(DeliveryCargo) == 1, "one genuine original regional consignment on the bank");
            yield return PosyWalkTo(parcel, "reach source parcel");
            var pack = Player.GetPart<InventoryPart>();
            int weight = pack.GetCarriedWeight(), sealedWeight = InventoryPart.GetItemWeight(parcel), food = Packed("DriedMeat");
            int money = GantryMoney, stock = DeliverySand(DeliveryGiver()), clay = Packed("FireClay");
            Require(weight + sealedWeight > pack.MaxWeight && weight + 2 <= pack.MaxWeight && food >= 2, "sealed load requires making room but its two measures fit");
            GantryRecord("field bank before handling");
            if (GantrySix)
            {
                yield return GantryRow(parcel, GantrySplit, "gantry-field-choice");
                var job = DeliveryGiver().GetPart<RegionalRequestPart>();
                var receipt = Player.GetProperty(RegionalSituationNotes.NoteKey(DeliveryJob));
                Require(job.Completed && !job.Accepted && Player.GetIntProperty(RegionalSituationNotes.CompletionKey(DeliveryJob)) == 1
                    && receipt?.IndexOf("split", StringComparison.OrdinalIgnoreCase) >= 0
                    && DeliveryLooseCargo() == null && CountGraphId(DeliveryCargo) == 0 && Packed("SilverSand") == 2
                    && Packed("DriedMeat") == food && GantryMoney == money && DeliverySand(DeliveryGiver()) == stock && Packed("FireClay") == clay,
                    "two loose measures at source while retaining the travel food and forgoing the original payment");
            }
            else
            {
                yield return GantryOpenMenu(parcel);
                var rows = DeliveryRows();
                Require(!rows.Any(r => r.Command == GantrySplit && !r.IsDisabled), "the field split is unavailable for this choice");
                _observations.Add(new {phase = "gantry-constrained-pack", original = parcel.ID, weight, sealedWeight, capacity = pack.MaxWeight,
                    food, rows = rows.Select(r => new {r.Command, r.Display, r.IsDisabled, r.DisabledReason}).ToArray()});
                yield return Capture("gantry-field-choice");
                yield return CloseNormal();
                var meat = pack.Objects.Single(e => e.BlueprintName == "DriedMeat");
                string foodId = meat.ID;
                int foodUnits = Units(meat);
                yield return ItemAction(meat, "drop");
                if (Field(_input.InventoryUI, "_dropAmountItem") is Entity)
                {
                    yield return Tap(Key.Digit2);
                    Require((int)Field(_input.InventoryUI, "_dropAmount") == 2, "two rations selected in the native drop amount");
                    yield return Tap(Key.Enter);
                }
                yield return CloseNormal();
                Require(Packed("DriedMeat") == food - 2 && At.Objects.Any(e => e.BlueprintName == "DriedMeat" && Units(e) == 2),
                    "two actual rations were placed on the ground");
                _observations.Add(new {phase = "gantry-left-rations", foodId, foodUnits, at = Zone.GetEntityPosition(Player).ToString(), tick = Tick});
                yield return GantryRow(parcel, "Take", "gantry-take-sealed-parcel");
                Require(GantryCargoInPack && DeliveryLooseCargo() == null && CountGraphId(DeliveryCargo) == 1, "one original parcel in traveler's pack");
            }
            Check("gantry_original_custody", true);
            GantryRecord("left field with chosen load");
            yield return GantryTravel(WellmeetCompositionPlan.ZoneID);
        }

        void GantryMarket(string stage)
        {
            double performance = TradeSystem.GetTradePerformance(Player);
            var site = GantryScales;
            _observations.Add(new {phase = "gantry-market", stage, tick = Tick, clock = GantryNow, scales = GantryPans().ID,
                stageOfRepair = site.Stage.ToString(), method = site.ResolvedByMethod.ToString(), resolved = site.ResolvedAtTurn, due = site.RelapseAtTurn,
                custody = GantryPans().GetPart<InventoryPart>()?.Objects.Select(e => e.ID).ToArray(), rate = PlaceConsequences.PriceModifier(DeliveryGiver()),
                offers = Zone.GetReadOnlyEntities().Where(e => e.HasPart<TraderPart>()).SelectMany(s => TradeSystem.GetTraderStock(s)
                    .Select(i => new { seller = s.ID, merchant = s.GetDisplayName(), tender = Tender.For(s).ToString(), i.ID, i.BlueprintName,
                        units = Units(i), unit = TradeSystem.GetBuyPrice(i, performance, s, 1), lot = TradeSystem.GetBuyPrice(i, performance, s) })).ToArray()});
            WriteReport();
        }

        IEnumerator GantryMarketScreen()
        {
            var seller = DeliveryGiver();
            yield return PosyWalkTo(seller, "inspect working market");
            yield return GantrySpeak(seller);
            yield return Choice(c => c.Actions?.Any(a => a.Key == "StartTrade") == true);
            var ui = _input.TradeUI;
            Require(State == "TradeOpen" && ReferenceEquals(Field(ui, "_trader"), seller), "the actual merchant's working price screen");
            if (!ui.IsDealMode) yield return Tap(Key.D);
            var tonic = TradeSystem.GetTraderStock(seller).First(e => e.BlueprintName == "HealingTonic");
            _westBridgeStop = null;
            yield return WestBridgeMarkTradeRow(tonic, true, 1);
            int expected = TradeSystem.GetBuyPrice(tonic, TradeSystem.GetTradePerformance(Player), seller, 1);
            Require(_westBridgeStop == null && ui.Deal.Taking(tonic) == 1 && ui.Deal.TakeValue == expected,
                "the physical merchant quotes the working rate on one selected tonic in the trade screen");
            _observations.Add(new {phase = "gantry-working-offer", seller = seller.ID, tonic = tonic.ID, quote = ui.Deal.TakeValue, tick = Tick});
            GantryMarket("open native trade screen");
            yield return Capture("gantry-working-price");
            yield return CloseNormal();
        }

        IEnumerator GantryDeliver()
        {
            var seller = DeliveryGiver();
            var job = seller.GetPart<RegionalRequestPart>();
            int before = GantryMoney, clay = DeliveryClay(), sand = DeliverySand(seller);
            Require(GantryCargoInPack && job.Accepted && !job.Completed, "the traveler owns the original before delivery");
            yield return GantryRow(seller, "RegionalRequest:deliver", "gantry-paid-delivery");
            Require(job.Completed && !job.Accepted && GantryMoney == before + 12 && DeliveryClay() == clay + 1
                && DeliverySand(seller) == sand + 2 && CountGraphId(DeliveryCargo) == 0, "twelve drams, a clay and two stock sand for the one spent original");
            GantryRecord("original delivered once");
        }

        IEnumerator GantryBuyBack()
        {
            var seller = DeliveryGiver();
            yield return GantrySpeak(seller);
            yield return Choice(c => c.Actions?.Any(a => a.Key == "StartTrade") == true);
            var ui = _input.TradeUI;
            Require(State == "TradeOpen" && ReferenceEquals(Field(ui, "_trader"), seller), "same claimant's native trade screen");
            if (!ui.IsDealMode) yield return Tap(Key.D);
            _westBridgeStop = null;
            int wanted = 2, purse = GantryMoney, stock = DeliverySand(seller);
            foreach (var lot in TradeSystem.GetTraderStock(seller).Where(i => i.BlueprintName == "SilverSand"))
            {
                int count = Math.Min(Units(lot), wanted);
                if (count == 0) break;
                yield return WestBridgeMarkTradeRow(lot, true, count);
                wanted -= count;
            }
            foreach (string name in new[] {"FireClay", "HandBellows"})
                yield return WestBridgeMarkTradeRow(Player.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == name), false, 1);
            var deal = ui.Deal;
            Require(_westBridgeStop == null && wanted == 0 && deal.Tender == TenderKind.Barter && deal.Refusal() == null,
                "delivered clay and carried hand bellows cover the two measures");
            _observations.Add(new {phase = "gantry-buyback", ask = deal.TakeValue, offered = deal.GiveValue, cash = deal.DramsFromPlayer,
                took = deal.Takes.Select(l => new {l.Item.ID, l.Item.BlueprintName, l.Count}).ToArray(),
                gave = deal.Gives.Select(l => new {l.Item.ID, l.Item.BlueprintName, l.Count}).ToArray()});
            yield return Tap(Key.O);
            Require((bool)Field(ui, "_confirmDeal") && (bool)Field(ui, "_confirmActive"), "the real counter offers confirmation");
            yield return Capture("gantry-buyback-confirmation");
            yield return Tap(Key.Y);
            Require(Packed("SilverSand") == 2 && DeliverySand(seller) == stock - 2 && GantryMoney == purse && Packed("HandBellows") == 0,
                "the two bought measures transfer in return for the selected barter");
            yield return CloseNormal();
        }

        IEnumerator GantryPatchAndWait(double brokenRate)
        {
            yield return GantryRow(GantryPans(), "PlaceSiteRepair|Patch", "gantry-prop-scales");
            var site = GantryScales;
            int expiry = site.RelapseAtTurn.GetValueOrDefault();
            double working = PlaceConsequences.PriceModifier(DeliveryGiver());
            bool patched = Packed("SilverSand") == 0 && site.Stage == RepairStage.TemporarilyPurified
                && expiry - site.ResolvedAtTurn == 900 && working < brokenRate;
            Check("gantry_weighing", patched);
            Require(patched, "two measures prop the scales for exactly 900 clock ticks at the working rate");
            GantryMarket("loose ballast on the pans");
            yield return GantryMarketScreen();
            yield return GantryCheckpoint("gantry-live-patch");
            Require(GantryScales.RelapseAtTurn == expiry && PlaceConsequences.PriceModifier(DeliveryGiver()) == working,
                "the same live temporary patch survived disk reload");
            // Pay elapsed turns in the market so the last working quote and first expired quote
            // are measured on the same traders and stock without a generated-zone change.
            for (int i = 0; i < 100 && GantryNow < expiry; i++)
            {
                if (expiry - GantryNow <= 10) GantryMarket("last working quote before expiry");
                yield return Paid(Tap(Key.Period), "local", "wait at the pans for the loose ballast");
            }
            bool expired = GantryNow >= expiry && GantryScales.Stage == RepairStage.Fouled && PlaceConsequences.PriceModifier(DeliveryGiver()) == brokenRate;
            GantryMarket("ordinary patch expired");
            Require(expired, "the paid clock passed the original due turn and the old rate returned");
        }

        IEnumerator GantryLodge(double brokenRate)
        {
            var seller = DeliveryGiver();
            int purse = GantryMoney, clay = DeliveryClay(), stock = DeliverySand(seller);
            yield return GantryRow(GantryPans(), GantryBond, "gantry-lodge-sealed-sack");
            bool Bonded() => !GantryCargoInPack && CountGraphId(DeliveryCargo) == 1
                && GantryPans().GetPart<PlaceSiteObjectPart>()?.BondedSandId == DeliveryCargo
                && GantryPans().GetPart<InventoryPart>()?.Objects.Count(e => e.ID == DeliveryCargo) == 1;
            double working = PlaceConsequences.PriceModifier(seller);
            Require(Bonded() && working < brokenRate && GantryMoney == purse && DeliverySand(seller) == stock,
                "the original sealed parcel physically supports the scales without paying its delivery");
            GantryMarket("first lodged and weighed");
            yield return GantryMarketScreen();
            yield return PosyWalkTo(seller, "test delivery while the scales hold the parcel");
            yield return GantryOpenMenu(seller);
            var blocked = DeliveryRows().SingleOrDefault(a => a.Name == "RegionalRequestDeliver");
            Require(blocked?.IsDisabled == true, "the merchant refuses the physical parcel while it is in the pans");
            yield return CargoHighlight(blocked);
            yield return Capture("gantry-merchant-cannot-deliver");
            yield return CloseNormal();
            yield return GantryTravel(GantryCompositionPlan.ZoneID);
            yield return GantryTravel(WellmeetCompositionPlan.ZoneID);
            yield return GantryCheckpoint("gantry-bond-after-trip");
            seller = DeliveryGiver();
            bool persists = Bonded() && GantryScales.Stage == RepairStage.Fouled && PlaceConsequences.PriceModifier(seller) == working
                && GantryMoney == purse && DeliverySand(seller) == stock && DeliveryClay() == clay;
            Check("gantry_weighing", persists);
            Require(persists, "the same bonded original and working quote survived a trip and a disk reload");
            GantryMarket("bond after trip and reload");
            yield return GantryRow(GantryPans(), GantryWithdraw, "gantry-withdraw-sealed-sack");
            Require(GantryCargoInPack && CountGraphId(DeliveryCargo) == 1 && PlaceConsequences.PriceModifier(seller) == brokenRate,
                "the original has returned to the traveler and the weighing it supplied stopped");
            GantryMarket("after reclaiming still-sealed original");
            yield return GantryDeliver();
        }

        IEnumerator GantryFilterArm()
        {
            yield return GantryChooseCount();
            yield return GantryHearJob();
            yield return GantryFieldBank();
            double brokenRate = PlaceConsequences.PriceModifier(DeliveryGiver());
            GantryMarket("before putting the load to work");
            if (GantryFive) yield return GantryLodge(brokenRate);
            else
            {
                if (!GantrySix)
                {
                    yield return GantryDeliver();
                    yield return GantryBuyBack();
                }
                yield return GantryPatchAndWait(brokenRate);
            }
            yield return GantryCheckpoint("gantry-outcome");
            var request = DeliveryGiver().GetPart<RegionalRequestPart>();
            bool ended = request.Completed && !request.Accepted && Player.GetIntProperty(RegionalSituationNotes.CompletionKey(DeliveryJob)) == 1
                && CountGraphId(DeliveryCargo) == 0 && !request.CanAct(Player, Zone, "deliver")
                && PlaceConsequences.PriceModifier(DeliveryGiver()) == brokenRate;
            Check("gantry_later_outcome", ended);
            Require(ended, "spent parcel and lost weighing service persist at the end");
        }
    }
}
