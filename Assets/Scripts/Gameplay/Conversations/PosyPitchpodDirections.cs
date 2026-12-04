using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    internal static class PosyPitchpodDirections
    {
        internal const string OpenAction = "AskPosyPitchpodGround", RememberAction = "RememberPosyPitchpodGround";
        private const string Posy = "Overworld.5.9.0", Topic = "PosyPitchpodGround";

        internal static void AppendChoice(List<ChoiceData> choices)
        {
            if (ConversationManager.CurrentNode?.ID == "Start" && AtElder(ConversationManager.Speaker, ConversationManager.Listener))
                choices.Add(Choice("Where can I find pitchpod resin?", OpenAction, ""));
        }

        private static bool AtElder(Entity elder, Entity player)
        {
            var town = SettlementRuntime.ActiveZone;
            string conversation = elder?.GetPart<ConversationPart>()?.ConversationID;
            return town?.ZoneID == Posy && elder?.BlueprintName == "Elder"
                && elder.Properties.TryGetValue("SettlementId", out var home) && home == Posy
                && (conversation == "Elder_1" || conversation == "Elder_Well_1")
                && ConversationManager.CurrentConversation?.ID == conversation
                && ConversationManager.Speaker == elder && ConversationManager.Listener == player
                && player?.HasTag("Player") == true && WorldResourceActions.Nearby(player, elder, town)
                && elder.GetStatValue("Hitpoints", 0) > 0 && !CombatSystem.IsDeathHandled(elder)
                && !FactionManager.IsHostile(elder, player)
                && WorldLocationContext.For(town) is OverworldZoneManager manager && manager.ActiveZone == town;
        }

        internal static string Open(Entity elder, Entity player, string unused)
        {
            if (ConversationManager.CurrentNode?.ID != "Start" || !AtElder(elder, player)) return "directions_unavailable";
            var lead = Find(WorldLocationContext.For(SettlementRuntime.ActiveZone), out bool recorded);
            var page = new NodeData { ID = Topic };
            if (lead == null)
                page.Text = "I know the plant, but I couldn't give you a place to look for it.";
            else
            {
                page.Text = lead.Text + (recorded
                    ? " Pitchpod has grown there before. Someone may already have gathered it."
                    : " I'd look for pitchpod there. Some stretches of that ground turn up nothing.")
                    + " A ripe pod gives resin and seed. Sow the seed in a tilled bed and keep it watered if you want another crop.";
                page.Choices.Add(Choice("Mark the pitchpod ground in my travel notes.", RememberAction, lead.DestinationZoneID));
            }
            page.Choices.Add(new ChoiceData { Text = "[Back]", Target = "Start" });
            ConversationManager.CurrentNode = page;
            return null;
        }

        internal static string Remember(Entity elder, Entity player, string destination)
        {
            if (ConversationManager.CurrentNode?.ID != Topic || !AtElder(elder, player)) return "directions_unavailable";
            var lead = Find(WorldLocationContext.For(SettlementRuntime.ActiveZone), out _);
            if (lead == null || lead.DestinationZoneID != destination)
            { MessageLog.Add("Those pitchpod directions are no longer available."); return "directions_unavailable"; }
            if (!RegionalTravelNotes.Remember(player, lead)) return "travel_notes_full";
            MessageLog.Add(lead.Text + " Recorded in [Q], [Tab] travel notes.");
            return null;
        }

        private static RegionalTravelLead Find(OverworldZoneManager manager, out bool recorded)
        {
            // The receipt survives gathering. Its presence says nothing about today's yield.
            var species = BiomeCropCatalog.ForBiome(BiomeType.Spread);
            int pitchpod = species.ToList().FindIndex(row => row.CropBlueprint == "PitchpodCrop");
            recorded = false;
            if (pitchpod < 0) return null;
            var known = new List<string>();
            foreach (var pair in manager.CachedZones)
            {
                if (!BiomeCropPlan.TryParseCanonicalAddress(pair.Key, out _, out _, out int depth) || depth != 0) continue;
                string key = new BiomeCropSite(pair.Key, BiomeType.Spread, pitchpod, manager.WorldSeed).Key;
                if (pair.Value.GetReadOnlyEntitiesWithPart<BiomeCropPatchPart>().Any(e =>
                    e.BlueprintName == "BiomeCropPatchRecord" && e.ID == key &&
                    e.GetPart<BiomeCropPatchPart>() is { CropBlueprint: "PitchpodCrop" } record && record.SiteKey == key))
                    known.Add(pair.Key);
            }
            recorded = known.Count != 0;
            IEnumerable<string> candidates = known;
            if (!recorded)
                candidates = BiomeCropPlan.SurfaceSites(manager)
                    .Where(site => !manager.CachedZones.ContainsKey(site.ZoneID)
                        && site.Biome == BiomeType.Spread
                        && site.SpeciesIndex == pitchpod)
                    .Select(site => site.ZoneID);
            var from = WorldMap.FromZoneID(Posy);
            string destination = candidates.OrderBy(id =>
            {
                var to = WorldMap.FromZoneID(id);
                return Math.Max(Math.Abs(to.x - from.x), Math.Abs(to.y - from.y));
            }).ThenBy(id => id, StringComparer.Ordinal).FirstOrDefault();
            return destination == null ? null : new RegionalTravelLead
            {
                OriginZoneID = Posy, DestinationZoneID = destination,
                DestinationName = recorded ? "Recorded pitchpod bed" : "Possible pitchpod ground"
            };
        }

        private static ChoiceData Choice(string text, string action, string value) => new ChoiceData
        {
            Text = text, Target = "", Actions = new List<ConversationParam> { new ConversationParam { Key = action, Value = value } }
        };
    }
}
