using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>Historical reports from frozen eligible addresses, never remote owners.
    /// Only the current bounded offer can authorize an explicit note write.</summary>
    public static partial class SpreadDiscoveryReports
    {
        public const string ActionName = "RememberSpreadDiscovery";
        private static Offer[] offers = Array.Empty<Offer>();
        private static ulong revision;

        private sealed class Context
        {
            internal Zone Zone;
            internal OverworldZoneManager Manager;
            internal WorldMap Map;
            internal SpreadRareEncounterPlan Plan;
            internal SpreadWayhousePlan Wayhouse;
            internal SpreadExplorationPlan Exploration;
            internal Entity Speaker, Player;
            internal PhysicsPart SpeakerPhysics, PlayerPhysics;
            internal RenderPart SpeakerRender, PlayerRender;
            internal ConversationPart ConversationPart;
            internal ConversationData Conversation;
            internal NodeData Node;
            internal Cell SpeakerCell, PlayerCell;
            internal string SpeakerID, PlayerID, Name, ConversationID, NodeID, WorldKey;
        }

        private sealed class Offer
        {
            internal string Token;
            internal Context Source;
            internal SpreadDiscoveryNotes.Record Record;
        }

        public static void ClearOffers()
        {
            offers = Array.Empty<Offer>();
            offeredNews = null;
        }

        public static void AppendChoices(List<ChoiceData> choices)
        {
            ClearOffers();
            if (choices == null || !TryContext(out var context)) return;
            // This is a UI revision, not gameplay randomness or saved discovery state.
            revision = revision == ulong.MaxValue ? 1 : revision + 1;
            if (context.NodeID == "Start")
            {
                AppendTurnbankNews(choices, context);
                return;
            }
            var current = new List<Offer>(3);
            foreach (var record in Build(context))
            {
                string token = record.Family + "|" + record.DestinationZoneID + "|" + revision;
                current.Add(new Offer { Token = token, Source = context, Record = record });
                choices.Add(new ChoiceData
                {
                    Text = record.Family == SpreadDiscoveryNotes.Pair
                        ? "Remember ditch-cutters (unconfirmed)"
                        : record.Family == SpreadDiscoveryNotes.Viper ? "Remember chalk-ring vipers (unconfirmed)"
                        : record.Family == SpreadDiscoveryNotes.Wayhouse
                            ? (ReadTurnbankWord(context, out var visited, out _) && visited == record.DestinationZoneID
                                ? "Remember the route to Turnbank" : "Remember Turnbank wayhouse (unconfirmed)")
                        : record.Family == SpreadDiscoveryNotes.PeatWorks ? "Remember peat-packing mallet (unconfirmed)"
                        : "Remember " + SpreadDiscoveryNotes.FieldPlaceName(record.Family) + " (unconfirmed)",
                    Target = "",
                    Actions = new List<ConversationParam> { new ConversationParam { Key = ActionName, Value = token } }
                });
            }
            offers = current.ToArray();
        }

        public static string AppendText(string original)
        {
            if (!TryContext(out var context) || context.NodeID == "Start") return original;
            string text = original ?? "";
            foreach (var record in Build(context))
            {
                text += (text.Length == 0 ? "" : "\n\n") + SpreadDiscoveryNotes.Describe(record);
                if (record.Family == SpreadDiscoveryNotes.Wayhouse && ReadTurnbankWord(context, out var visited, out bool toldKey)
                    && visited == record.DestinationZoneID)
                    text += " " + WhatITellTravelers(toldKey);
            }
            return text;
        }

        public static string TryRemember(Entity speaker, Entity player, string token)
        {
            Offer offered = null;
            if (!string.IsNullOrEmpty(token))
                foreach (var offer in offers) if (offer.Token == token) { offered = offer; break; }
            if (offered == null || !ReferenceEquals(speaker, offered.Source.Speaker)
                || !ReferenceEquals(player, offered.Source.Player) || !TryContext(out var current)
                || !SameContext(offered.Source, current) || !StillSelected(current, offered.Record))
                return Refuse("discovery_offer_stale");
            if (offered.Record.Version == 2)
            {
                if (!SpreadDiscoveryNotes.Remember(player, offered.Record, current.WorldKey, out string refusal)) return Refuse(refusal);
            }
            else if (!SpreadDiscoveryNotes.Remember(player, offered.Record)) return Refuse("discovery_note_invalid");
            if (offered.Record.Family == SpreadDiscoveryNotes.Wayhouse && ReadTurnbankWord(current, out var visited, out _)
                && visited == offered.Record.DestinationZoneID)
                MessageLog.Add("Turnbank directions recorded in [Q], [Tab] Field notes alongside your visit.");
            else MessageLog.Add("Report recorded in [Q], [Tab] travel notes; unconfirmed when heard.");
            return null;
        }

        private static string Refuse(string reason)
        {
            MessageLog.Add(reason == "discovery_note_capacity"
                ? "Your travel notes are full. This new report was not recorded; your earlier notes are intact."
                : "That report is no longer available from this conversation.");
            return reason;
        }

        private static bool TryContext(out Context context)
        {
            context = null;
            var speaker = ConversationManager.Speaker;
            var player = ConversationManager.Listener;
            var conversation = ConversationManager.CurrentConversation;
            var node = ConversationManager.CurrentNode;
            string conversationID = conversation?.ID;
            bool resident = ResidentNode(speaker, conversationID, node?.ID);
            if (!((conversationID == "Scribe_1" && (node?.ID == "WildernessReports" || node?.ID == "Start"))
                || (conversationID == "Innkeeper_1" && (node?.ID == "Rumors" || node?.ID == "Start")) || resident)) return false;
            var zone = speaker?.SpatialZone;
            var manager = WorldLocationContext.For(zone);
            if (zone == null || manager?.WorldMap == null || !SpreadDiscoveryNotes.CanonicalSurface(zone.ZoneID)
                || !ReferenceEquals(manager.ActiveZone, zone) || !ReferenceEquals(SettlementRuntime.ActiveZone, zone)
                || !manager.CachedZones.TryGetValue(zone.ZoneID, out var cached) || !ReferenceEquals(cached, zone)
                || !Live(speaker, zone) || !Live(player, zone) || !player.HasTag("Player")
                || !ReferenceEquals(StoryletPart.LocalPlayer, player)) return false;
            var part = speaker.GetPart<ConversationPart>();
            var render = speaker.GetPart<RenderPart>();
            if (part == null || !ReferenceEquals(part.ParentEntity, speaker) || part.ConversationID != conversationID
                || render == null || !ReferenceEquals(render.ParentEntity, speaker)
                || !SpreadDiscoveryNotes.BoundedText(speaker.ID, 128) || !SpreadDiscoveryNotes.BoundedText(player.ID, 128)
                || !SpreadDiscoveryNotes.BoundedText(render.DisplayName, 160)
                || FactionManager.IsHostile(speaker, player) || FactionManager.IsHostile(player, speaker)) return false;
            context = new Context
            {
                Zone = zone, Manager = manager, Map = manager.WorldMap, Plan = manager.RareEncounters, Wayhouse = manager.Wayhouse,
                Exploration = manager.Exploration, WorldKey = manager.Exploration?.WorldKey,
                Speaker = speaker, Player = player, SpeakerID = speaker.ID, PlayerID = player.ID,
                SpeakerPhysics = speaker.GetPart<PhysicsPart>(), PlayerPhysics = player.GetPart<PhysicsPart>(),
                SpeakerRender = render, PlayerRender = player.GetPart<RenderPart>(), ConversationPart = part,
                Conversation = conversation, Node = node, ConversationID = conversationID, NodeID = node.ID,
                SpeakerCell = zone.GetEntityCell(speaker), PlayerCell = zone.GetEntityCell(player), Name = render.DisplayName
            };
            return true;
        }

        private static bool ResidentNode(Entity speaker, string conversation, string node)
            => node == "Nearby" && ((speaker?.BlueprintName == "SpreadSeedKeeper" && conversation == "SpreadSeedKeeper_1")
                || (speaker?.BlueprintName == "SpreadWaysideCook" && conversation == "SpreadWaysideCook_1"));

        private static bool Live(Entity actor, Zone zone)
        {
            if (actor == null || !ReferenceEquals(actor.SpatialZone, zone) || zone.GetEntityCell(actor) == null
                || actor.GetStatValue("Hitpoints", 0) <= 0 || CombatSystem.IsDeathHandled(actor)) return false;
            var physics = actor.GetPart<PhysicsPart>();
            var render = actor.GetPart<RenderPart>();
            return physics != null && ReferenceEquals(physics.ParentEntity, actor)
                && physics.InInventory == null && physics.Equipped == null
                && (render == null || ReferenceEquals(render.ParentEntity, actor));
        }

        private static bool SameContext(Context a, Context b)
        {
            return ReferenceEquals(a.Zone, b.Zone) && ReferenceEquals(a.Manager, b.Manager)
                && ReferenceEquals(a.Map, b.Map) && ReferenceEquals(a.Plan, b.Plan)
                && ReferenceEquals(a.Wayhouse, b.Wayhouse)
                && ReferenceEquals(a.Exploration, b.Exploration) && a.WorldKey == b.WorldKey
                && ReferenceEquals(a.Speaker, b.Speaker) && ReferenceEquals(a.Player, b.Player)
                && ReferenceEquals(a.SpeakerPhysics, b.SpeakerPhysics) && ReferenceEquals(a.PlayerPhysics, b.PlayerPhysics)
                && ReferenceEquals(a.SpeakerRender, b.SpeakerRender) && ReferenceEquals(a.PlayerRender, b.PlayerRender)
                && ReferenceEquals(a.ConversationPart, b.ConversationPart)
                && ReferenceEquals(a.Conversation, b.Conversation) && ReferenceEquals(a.Node, b.Node)
                && ReferenceEquals(a.SpeakerCell, b.SpeakerCell) && ReferenceEquals(a.PlayerCell, b.PlayerCell)
                && a.SpeakerID == b.SpeakerID && a.PlayerID == b.PlayerID && a.Name == b.Name
                && a.ConversationID == b.ConversationID && a.NodeID == b.NodeID;
        }

        private static List<SpreadDiscoveryNotes.Record> Build(Context context)
        {
            var result = new List<SpreadDiscoveryNotes.Record>(3);
            if (ResidentNode(context.Speaker, context.ConversationID, context.NodeID))
            {
                if (context.Exploration?.Enabled != true) return result;
                var origin = WorldMap.FromZoneID(context.Zone.ZoneID);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var row in context.Exploration.Entries
                    .Where(e => e.ZoneID != context.Zone.ZoneID && SpreadDiscoveryNotes.FieldPlaceName(SpreadDiscoveryNotes.FieldFamily(e.Family)) != null)
                    .Select(e => new { Entry = e, Distance = Distance(origin, WorldMap.FromZoneID(e.ZoneID)) })
                    .Where(e => e.Distance <= 4).OrderBy(e => e.Distance).ThenBy(e => e.Entry.ZoneID, StringComparer.Ordinal))
                {
                    string family = SpreadDiscoveryNotes.FieldFamily(row.Entry.Family);
                    if (!Selected(context, family, row.Entry.ZoneID) || !seen.Add(family)) continue;
                    AddIfSelected(context, family, row.Entry.ZoneID, result);
                    if (result.Count == 2) break;
                }
                // One explicit regional equipment lead follows the two existing
                // nearby reports. Eligibility describes historical geography,
                // never the contents of a remotely cached destination.
                AddIfSelected(context, SpreadDiscoveryNotes.PeatWorks, SoddenDistrictPlan.WorksZoneID, result);
                return result;
            }
            if (context.Plan?.Initialized == true)
            {
                AddIfSelected(context, SpreadDiscoveryNotes.Pair, context.Plan.PairZoneID, result);
                AddIfSelected(context, SpreadDiscoveryNotes.Viper, context.Plan.ViperZoneID, result);
            }
            AddIfSelected(context, SpreadDiscoveryNotes.Wayhouse, context.Wayhouse?.ZoneID, result);
            return result;
        }

        private static int Distance((int x, int y, int z) a, (int x, int y, int z) b)
            => Math.Abs(a.x - b.x) + Math.Abs(a.y - b.y);

        private static void AddIfSelected(Context context, string family, string id, List<SpreadDiscoveryNotes.Record> result)
        {
            if (!Selected(context, family, id)) return;
            result.Add(new SpreadDiscoveryNotes.Record
            {
                Version = SpreadDiscoveryNotes.ValidWorldKey(context.WorldKey) ? 2 : 1,
                WorldKey = SpreadDiscoveryNotes.ValidWorldKey(context.WorldKey) ? context.WorldKey : null,
                Subject = SpreadDiscoveryNotes.ValidWorldKey(context.WorldKey) ? SubjectFor(family) : null,
                Family = family, OriginZoneID = context.Zone.ZoneID, DestinationZoneID = id,
                InformantID = context.SpeakerID, InformantName = context.Name,
                Formation = FormationFor(family, id)
            });
        }

        private static bool StillSelected(Context context, SpreadDiscoveryNotes.Record record)
        {
            bool modern = SpreadDiscoveryNotes.ValidWorldKey(context.WorldKey);
            return record.Version == (modern ? 2 : 1)
                && (!modern || record.WorldKey == context.WorldKey && record.Subject == SubjectFor(record.Family))
                && record.OriginZoneID == context.Zone.ZoneID && Selected(context, record.Family, record.DestinationZoneID)
                && record.Formation == FormationFor(record.Family, record.DestinationZoneID);
        }

        private static string SubjectFor(string family)
            => family == SpreadDiscoveryNotes.PeatWorks ? SpreadDiscoveryNotes.PeatMalletSubject : SpreadDiscoveryNotes.PlaceSubject;

        private static string FormationFor(string family, string id)
            => family == SpreadDiscoveryNotes.PeatWorks ? SpreadDiscoveryNotes.WorksFormation
                : FormationSelector.For(BiomeType.Spread, id).ToString();

        private static bool Selected(Context context, string family, string id)
        {
            if (!SpreadDiscoveryNotes.CanonicalSurface(id)) return false;
            if (family == SpreadDiscoveryNotes.PeatWorks)
            {
                var origin = WorldMap.FromZoneID(context.Zone.ZoneID);
                return id == SoddenDistrictPlan.WorksZoneID && SpreadDiscoveryNotes.ValidWorldKey(context.WorldKey)
                    && ResidentNode(context.Speaker, context.ConversationID, context.NodeID)
                    && context.Map.GetBiome(origin.x, origin.y) == BiomeType.Spread
                    && SoddenDistrict.Eligible(context.Manager, id);
            }
            if (SpreadDiscoveryNotes.FieldPlaceName(family) != null)
            {
                return ResidentNode(context.Speaker, context.ConversationID, context.NodeID)
                    && context.Exploration != null && context.Exploration.TryGetPlacement(context.Manager, id, out var entry)
                    && SpreadDiscoveryNotes.FieldFamily(entry.Family) == family && id != context.Zone.ZoneID
                    && Distance(WorldMap.FromZoneID(context.Zone.ZoneID), WorldMap.FromZoneID(id)) <= 4;
            }
            if (family == SpreadDiscoveryNotes.Wayhouse) return context.Wayhouse?.Selects(context.Manager, id) == true;
            if (context.Plan?.Initialized != true) return false;
            if (family == SpreadDiscoveryNotes.Viper) return context.Plan.SelectsViper(context.Manager, id);
            if (family != SpreadDiscoveryNotes.Pair || context.Plan.PairZoneID != id
                || !SpreadRareEncounterPlan.IsEligible(context.Manager, id)) return false;
            var formation = FormationSelector.For(BiomeType.Spread, id);
            return formation == Formation.Hedgerow || formation == Formation.OldRoad;
        }
    }
}
