using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A single physical catch. The saved reference retains the
    /// original animal's identity, health and behavior until it is set down.</summary>
    public sealed class LiveCatchPart : Part, IInventoryActionReceiptOwner
    {
        public override string Name => "LiveCatch";
        public Entity Animal;

        public bool OwnsInventoryReceipt(string command) =>
            command?.StartsWith("ReleaseAnimal|", StringComparison.Ordinal) == true;

        bool Packed(Zone zone) => ParentEntity?.GetPart<LiveCatchPart>() == this
            && ParentEntity.BlueprintName == "LiveCatch" && !ParentEntity.HasPart<StackerPart>()
            && ParentEntity.HasTag("NoTrade") && LooseStock.IsFree(ParentEntity)
            && Animal != null && Animal.SpatialZone == null && WildCapture.Unowned(Animal)
            && WildCapture.Species(zone, Animal.BlueprintName) != null
            && Animal.GetProperty("LiveCatchHolder") == ParentEntity.ID;

        static Cell ClearGround(Entity actor, Entity animal, Zone zone)
        {
            var here = zone.GetEntityCell(actor);
            if (here?.Level != WalkLevel.Ground) return null;
            for (int y = here.Y - 1; y <= here.Y + 1; y++)
            for (int x = here.X - 1; x <= here.X + 1; x++)
            {
                var cell = zone.GetCell(x, y);
                if (cell != null && cell.IsVisible && cell.Explored && LocalPorterPart.ClearStep(animal, zone, cell))
                    return cell;
            }
            return null;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "CanBeTraded") return false;
            bool query = e.ID == "GetInventoryActions";
            if (!query && (e.ID != "InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command")))) return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (!LocalGatheringClaims.PlayerAvailable(actor, zone) || !Packed(zone)
                || !WorldResourceActions.Carried(actor, ParentEntity)) return true;
            var cell = ClearGround(actor, Animal, zone);
            var actions = e.GetParameter<InventoryActionList>("Actions");
            if (cell == null)
            {
                if (query) actions?.AddDisabled("ReleaseAnimal", "release animal", "blocked", "Stand beside clear ground.");
                return true;
            }
            string key = $"ReleaseAnimal|{ParentEntity.ID}|{Animal.ID}|{zone.ZoneID}|{cell.X}|{cell.Y}";
            if (query)
            {
                actions?.AddActionWithHint("ReleaseAnimal", "release " + Animal.GetDisplayName(), key,
                    "Let it go nearby. To restock a pen, use the gate instead.", time: ActionTime.OneAction);
                return true;
            }
            return Place(actor, zone, cell, null, key, e);
        }

        // The two outside spaces are the adult stalls. Never take over the
        // central nursery, displace a survivor or replace a wandering animal.
        static Cell Vacancy(TendedPenPart pen, Entity actor, Zone zone, Entity animal)
        {
            var gate = pen.ParentEntity;
            if (gate?.GetPart<TendedPenPart>() != pen || gate.GetPart<LocalYieldPart>()?.Keeper == null
                || !LocalLabor.Sound(gate) || !WorldResourceActions.Nearby(actor, gate, zone)
                || gate.GetPart<DoorPart>()?.CanOperate(actor, zone) != true
                || animal.BlueprintName != pen.Species) return null;
            var at = zone.GetEntityCell(gate);
            if (!WorldResourceActions.DisclosedGroundOccupant(gate, zone, at)) return null;
            bool breeding = gate.HasPart<BreedingPenPart>();
            int adults = zone.GetReadOnlyEntitiesWithPart<BrainPart>().Count(a =>
                a.GetTag("Stockyard") == gate.ID && LocalGatheringClaims.Alive(a) && (!breeding || a.HasTag("Breeder")));
            if (adults >= 2) return null;
            for (int side = -1; side <= 1; side += 2)
            {
                var spot = zone.GetCell(at.X + pen.InwardX - side * pen.InwardY,
                    at.Y + pen.InwardY + side * pen.InwardX);
                if (spot != null && LocalPorterPart.ClearStep(animal, zone, spot)) return spot;
            }
            return null;
        }

        internal static bool AtGate(TendedPenPart pen, GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            var gate = pen.ParentEntity;
            if (!LocalGatheringClaims.PlayerAvailable(actor, zone) || gate?.GetPart<LocalYieldPart>()?.Keeper == null
                || WildCapture.Species(zone, pen.Species) is not { } species
                || !WorldResourceActions.Nearby(actor, gate, zone)) return true;
            var catchPart = actor.GetPart<InventoryPart>().Objects.Select(i => i.GetPart<LiveCatchPart>())
                .FirstOrDefault(c => c?.Animal?.BlueprintName == pen.Species && c.Packed(zone)
                    && WorldResourceActions.Carried(actor, c.ParentEntity));
            var actions = e.GetParameter<InventoryActionList>("Actions");
            string label = "restock pen with a live " + species;
            if (catchPart == null)
            {
                if (e.ID == "GetInventoryActions" && pen.Stock().Count() < 2)
                {
                    var tags = WorldLocationContext.For(zone).Factory.Blueprints[pen.Species].Tags;
                    var where = tags.TryGetValue("CatchHabitat", out var habitat) ? " in " + habitat : "";
                    actions?.AddDisabled("RestockPen", label, "missing_animal", $"Catch a wild {species} alive{where} and bring it here.");
                }
                return true;
            }
            var spot = Vacancy(pen, actor, zone, catchPart.Animal);
            string key = $"RestockPen|{gate.ID}|{catchPart.ParentEntity.ID}|{catchPart.Animal.ID}|{spot?.X}|{spot?.Y}";
            if (e.ID == "GetInventoryActions")
            {
                if (spot == null) actions?.AddDisabled("RestockPen", label, "no_stall", "The gate needs a vacant, safe stall.");
                else actions?.AddActionWithHint("RestockPen", label, key,
                    "Give the animal to this pen permanently.", time: ActionTime.OneAction);
                return true;
            }
            return spot == null || catchPart.Place(actor, zone, spot, pen, key, e);
        }

        bool Place(Entity actor, Zone zone, Cell cell, TendedPenPart pen, string key, GameEvent e)
        {
            var item = ParentEntity;
            var gate = pen?.ParentEntity;
            var animal = Animal;
            var pack = actor.GetPart<InventoryPart>();
            if (key != e.GetStringParameter("Command") || e.GetParameter<Entity>("Item") != (gate ?? item)
                || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx
                || !SecondExplorationActions.Claim(tx, actor, key, animal, item)
                || gate != null && !tx.TryClaim(gate, actor, key)) return true;
            var receipt = InventoryTransferSnapshot.Capture(pack);
            tx.Do(null, receipt.Restore);
            if (!receipt.Apply(() => pack.RemoveObject(item))) return true;
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(() => Packed(zone) && Animal == animal && LocalGatheringClaims.PlayerAvailable(actor, zone)
                && actor.GetPart<InventoryPart>() == pack
                && (pen == null ? ClearGround(actor, animal, zone) : Vacancy(pen, actor, zone, animal)) == cell);
            var brain = animal.GetPart<BrainPart>();
            var faction = animal.GetTag("Faction");
            int oldX = brain.StartingCellX, oldY = brain.StartingCellY;
            bool wanders = brain.Wanders, random = brain.WandersRandomly;
            tx.ApplyAtCommit(() =>
            {
                if (gate != null)
                {
                    if (!Stockyard.Domesticate(animal, gate, gate.GetPart<LocalYieldPart>().Keeper, cell.X, cell.Y))
                        throw new InvalidOperationException("The animal cannot settle here.");
                    if (gate.HasPart<BreedingPenPart>()) animal.SetTag("Breeder");
                }
                else { brain.StartingCellX = cell.X; brain.StartingCellY = cell.Y; }
                if (!zone.AddEntity(animal, cell.X, cell.Y)) throw new InvalidOperationException("The animal needs more space.");
                animal.Properties.Remove("LiveCatchHolder");
                Animal = null;
            }, () =>
            {
                if (animal.SpatialZone == zone) zone.RemoveEntity(animal);
                animal.Tags.Remove("Stockyard");
                animal.Tags.Remove("Breeder");
                if (faction == null) animal.Tags.Remove("Faction"); else animal.SetTag("Faction", faction);
                brain.StartingCellX = oldX;
                brain.StartingCellY = oldY;
                brain.Staying = false;
                brain.Wanders = wanders;
                brain.WandersRandomly = random;
                animal.Properties["LiveCatchHolder"] = item.ID;
                Animal = animal;
            });
            tx.AfterCommit(() =>
            {
                brain.CurrentZone = zone;
                if (TurnManager.Active is { } turns && turns.IsRegistered(actor)) turns.AddEntity(animal);
                ZoneRenderHooks.MarkCellDirty(cell, "Live animal");
                MessageLog.Add(gate == null ? $"You release the {animal.GetDisplayName()}."
                    : $"You settle the {animal.GetDisplayName()} in the pen.");
            });
            e.Handled = true;
            return false;
        }
    }
}
