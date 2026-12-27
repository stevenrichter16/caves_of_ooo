namespace CavesOfOoo.Core
{
    /// <summary>Maintains the derived identity lookup for an authored sealed
    /// consignment acquired through native pickup or container retrieval. This
    /// observer never moves cargo, grants work, or generates a zone.</summary>
    public sealed class RegionalCargoPart : Part
    {
        public override string Name => "RegionalCargo";
        // Receipt and actor must refer to this exact open delivery. Never mark
        // the source tile itself, a loose substitute, a hidden or stored sack,
        // or an item from another world.
        [System.NonSerialized] private RegionalSituationDefinition delivery;
        [System.NonSerialized] private int worldSeed;
        [System.NonSerialized] private string instance, sourceId, actId, noteKey, completionKey;

        internal static bool VisibleJob(Entity actor, Entity item, Zone zone, Cell cell)
        {
            if (item?.BlueprintName != "Sack" || item.GetPart<RegionalCargoPart>() is not { } cargo
                || cargo.ParentEntity != item || actor == null || actor.SpatialZone != zone
                || actor != CavesOfOoo.Storylets.StoryletPart.LocalPlayer
                || !WorldResourceActions.DisclosedGroundOccupant(item, zone, cell)) return false;
            var manager = WorldLocationContext.For(zone);
            return manager != null && manager.CachedZones.TryGetValue(zone.ZoneID, out var live) && live == zone
                && cargo.Matches(actor, manager.WorldSeed);
        }

        // Only the derived keys are cached. Pack contents, distant stock and
        // the recipient's location are never scanned by the per-frame guide.
        private bool Matches(Entity actor, int seed)
        {
            string id = ParentEntity.GetProperty(RegionalSituations.CargoDefinition);
            if (delivery == null || delivery.Id != id || worldSeed != seed)
            {
                delivery = RegionalSituations.Find(id);
                if (delivery == null) return false;
                worldSeed = seed;
                instance = RegionalSituations.InstanceId(delivery, seed);
                sourceId = RegionalSituations.SourceId(delivery, seed);
                actId = RegionalSituationNotes.ActId(instance);
                noteKey = RegionalSituationNotes.NoteKey(instance);
                completionKey = RegionalSituationNotes.CompletionKey(instance);
            }
            var entry = CavesOfOoo.Storylets.StoryletPart.Current?.GetClosure(actId);
            return entry != null && entry.IsOpen && entry.Where == delivery.RecipientZoneId
                && !string.IsNullOrEmpty(entry.GiverId) && actor.GetIntProperty(completionKey) == 0
                && !string.IsNullOrWhiteSpace(actor.GetProperty(noteKey))
                && delivery.Kind == RegionalSituationKind.Recovery
                && RegionalSituations.IsCargo(ParentEntity, delivery, instance, sourceId);
        }

        public override bool HandleEvent(GameEvent e)
        {
            if(e.ID=="Taken"&&ReferenceEquals(e.GetParameter<Entity>("Item"),ParentEntity))
                RegionalSituations.RegisterTakenCargo(ParentEntity,e.GetParameter<Entity>("Actor"));
            return true;
        }
    }
}
