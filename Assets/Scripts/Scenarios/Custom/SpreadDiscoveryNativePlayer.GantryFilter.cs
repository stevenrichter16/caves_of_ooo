using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using Newtonsoft.Json;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        public const string GantryPosyBody = "8aa26e0c0ceccf32bdeb97784ced6e91da0136e60d6a5dec76fd975332dc4c21";
        public const string GantryPosyMeta = "7f14097f42ab6b27c647242191292376170590b53bb0f86d6d42a31b79346c5f";
        const string GantryConcern = "gantry.manifest";
        const string GantryFilterIntent = "Follow one earned traveler's Gantry count through the handling of the original Wellmeet sand parcel and its later use at the scales.";
        const string GantryFilterLimits = "A scripted keyboard route on seed 65 records visible choices, physical custody and local prices. Human interpretation and other seeds require separate observation.";
        string _gantryFilterMode;
        bool GantryBaseline => _gantryFilterMode == "gantry-filter-baseline";
        string[] GantryFilterChecks => new[] { "gantry_earned_source", "gantry_open_fork" };
        bool GantryFilterEvidence => HasYardCapture("gantry-registrar-pitch") && HasYardCapture("gantry-before-count");
        Entity GantryRegistrar() => Manager.CachedZones.TryGetValue(GantryCompositionPlan.ZoneID, out var town)
            ? town.GetReadOnlyEntities().SingleOrDefault(e => e.BlueprintName == "GantryRegistrar") : null;
        ConcernConversation.State GantryManifestState => ConcernConversation.StateOf(ConcernRegistry.Get(GantryConcern), GantryRegistrar(), Player);

        public void InitializeGantryFilter(ScenarioContext context, string mode)
        {
            _gantryFilterMode = mode;
            InitializeCartSetback(context);
        }

        void GantryRecord(string stage)
        {
            var pack = Player.GetPart<InventoryPart>();
            var giver = DeliveryGiver();
            var request = giver?.GetPart<RegionalRequestPart>();
            _observations.Add(new { phase = "gantry-filter", stage, tick = Tick, zone = Zone.ZoneID, at = At.X + "," + At.Y,
                traveler = Player.ID, health = Player.GetStatValue("Hitpoints"), money = TradeSystem.GetDrams(Player),
                weight = pack.GetCarriedWeight(), capacity = pack.MaxWeight, local = _localInputs, atlas = _mapSteps,
                pack = CartStock().Select(e => new {e.ID, e.BlueprintName, count = Units(e)}).ToArray(),
                registrar = GantryRegistrar()?.ID, seller = giver?.ID, request = request?.InstanceId, accepted = request?.Accepted,
                completed = request?.Completed, originalOnBank = DeliveryLooseCargo()?.ID, parcelCopies = CountGraphId(DeliveryCargo),
                sandOnCounter = giver == null ? (int?)null : DeliverySand(giver), recent = MessageLog.GetRecent(6).ToArray() });
            WriteReport();
        }

        IEnumerator GantryCheckpoint(string label)
        {
            int tick = Tick; string zone = Zone.ZoneID, gear = Gear(Player), who = Player.ID;
            int x = At.X, y = At.Y, originals = CountGraphId(DeliveryCargo);
            yield return CutbankSave();
            string saved = CopyEarnedCheckpoint(label), meta = HydroMetadataPath(saved);
            File.Copy(HydroMetadataPath(SaveFile()), meta, false);
            string bodyHash = HashFile(saved), metaHash = HashFile(meta);
            var old = Player;
            yield return Reload(old);
            Require(old != Player && Player.ID == who && Tick == tick && Zone.ZoneID == zone && At.X == x && At.Y == y
                && Gear(Player) == gear && CountGraphId(DeliveryCargo) == originals && HashFile(SaveFile()) == bodyHash
                && HashFile(HydroMetadataPath(SaveFile())) == metaHash, "the actual traveler, pack and parcel count survived F5 and F6");
            _observations.Add(new { phase = "gantry-filter-save", label, tick, file = Path.GetFileName(saved), bodyHash, metaHash });
            GantryRecord(label);
            yield return Capture(label);
        }

        IEnumerator GantryNode(string node)
        {
            var registrar = GantryRegistrar();
            yield return PosyWalkTo(registrar, "reach Gantry registrar");
            yield return WorldAction(registrar, "Chat");
            Require(ConversationManager.Speaker == registrar && SaltOffered(ConcernConversation.OpenAction, node + "|" + GantryConcern),
                "the reached registrar offers " + node + " for the actual manifest");
            yield return SaltDialogue(ConcernConversation.OpenAction, node + "|" + GantryConcern);
            _observations.Add(new { phase = "gantry-dialogue", node, registrar = registrar.ID, tick = Tick,
                speech = ConversationManager.CurrentNode?.Text, choices = ConversationManager.VisibleChoices.Select(c => c.Text).ToArray() });
            WriteReport();
        }

        IEnumerator GantryFilterJourney(BootMenuController boot)
        {
            string quick = Path.Combine(_ownedRoot, CartGame, "Quick.sav.gz");
            Require(boot?.IsActive == true && SaveGameService.SaveRootOverride == _ownedRoot && SaveGameService.FlushPendingSaves()
                && File.Exists(Path.Combine(UnityEngine.Application.dataPath, "..", ".design-lab-verification"))
                && HashFile(quick) == GantryPosyBody && HashFile(HydroMetadataPath(quick)) == GantryPosyMeta,
                "both original Posy files are staged in the isolated root");
            yield return Tap(Key.C);
            if (State == "AwaitingTalkDirection") yield return Tap(Key.Escape);
            yield return CloseNormal();
            _started = true;
            _connectedOriginalDaggerId = "2703";
            bool source = !DevMode.Enabled && Manager.WorldSeed == 65 && Tick == 17640 && Zone.ZoneID == PosyTownZone
                && PosyArt("CompositionSealed") && !Manager.CachedZones.ContainsKey(GantryCompositionPlan.ZoneID)
                && !Manager.CachedZones.ContainsKey(WellmeetCompositionPlan.ZoneID) && !Manager.CachedZones.ContainsKey(DeliveryField);
            Check("gantry_earned_source", source);
            Require(source, "earned Posy departure before either place or the field parcel");
            GantryRecord("Posy departure");
            yield return TravelSurface(GantryCompositionPlan.ZoneID);
            yield return GantryNode("pitch");
            bool open = GantryManifestState == ConcernConversation.State.Offerable && SaltOffered(ConcernConversation.AcceptAction, GantryConcern)
                && SaltOffered(ConcernConversation.RefuseAction, GantryConcern);
            yield return Capture("gantry-registrar-pitch");
            yield return CloseNormal();
            Require(open, "both ordinary replies on the original registrar's pitch");
            yield return GantryCheckpoint("gantry-before-count");
            bool fork = PeatNear(GantryRegistrar()) && GantryManifestState == ConcernConversation.State.Offerable;
            Check("gantry_open_fork", fork);
            Require(fork, "both counts still open beside the registrar after disk reload");
        }
    }
}
