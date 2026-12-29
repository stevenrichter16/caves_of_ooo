using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Wildlife opts in by species. Consult the blueprint so wild
    /// animals in existing saves have the same interaction as new arrivals.</summary>
    internal static class WildCapture
    {
        internal static string Species(Zone zone, string name)
        {
            var factory = WorldLocationContext.For(zone)?.Factory;
            return name != null && factory != null && factory.Blueprints.ContainsKey("LiveCatch")
                && factory.Blueprints.TryGetValue(name, out var species)
                && species.Tags.TryGetValue("HandCatchable", out var label) ? label : null;
        }

        internal static bool Unowned(Entity animal) =>
            LocalGatheringClaims.Alive(animal) && LocalLabor.Sound(animal) && animal.HasTag("Creature")
            && !animal.HasTag("Player") && !animal.HasTag("Stockyard") && !animal.HasTag("Breeder")
            && !animal.HasTag("Temporary") && !animal.HasTag("NoDropOnDeath") && !animal.HasPart<ConversationPart>()
            && !animal.HasTag("Pet") && !SecondExplorationActions.Special(animal)
            && !animal.HasPart<SpatialFootprintPart>() && !animal.HasPart<JourneyPart>()
            && !animal.HasPart<TraderPart>() && !animal.HasEffect<RecruitedEffect>()
            && !DragSystem.IsDragging(animal) && !DragSystem.IsBeingDragged(animal)
            && !WorkerCalendarPart.Booked(animal) && !LocalPorterReservationPart.Blocks(animal)
            && animal.GetPart<PhysicsPart>() is { Solid: true, Takeable: false, Equipped: null, InInventory: null }
            && animal.GetPart<InventoryPart>() is { Objects: { Count: 0 }, EquippedItems: { Count: 0 } }
            && animal.GetPart<Body>()?.GetEquippedParts(null).Count == 0
            && animal.GetPart<BrainPart>() is { Passive: true, Staying: false, Target: null,
                PartyLeader: null, PartyMembers: { Count: 0 }, InConversation: false };

        internal static bool HandleEvent(Entity animal, GameEvent e)
        {
            bool query = e.ID == "GetInventoryActions";
            string command = e.GetStringParameter("Command");
            if (!query && command?.StartsWith("CatchAlive|", StringComparison.Ordinal) != true) return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (animal == null || zone == null || Species(zone, animal.BlueprintName) is not { } species) return true;
            var spot = zone.GetEntityCell(animal);
            bool Ready() => LocalGatheringClaims.PlayerAvailable(actor, zone) && WorldResourceActions.Nearby(actor, animal, zone)
                && WorldResourceActions.DisclosedGroundOccupant(animal, zone, spot) && Unowned(animal)
                && !animal.Properties.ContainsKey("LiveCatchHolder") && !animal.GetPart<BrainPart>().IsPersonallyHostileTo(actor);
            if (!Ready()) return true;
            string key = $"CatchAlive|{animal.ID}|{zone.ZoneID}|{spot.X}|{spot.Y}";
            var pack = actor.GetPart<InventoryPart>();
            var fits = CarriedStorage.FitsCombinedLoad(pack, 1);
            if (query)
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                string label = $"catch {species} alive";
                if (fits) actions?.AddActionWithHint("CatchAlive", label, key,
                    "Carry it to a pen gate or release it from your pack.", time: ActionTime.OneAction);
                else actions?.AddDisabled("CatchAlive", label, "pack_full", "Make room for 1 lb in your pack.");
                return true;
            }
            if (!fits || command != key || e.GetParameter<Entity>("Item") != animal
                || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx
                || !SecondExplorationActions.Claim(tx, actor, command, animal)) return true;
            tx.OwnItemActionRollback(animal, command);
            var item = WorldLocationContext.For(zone).Factory.CreateEntity("LiveCatch");
            if (item?.GetPart<LiveCatchPart>() is not { } catchPart || !tx.TryClaim(item, actor, command)) return true;
            item.GetPart<RenderPart>().DisplayName = "live " + species;
            var receipt = InventoryTransferSnapshot.Capture(pack, item);
            tx.Do(null, receipt.Restore);
            if (!receipt.Apply(() => pack.AddRetrievedObject(item))) return true;
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(() => Ready() && WorldResourceActions.Carried(actor, item) && catchPart.Animal == null
                && CarriedStorage.FitsCombinedLoad(pack, 0));
            // Only move the exact living animal after all action observers agree.
            tx.ApplyAtCommit(() =>
            {
                if (!zone.RemoveEntity(animal)) throw new InvalidOperationException("The animal moved away.");
                animal.Properties["LiveCatchHolder"] = item.ID;
                catchPart.Animal = animal;
            }, () =>
            {
                if (catchPart.Animal != animal) return;
                animal.Properties.Remove("LiveCatchHolder");
                catchPart.Animal = null;
                zone.AddEntity(animal, spot.X, spot.Y, spot.Level);
            });
            tx.AfterCommit(() =>
            {
                TurnManager.Active?.RemoveEntity(animal);
                var brain = animal.GetPart<BrainPart>();
                brain.CurrentZone = null;
                brain.ClearGoals();
                ZoneRenderHooks.MarkCellDirty(spot, "Wild catch");
                MessageLog.Add($"You catch the {species} alive. Bring it to a pen gate or release it from your pack.");
            });
            e.Handled = true;
            return false;
        }
    }
}
