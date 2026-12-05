using System;

namespace CavesOfOoo.Core
{
    public static class FarraGroveDirections
    {
        private const string Note = "FarraGroveDirections";
        private const string SurfaceNote = "Farra at Morrowfast wanted people to have a place to return to, and a choice about using it. Hesta's post is east of the north arch. For the Choir's own account of cutting iron, Farra suggested asking a keeper at a shrine fire in the fungal fields. Some fields have no shrine.";
        private const string VaultNote = "Farra also heard of voices in the vault of the Deepest Cathedral, northeast of Morrowfast. Two descents and a dangerous climb back.";

        public static bool CanAsk(Entity speaker, Entity player, string topic)
        {
            if (ConversationManager.CurrentConversation?.ID != "Morrowfast_Farra" || ConversationManager.Speaker != speaker
                || ConversationManager.Listener != player || !MorrowfastExpedition.ValidConversation(speaker, player, out var zone))
                return false;
            var manager = WorldLocationContext.For(zone);
            if (manager.ActiveZone != zone) return false;
            string node = ConversationManager.CurrentNode?.ID;
            switch (topic)
            {
                case "ask": return node == "Start" || node == "DryGoods" || node == "Bower";
                case "surface-note": return node == "GroveVoices";
                case "vault": return node == "GroveVoices" && AreaCompositionScope.IsCathedralSite(manager.WorldMap.GetPOI(5, 4));
                case "vault-note": return node == "GroveVault" && AreaCompositionScope.IsCathedralSite(manager.WorldMap.GetPOI(5, 4));
                default: return false;
            }
        }

        public static string Select(Entity speaker, Entity player, string topic)
        {
            if (!CanAsk(speaker, player, topic)) return "directions_unavailable";
            if (topic == "surface-note" || topic == "vault-note")
            {
                int heard = topic == "vault-note" ? 2 : 1;
                player.SetIntProperty(Note, Math.Max(heard, player.GetIntProperty(Note)));
                MessageLog.Add("You keep Farra's words in [Q], [Tab] Field Notes.");
            }
            return null;
        }

        // Read only the account this character chose to keep, including on Continue.
        public static string[] Read(Entity player) => player?.GetIntProperty(Note) switch
        {
            1 => new[] { SurfaceNote },
            2 => new[] { SurfaceNote, VaultNote },
            _ => Array.Empty<string>()
        };
    }
}
