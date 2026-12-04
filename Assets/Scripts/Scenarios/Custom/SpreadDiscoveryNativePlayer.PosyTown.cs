using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Storylets;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string PosyConcern = "posy.composition";
        string _posyTownCloakId, _posyTownElderId;
        int PosyRegard => PlayerReputation.Get(SettingBenchPart.Faction);
        Entity PosyBench => Zone.GetReadOnlyEntities().Single(e => e.HasPart<SettingBenchPart>());
        Entity PosyWornCloak => Player.GetPart<InventoryPart>().EquippedItems.Values.FirstOrDefault(e =>
            e != null && e.ID == _posyTownCloakId && Owns(Player, e));

        string PosyPitchpodNote => RegionalTravelNotes.Read(Player).SingleOrDefault(s =>
            s.IndexOf("pitchpod", StringComparison.OrdinalIgnoreCase) >= 0 && s.Contains("(8,12)"));

        IEnumerator PosyOpenElder(string node)
        {
            Require(Zone.ZoneID == PosyTownZone, "asking a resident in Posy");
            var elders = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == ConcernConversation.ElderRole
                    && e.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(e))
                .OrderByDescending(e => e.ID == _posyTownElderId)
                .ThenByDescending(e => e.GetProperty("SettlementId") == PosyTownZone)
                .ThenBy(e => SpatialQuery.Distance(Zone, Player, e)).ThenBy(e => e.ID, StringComparer.Ordinal).ToArray();
            foreach (var elder in elders)
            {
                yield return PosyWalkTo(elder, "elder-" + node);
                yield return WorldAction(elder, "Chat");
                if (ConversationManager.IsActive && ReferenceEquals(ConversationManager.Speaker, elder)
                    && ReferenceEquals(ConversationManager.Listener, Player))
                {
                    if ((bool)Field(_input.DialogueUI, "_revealing")) yield return Tap(Key.Enter);
                    if (SaltOffered(ConcernConversation.OpenAction, node + "|" + PosyConcern))
                    {
                        _posyTownElderId = elder.ID;
                        yield return SaltDialogue(ConcernConversation.OpenAction, node + "|" + PosyConcern);
                        _observations.Add(new { phase = "posy-elder", node, tick = Tick, elder = elder.ID,
                            text = ConversationManager.CurrentText, rows = ConversationManager.VisibleChoices.Select(c => c.Text).ToArray() });
                        WriteReport();
                        yield break;
                    }
                }
                yield return CloseNormal();
            }
            Require(false, "a living elder offers the current Posy " + node + " conversation");
        }

        IEnumerator PosyBrief()
        {
            Require(Zone.ZoneID == PosyTownZone, "original journey starts in Posy");
            var cloak = Player.GetPart<InventoryPart>().EquippedItems.Values.Where(e => e != null && Owns(Player,e)
                && e.HasPart<ArmorPart>() && e.BlueprintName.IndexOf("Cloak",StringComparison.OrdinalIgnoreCase) >= 0).Distinct().Single();
            _posyTownCloakId = cloak.ID;
            var bench = PosyBench;
            yield return PosyWalkTo(bench, "first-bench");
            int readTick = Tick;
            yield return OpenWorldOwnerMenu(bench);
            _observations.Add(new { phase = "posy-first-bench", tick = Tick, bench = bench.ID, cloak = cloak.ID,
                regard = PosyRegard, rows = SillMenu.Select(a => new { a.Display, a.Hint, a.DisabledReason }).ToArray() });
            yield return Capture("posy-bench-before");
            yield return MenuAction("Examine");
            yield return CutbankReadAndClose("posy-bench-guide");
            Require(Tick == readTick, "reading the actual bench is free");

            yield return PosyOpenElder("pitch");
            Require(SaltOffered(ConcernConversation.AcceptAction, PosyConcern), "the elder offers the unfinished composition");
            yield return Capture("posy-pitch-before");
            int before = Tick;
            yield return SaltDialogue(ConcernConversation.AcceptAction, PosyConcern);
            Require(SaltOffered("AskPosyPitchpodGround", ""), "named Posy elder offers a direction before departure");
            yield return SaltDialogue("AskPosyPitchpodGround", "");
            Require(ConversationManager.CurrentNode?.ID == "PosyPitchpodGround", "real pitchpod directions are open");
            string directions = ConversationManager.CurrentText;
            _observations.Add(new { phase = "posy-grower-directions", elder = _posyTownElderId, directions, tick = Tick });
            yield return Capture("posy-resin-directions");
            yield return SaltDialogue("RememberPosyPitchpodGround", PosyPatchZone);
            yield return CloseNormal();
            yield return Tap(Key.Q);
            yield return Tap(Key.Tab);
            Require(_input.QuestLogUI.IsOpen && _input.QuestLogUI.NotesVisible, "real travel notes opened");
            var visible = NormalizeText(string.Join(" ", (List<string>)Field(_input.QuestLogUI, "_noteLines")));
            string note = PosyPitchpodNote;
            Require(note != null && visible.Contains(NormalizeText(note)), "the actual Q/Tab journal displays the remembered seed-65 pitchpod ground");
            yield return Capture("posy-pitchpod-journal");
            yield return CloseNormal();
            _observations.Add(new { phase = "posy-route-before-departure", tick = Tick, note });
            Require(Tick == before, "accepting the concern leaves both approaches free");
            PosyRecord("town-briefed");
        }

        IEnumerator PosySettleComposition(bool seal)
        {
            yield return PosyOpenElder("status");
            string selected = seal ? "resin" : "held", action = seal ? ConcernConversation.SupplyAction : ConcernConversation.OfferAction;
            int before = Packed(SettingBenchPart.ResinBlueprint), regard = PosyRegard, tick = Tick;
            Require(SaltOffered(action, PosyConcern + "|" + selected), "real elder offers " + selected);
            yield return Capture("posy-" + selected + "-offer");
            yield return SaltDialogue(action, PosyConcern + "|" + selected);
            yield return CloseNormal();
            Require(Tick == tick && Packed(SettingBenchPart.ResinBlueprint) == before - (seal ? 2 : 0),
                "elder's original transaction charges the selected approach");
            var elder = Owner(_posyTownElderId);
            var concern = ConcernRegistry.Get(PosyConcern);
            for (int i = 0; i < 2 && ConcernConversation.StateOf(concern, elder, Player) == ConcernConversation.State.Working; i++)
                yield return Paid(Tap(Key.Period), "local", "posy-wait-for-" + selected);
            string condition = seal ? "Posy.CompositionSealed" : "Posy.YouWereHeld";
            Require(SettlementManager.Current.HasCondition(PosyTownZone, condition) && PosyRegard == regard + (seal ? 4 : 8),
                "chosen composition takes effect with its actual standing");
            yield return PosyOpenElder("report");
            int money = TradeSystem.GetDrams(Player), xp = SaltTotalExperience();
            yield return SaltDialogue(ConcernConversation.ReportAction, PosyConcern);
            yield return CloseNormal();
            Require(TradeSystem.GetDrams(Player) == money + 20 && SaltTotalExperience() == xp + 50
                && ConcernConversation.StateOf(concern, Owner(_posyTownElderId), Player) == ConcernConversation.State.Done,
                "completed composition pays twenty drams and fifty experience once");
            PosyRecord("reported-" + selected);
        }

        IEnumerator PosyResinHandover() => PosySettleComposition(true);

        IEnumerator PosyFrameRegard()
        {
            var frame = Zone.GetReadOnlyEntities().Single(e => e.HasPart<SortingFramePart>());
            yield return PosyWalkTo(frame, "sorters-frame");
            var pack = Player.GetPart<InventoryPart>();
            for (int n = 0; PosyRegard < SettingBenchPart.MinRegard && n < 2; n++)
            {
                yield return OpenWorldOwnerMenu(frame);
                var fitting = from row in SillMenu where !row.IsDisabled && SortingFramePart.IsCommand(row.Command)
                    let item = pack.Objects.FirstOrDefault(e => e.ID == Uri.UnescapeDataString(row.Command.Substring(SortingFramePart.Prefix.Length)))
                    where item != null && item.BlueprintName != SettingBenchPart.ResinBlueprint && item.BlueprintName != "PitchpodSeed"
                    orderby row.Display.IndexOf("striking", StringComparison.OrdinalIgnoreCase) >= 0 descending,
                        (item.BlueprintName == "CandyCarrotSeed" || item.BlueprintName == "EmberwheatSeed") descending,
                        (item.GetPart<CommercePart>()?.Value ?? 0), item.ID
                    select new { item, row };
                var selection = fitting.FirstOrDefault();
                Require(selection != null, "visible Sorters' frame accepts a carried piece apart from the resin and its seed");
                int before = PosyRegard, count = Packed(selection.item.BlueprintName), tick = Tick;
                _observations.Add(new { phase = "posy-frame-offer", frame = frame.ID, item = selection.item.ID,
                    selection.item.BlueprintName, selection.row.Display, selection.row.Hint, count, before, tick });
                yield return Capture("posy-frame-offer-" + n);
                yield return Paid(MenuAction(selection.row.Command), "local", "posy-give-coloured-piece");
                Require(Packed(selection.item.BlueprintName) == count - 1 && PosyRegard > before, "one original piece earns standing");
                yield return CloseNormal();
            }
            Require(PosyRegard >= SettingBenchPart.MinRegard, "the frame earned access to lacquer");
            PosyRecord("frame-standing-earned");
        }

        IEnumerator PosyLacquer(string label)
        {
            var bench = PosyBench;
            yield return PosyWalkTo(bench, "lacquer-" + label);
            var cloak = PosyWornCloak;
            Require(cloak != null && !cloak.HasPart<EnhancementLacquered>(), "the same original cloak is worn and untreated");
            var armor = cloak.GetPart<ArmorPart>();
            int av = armor.AV, dv = armor.DV, before = Packed(SettingBenchPart.ResinBlueprint);
            string command = SettingBenchPart.LacquerPrefix + Uri.EscapeDataString(cloak.ID) + "|1";
            yield return OpenWorldOwnerMenu(bench);
            if (!SillMenu.Any(a => a.Command == command))
                yield return MenuAction(WorldInteractionSystem.ToolGroupPrefix + WorldMenuLayout.LacquerGear);
            var chosen = SillMenu.Single(a => a.Command == command && !a.IsDisabled);
            _observations.Add(new { phase = "posy-lacquer-bill", label, tick = Tick, bench = bench.ID, cloak = cloak.ID,
                chosen.Display, chosen.Hint, before, av, dv, regard = PosyRegard });
            yield return Capture("posy-" + label + "-lacquer-bill");
            yield return Paid(MenuAction(command), "local", "posy-" + label + "-coat-cloak");
            yield return CloseNormal();
            Require(PosyWornCloak == cloak && armor.AV == av + 1 && armor.DV == dv && cloak.HasPart<EnhancementLacquered>()
                && Packed(SettingBenchPart.ResinBlueprint) == before - 1, "one resin lacquers the original worn cloak and raises its armor by one");
            yield return Capture("posy-" + label + "-cloak");
            PosyRecord(label + "-cloak-lacquered");
        }

        IEnumerator PosyTownDirect()
        {
            yield return PosyBrief();
            yield return PosySettleComposition(false);
            yield return PosyVisit(PosyPatchZone);
            yield return PosyHarvest("direct");
            yield return PosyVisit(PosyTownZone);
            yield return PosyLacquer("direct");
        }
    }
}
