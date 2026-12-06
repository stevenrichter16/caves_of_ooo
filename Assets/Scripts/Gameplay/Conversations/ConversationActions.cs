using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Registry of conversation action functions.
    /// Each action takes (speaker, listener, argument) and performs a side effect.
    /// Actions are executed when a player selects a dialogue choice.
    /// </summary>
    public static class ConversationActions
    {
        public delegate void ActionFunc(Entity speaker, Entity listener, string argument);

        private static Dictionary<string, ActionFunc> _actions
            = new Dictionary<string, ActionFunc>();

        // Required handlers return null on success or a stable rejection reason.
        private static readonly Dictionary<string, Func<Entity, Entity, string, string>> _requiredActions
            = new Dictionary<string, Func<Entity, Entity, string, string>>();
        private static bool _initialized;

        /// <summary>
        /// Optional: EntityFactory for GiveItem action. Set by GameBootstrap.
        /// </summary>
        public static Data.EntityFactory Factory;

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            RegisterDefaults();
        }

        public static void Register(string name, ActionFunc func)
        {
            _requiredActions.Remove(name);
            _actions[name] = func;
        }

        public static void RegisterRequired(string name, Func<Entity, Entity, string, string> func)
        {
            _requiredActions[name] = func;
            _actions[name] = (speaker, listener, argument) => InvokeRequired(name, func, speaker, listener, argument);
        }

        private static bool InvokeRequired(string name, Func<Entity, Entity, string, string> func,
            Entity speaker, Entity listener, string argument)
            => RunRequired(name, func, speaker, listener, argument) == null;

        private static string RunRequired(string name, Func<Entity, Entity, string, string> func,
            Entity speaker, Entity listener, string argument)
        {
            string reason = func(speaker, listener, argument);
            CavesOfOoo.Diagnostics.Diag.Record("event", reason == null ? "ConversationActionApplied" : "ConversationActionRejected",
                actor: listener, target: speaker, payload: new { action = name, argument, reason });
            return reason;
        }

        /// <summary>Run one required action and return its refusal reason, or null when it
        /// applied. "unknown_action" when no required action has that name.</summary>
        public static string ExecuteRequired(string name, Entity speaker, Entity listener, string argument)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(name) || !_requiredActions.TryGetValue(name, out var required)) return "unknown_action";
            return RunRequired(name, required, speaker, listener, argument);
        }

        /// <summary>Execute one action and report required handover/repair refusal.
        /// Registered legacy void actions report success after invocation.</summary>
        public static bool TryExecute(string name, Entity speaker, Entity listener, string argument)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(name)) return false;
            if (_requiredActions.TryGetValue(name, out var required))
                return InvokeRequired(name, required, speaker, listener, argument);
            if (!_actions.TryGetValue(name, out var action))
            {
                Debug.LogWarning($"[Conversation] Unknown action: '{name}'");
                return false;
            }
            action(speaker, listener, argument);
            return true;
        }

        /// <summary>Execute a dialogue choice in order, stopping at a required
        /// refusal. Earlier actions are not rolled back; authored costs/deliveries
        /// must precede rewards. Legacy ExecuteAll retains its void contract.</summary>
        public static bool TryExecuteAll(List<Data.ConversationParam> actions, Entity speaker, Entity listener)
        {
            if (actions == null) return true;
            for (int i = 0; i < actions.Count; i++)
                if (!TryExecute(actions[i].Key, speaker, listener, actions[i].Value)) return false;
            return true;
        }

        /// <summary>
        /// Returns true if an action with this name is registered. Used by
        /// content loaders (e.g. StoryletRegistry) to fail-fast on unknown
        /// action names at load time, since Execute() silently no-ops with
        /// a warning for unknown names.
        /// </summary>
        public static bool IsRegistered(string name)
        {
            EnsureInitialized();
            return !string.IsNullOrEmpty(name) && _actions.ContainsKey(name);
        }

        public static void Execute(string name, Entity speaker, Entity listener, string argument)
        {
            EnsureInitialized();

            if (_actions.TryGetValue(name, out var func))
            {
                func(speaker, listener, argument);
                return;
            }

            Debug.LogWarning($"[Conversation] Unknown action: '{name}'");
        }

        /// <summary>
        /// Execute all actions on a choice.
        /// </summary>
        public static void ExecuteAll(List<Data.ConversationParam> actions,
            Entity speaker, Entity listener)
        {
            if (actions == null) return;
            for (int i = 0; i < actions.Count; i++)
            {
                Execute(actions[i].Key, speaker, listener, actions[i].Value);
            }
        }

        private static void RegisterDefaults()
        {
            RegisterRequired("SillSoundDialogue", SillSoundDialogue.Select);
            RegisterRequired("AskSillWellDirections", SillWellDirections.Ask);
            RegisterRequired(HouseWitnessDirections.AskAction, HouseWitnessDirections.Ask);
            RegisterRequired(PosyMessageDirections.Action, PosyMessageDirections.Ask);
            RegisterRequired("HearVexTestimony", VexTestimony.Hear);
            RegisterRequired("TellTheronVexTestimony", VexTestimony.TellTheron);
            RegisterRequired("TellNylaVexTestimony", VexTestimony.TellNyla);
            RegisterRequired("ClarifyHouseSaltStore", HouseWitnessNotes.ClarifySaltStore);
            RegisterRequired("OfferHouseSaltTally", HouseWitnessNotes.OfferSaltTally);
            RegisterRequired("FoldHouseSaltTally", HouseWitnessNotes.FoldSaltTally);
            RegisterRequired("ReportHouseSaltTally", HouseWitnessNotes.ReportSaltTally);
            RegisterRequired(PosyPitchpodDirections.OpenAction, PosyPitchpodDirections.Open);
            RegisterRequired(PosyPitchpodDirections.RememberAction, PosyPitchpodDirections.Remember);
            RegisterRequired(TallyCarriageForm.Action, TallyCarriageForm.Open);
            RegisterRequired("AskSmithAboutGrove", (speaker, listener, topic) =>
                RegionalRequestPart.CanAskSmithAboutGrove(speaker, listener, topic) ? null : "grove_referral_unavailable");
            RegisterRequired(SpreadDiscoveryReports.ActionName, SpreadDiscoveryReports.TryRemember);
            RegisterRequired(SpreadDiscoveryReports.ShareNewsAction, SpreadDiscoveryReports.ShareTurnbankNews);
            RegisterRequired(RegionalGuidance.ActionName, (speaker, listener, id) => RegionalGuidance.TryRemember(SettlementRuntime.ActiveZone, speaker, listener, id));

            // Add a message to the game log
            Register("AddMessage", (speaker, listener, arg) =>
            {
                MessageLog.Add(arg);
            });

            // Set a tag on the listener (player): "TagName" or "TagName:Value"
            Register("SetTag", (speaker, listener, arg) =>
            {
                if (listener == null) return;
                int colon = arg.IndexOf(':');
                if (colon >= 0)
                    listener.SetTag(arg.Substring(0, colon), arg.Substring(colon + 1));
                else
                    listener.SetTag(arg, "");
            });

            // Set a property on the listener (player): "PropName:Value"
            Register("SetProperty", (speaker, listener, arg) =>
            {
                if (listener == null) return;
                int colon = arg.IndexOf(':');
                if (colon >= 0)
                    listener.Properties[arg.Substring(0, colon)] = arg.Substring(colon + 1);
                else
                    listener.Properties[arg] = "";
            });

            // Set a property on the speaker: "PropName:Value"
            Register("SetSpeakerProperty", (speaker, listener, arg) =>
            {
                if (speaker == null) return;
                int colon = arg.IndexOf(':');
                if (colon >= 0)
                    speaker.Properties[arg.Substring(0, colon)] = arg.Substring(colon + 1);
                else
                    speaker.Properties[arg] = "";
            });

            // Set an int property on the listener: "PropName:IntValue"
            Register("SetIntProperty", (speaker, listener, arg) =>
            {
                if (listener == null) return;
                int colon = arg.IndexOf(':');
                if (colon < 0) return;
                string key = arg.Substring(0, colon);
                if (int.TryParse(arg.Substring(colon + 1), out int val))
                    listener.SetIntProperty(key, val);
            });

            // Give an item to the listener (player) by blueprint name
            RegisterRequired("GiveItem", (speaker, listener, arg) =>
            {
                if (listener == null) return "missing_listener";
                if (Factory == null) return "missing_factory";
                var item = Factory.CreateEntity(arg);
                if (item == null)
                {
                    Debug.LogWarning($"[Conversation] GiveItem: blueprint '{arg}' not found.");
                    return "unknown_blueprint";
                }
                return DeliverItem(listener, item);
            });

            // EC3: the Choir does not sell; a walker gives themselves and the tendril gives what it holds.
            RegisterRequired("OfferToChoir", (speaker, listener, arg) => ChoirOffering.Offer(speaker, listener));

            // A handover removes one positive carried unit, not its whole stack.
            RegisterRequired("TakeItem", (speaker, listener, arg) =>
                TakeOne(listener, arg, matchTag: false));

            RegisterRequired("AskCinderholdWorkshopDirections", (speaker, visitor, _) =>
                CinderholdWorkshopNotice.CanAskAboutSmith(speaker, visitor) ? null : "directions_unavailable");

            RegisterRequired("ShowWorkshopQuench", (smith, visitor, _) =>
            {
                bool AtCounter() => ConversationManager.CurrentConversation?.ID == "Shop_Weaponsmith"
                    && ConversationManager.CurrentNode?.ID == "Start"
                    && ConversationManager.Speaker == smith && ConversationManager.Listener == visitor
                    && MerchantStockService.CanDiscussQuenching(smith, visitor);

                if (!AtCounter()) return "workshop_unavailable";
                // Asking to see the lot is a counter visit, just like opening Trade.
                MerchantStockService.Reconcile(smith, smith.SpatialZone, TurnManager.Active?.TickCount ?? 0);
                // A stock callback can change who is still here. Describe only the surviving physical lot.
                if (!AtCounter()) return "workshop_unavailable";
                var page = new NodeData { ID = "WorkshopQuench", Text = MerchantStockService.DescribeQuenchLot(smith) };
                bool knowsYard = CinderholdWorkshopNotice.CanReferToMossYard(smith.SpatialZone);
                page.Choices.Add(new ChoiceData { Text = "Where could I find a loose mat?", Target = knowsYard ? "FireMossSources" : "FireMossTrade" });
                page.Choices.Add(new ChoiceData { Text = "[Back]", Target = "Start" });
                ConversationManager.CurrentNode = page;
                return null;
            });

            // Open the trade screen after conversation ends
            Register("StartTrade", (speaker, listener, arg) =>
            {
                ConversationManager.PendingTradePartner = speaker;
            });

            // Initiate an attack on the NPC after conversation ends
            Register("StartAttack", (speaker, listener, arg) =>
            {
                ConversationManager.PendingAttackTarget = speaker;
            });

            // Change faction feeling: "FactionA:FactionB:Delta"
            // When one side is "Player", routes through PlayerReputation.
            Register("ChangeFactionFeeling", (speaker, listener, arg) =>
            {
                var parts = arg.Split(':');
                if (parts.Length < 3) return;
                if (!int.TryParse(parts[2], out int delta)) return;

                if (parts[1] == "Player")
                {
                    // "RotChoir:Player:5" → modify player rep with RotChoir
                    PlayerReputation.Modify(parts[0], delta);
                }
                else if (parts[0] == "Player")
                {
                    // "Player:RotChoir:5" → modify player rep with RotChoir
                    PlayerReputation.Modify(parts[1], delta);
                }
                else
                {
                    // NPC-to-NPC faction feeling
                    int current = FactionManager.GetFactionFeeling(parts[0], parts[1]);
                    FactionManager.SetFactionFeeling(parts[0], parts[1], current + delta);
                    if (delta > 0)
                        MessageLog.Add($"Relations between {FactionManager.GetDisplayName(parts[0])} and {FactionManager.GetDisplayName(parts[1])} improve.");
                    else if (delta < 0)
                        MessageLog.Add($"Relations between {FactionManager.GetDisplayName(parts[0])} and {FactionManager.GetDisplayName(parts[1])} worsen.");
                }
            });

            RegisterRequired(WellKeeperPurification.Action, WellKeeperPurification.TryTeach);

            RegisterRequired("ResolveSettlementSite", (speaker, listener, arg) =>
            {
                if (speaker == null || listener == null) return "missing_participant";
                if (string.IsNullOrWhiteSpace(arg)) return "missing_method";
                if (SettlementManager.Current == null) return "missing_settlement_manager";
                string[] parts = arg.Split(':');
                if (parts.Length != 2) return "invalid_method";
                string settlementId = ResolveSettlementId(speaker);
                if (string.IsNullOrEmpty(settlementId)) return "missing_settlement";
                if (!Enum.TryParse(parts[1], out RepairMethodId method)) return "unknown_method";
                if (!SettlementManager.Current.ApplyRepairMethod(settlementId, parts[0], method, listener))
                    return "repair_refused";
                SettlementManager.Current.RefreshActiveZonePresentation(SettlementRuntime.ActiveZone);
                SettlementRuntime.MarkZoneDirty();
                return null;
            });

            // C1 (Docs/PLACE-WORK-AND-PROGRESSION.md): buy a place's repair from the
            // Concord. arg "Place:SiteId:Drams". Tine books a workday;
            // other sites still use their existing immediate repair.
            RegisterRequired("ContractPlaceRepair", (speaker, listener, arg) =>
            {
                if (listener == null) return "missing_participant";
                var parts = arg?.Split(':');
                if (parts == null || parts.Length != 3 || !int.TryParse(parts[2], out int cost) || cost < 0) return "invalid_argument";
                string zoneId = CavesOfOoo.Concerns.PlaceSites.ZoneIdOf(parts[0]);
                if (zoneId == null) return "unknown_place";
                var manager = SettlementManager.Current;
                if (manager == null) return "missing_settlement_manager";
                var site = manager.GetSite(zoneId, parts[1]);
                if (site == null) return "unknown_site";
                if (site.Stage >= RepairStage.StableRepair) { MessageLog.Add("That is already properly repaired."); return "already_repaired"; }
                if (manager.PendingWeirContract(zoneId, parts[1]).HasValue)
                {
                    MessageLog.Add(manager.WeirContractStatus(zoneId, parts[1]));
                    return SettlementManager.ContractPending;
                }
                int drams = TradeSystem.GetDrams(listener);
                if (drams < cost) { MessageLog.Add($"The Concord's price is {cost} drams; you have {drams}."); return "insufficient_drams"; }
                if (SettlementManager.IsWeirContract(zoneId, parts[1]))
                {
                    var refusal = manager.BookWeirContract(zoneId, parts[1], listener, cost);
                    if (refusal != null) return refusal;
                }
                else
                {
                    var payment = new Inventory.InventoryTransaction();
                    try
                    {
                        if (cost > 0 && !Ledger.StageDebit(listener, cost, "concord-repair-contract", payment)) return "insufficient_drams";
                        if (!manager.ApplyRepairMethod(zoneId, parts[1], RepairMethodId.Contracted, listener, payment)) return "repair_refused";
                        payment.Commit();
                    }
                    finally { payment.Rollback(); }
                }
                PlayerReputation.Modify("SaccharineConcord", 5);
                manager.RefreshActiveZonePresentation(SettlementRuntime.ActiveZone);
                SettlementRuntime.MarkZoneDirty();
                return null;
            });

            // EC7 (Docs/ECONOMY-SYSTEM.md §12.4): the Concord's account. Argument: drams.
            RegisterRequired(ConcordAccount.BorrowAction, (speaker, listener, arg) =>
                int.TryParse(arg, out int principal) ? ConcordAccount.Borrow(speaker, listener, principal, WorldClock.CurrentTick) : "invalid_argument");
            RegisterRequired(ConcordAccount.RepayAction, (speaker, listener, arg) =>
                int.TryParse(arg, out int amount) ? ConcordAccount.Repay(speaker, listener, amount, WorldClock.CurrentTick) : "invalid_argument");

            // The Concord's carriage (Docs/MACHINE-INVENTED-USES.md): send a parcel to the other post, collect what has arrived. Arguments are zone ids and item ids.
            RegisterRequired(ConcordCarriage.OpenAction, ConcordCarriage.Open);
            RegisterRequired(ConcordCarriage.SendAction, ConcordCarriage.Send);
            RegisterRequired(ConcordCarriage.CollectAction, ConcordCarriage.Collect);

            // C2: place concerns in conversation (CavesOfOoo.Concerns.ConcernConversation).
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.OpenAction, CavesOfOoo.Concerns.ConcernConversation.Open);
            RegisterRequired(CavesOfOoo.Concerns.QuillholdCollation.FileAction, CavesOfOoo.Concerns.QuillholdCollation.File);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.CopyDeskOilAction, CavesOfOoo.Concerns.ConcernConversation.GiveCopyDeskOil);
            RegisterRequired(CavesOfOoo.Concerns.SaltCarrierAgreement.Action, CavesOfOoo.Concerns.SaltCarrierAgreement.Answer);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.AcceptAction, CavesOfOoo.Concerns.ConcernConversation.Accept);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.RefuseAction, CavesOfOoo.Concerns.ConcernConversation.Refuse);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.ReportAction, CavesOfOoo.Concerns.ConcernConversation.Report);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.OfferAction, CavesOfOoo.Concerns.ConcernConversation.TakeOffer);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.SupplyAction, CavesOfOoo.Concerns.ConcernConversation.HandSupply);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.LiquidSupplyAction, CavesOfOoo.Concerns.ConcernConversation.HandLiquidSupply);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.MaterialSupplyAction, CavesOfOoo.Concerns.ConcernConversation.HandMaterialSupply);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.IssueCargoAction, CavesOfOoo.Concerns.ConcernConversation.IssueCargo);
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.DeliverCargoAction, CavesOfOoo.Concerns.ConcernConversation.DeliverCargo);

            // C3c: "Place:SiteId:Lasting|Patch" — repair a data-driven structure by hand.
            RegisterRequired(CavesOfOoo.Concerns.ConcernConversation.RepairAction, (speaker, listener, arg) =>
            {
                var parts = arg?.Split(':');
                if (parts == null || (parts.Length != 3 && parts.Length != 4) || (parts[2] != "Lasting" && parts[2] != "Patch")) return "invalid_argument";
                string zoneId = CavesOfOoo.Concerns.PlaceSites.ZoneIdOf(parts[0]);
                if (zoneId == null) return "unknown_place";
                if (SettlementManager.Current == null) return "missing_settlement_manager";
                string reason = SettlementManager.Current.RepairPlaceSite(zoneId, parts[1], parts[2] == "Lasting", listener,
                    null, parts.Length == 4 ? parts[3] : null);
                if (reason != null && parts.Length == 4)
                {
                    MessageLog.Add("That hand-over could not be made. Check the available cloak and peg.");
                    string prefix = CavesOfOoo.Concerns.ConcernConversation.NodePrefix;
                    string node = ConversationManager.CurrentNode?.ID;
                    if (ConversationManager.Speaker == speaker && ConversationManager.Listener == listener
                        && node != null && node.StartsWith(prefix + "status|", StringComparison.Ordinal))
                        CavesOfOoo.Concerns.ConcernConversation.Open(speaker, listener, node.Substring(prefix.Length));
                }
                if (reason == null && ConversationManager.Speaker != null && ConversationManager.CurrentNode != null
                    && ConversationManager.CurrentNode.ID != null && ConversationManager.CurrentNode.ID.StartsWith(CavesOfOoo.Concerns.ConcernConversation.NodePrefix))
                    ConversationManager.CurrentNode = new Data.NodeData { ID = CavesOfOoo.Concerns.ConcernConversation.NodePrefix + "repaired", Text = "\"That'll do it.\"",
                        Choices = { new Data.ChoiceData { Text = "[Back]", Target = "Start" } } };
                if (reason == null) { SettlementManager.Current.RefreshActiveZonePresentation(SettlementRuntime.ActiveZone); SettlementRuntime.MarkZoneDirty(); }
                return reason;
            });

            // W1: "Drams" — pay that much or nothing (a concern's Settle offer).
            RegisterRequired("PayDrams", (speaker, listener, arg) =>
            {
                if (listener == null) return "missing_listener";
                if (!int.TryParse(arg, out int cost) || cost < 0) return "invalid_argument";
                int drams = TradeSystem.GetDrams(listener);
                if (drams < cost) { MessageLog.Add($"That's {cost} drams; you have {drams}."); return "insufficient_drams"; }
                if (cost > 0 && !Ledger.TryDebit(listener, cost, "concern-settlement", out _)) return "insufficient_drams";
                MessageLog.Add($"You pay {cost} drams.");
                return null;
            });

            // C4: "Place:Condition" — the place changes (PlaceConditionCatalog says how).
            RegisterRequired("SetPlaceCondition", (speaker, listener, arg) =>
            {
                int colon = arg?.IndexOf(':') ?? -1;
                if (colon <= 0 || colon == arg.Length - 1) return "invalid_argument";
                string zoneId = CavesOfOoo.Concerns.PlaceSites.ZoneIdOf(arg.Substring(0, colon));
                if (zoneId == null) return "unknown_place";
                if (SettlementManager.Current == null) return "missing_settlement_manager";
                SettlementManager.Current.SetCondition(zoneId, arg.Substring(colon + 1), true);
                return SettlementManager.Current.HasCondition(zoneId, arg.Substring(colon + 1)) ? null : "no_settlement";
            });

            // C4: "SkillClass" — a resident teaches a power free (no SP).
            RegisterRequired("TeachSkill", (speaker, listener, arg) =>
            {
                var skills = listener?.GetPart<CavesOfOoo.Skills.SkillsPart>();
                if (skills == null) return "missing_skills";
                if (string.IsNullOrEmpty(arg) || !CavesOfOoo.Skills.SkillRegistry.HasEntry(arg)) return "unknown_skill";
                if (skills.HasSkill(arg)) return "already_known";
                if (!skills.AddSkill(arg, "concern")) return "refused";
                MessageLog.AddAnnouncement((speaker?.GetDisplayName() ?? "Someone") + " shows you how it is done.");
                return null;
            });

            // C3a: "Blueprint:Count" — take exactly that many carried units, or nothing.
            RegisterRequired("TakeItemCount", (speaker, listener, arg) =>
            {
                if (listener == null) return "missing_listener";
                if (!CavesOfOoo.Concerns.ConcernItems.TryParseCount(arg, out string blueprint, out int count)) return "invalid_argument";
                return CavesOfOoo.Concerns.ConcernItems.TakeCarried(listener, blueprint, count) ? null : "short";
            });

            // Copy the first grimoire in the player's inventory, producing a GrimoireCopy
            RegisterRequired("CopyGrimoire", (speaker, listener, arg) =>
            {
                if (listener == null) return "missing_listener";
                if (Factory == null) return "missing_factory";
                var inv = listener.GetPart<InventoryPart>();
                if (inv == null) return "missing_inventory";
                Entity grimoire = null;
                for (int i = 0; i < inv.Objects.Count; i++)
                {
                    var candidate = inv.Objects[i];
                    if (inv.CanConsumeOne(candidate) && candidate.HasTag("Grimoire") && !candidate.HasTag("GrimoireCopy"))
                    { grimoire = candidate; break; }
                }
                if (grimoire == null)
                {
                    MessageLog.Add("You don't have a grimoire to copy.");
                    return "missing_original";
                }
                var grimoirePart = grimoire.GetPart<GrimoirePart>();
                if (grimoirePart == null) return "missing_original_payload";
                Entity copy = Factory.CreateEntity("GrimoireCopy");
                if (copy == null) return "missing_copy_blueprint";
                var copyPart = copy.GetPart<GrimoirePart>();
                if (copyPart == null) return "missing_copy_payload";
                copyPart.KnowledgeProperty = grimoirePart.KnowledgeProperty;
                copyPart.LearnMessage = grimoirePart.LearnMessage;
                copyPart.AlreadyKnownMessage = grimoirePart.AlreadyKnownMessage;
                copyPart.SkillClassName = grimoirePart.SkillClassName;
                var copyRender = copy.GetPart<RenderPart>();
                var origRender = grimoire.GetPart<RenderPart>();
                if (copyRender != null && origRender != null)
                    copyRender.DisplayName = "copy of " + origRender.DisplayName;
                string refusal = DeliverItem(listener, copy);
                if (refusal != null) return refusal;
                MessageLog.AddAnnouncement("The scribe finishes a faithful copy.");
                return null;
            });

            RegisterRequired("TakeItemWithTag", (speaker, listener, arg) =>
                TakeOne(listener, arg, matchTag: true));

            // M2.1: Pacify the speaker (the NPC) for N turns — e.g., a
            // Charisma-gated "Stand down" dialogue branch can non-violently
            // resolve a combat scenario. Argument is an integer duration in
            // turns; default 100 when empty/invalid. Idempotent: if a
            // NoFightGoal is already present on the speaker, this is a
            // no-op (no stacking, no duration extension) so chained calls
            // can't accidentally reset an ongoing pacification.
            //
            // Note: NoFightGoal suppresses AIBoredEvent on the pacified
            // entity, so AISelfPreservation won't push RetreatGoal while the
            // NPC is calmed. See NoFightGoal's xml-doc for the broader
            // gotcha.
            Register("PushNoFightGoal", (speaker, listener, arg) =>
            {
                if (speaker == null) return;
                var brain = speaker.GetPart<BrainPart>();
                if (brain == null) return;

                // Idempotent: if already pacified, emit visible feedback
                // so the player sees why the "Stand down, friend" choice
                // looks like it did nothing.
                if (brain.HasGoal<NoFightGoal>())
                {
                    MessageLog.Add($"{speaker.GetDisplayName()} is already at peace.");
                    return;
                }

                // `int.TryParse` writes 0 to the out param on failure, which
                // NoFightGoal treats as INFINITE — so a typo in the dialogue
                // JSON would silently pacify the NPC forever. Guard by only
                // taking the parsed value when parse succeeds AND the value
                // is positive. Rejects "0" for the same reason (authors
                // wanting infinite should use the auto-pacify path, not
                // this action).
                int duration = 100;
                if (!string.IsNullOrEmpty(arg)
                    && int.TryParse(arg, out int parsed)
                    && parsed > 0)
                {
                    duration = parsed;
                }

                brain.PushGoal(new NoFightGoal(duration, wander: false));
                MessageLog.Add($"{speaker.GetDisplayName()} stands down.");
            });

            // ── House Drama actions ───────────────────────────────────────────

            // arg: "DramaID:PointID:NewState" or "DramaID:PointID:NewState:PathID"
            Register("AdvancePressurePoint", (speaker, listener, arg) =>
            {
                var parts = arg.Split(':');
                if (parts.Length < 3) return;
                string pathId = parts.Length >= 4 ? parts[3] : null;
                HouseDramaRuntime.AdvancePressurePoint(parts[0], parts[1], parts[2], pathId);
            });

            // arg: "DramaID:NpcID:FactID"
            Register("RevealWitnessFact", (speaker, listener, arg) =>
            {
                var parts = arg.Split(':');
                if (parts.Length < 3) return;
                HouseDramaRuntime.RevealWitnessFact(parts[0], parts[1], parts[2]);
            });

            // arg: "DramaID:Amount"
            Register("AddCorruption", (speaker, listener, arg) =>
            {
                int colon = arg.IndexOf(':');
                if (colon < 0) return;
                if (!int.TryParse(arg.Substring(colon + 1), out int amount)) return;
                HouseDramaRuntime.AddCorruption(arg.Substring(0, colon), amount);
            });

            // arg: "DramaID"
            Register("StartDrama", (speaker, listener, arg) =>
            {
                if (string.IsNullOrEmpty(arg)) return;
                if (HouseDramaRuntime.IsDramaActive(arg)) return;
                if (!HouseDramaRuntime.IsDramaRegistered(arg))
                {
                    var data = Data.HouseDramaLoader.Get(arg);
                    if (data == null) return;
                    HouseDramaRuntime.RegisterDrama(data);
                }
                HouseDramaRuntime.ActivateDrama(arg);
            });

            // arg: "DramaID:EffectString" — e.g. "Thresker:close:InheritanceHinge:SilentBargain"
            Register("TriggerCrossover", (speaker, listener, arg) =>
            {
                int colon = arg.IndexOf(':');
                if (colon < 0) return;
                string dramaId = arg.Substring(0, colon);
                string effect   = arg.Substring(colon + 1);
                HouseDramaRuntime.ApplyCrossoverEffect(dramaId, effect);
            });

            // ── Narrative state actions ───────────────────────────────────────

            // arg: "key:value"
            Register("SetFact", (speaker, listener, arg) =>
            {
                var ns = NarrativeStatePart.Current;
                if (ns == null) return;
                int colon = arg.IndexOf(':');
                if (colon < 0) return;
                if (!int.TryParse(arg.Substring(colon + 1), out int value)) return;
                ns.SetFact(arg.Substring(0, colon), value);
            });

            // arg: "key:delta"
            Register("AddFact", (speaker, listener, arg) =>
            {
                var ns = NarrativeStatePart.Current;
                if (ns == null) return;
                int colon = arg.IndexOf(':');
                if (colon < 0) return;
                if (!int.TryParse(arg.Substring(colon + 1), out int delta)) return;
                ns.AddFact(arg.Substring(0, colon), delta);
            });

            // arg: "key"
            Register("ClearFact", (speaker, listener, arg) =>
            {
                var ns = NarrativeStatePart.Current;
                if (ns == null || string.IsNullOrEmpty(arg)) return;
                ns.ClearFact(arg);
            });

            // arg: "Target:topic:tier"  Target ∈ {Listener, Speaker}
            Register("Reveal", (speaker, listener, arg) =>
            {
                var parts = arg.Split(':', 3);
                if (parts.Length < 3) return;
                if (!int.TryParse(parts[2], out int tier)) return;
                Entity target = parts[0] == "Speaker" ? speaker : listener;
                var kp = target?.GetPart<KnowledgePart>();
                kp?.Reveal(parts[1], tier);
            });

            // ── QS.3 quest-lifecycle actions ─────────────────────────────
            // Per Docs/QUEST-SYSTEM.md. All four delegate to
            // StoryletPart.Current. If the storylet system isn't
            // bootstrapped (Current == null), each action is a no-op
            // — defensive, mirrors the predicate side's behavior.

            // StartQuest(questId) — adds quest to active dict at
            // stage 0, fires stage-0 OnEnter effects immediately,
            // records quest/Started diag. Idempotent: no-op if the
            // quest is already active OR already completed (player
            // can't re-take a finished quest).
            Register("StartQuest", (speaker, listener, arg) =>
            {
                if (string.IsNullOrEmpty(arg)) return;
                var sp = CavesOfOoo.Storylets.StoryletPart.Current;
                if (sp == null) return;
                if (sp.IsQuestActive(arg)) return;
                if (sp.IsQuestCompleted(arg)) return;

                // QS.3 cold-eye fix #4+#5: validate registry membership
                // BEFORE adding to _quests. Without this, a typo in arg
                // (or a save-game referencing a since-removed quest)
                // would silently brick the slot — the QuestState would
                // be added with no matching QuestData, IfQuestActive
                // would return true forever, and AdvanceQuestStage would
                // see Stages.Count=0 and auto-complete on first advance.
                // Better: refuse to start, log a warning, leave the
                // slot free for content fixes.
                var quest = CavesOfOoo.Storylets.StoryletRegistry.FindQuest(arg);
                if (quest == null)
                {
                    UnityEngine.Debug.LogWarning(
                        $"[Conversation] StartQuest: unknown quest id '{arg}' " +
                        $"(no matching QuestData in StoryletRegistry).");
                    return;
                }

                int currentTurn = TurnManager.Active?.TickCount ?? 0;
                var state = new CavesOfOoo.Storylets.QuestState
                {
                    QuestId = arg,
                    CurrentStageIndex = 0,
                    EnteredStageAtTurn = currentTurn,
                };
                sp.StartQuest(state);
                // ES.3: remember who the act was taken on from, and where, for the closure-ledger.
                sp.SetGiver(arg, speaker, SettlementRuntime.ActiveZone);

                if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("quest"))
                {
                    CavesOfOoo.Diagnostics.Diag.Record(
                        category: "quest", kind: "Started",
                        actor: listener, payload: new { questId = arg });
                }

                // Fire stage-0 OnEnter effects immediately so the
                // player sees the first scripted message ("deliver
                // this letter to Marceline" etc) without waiting for
                // a tick.
                if (quest.Stages != null && quest.Stages.Count > 0
                    && quest.Stages[0].OnEnter != null)
                {
                    ExecuteAll(quest.Stages[0].OnEnter, speaker, listener);
                }
            });

            // AdvanceQuestStage(questId) — bump the current stage
            // index by 1 and fire the new stage's OnEnter effects.
            // If past the terminal stage, auto-complete the quest
            // (StoryletPart.AdvanceQuestStage handles both branches +
            // diag records). No-op on quests that aren't active.
            //
            // QS.3 cold-eye fix #3: pass listener as `actor` so the
            // diag substrate records player-driven advances/completions
            // distinctly from tick-driven ones (which pass null).
            Register("AdvanceQuestStage", (speaker, listener, arg) =>
            {
                if (string.IsNullOrEmpty(arg)) return;
                var sp = CavesOfOoo.Storylets.StoryletPart.Current;
                if (sp == null) return;
                if (!sp.IsQuestActive(arg)) return;

                int currentTurn = TurnManager.Active?.TickCount ?? 0;
                int newIndex = sp.AdvanceQuestStage(arg, currentTurn, actor: listener);
                if (newIndex < 0) return;  // auto-completed

                // Fire OnEnter for the NEW stage.
                var quest = CavesOfOoo.Storylets.StoryletRegistry.FindQuest(arg);
                if (quest != null && newIndex < quest.Stages.Count
                    && quest.Stages[newIndex].OnEnter != null)
                {
                    ExecuteAll(quest.Stages[newIndex].OnEnter, speaker, listener);
                }
            });

            // CompleteQuest(questId) — explicit completion (instead
            // of letting AdvanceQuestStage auto-complete at the
            // terminal stage). Useful when content wants to short-
            // circuit a quest (e.g., player chooses an "abandon"
            // branch but the system tracks it as completed).
            //
            // QS.3 cold-eye fix #1: delegates to the centralized
            // StoryletPart.CompleteQuest helper so the quest/Completed
            // diag is fired from ONE place — same as the
            // AdvanceQuestStage auto-complete branch. Pre-fix the
            // action duplicated the helper's payload shape; a future
            // payload-shape change would have needed updates in both.
            Register("CompleteQuest", (speaker, listener, arg) =>
            {
                if (string.IsNullOrEmpty(arg)) return;
                var sp = CavesOfOoo.Storylets.StoryletPart.Current;
                if (sp == null) return;
                sp.CompleteQuest(arg, actor: listener);
            });

            // FailQuest(questId) — remove from active set without
            // recording in completed. v1: failed quests can be
            // retaken (the predicate side returns IfQuestNotStarted
            // = true again). If playtest reveals the player needs
            // "you already failed this" feedback, add a separate
            // _failedQuests HashSet in a follow-on. Documented as
            // 🟡 in Docs/QUEST-SYSTEM.md.
            Register("FailQuest", (speaker, listener, arg) =>
            {
                if (string.IsNullOrEmpty(arg)) return;
                var sp = CavesOfOoo.Storylets.StoryletPart.Current;
                if (sp == null) return;
                // Q4.1: delegate to StoryletPart.FailQuest — the single
                // source for the remove + quest/Failed diag + QuestFailed
                // event (mirrors how this action's CompleteQuest sibling
                // delegates to StoryletPart.CompleteQuest). The inactive-
                // quest guard now lives inside FailQuest.
                sp.FailQuest(arg, actor: listener);
            });

            // ES.2 (Docs/ENDING-SPINE.md): RefuseQuest(questId) — end an active
            // act by a spoken no, to the giver's face. Not a failure; the
            // closure-ledger records it as Refused and the act can be re-taken.
            Register("RefuseQuest", (speaker, listener, arg) =>
            {
                if (string.IsNullOrEmpty(arg)) return;
                CavesOfOoo.Storylets.StoryletPart.Current?.RefuseQuest(arg, actor: listener);
            });

            // Q3.3: FinishObjective(questId:objId[~objId2~...]) — finish one
            // or more objectives in the quest's current stage from dialogue.
            // The ~-delimited list mirrors Qud's FinishQuestStep("a~b~c").
            // Each call runs the objective's OnEnter + advances the stage
            // when all non-Optional objectives are done (StoryletPart owns
            // that logic). listener = the player (reward target / diag actor).
            Register("FinishObjective", (speaker, listener, arg) =>
            {
                if (string.IsNullOrEmpty(arg)) return;
                int colon = arg.IndexOf(':');
                if (colon < 0) return;
                string questId = arg.Substring(0, colon);
                string objList = arg.Substring(colon + 1);
                var sp = CavesOfOoo.Storylets.StoryletPart.Current;
                if (sp == null) return;
                var ids = objList.Split('~');
                for (int i = 0; i < ids.Length; i++)
                {
                    var id = ids[i];
                    if (!string.IsNullOrEmpty(id))
                        sp.FinishObjective(questId, id, actor: listener);
                }
            });

            // ── QS.5 reward actions ──────────────────────────────────────
            // Per Docs/QUEST-SYSTEM.md. Wraps existing infrastructure
            // (LevelingSystem + TradeSystem) so quest content can grant
            // XP and drams from a stage's OnEnter list — the canonical
            // place to put rewards on a terminal stage's `OnEnter`.
            //
            // These are the v1 reward action set. Existing actions
            // (GiveItem, ChangeFactionFeeling, AddFact, SetFact, Reveal)
            // already cover the rest of the standard quest-reward
            // surface. Future content authoring will surface the next
            // necessary reward type.

            // AwardXP(amount) — grant the listener (typically the
            // player) `amount` XP and trigger the level-up check.
            // Defensive: parse failures + non-positive amounts no-op
            // so a typo in JSON content can't grant absurd XP.
            Register("AwardXP", (speaker, listener, arg) =>
            {
                if (!int.TryParse(arg, out int amt) || amt <= 0) return;
                if (listener == null) return;

                var xp = listener.GetStat("Experience");
                if (xp == null) return;
                xp.BaseValue += amt;

                MessageLog.Add($"You gain {amt} XP.");

                // Trigger the level-up check. Zone passed as null —
                // tick-driven advances may not have a zone reference.
                // CheckLevelUp guards null zone for the FX path.
                LevelingSystem.CheckLevelUp(listener, /*zone*/null);
            });

            // GiveDrams(amount) — grant the listener `amount` drams
            // (CoO's currency, IntProperty "Drams"). Mirrors the
            // shape of AwardXP — same parse-then-validate-then-mutate
            // flow. Defensive against negative/zero (use TakeDrams
            // for cost actions if/when added; not in v1).
            Register("GiveDrams", (speaker, listener, arg) =>
            {
                if (!int.TryParse(arg, out int amt) || amt <= 0) return;
                if (listener == null) return;

                // EC2: a named faucet. A reward the purse cannot hold is refused whole; it never wraps.
                if (!Ledger.TryCredit(listener, amt, "conversation-reward", out _))
                { MessageLog.Add("You cannot carry that much currency."); return; }

                MessageLog.Add($"You receive {amt} drams.");
            });

            // ── WRS.M2 weapon-rental actions ─────────────────────────
            // Per Docs/WEAPON-RENTAL-SYSTEM.md. Mirror the GiveDrams
            // shape for the Ink wallet, plus dialogue verbs that drive
            // RentalSystem.TryRent / TryReturn from a conversation
            // choice. Deliberately kept thin: the Quartermaster
            // dialogue offers one choice per stocked blueprint
            // (RentItem:RentalDagger etc.) instead of a list-picker UI,
            // matching how Qud quest-reward menus are structured.

            // GiveInk(amount) — grant the listener `amount` Ink.
            // Same defensive shape as GiveDrams: parse, validate
            // positive, mutate.
            Register("GiveInk", (speaker, listener, arg) =>
            {
                if (!int.TryParse(arg, out int amt) || amt <= 0) return;
                if (listener == null) return;

                RentalSystem.AddInk(listener, amt);
                MessageLog.Add($"You receive {amt} ink.");
            });

            // RestAtInn(costDrams[:site]) — BIOME-OVERHAUL A4/B2. Paid
            // rest: charge the listener, run the shared RestSystem rest
            // (full heal + 60-turn clock advance, hostile-gated), and
            // add WellRested on top. Self-contained refusal paths (no
            // charge on any failure), same defensive shape as RentItem.
            // B2 generalized the arg: "10" (the inn) or "8:hermit's
            // fire" — hermits reuse the whole flow at their own rate
            // with their own site label in the rest message.
            // W2.5 — the host names you guest. The spoken half lives in
            // the conversation node (the oath codex is the source text);
            // this is the mechanical half. Re-claiming refreshes the
            // three days (UnderTheClothEffect.OnStack).
            // H1: the host is recorded, and an oathbreaker is never named guest.
            Register("ClaimGuestRight", (speaker, listener, arg) =>
            {
                if (listener == null) return;
                if (listener.HasTag("Player") && TentRightOath.IsOathbreaker())
                {
                    MessageLog.Add((speaker?.GetDisplayName() ?? "The host") + " does not lift the cloth for you, or pour you water.");
                    return;
                }
                listener.ApplyEffect(new UnderTheClothEffect(speaker), speaker, null);
            });

            // H1: swear the Tent-Right oath and become a host.
            RegisterRequired("SwearTentRightOath", (speaker, listener, arg) =>
                TentRightOath.Swear(listener, speaker));

            // W2.7 — arg: mineral blueprint name. The FIRST production
            // caller of MineralTradeService.TryTrade (shipped in E.3.5
            // with zero consumers). The service handles all rejection
            // paths + diag; this action only adds the spoken outcome.
            RegisterRequired("OfferFoundingStone", (speaker, listener, arg) =>
                FoundingTrustService.TryOffer(listener, speaker) ? null : "founding_offer_refused");

            RegisterRequired("SellMineral", (speaker, listener, arg) =>
            {
                bool traded = MineralTradeService.TryTrade(listener, speaker, arg);
                MessageLog.Add(traded
                    ? "Weighed, entered, and thanks given."
                    : "Nothing to weigh.");
                return traded ? null : "mineral_trade_refused";
            });

            Register("RestAtInn", (speaker, listener, arg) => RestAtInn(listener, arg, false));
            Register("RestAtInnUntilNextBand", (speaker, listener, arg) => RestAtInn(listener, arg, true));

            // CureEffect(effectName) — BIOME-OVERHAUL B2. Remove the
            // named status effect from the listener; matches the effect
            // type name with or without the "Effect" suffix, or its
            // DisplayName, case-insensitive. The hermit healer's verb —
            // polite message on both branches.
            Register("CureEffect", (speaker, listener, arg) =>
            {
                if (listener == null || string.IsNullOrWhiteSpace(arg)) return;
                string want = arg.Trim();
                var effects = listener.GetPart<StatusEffectsPart>();
                bool removed = effects != null && effects.RemoveEffect(eff =>
                    eff.GetType().Name.Equals(want, System.StringComparison.OrdinalIgnoreCase)
                    || eff.GetType().Name.Equals(want + "Effect", System.StringComparison.OrdinalIgnoreCase)
                    || (eff.DisplayName != null && eff.DisplayName.Equals(want, System.StringComparison.OrdinalIgnoreCase)));
                MessageLog.Add(removed
                    ? "The sickness is drawn out of you."
                    : "There is nothing in you that needs curing.");
            });

            // RentItem(blueprintName) — find the first item in the
            // speaker's inventory whose blueprint matches `arg` and
            // route through RentalSystem.TryRent. Silently no-ops if
            // the speaker has no matching stock; TryRent itself emits
            // the player-visible failure messages (insufficient ink,
            // not rentable, etc.).
            Register("RentItem", (speaker, listener, arg) =>
            {
                if (string.IsNullOrEmpty(arg)) return;
                if (speaker == null || listener == null) return;

                if (speaker.GetPart<InventoryPart>() == null) return;
                var stock = RentalSystem.FindRackLoan(speaker, arg);
                if (stock == null)
                {
                    MessageLog.Add($"{speaker.GetDisplayName()} has none of those left.");
                    return;
                }

                RentalSystem.TryRent(listener, speaker, stock);
            });

            // ReturnRentals — collect every rental owed to the speaker
            // (matched by RentalPart.LessorBlueprintName ==
            // speaker.BlueprintName) and route each through
            // RentalSystem.TryReturn. Walks BOTH carried and equipped
            // items: the typical user case is "rented, equipped,
            // fought, came back" so an equipped rental is the rule
            // not the exception (cold-eye-2 Finding 1). TryReturn
            // handles unequip-first internally, so the action just
            // needs to enumerate.
            //
            // Snapshot the candidate list first because TryReturn
            // mutates inv.Objects / inv.EquippedItems mid-loop.
            Register("ReturnRentals", (speaker, listener, arg) =>
            {
                if (speaker == null || listener == null) return;

                if (listener.GetPart<InventoryPart>() == null) return;
                var candidates = RentalSystem.FindLoansToReturn(listener, speaker);

                int returnedCount = 0;
                for (int i = 0; i < candidates.Count; i++)
                {
                    var item = candidates[i];
                    var rental = item.GetPart<RentalPart>();
                    if (rental == null) continue;
                    if (rental.LessorBlueprintName != speaker.BlueprintName) continue;

                    if (RentalSystem.TryReturn(listener, speaker, item))
                        returnedCount++;
                }

                if (returnedCount == 0)
                    MessageLog.Add("You have no rentals to return here.");
            });
        }

        private static string TakeOne(Entity listener, string argument, bool matchTag)
        {
            if (listener == null) return "missing_listener";
            if (string.IsNullOrEmpty(argument)) return "missing_item_selector";
            var inventory = listener.GetPart<InventoryPart>();
            if (inventory == null) return "missing_inventory";
            for (int i = 0; i < inventory.Objects.Count; i++)
            {
                var item = inventory.Objects[i];
                if (!(matchTag ? item.HasTag(argument) : item.BlueprintName == argument)
                    || !inventory.CanConsumeOne(item)) continue;
                string name = InventoryPart.GetUnitDisplayName(item);
                if (!inventory.TryConsumeOne(item)) continue;
                MessageLog.Add($"You hand over {name}.");
                return null;
            }
            MessageLog.Add("You no longer have the required item to hand over.");
            return "missing_positive_unit";
        }

        // Shared GiveItem/copy delivery: both inventory and ground placement can refuse.
        internal static string DeliverItem(Entity listener, Entity item)
        {
            var inventory = listener.GetPart<InventoryPart>();
            if (inventory == null) return "missing_inventory";
            string name = InventoryPart.GetUnitDisplayName(item);
            if (inventory.AddObject(item))
            {
                MessageLog.Add($"You receive {name}.");
                return null;
            }
            var zone = SettlementRuntime.ActiveZone;
            var pos = zone != null ? zone.GetEntityPosition(listener) : (-1, -1);
            if (pos.Item1 >= 0 && zone.AddEntity(item, pos.Item1, pos.Item2))
            {
                MessageLog.Add($"Your pack is full — {name} falls at your feet.");
                return null;
            }
            MessageLog.Add($"There is no room to receive {name} here.");
            return pos.Item1 < 0 ? "missing_delivery_cell" : "ground_placement_refused";
        }

        private static string ResolveSettlementId(Entity speaker)
        {
            if (speaker == null)
                return null;

            string settlementId;
            return speaker.Properties.TryGetValue("SettlementId", out settlementId)
                ? settlementId
                : null;
        }

        public static void Reset()
        {
            _actions.Clear();
            _requiredActions.Clear();
            _initialized = false;
        }
        private static void RestAtInn(Entity listener, string arg, bool untilNextBand)
        {
            if (listener == null) return;
            string site = "inn";
            string costPart = arg ?? "";
            int colon = costPart.IndexOf(':');
            if (colon >= 0)
            {
                string label = costPart.Substring(colon + 1).Trim();
                if (label.Length > 0) site = label;
                costPart = costPart.Substring(0, colon);
            }
            if (!int.TryParse(costPart, out int cost) || cost < 0) cost = 10;

            int drams = listener.GetIntProperty(TradeSystem.CURRENCY_PROP, 0);
            if (drams < cost)
            {
                MessageLog.Add($"The rest costs {cost} drams — you can't cover it.");
                return;
            }

            bool rested = untilNextBand
                ? RestSystem.TryRestUntilNextBand(listener, SettlementRuntime.ActiveZone, site, out _)
                : RestSystem.TryRest(listener, SettlementRuntime.ActiveZone, site, out _);
            if (!rested) return; // Rest already messaged + diagnosed; no charge.

            if (cost > 0) Ledger.TryDebit(listener, cost, "inn:" + site, out _);
            listener.ForceApplyEffect(new WellRestedEffect());
            MessageLog.Add($"You pay {cost} drams.");
        }
    }
}
