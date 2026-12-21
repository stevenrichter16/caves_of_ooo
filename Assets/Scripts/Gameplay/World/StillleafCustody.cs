using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// The Stillleaf Archive, SA.4 (Docs/MIDGAME-STILLLEAF-ARCHIVE.md): custody
    /// of the register and its aftermath. Three incompatible testimonies, one
    /// enacted choice, each physical, persistent and one-time:
    /// <list type="bullet">
    /// <item><b>deliver</b> (the Searcher): the register is sealed into Quillhold's
    /// archive beside her; Recension standing rises; terms given to Curation, if
    /// any, cost standing there, even after a witnessed visit.</item>
    /// <item><b>file</b> (the Indexer): the register goes into the salt file beside
    /// its keeper, unread, and the file locks; Curation standing rises.</item>
    /// <item><b>reseal</b> (a world action at the vault door): with the keeper's key
    /// carried and the register inside, the door is locked again. Neither faction
    /// is paid; both can be told truthfully (<b>report</b>). Refusal is closure.</item>
    /// </list>
    /// </summary>
    public static class StillleafCustody
    {
        /// <summary>Player int property: 0 undecided, then one of the outcomes below.</summary>
        public const string Outcome = "StillleafOutcome";
        public const int OutcomeDelivered = 1, OutcomeFiled = 2, OutcomeResealed = 3;
        /// <summary>SA.5: the record was destroyed; reported to either resident, the chain closes.</summary>
        public const int OutcomeLost = 4;
        public const string ToldSearcher = "StillleafToldSearcher", ToldIndexer = "StillleafToldIndexer";
        // The Indexer may have seen the original without ever taking it.
        public const string CoverSeen = "StillleafCoverSeen";
        public const string ResealCommand = "StillleafReseal";
        public const string RecensionFaction = "Palimpsest", CurationFaction = "PaleCuration";
        public const int RecensionForTheRecord = 10, CurationForTheRecord = 10, CurationBrokenAgreement = -10, CurationBrokenBargain = -4;
        public const int ResealCost = 1000;

        public static bool Owns(string command) => command == "show" || command == "deliver" || command == "file" || command == "report";
        public static bool IsWorldCommand(string command) => command == ResealCommand;

        public static Entity CarriedRegister(Entity player)
        {
            var inventory = player?.GetPart<InventoryPart>();
            if (inventory != null) foreach (var e in inventory.Objects)
                if (e.ID == StillleafArchive.RegisterId && e.GetPart<PhysicsPart>()?.InInventory == player) return e;
            return null;
        }
        public static bool HasKey(Entity player)
            => KeyPart.FindAccessible(player, SealedLibraryBuilder.KeyID, player?.SpatialZone) != null;

        private static Entity FindRegister(Zone zone)
        {
            foreach (var e in zone.GetReadOnlyEntities()) if (e.ID == StillleafArchive.RegisterId) return e;
            return null;
        }

        // ── Conversation verbs ────────────────────────────────────────────

        // A file can double as ordinary storage between releasing the key and
        // filing. The keeper's own key is the only other item that belongs in it.
        private static bool ReadyToSeal(ContainerPart drawer)
        {
            if (drawer.Contents.Count == 0) return true;
            var key = drawer.Contents[0];
            return drawer.Contents.Count == 1 && key?.ID == StillleafSaltVault.KeyId
                && key.BlueprintName == StillleafArchive.KeyBlueprint
                && key.GetPart<KeyPart>()?.KeyId == SealedLibraryBuilder.KeyID
                && key.GetPart<PhysicsPart>()?.InInventory == drawer.ParentEntity;
        }

        private static bool Claimant(Entity speaker, Entity player, out bool searcher, out Zone zone)
        {
            searcher = StillleafArchiveContent.ValidConversation(speaker, player, StillleafArchiveContent.QuillholdZoneId, StillleafArchiveContent.SearcherId, StillleafArchiveContent.SearcherBlueprint, out zone);
            bool indexer = !searcher && StillleafArchiveContent.ValidConversation(speaker, player, StillleafSaltVault.ZoneId, StillleafSaltVault.IndexerId, StillleafSaltVault.IndexerBlueprint, out zone);
            return searcher || indexer;
        }

        // A remembered encounter is evidence of the decision, never of who holds
        // the original today. The two reports are private and independent.
        internal static string Recollection(Entity speaker, Entity player, string conversation, string node, string fallback)
        {
            if (node != "Start" && node != "Reported" && node != "Noted") return fallback;
            if (!Claimant(speaker, player, out bool searcher, out _)
                || conversation != (searcher ? StillleafArchiveContent.ConversationId : StillleafSaltVault.ConversationId))
                return fallback;

            int decision = player.GetIntProperty(Outcome);
            if (searcher && decision == OutcomeDelivered)
                return node == "Start" ? "Hollin turns her little notebook round. 'There's your name. See? Just under Stillleaf.'" : fallback;
            if (!searcher && decision == OutcomeFiled)
                return node == "Start" ? "She finds the entry without turning a page. 'You filed it unread. Most people ask for one last look.'" : fallback;

            if (player.GetIntProperty(searcher ? ToldSearcher : ToldIndexer) != 1) return fallback;
            bool first = node == (searcher ? "Reported" : "Noted");
            if (!first && node != "Start") return fallback;
            switch (decision)
            {
                case OutcomeDelivered:
                    return QuillholdEntry(player, first);
                case OutcomeFiled:
                    if (!first)
                        return "Hollin moves a pin to make room for your elbow. 'I put the salt file on my map after you told me.'";
                    if (player.GetIntProperty(StillleafRegisterPart.Destroyed) == 1)
                        return "'So it survived Stillleaf and the salt file, only to be lost now.' Hollin reaches for a clean slip.";
                    if (player.GetIntProperty(StillleafFilePart.Broken) == 1 || CarriedRegister(player) != null)
                        return "Hollin stops drawing. 'Wait. Start again from the part where you put it in the salt file.'";
                    return "Hollin pulls the pin out of Stillleaf. 'The salt file, then. Twenty years wondering if that book was real.'";
                case OutcomeResealed:
                    if (searcher)
                        return first
                            ? "'You turned the key on it?' She reaches for the ink. 'Here, draw me the room.'"
                            : "Hollin runs a finger down a list of shelf numbers. 'I remember the day you told me about the key.'";
                    return first
                        ? "Her pen stops. 'Inside when you turned the key? Good. I can give the keeper an answer.'"
                        : "She taps a line in her ledger. 'Stillleaf. You turned the key yourself.'";
                case OutcomeLost:
                    if (searcher)
                        return first ? "'Gone?' Hollin folds her map along an old crease. 'Give me a minute.'"
                                     : "'I kept the map.' Hollin unfolds it. 'Even after you told me about the book.'";
                    return first ? "'Destroyed.' For once she forgets to blot the page."
                                 : "Halm opens the ledger at an ink stain. 'The day you told me we'd lost Stillleaf.'";
                default:
                    return fallback;
            }
        }

        private static string QuillholdEntry(Entity player, bool first)
        {
            int terms = player.GetIntProperty(StillleafSaltVault.Terms);
            if (first)
                return "She writes 'Quillhold' in a narrow hand. " + (terms switch
                {
                    StillleafSaltVault.TermsAgreed => "'And here I am with your promise and an empty place beside the keeper.'",
                    StillleafSaltVault.TermsBargained => player.GetIntProperty(CoverSeen) == 1
                        ? "'I'd know that binding anywhere now.'"
                        : "'You were going to show me first.' She puts the pen down.",
                    StillleafSaltVault.TermsRefused => "'You did warn me. I was hoping you'd reconsider.'",
                    _ => "'I have no claim on it. You owed me no book.'"
                });
            return "She taps the word 'Quillhold'. " + (terms switch
            {
                StillleafSaltVault.TermsAgreed => "'You promised me the book. I kept a place for it.'",
                StillleafSaltVault.TermsBargained => player.GetIntProperty(CoverSeen) == 1
                    ? "'I saw the cover. That's my signature there.'"
                    : "'You promised me a look.' The space for her signature is bare.",
                StillleafSaltVault.TermsRefused => "'You said no when I asked. I wrote that down too.'",
                _ => "'You never promised me the book. I would have written it down.'"
            });
        }

        public static bool CanConversation(Entity speaker, Entity player, string command)
        {
            if (!Claimant(speaker, player, out bool searcher, out var zone)) return false;
            bool indexer = !searcher;
            int outcome = player.GetIntProperty(Outcome);
            switch (command)
            {
                case "show":
                    return indexer && outcome == 0 && player.GetIntProperty(CoverSeen) == 0
                        && player.GetIntProperty(StillleafSaltVault.Terms) == StillleafSaltVault.TermsBargained
                        && CarriedRegister(player) != null;
                case "deliver": return searcher && outcome == 0 && CarriedRegister(player) != null;
                case "file":
                case "clearDrawer":
                    if (!indexer || outcome != 0 || CarriedRegister(player) == null) return false;
                    var cabinet = StillleafSaltVault.FindCabinet(zone);
                    if (cabinet?.BlueprintName != StillleafSaltVault.CabinetBlueprint
                        || cabinet.GetPart<ContainerPart>() is not { Contents: not null } drawer) return false;
                    return command == "file" ? ReadyToSeal(drawer) : !drawer.IsLocked && !ReadyToSeal(drawer);
                case "report":
                    if (outcome == 0 && player.GetIntProperty(StillleafRegisterPart.Destroyed) == 1) outcome = OutcomeLost;
                    if (outcome == 0) return false;
                    return searcher ? outcome != OutcomeDelivered && player.GetIntProperty(ToldSearcher) == 0
                                    : outcome != OutcomeFiled && player.GetIntProperty(ToldIndexer) == 0;
                default: return false;
            }
        }

        public static bool TryConversation(Entity speaker, Entity player, string command)
        {
            if (!Owns(command) || !CanConversation(speaker, player, command)) return Reject(speaker, player, command, "unavailable");
            var zone = SettlementRuntime.ActiveZone;
            var inventory = player.GetPart<InventoryPart>();
            int terms = player.GetIntProperty(StillleafSaltVault.Terms);
            if (command == "show")
            {
                player.SetIntProperty(CoverSeen, 1);
                MessageLog.Add("Halm signs the margin. 'Seen here, unread. The book leaves with you.'");
            }
            else if (command == "deliver")
            {
                var register = CarriedRegister(player);
                var seat = zone.GetEntityCell(speaker); if (seat == null) return Reject(speaker, player, command, "no_place");
                if (!inventory.RemoveObject(register)) return Reject(speaker, player, command, "transfer_failed");
                if (!zone.AddEntity(register, seat.X, seat.Y)) { inventory.AddObject(register); return Reject(speaker, player, command, "placement_failed"); }
                register.GetPart<PhysicsPart>().Takeable = false;
                register.GetPart<RenderPart>().DisplayName = "the Stillleaf register (sealed)";
                var examine = register.GetPart<ExaminablePart>();
                if (examine != null) examine.Text = "The Stillleaf register, sealed into Quillhold's archive the hour it arrived, by the Mainline's hand. Hollin read the shelf-marks once before the seal went on. What the entries said, nobody here will say.";
                ZoneRenderHooks.MarkCellDirty(seat.X, seat.Y, "StillleafDelivered");
                Conclude(player, OutcomeDelivered);
                PlayerReputation.Modify(RecensionFaction, RecensionForTheRecord);
                if (terms == StillleafSaltVault.TermsAgreed)
                { PlayerReputation.Modify(CurationFaction, CurationBrokenAgreement); MessageLog.Add("You agreed to bring the register to the Salt-Vault to be filed. Curation's file will say otherwise."); }
                else if (terms == StillleafSaltVault.TermsBargained)
                {
                    PlayerReputation.Modify(CurationFaction, CurationBrokenBargain);
                    MessageLog.Add(player.GetIntProperty(CoverSeen) == 1
                        ? "Curation's file reads 'cover seen, custody not promised.' They still resent losing the register to Quillhold."
                        : "Curation's file reads 'visit promised, no visit recorded.' The book is out of your hands.");
                }
                MessageLog.Add("Hollin: 'Sealed within the hour; the Mainline will see to that, and I will let them. But it is real, and it is here, and no one will have to search for it again.'");
            }
            else if (command == "file")
            {
                var register = CarriedRegister(player);
                var cabinet = StillleafSaltVault.FindCabinet(zone); var container = cabinet.GetPart<ContainerPart>();
                if (!inventory.RemoveObject(register)) return Reject(speaker, player, command, "transfer_failed");
                int capacity = container.MaxItems;
                if (capacity >= 0) container.MaxItems = Math.Max(capacity, container.Contents.Count + 1);
                if (!container.AddItem(register))
                {
                    container.MaxItems = capacity;
                    inventory.AddObject(register);
                    return Reject(speaker, player, command, "file_refused");
                }
                container.Locked = true;
                // The traveler watched it go in. The drawer bears the inscription,
                // leaving the original slate readable if the file is later broken.
                container.ForgetEmptyVisit(player);
                var drawer = cabinet.GetPart<ExaminablePart>();
                if (drawer != null) drawer.Text = "A salt-sealed drawer beside the Indexer's desk. Its lead-line reads \"Keeping is not the same as showing.\" The register that answers to it is filed inside, unread, beside its keeper.";
                var c = zone.GetEntityCell(cabinet); if (c != null) ZoneRenderHooks.MarkCellDirty(c.X, c.Y, "StillleafFiled");
                Conclude(player, OutcomeFiled);
                PlayerReputation.Modify(CurationFaction, CurationForTheRecord);
                MessageLog.Add("Halm: 'Entered: one register, filed beside its keeper, unread. Status: continuing.'");
            }
            else
            {
                bool searcher = speaker.ID == StillleafArchiveContent.SearcherId;
                if (player.GetIntProperty(Outcome) == 0 && player.GetIntProperty(StillleafRegisterPart.Destroyed) == 1)
                {
                    // A lost record closes the chain: no outcome to enact, nothing paid, nothing failed.
                    player.SetIntProperty(Outcome, OutcomeLost);
                    StoryletPart.Current?.RefuseQuest(StillleafArchiveContent.QuestId, player);
                }
                player.SetIntProperty(searcher ? ToldSearcher : ToldIndexer, 1);
                MessageLog.Add(ReportLine(searcher, player, terms));
            }
            Diag.Record("quest", "StillleafArchiveApplied", actor: player, target: speaker, payload: new { command, questId = StillleafArchiveContent.QuestId, outcome = player.GetIntProperty(Outcome) });
            return true;
        }

        private static string ReportLine(bool searcher, Entity player, int terms)
        {
            int outcome = player.GetIntProperty(Outcome);
            bool brokeTheFile = player.GetIntProperty(StillleafFilePart.Broken) == 1;
            if (searcher && outcome == OutcomeFiled)
            {
                if (player.GetIntProperty(StillleafRegisterPart.Destroyed) == 1)
                    return "Hollin: 'Filed, then destroyed.' She takes a fresh slip. 'Would you sit with me and name what you remember?'";
                if (brokeTheFile)
                    return "Hollin: 'You filed it unread and then broke the file?' She sets down her pen. 'I asked you to find it. I never asked you to steal it back.'";
                if (CarriedRegister(player) != null)
                    return "Hollin: 'That was in the salt file. How did you come by it again?' She leaves the line for its whereabouts blank.";
            }
            // Report what the traveler did. The key still fits after a reseal.
            // Reopening cannot confer a second claim on either house.
            if (outcome == OutcomeResealed)
            {
                string breakage = brokeTheFile ? " Salt file broken by the bearer." : "";
                if (player.GetIntProperty(StillleafRegisterPart.Destroyed) == 1)
                    return searcher
                        ? "Hollin: 'You sealed it, and afterward it was destroyed.' She rubs out one penciled shelf. 'I was going to put the year there.'"
                        : $"Halm: 'Entered in order. Vault resealed. Register since destroyed.{breakage}'";
                if (CarriedRegister(player) != null)
                    return searcher
                        ? "Hollin: 'You sealed it and then you brought it out? Leave me the shelf numbers. You chose to keep it out of our hands. I can still honor that.'"
                        : $"Halm: 'Vault resealed, then opened again. Register in hand, unfiled.{breakage} I shall need another line.'";
            }
            if (outcome == OutcomeLost)
                return searcher
                    ? "Hollin: 'Destroyed.' She closes the survey map. 'Then the shelf-marks are all that is left of it, and they were all I had before. That is not your debt. It is only a loss, and the Searchers have kept those before.'"
                    : "Halm: 'Entered: register, destroyed; keeper's file remains open. Status: continuing. The Curation does not grieve on the record. Off it, I would have liked to hold that one.'";
            if (!searcher && brokeTheFile)
            {
                string termsEntry = terms switch
                {
                    StillleafSaltVault.TermsAgreed => "You agreed to file it here.",
                    StillleafSaltVault.TermsBargained => player.GetIntProperty(CoverSeen) == 1
                        ? "I saw the cover. Custody not promised."
                        : "Visit promised, no sighting entered. Custody not promised.",
                    StillleafSaltVault.TermsRefused => "You declined my request.",
                    _ => "No terms entered."
                };
                string location = outcome == OutcomeResealed ? "inside at resealing" : "at Quillhold";
                return $"Halm: 'Register {location}. {termsEntry} Salt file broken by the bearer. All three entries stand.'";
            }
            if (searcher)
                return outcome == OutcomeFiled
                    ? "Hollin: 'Filed beside its keeper, unread. Then the shelf-marks were true and the library is real, and that is more than the Searchers had yesterday. I said I would pay for the record. I will not pay for its absence, and I will not pretend you owed it to me.'"
                    : "Hollin: 'Sealed again, by you. Then I can ink in the shelf numbers. Keeping is not the same as losing. Go well.'";
            if (outcome == OutcomeResealed)
                return "Halm: 'You turned the keeper's key with the register inside. I can enter that as correct, by other means.'";
            if (terms == StillleafSaltVault.TermsAgreed)
                return "Halm: 'Entered: register delivered to Quillhold, against terms agreed. The file will say so for as long as there are files.'";
            if (terms == StillleafSaltVault.TermsBargained)
                return player.GetIntProperty(CoverSeen) == 1
                    ? "Halm: 'Delivered to Quillhold, custody not promised. I saw the cover myself.' She runs her nail along the entry. 'I left room here for the shelf number.'"
                    : "Halm: 'Delivered to Quillhold, custody not promised. Visit promised, no sighting entered.' She rules a line through the space for her signature.";
            return "Halm: 'Entered: register at Quillhold. Nothing was promised; nothing is owed. The keeper's file stays open.'";
        }

        private static void Conclude(Entity player, int outcome)
        {
            player.SetIntProperty(Outcome, outcome);
            var current = StoryletPart.Current;
            if (current != null && current.IsQuestActive(StillleafArchiveContent.QuestId))
            {
                current.FinishObjective(StillleafArchiveContent.QuestId, "choose", player);
                current.CompleteQuest(StillleafArchiveContent.QuestId, player);
            }
        }

        // ── The reseal, a world action at the vault door ──────────────────

        public static bool TryWorldAction(Entity target, Entity actor, Zone zone, string command, out int energyCost)
        {
            energyCost = 0;
            if (!IsWorldCommand(command)) return false;
            string reason = ResealRefusal(target, actor, zone);
            if (reason != null)
            {
                string tell = reason == "no_key" ? "The seal needs the keeper's key." : reason == "carrying_register" ? "You are carrying the register; the vault would be sealed empty."
                    : reason == "register_not_inside" || reason == "no_register_in_vault" ? "The register is not inside the vault." : reason == "doorway_occupied" ? "Someone stands in the doorway."
                    : reason == "not_beside_the_door" || reason == "inside_the_archive" ? "Stand outside, beside the door." : reason == "custody_decided" ? "The register's custody was already decided." : null;
                if (tell != null) MessageLog.Add(tell);
                Diag.Record("quest", "StillleafArchiveRejected", actor: actor, target: target, payload: new { command, reason });
                return false;
            }
            target.GetPart<LockPart>().IsLocked = true;
            var physics = target.GetPart<PhysicsPart>(); if (physics != null) physics.Solid = true;
            var cell = zone.GetEntityCell(target); ZoneRenderHooks.MarkCellDirty(cell.X, cell.Y, "StillleafResealed");
            Conclude(actor, OutcomeResealed);
            MessageLog.Add("You turn the keeper's key back the way it came. The seal takes. The register stays where it was kept, and the door remembers how to be a wall.");
            Diag.Record("quest", "StillleafArchiveApplied", actor: actor, target: target, payload: new { command, questId = StillleafArchiveContent.QuestId, outcome = OutcomeResealed });
            energyCost = ResealCost;
            return true;
        }

        private static string ResealRefusal(Entity door, Entity actor, Zone zone)
        {
            if (zone?.ZoneID != SealedLibraryBuilder.ZoneID || door?.GetPart<LockPart>()?.KeyId != SealedLibraryBuilder.KeyID || door.GetPart<SealedLibraryBarrierPart>() == null) return "not_the_vault_door";
            if (actor == null || !actor.HasTag("Player") || actor.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(actor)) return "no_actor";
            if (actor.GetIntProperty(Outcome) != 0) return "custody_decided";
            if (door.GetPart<LockPart>().IsLocked) return "already_sealed";
            var dc = zone.GetEntityCell(door); var ac = zone.GetEntityCell(actor);
            if (dc == null || ac == null) return "no_place";
            if (ac == dc || Math.Max(Math.Abs(dc.X - ac.X), Math.Abs(dc.Y - ac.Y)) != 1) return "not_beside_the_door";
            foreach (var o in dc.Objects) if (o.HasTag("Creature")) return "doorway_occupied";
            if (!HasKey(actor)) return "no_key";
            if (CarriedRegister(actor) != null) return "carrying_register";
            var register = FindRegister(zone); if (register == null) return "no_register_in_vault";
            var rc = zone.GetEntityCell(register); if (rc == null) return "no_register_in_vault";
            // Separation is symmetric. The archive's permanent paving identifies
            // the inside even when the door was built on another part of the floor.
            if (ArchivePaving(ac)) return "inside_the_archive";
            if (rc == dc || !ArchivePaving(rc) || !Inside(zone, rc, dc, ac)) return "register_not_inside";
            return null;
        }

        private static bool ArchivePaving(Cell cell)
        {
            foreach (var owner in cell.Objects)
                if (owner.BlueprintName == "SealedLibraryFloor") return true;
            return false;
        }

        /// <summary>With the door cell treated as
        /// solid, the flood from its cell (creatures ignored) never reaches the
        /// actor standing outside.</summary>
        private static bool Inside(Zone zone, Cell from, Cell door, Cell outside)
        {
            var seen = new bool[Zone.Width, Zone.Height]; var q = new Queue<Cell>(); seen[from.X, from.Y] = true; q.Enqueue(from);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == outside) return false;
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                {
                    var n = zone.GetCell(c.X + dx, c.Y + dy);
                    if (n == null || seen[n.X, n.Y] || n == door) continue;
                    bool open = true;
                    foreach (var o in n.Objects) if (!o.HasTag("Creature") && (o.GetPart<PhysicsPart>()?.Solid == true || o.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true)) { open = false; break; }
                    if (!open) continue;
                    seen[n.X, n.Y] = true; q.Enqueue(n);
                }
            }
            return true;
        }

        private static bool Reject(Entity speaker, Entity player, string command, string reason)
        { Diag.Record("quest", "StillleafArchiveRejected", actor: player, target: speaker, payload: new { command, reason }); return false; }
    }
}
