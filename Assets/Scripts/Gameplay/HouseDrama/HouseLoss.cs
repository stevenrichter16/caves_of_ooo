namespace CavesOfOoo.Core
{
    /// <summary>
    /// Identity comes from the person who died. Labels are for the traveler.
    /// An older world can have more than one household with the same names,
    /// so address the news to the actual local head, never a global house flag.
    /// </summary>
    internal static class HouseLoss
    {
        const string Recipient = "HouseLossFor";
        const string Member = "HouseLossOf";

        static bool IsTheron(Entity actor) =>
            actor?.GetPart<HouseDramaPart>() is { DramaID: "Vex", NpcId: "theron", NpcRole: "DiminishedHead" }
            && actor.GetTag("DramaID") == "Vex" && actor.GetTag("DramaNpcId") == "theron"
            && actor.HasTag("Creature") && !string.IsNullOrEmpty(actor.ID);

        internal static void Identify(Entity source, Entity remains, Zone zone)
        {
            if (source.GetPart<HouseDramaPart>() is not { DramaID: "Vex" } person
                || (person.NpcId, person.NpcRole) is not (("nyla", "RisingInheritor") or ("sael", "SilencedHelper"))
                || source.SpatialZone != zone || source.GetTag("DramaID") != person.DramaID
                || source.GetTag("DramaNpcId") != person.NpcId || string.IsNullOrEmpty(source.ID)
                || remains.GetProperty("SourceID") != source.ID || !remains.HasTag("Corpse")) return;

            Entity recipient = null;
            foreach (var resident in zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>())
            {
                if (!IsTheron(resident)) continue;
                if (recipient != null) return;
                recipient = resident;
            }
            if (recipient == null) return;
            remains.Properties[Recipient] = recipient.ID;
            remains.Properties[Member] = person.NpcId;
        }

        static string Topic(string recipient, string member) => "vex.remains." + member + "." + recipient;

        // Only a completed encounter can be reported later, including after
        // a companion takes the weight or the body is left in a graveyard.
        internal static void Remember(Entity player, Entity remains)
        {
            if (player?.HasTag("Player") != true || remains?.HasTag("Corpse") != true
                || remains.HasTag("Creature") || string.IsNullOrEmpty(remains.GetProperty("SourceID"))) return;
            string recipient = remains.GetProperty(Recipient), member = remains.GetProperty(Member);
            if (!string.IsNullOrEmpty(recipient) && member is "sael" or "nyla")
                KnowledgePart.Teach(player, Topic(recipient, member), 3);
        }

        internal static bool Recognized(Entity speaker, Entity listener, string member) =>
            member is "sael" or "nyla" && IsTheron(speaker) && listener?.HasTag("Player") == true
            && listener.GetPart<KnowledgePart>()?.Knows(Topic(speaker.ID, member), 3) == true;
    }
}
