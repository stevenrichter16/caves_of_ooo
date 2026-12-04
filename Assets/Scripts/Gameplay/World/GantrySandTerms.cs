using CavesOfOoo.Concerns;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    internal static class GantrySandTerms
    {
        internal static readonly RegionalSituationDefinition Job = RegionalSituations.Find("wellmeet-filters");
        private const string Manifest = "gantry.manifest";
        private const string Gantry = "Overworld.7.8.0";

        internal static bool BacksSix(Entity actor) => BackedCount(actor, 1);
        internal static bool BacksFive(Entity actor) => BackedCount(actor, 2);

        private static bool BackedCount(Entity actor, int approach)
        {
            var facts = NarrativeStatePart.Current;
            var state = WorldLocationContext.For(actor?.SpatialZone)?.SettlementManager;
            if (actor == null || actor != StoryletPart.LocalPlayer || facts == null || state == null
                || facts.GetFact(ConcernRegistry.ApproachFact(Manifest)) != approach
                || StoryletPart.Current?.GetClosure(ConcernRegistry.QuestIdFor(Manifest))?.State == ClosureState.Refused)
                return false;
            bool six = state.HasExistingCondition(Gantry, "Gantry.ManifestEntered");
            bool five = state.HasExistingCondition(Gantry, "Gantry.ShortCountSigned");
            int signed = facts.GetFact(ConcernRegistry.DoneFact(Manifest, "sign"));
            return approach == 1 ? six && !five && signed == 0 && facts.GetFact(ReadableDocumentPart.ReadFact("gantry-manifest")) == 1
                : five && !six && signed == 1;
        }

        // Accepting marks the native merchant's own part. Never load a settlement
        // just to display a field row, nor let a replacement claim the contract.
        internal static RegionalRequestPart AcceptedRequest(OverworldZoneManager manager, Entity actor)
        {
            if (manager == null || actor == null || actor != StoryletPart.LocalPlayer || !actor.HasTag("Player")
                || manager.ActiveZone != actor.SpatialZone || !WorldResourceActions.ActorCurrent(actor, actor.SpatialZone)
                || !RegionalSituations.SourceAllowed(Job, manager) || !RegionalSituations.RecipientMapAllowed(Job, manager)
                || !manager.CachedZones.TryGetValue(Job.RecipientZoneId, out var town)) return null;
            var seller = RegionalSituations.Recipient(town, Job);
            var request = seller?.GetPart<RegionalRequestPart>();
            string instance = RegionalSituations.InstanceId(Job, manager.WorldSeed);
            if (request == null || request.ParentEntity != seller || request.DefinitionId != Job.Id
                || request.InstanceId != instance || request.RecipientId != seller.ID || !request.Accepted || request.Completed
                || actor.GetIntProperty(RegionalSituationNotes.CompletionKey(instance)) != 0
                || seller.BlueprintName != Job.RecipientBlueprint || !seller.HasTag("Creature")
                || seller.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(seller)
                || !seller.HasPart<TraderPart>() || !seller.HasPart<ConversationPart>() || !seller.HasPart<InventoryPart>()
                || seller.GetPart<RenderPart>()?.Visible != true || !WorldResourceActions.Ground(seller, town)
                || FactionManager.IsHostile(seller,actor)) return null;
            var act = StoryletPart.Current?.GetClosure("regional:" + instance);
            if (act != null && (!act.IsOpen || !string.IsNullOrEmpty(act.GiverId) && act.GiverId != seller.ID
                || !string.IsNullOrEmpty(act.Where) && act.Where != town.ZoneID)) return null;
            return request;
        }

        // A saved pledge lives inside the scales' inventory, outside ordinary
        // ground and player-pack lookups. Check that custody even on a cold load.
        internal static bool CompetingBond(OverworldZoneManager world, Entity parcel)
        {
            if (!world.CachedZones.TryGetValue(Job.RecipientZoneId,out var town)) return false;
            foreach (var scales in town.GetReadOnlyEntitiesWithPart<PlaceSiteObjectPart>())
            {
                var site = scales.GetPart<PlaceSiteObjectPart>();
                if (site.Place != "Wellmeet" || site.SiteId != "Scales" || scales.BlueprintName != "PanScales"
                    || scales.GetPart<InstallationMarkerPart>()?.InstallationId != "wellmeet-pan-scales") continue;
                var stored = scales.GetPart<InventoryPart>();
                if (stored != null) foreach (var item in stored.Objects)
                    if (item != null && item != parcel && item.ID == parcel.ID) return true;
            }
            return false;
        }

        internal static Entity OriginalCargo(OverworldZoneManager manager, Entity holder, RegionalRequestPart request)
        {
            if (manager == null || holder == null || request == null) return null;
            var player = StoryletPart.LocalPlayer;
            if (holder != player && RegionalSituations.CarriedCargo(player, Job, request.InstanceId) != null) return null;
            return RegionalSituations.OriginalCarriedCargo(manager,holder,Job,request.InstanceId);
        }
    }
}
