using System.Collections;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using Newtonsoft.Json;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string CarriageAction = "SaltCarrierAgreement";
        const string CarriageFact = "concern.firsttent.clan.carriage.";
        static readonly string[] CarriageChecks = {
            "ordinary_start", "carriage_original_pair", "carriage_host_offer", "carriage_voluntary_agreement",
            "carriage_consent_reload", "cargo_job_accepted", "cargo_loaded_in_field", "cargo_party_returned", "carriage_loaded_reload",
            "carriage_worker_paid", "carriage_reported", "carriage_independent_return", "carriage_worker_remembers"
        };
        bool CarriageEvidence => new[] { "carriage-host-terms", "carriage-worker-terms", "carriage-worker-handover",
            "carriage-host-report", "carriage-worker-return" }.All(HasYardCapture);

        void CarriageRecord(string stage)
        {
            var guest = Manager.CachedZones.Values.SelectMany(z => z.GetReadOnlyEntities()).SingleOrDefault(e => e.ID == SaltGuestId);
            _observations.Add(new { phase = "replacement-carriage", stage, state = CargoState(),
                originalCarrier = guest?.ID, workerPosition = guest?.SpatialZone?.GetEntityPosition(guest).ToString(),
                merchantPosition = DeliveryGiver()?.SpatialZone?.GetEntityPosition(DeliveryGiver()).ToString(), workerAgreement = guest?.GetProperty("SaltCarrierCarriageFor"),
                workerReceipt = guest?.GetProperty("SaltCarrierCarriageReceipt"), offered = SaltFact(CarriageFact + "offered"),
                performed = SaltFact(CarriageFact + "done"), concern = SaltState.ToString(),
                approach = SaltFact(ConcernRegistry.ApproachFact(SaltConcern)), paidDebt = SaltCondition("ContractPaid"),
                totalXP = SaltTotalExperience(), standing = PlayerReputation.Get("TentRight"), messages = MessageLog.GetRecent(5),
                dialogue = ConversationManager.IsActive ? ConversationManager.CurrentText : null,
                choices = ConversationManager.VisibleChoices?.Select(c => c.Text).ToArray(), local = _localInputs, atlas = _mapSteps });
            WriteReport();
        }

        IEnumerator CarriageTerms()
        {
            yield return TravelSurface(SaltTown);
            yield return SaltOpenHost("status");
            yield return SaltDialogue(ConcernConversation.OpenAction, "carriage-offer|" + SaltConcern);
            CarriageRecord("host offers replacement service");
            yield return Capture("carriage-host-terms");
            yield return SaltDialogue(CarriageAction, "terms");
            yield return CloseNormal();
            bool offered = SaltFact(CarriageFact + "offered") == 1 && SaltFact(CarriageFact + "done") == 0 && SaltState == ConcernConversation.State.Working;
            Check("carriage_host_offer", offered); Require(offered, "host authorized the replacement while the original claim remains open");

            yield return TravelSurface(WellmeetCompositionPlan.ZoneID);
            var guest = EscortGuest;
            yield return DeliveryApproach(guest, "willing-worker");
            Require(!CargoStopped && EscortCanonical(guest) && EscortMember(guest), "returned to the actual recruited carrier");
            yield return Chat(guest);
            yield return SaltDialogue(ConcernConversation.OpenAction, "carriage-worker|" + SaltConcern);
            CarriageRecord("carrier states her terms");
            yield return Capture("carriage-worker-terms");
            yield return SaltDialogue(CarriageAction, "agree");
            yield return CloseNormal();
            string agreement = guest.GetProperty("SaltCarrierCarriageFor");
            bool consent = !string.IsNullOrEmpty(agreement) && SaltFact(CarriageFact + "done") == 0 && SaltState == ConcernConversation.State.Working;
            Check("carriage_voluntary_agreement", consent); Require(consent, "the worker explicitly agreed before cargo or payment");
            yield return SaltBank("carriage-agreed");
            yield return Reload(Player);
            bool retained = EscortGuest != guest && EscortGuest?.GetProperty("SaltCarrierCarriageFor") == agreement && EscortMember(EscortGuest)
                && SaltFact(CarriageFact + "offered") == 1 && SaltFact(CarriageFact + "done") == 0;
            Check("carriage_consent_reload", retained); Require(retained, "consent survived F6 on the original recruit");
            CarriageRecord("consent restored");
        }

        IEnumerator CarriagePayWorker()
        {
            var merchant = DeliveryGiver();
            var guest = EscortGuest;
            yield return CargoApproachMerchant(merchant, guest);
            if (CargoStopped) yield break;
            // Followers idle within two cells of the traveler. Walk beyond the
            // counter so the carrier comes up to it, then turn back to speak.
            var used = new System.Collections.Generic.HashSet<Cell>();
            for (int n = 0; n < 8 && SpatialQuery.Distance(Zone, guest, merchant) > 1; n++)
            {
                var center = Zone.GetEntityCell(merchant);
                var worker = Zone.GetEntityCell(guest);
                _observations.Add(new { phase = "carriage-counter-positions", attempt = n, player = At.ToString(),
                    worker = worker.ToString(), merchant = center.ToString(), distance = SpatialQuery.Distance(Zone, guest, merchant) });
                var beyond = Enumerable.Range(-3, 7).SelectMany(dx => Enumerable.Range(-3, 7)
                    .Select(dy => Zone.GetCell(center.X + dx, center.Y + dy)))
                    .Where(c => c != null && c != At && !used.Contains(c) && Safe(Zone, c, 0) && Zone.CanPlaceFootprint(Player, c.X, c.Y)
                        && SpatialQuery.DistanceToCell(Zone, merchant, c.X, c.Y) >= 2)
                    .OrderBy(c => System.Math.Abs(c.X - center.X - 2 * System.Math.Sign(center.X - worker.X))
                        + System.Math.Abs(c.Y - center.Y - 2 * System.Math.Sign(center.Y - worker.Y)))
                    .FirstOrDefault(c => PathTo(at => at == c, clearance:0, requireOpenShoulder:false)?.Count <= 12);
                if (beyond == null) break;
                used.Add(beyond);
                yield return EscortWalk(c => c == beyond || SpatialQuery.Distance(Zone, guest, merchant) <= 1, 14, "bring-worker-up-to-counter", true);
                if (CargoStopped) yield break;
                for (int wait = 0; wait < 3 && SpatialQuery.Distance(Zone, guest, merchant) > 1
                    && SpatialQuery.Distance(Zone, Player, guest) > 2; wait++)
                    yield return Paid(Tap(UnityEngine.InputSystem.Key.Period), "local", "wait-for-worker-at-counter");
                yield return DeliveryApproach(merchant, "speak-across-counter");
                if (CargoStopped) yield break;
            }
            CarriageRecord("all three at the counter");
            yield return OpenWorldOwnerMenu(merchant);
            DeliveryMenu("authorized worker with original");
            var row = DeliveryRows().FirstOrDefault(a => a.Command == "RegionalRequest:deliver-carrier" && !a.IsDisabled);
            Require(row != null, "Parrit offered the original consenting worker her own handover");
            yield return CargoHighlight(row);
            CarriageRecord("worker holding the parcel at Parrit");
            yield return Capture("carriage-worker-handover");
            int money = TradeSystem.GetDrams(Player), wages = TradeSystem.GetDrams(guest), sand = DeliverySand(merchant),
                clay = Packed("FireClay"), workerClay = guest.GetPart<InventoryPart>().Objects.Where(i => i.BlueprintName == "FireClay").Sum(Units);
            yield return MenuAction(row.Command);
            yield return CloseNormal();
            bool paid = merchant.GetPart<RegionalRequestPart>().Completed && TradeSystem.GetDrams(guest) == wages + 12
                && TradeSystem.GetDrams(Player) == money && Packed("FireClay") == clay && DeliverySand(merchant) == sand + 2
                && guest.GetPart<InventoryPart>().Objects.Where(i => i.BlueprintName == "FireClay").Sum(Units) == workerClay + 1
                && CountGraphId(DeliveryCargo) == 0 && SaltFact(CarriageFact + "done") == 1 && !SaltCondition("ContractPaid");
            Check("carriage_worker_paid", paid); Require(paid, "one original consignment supplied the shop and paid the actual worker");
            CarriageRecord("worker received twelve drams and the clay");
        }

        IEnumerator CarriageJourney()
        {
            yield return LoadSaltFieldCheckpoint("rendezvous", "rendezvous_party_restored", "wellmeet-party");
            bool start = Zone.ZoneID == WellmeetCompositionPlan.ZoneID && EscortCanonical(EscortGuest) && EscortMember(EscortGuest)
                && Tick == 3710 && SaltState == ConcernConversation.State.Working && SaltFact(CarriageFact + "offered") == 0
                && TradeSystem.GetDrams(Player) == 75 && TradeSystem.GetDrams(EscortGuest) == 100;
            Check("carriage_original_pair", start); Require(start, "authenticated pre-agreement Wellmeet party on an existing save");
            yield return CarriageTerms();
            yield return CargoAcceptJob();
            if (!CargoStopped) yield return CargoFetch();
            if (!CargoStopped)
            {
                yield return SaltBank("carriage-loaded");
                string withCargo = JsonConvert.SerializeObject(CargoState());
                var originalWorker = EscortGuest;
                yield return Reload(Player);
                bool loaded = EscortGuest != originalWorker && JsonConvert.SerializeObject(CargoState()) == withCargo
                    && EscortGuest.GetPart<InventoryPart>().Objects.Any(item => item.ID == DeliveryCargo && Owns(EscortGuest, item));
                Check("carriage_loaded_reload", loaded); Require(loaded, "the consenting worker still carries the same sealed shipment on F6");
                CarriageRecord("loaded carrier and her original cargo restored");
                yield return CarriagePayWorker();
            }
            Require(!CargoStopped, "ordinary shipment remained reachable: " + _saltEscortStop + _deliveryStop);

            var worker = EscortGuest;
            yield return DeliveryApproach(worker, "worker-stays-in-Wellmeet");
            yield return EscortDismiss(worker);
            Require(!EscortMember(worker), "independent paid worker stays in Wellmeet");
            yield return TravelSurface(SaltTown);
            yield return SaltOpenHost("report");
            CarriageRecord("the host's report");
            yield return Capture("carriage-host-report");
            int xp = SaltTotalExperience(), standing = PlayerReputation.Get("TentRight");
            yield return SaltDialogue(ConcernConversation.ReportAction, SaltConcern);
            yield return CloseNormal();
            bool reported = SaltState == ConcernConversation.State.Done && SaltTotalExperience() == xp + 2200
                && PlayerReputation.Get("TentRight") == standing + 10 && SaltFact(ConcernRegistry.ApproachFact(SaltConcern)) == 4 && !SaltCondition("ContractPaid");
            Check("carriage_reported", reported); Require(reported, "replacement service resolved the claim and the host paid the ordinary report once");
            yield return TravelSurface(WellmeetCompositionPlan.ZoneID);
            CarriageRecord("return after releasing claim");
            yield return SaltBank("carriage-settled");
            string before = JsonConvert.SerializeObject(CargoState());
            yield return Reload(Player);
            var resident = EscortGuest;
            bool stable = resident != worker && EscortCanonical(resident) && !EscortMember(resident)
                && TradeSystem.GetDrams(resident) == 112 && TradeSystem.GetDrams(Player) == 75
                && SaltState == ConcernConversation.State.Done && SaltFact(CarriageFact + "done") == 1 && !SaltCondition("ContractPaid")
                && CountGraphId(SaltGuestId) == 1 && CountGraphId(DeliveryCargo) == 0 && JsonConvert.SerializeObject(CargoState()) == before;
            Check("carriage_independent_return", stable); Require(stable, "the same independent paid worker, shop and resolved concern persisted");
            CarriageRecord("reloaded paid worker and clan release");
            yield return DeliveryApproach(resident, "paid-worker-on-return");
            Require(!CargoStopped && PeatNear(resident), "reached the same independent worker after reload");
            yield return Chat(resident);
            yield return SaltDialogue(ConcernConversation.OpenAction, "carriage-worker|" + SaltConcern);
            bool remembers = ConversationManager.Speaker == resident && !string.IsNullOrEmpty(ConversationManager.CurrentText)
                && resident.GetProperty("SaltCarrierCarriageReceipt") == DeliveryJob;
            Check("carriage_worker_remembers", remembers);
            CarriageRecord("independent worker recounts her paid run");
            yield return Capture("carriage-worker-return");
            yield return CloseNormal();
        }
    }
}
