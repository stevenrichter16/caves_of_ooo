using System;
using System.Linq;

namespace CavesOfOoo.Core
{
    internal static class CinderholdWorkshopNotice
    {
        private const string Directions = "From the village well, follow the road east to the broad paved yard. The forge opens onto the yard from the north.";
        private const string DirectTrade = "You can carry fire-moss straight to the weaponsmith and offer it in trade for flame quenching.";
        private const string Moss = "Look for fire-moss at the eastern end of the yard. If any is growing, its mats cling to the warm stone.";
        private const string Shelf = "When the workshop opened, the smith listed a cinderhook axe head, an oak haft, a leather binding and a kilnfelt apron from a shuttered extraction crew. "
            + "The broad head strikes hard but is inaccurate. The apron gives 50 heat resistance while worn. It offers little physical armor and slows your movement. Ask the smith what remains.";

        private const string OldMoss = "Fire-moss grows on the warm stone at the far end of the workshop yard. The smith buys it for flame quenching.";
        private const string OldPickup = "Leave a stack of fire-moss in your camp box and speak to the smith to book pickup.";
        private const string OldShelf = "The workshop's opening shelf includes a cinderhook axe head, an oak haft and a leather binding. The broad head strikes hard but is inaccurate. Its kilnfelt apron offers 50 heat resistance while worn, at the cost of little physical armor and slower movement. Both are for sale. The smith lists them as the last pieces from a shuttered extraction crew.";

        private static string Guide(bool mossSite) => Directions + (mossSite ? " " + Moss : "") + " " + DirectTrade;

        internal static string Post(string townNotice, bool mossSite) => Guide(mossSite) + "\n" + townNotice + "\n" + Shelf;

        internal static bool CanAskAboutSmith(Entity speaker, Entity visitor)
        {
            var zone = speaker?.SpatialZone;
            if (!CinderholdCompositionPlan.IsSupportedZone(zone?.ZoneID) || speaker.GetProperty("SettlementId") != zone.ZoneID
                || visitor?.HasTag("Player") != true || !WorldResourceActions.Nearby(visitor, speaker, zone)
                || !SecondExplorationActions.Live(speaker) || FactionManager.IsHostile(speaker, visitor)) return false;

            var dialogue = speaker.GetPart<ConversationPart>()?.ConversationID;
            var node = ConversationManager.CurrentNode?.ID;
            if (ConversationManager.Speaker != speaker || ConversationManager.Listener != visitor || ConversationManager.CurrentConversation?.ID != dialogue
                || !(speaker.BlueprintName == "Quartermaster" && dialogue == "Quartermaster_1" && node == "Start"
                    || speaker.BlueprintName == "Tinker" && dialogue == "Tinker_1" && (node == "Start" || node == "AreaInfo"))) return false;

            var world = WorldLocationContext.For(zone);
            if (world?.ActiveZone != zone || !AreaCompositionScope.IsCinderholdSite(world.WorldMap?.GetPOI(6, 6))) return false;
            var (forge, rest) = CinderholdCompositionPlan.WorkshopFrontages(world.WorldSeed);
            var here = zone.GetEntityCell(speaker);
            if (!here.IsInterior || here.X <= forge.X || here.X >= forge.X + forge.Width - 1
                || here.Y <= forge.Y || here.Y >= forge.Y + forge.Height - 1) return false;

            bool HasFixture(int x, int y, string blueprint, bool townOwned)
            {
                var cell = zone.GetCell(x, y);
                return cell?.IsInterior == true && cell.Objects.Any(e => e.BlueprintName == blueprint
                    && (!townOwned || e.GetProperty("SettlementId") == zone.ZoneID) && WorldResourceActions.Ground(e, zone));
            }

            // The referral describes two public buildings, even when the smith is elsewhere.
            // Current attendance, health and trade inventory do not enter the answer.
            return HasFixture(forge.X + 5, forge.Y + 3, "TinkersForge", true)
                && HasFixture(forge.X + 10, forge.Y + 3, "SmithAnvil", true)
                && HasFixture(rest.X + 2, rest.Y + 2, "Bed", false);
        }

        internal static bool CanReferToMossYard(Zone speakerZone)
        {
            var world = WorldLocationContext.For(speakerZone);
            var town = world?.WorldMap?.GetPOI(6, 6);
            if (town?.Name != "Cinderhold" || !AreaCompositionScope.IsCinderholdSite(town)) return false;

            // The authored site may still be unvisited. An existing town keeps its original posting,
            // including after harvest; some older towns never had a moss bed.
            return !world.CachedZones.TryGetValue(CinderholdCompositionPlan.ZoneID, out var yard)
                || HasMossPosting(yard);
        }

        internal static bool HasPostedMossSite(Entity smith)
        {
            var yard = smith.SpatialZone;
            return yard != null && smith.GetProperty("SettlementId") == yard.ZoneID
                && AreaCompositionScope.IsCinderholdSite(WorldLocationContext.For(yard)?.WorldMap?.GetPOI(6, 6))
                && HasMossPosting(yard);
        }

        private static bool HasMossPosting(Zone yard)
        {
            if (!CinderholdCompositionPlan.IsSupportedZone(yard?.ZoneID)) return false;
            return yard.GetReadOnlyEntitiesWithPart<ExaminablePart>().Any(board =>
                board.BlueprintName == "CinderholdNoticeBoard" && board.GetProperty("SettlementId") == yard.ZoneID
                && WorldResourceActions.Ground(board, yard) && board.GetPart<ExaminablePart>().Text is string text
                && (text.StartsWith(Guide(true), StringComparison.Ordinal) || text.Split('\n').Contains(OldMoss)));
        }

        internal static string Read(ExaminablePart examine)
        {
            var text = examine.Text;
            var owner = examine.ParentEntity;
            var zone = owner?.SpatialZone;
            if (string.IsNullOrEmpty(text) || owner?.GetPart<ExaminablePart>() != examine
                || !CinderholdCompositionPlan.IsSupportedZone(zone?.ZoneID) || owner.GetProperty("SettlementId") != zone.ZoneID
                || !WorldResourceActions.Ground(owner, zone)
                || !AreaCompositionScope.IsCinderholdSite(WorldLocationContext.For(zone)?.WorldMap?.GetPOI(6, 6))) return text;

            // Existing saves carry these entire paragraphs on the physical board.
            // Only an exact old paragraph identifies a posting; keep other inscriptions verbatim.
            var lines = text.Split('\n');
            bool mossSite = Array.IndexOf(lines, OldMoss) >= 0;
            if (!mossSite && Array.IndexOf(lines, OldShelf) < 0 && Array.IndexOf(lines, OldPickup) < 0) return text;
            var retained = lines.Where(line => line != OldMoss && line != OldPickup)
                .Select(line => line == OldShelf ? Shelf : line);
            return Guide(mossSite) + "\n" + string.Join("\n", retained);
        }
    }
}
