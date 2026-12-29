from pathlib import Path
import sys
r=Path(sys.argv[1]);command,inv,part,ui,pick,tests=map(Path,(r/'owned').read_text().splitlines())
def change(f, marker, new):
 s=f.read_text();assert s.count(marker)==1,(marker,s.count(marker));f.write_text(s.replace(marker,new))
def before(f, marker, value):change(f,marker,value+marker)
before(part,'        /// <summary>Max items allowed.', '''        internal bool InStorageReach(Entity actor, Zone zone, Cell openedAt) => openedAt != null
            && ParentEntity?.GetPart<ContainerPart>() == this && zone?.GetEntityCell(ParentEntity) == openedAt
            && CarriedStorage.ActorCurrent(actor, zone) && WorldResourceActions.Ground(ParentEntity, zone)
            && DestructionSystem.IsWithinStrikeReach(actor, ParentEntity, zone);

        // Only the pack shortcut needs to discover the destination. Opening a
        // container has its own discovery path. Both require the same physical reach.
        internal bool OffersAdjacentDeposit(Entity actor, Zone zone, Cell cell)
            => OffersStorageView && !IsLocked && AllowsCleanAccess && Contents != null
                && !ParentEntity.HasTag("Creature") && !ParentEntity.HasPart<BrainPart>()
                && !ParentEntity.HasPart<DeliveryStoragePart>() && !ParentEntity.HasPart<PublicCargoStoragePart>()
                && !PackableFixturePart.IsInertKit(ParentEntity) && !HeldFixtureActions.IsPlayerHeld(ParentEntity)
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)
                && InStorageReach(actor, zone, cell) && RepairAccessFailure(actor, zone) == null;

''')
s=pick.read_text();i=s.index('        private bool StorageInReach()');j=s.index('        private bool StorageAccessible()',i)
pick.write_text(s[:i]+'''        private bool StorageInReach() => _openedStorage?.ParentEntity == _sourceContainer
            && _openedStorage?.InStorageReach(PlayerEntity, CurrentZone, _openedStorageCell) == true;

'''+s[j:])
before(inv,'        /// <summary>\n        /// Containers the actor can put things into:', '''        // A deliberate deposit can reach ordinary storage through Open → Store.
        // Fuel, processing and automatic transfers still use GetDepositContainers.
        internal static IEnumerable<Entity> AdjacentPackStorage(Entity actor, Zone zone)
        {
            var origin = zone?.GetEntityCell(actor);
            if (origin == null) yield break;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var cell = zone.GetCell(origin.X + dx, origin.Y + dy);
                if (!RouteWorkMenu.Visible(cell)) continue;
                foreach (var owner in cell.Objects)
                    if (owner != actor && owner.GetPart<ContainerPart>()?.OffersAdjacentDeposit(actor, zone, cell) == true)
                        yield return owner;
            }
        }

''')
before(command,'        public string Name => "PutInContainer";','''        private readonly System.Func<InventoryContext, bool> _packAccess;
        const string Changed = "This container is no longer available. Stand beside it and choose it again.";

        // Pin this visible destination without changing programmatic transfers,
        // carried storage, or the dedicated cargo and delivery commands.
        internal PutInContainerCommand(Entity container, Entity item, Entity actor, Zone zone) : this(container, item)
        {
            var storage = container.GetPart<ContainerPart>();
            var contents = storage?.Contents;
            var pack = actor.GetPart<InventoryPart>();
            var from = zone.GetEntityCell(actor);
            var to = zone.GetEntityCell(container);
            string id = container.ID;
            _packAccess = context => context.Actor == actor && (context.Zone ?? actor.SpatialZone) == zone
                && actor.GetPart<InventoryPart>() == pack && context.Inventory == pack && zone.GetEntityCell(actor) == from
                && from != to && container.ID == id && storage != null && storage.ParentEntity == container
                && storage.Contents == contents && storage.OffersAdjacentDeposit(actor, zone, to);
        }

        private bool FromPackCurrent(InventoryContext context) => _packAccess(context)
            && WorldResourceActions.Carried(context.Actor, _item, single: false)
            && !LocalPorterReservationPart.Blocks(_item);

''')
before(command,'            if (LocalPorterReservationPart.Blocks(_container)', '''            if (_packAccess != null && !FromPackCurrent(context))
                return InventoryValidationResult.Invalid(InventoryValidationErrorCode.BlockedByRule, Changed);

''')
before(command,'            if (CargoRefusal(context) is string cargoFailure)\n                return InventoryCommandResult.Fail', '''            if (_packAccess != null)
            {
                if (!FromPackCurrent(context))
                    return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, Changed);
                transaction.BeforeCommit(() => _packAccess(context) && !LocalPorterReservationPart.Blocks(_item));
            }
''')
change(command,'if ((delivery != null || _cargo != null || repair != null) &&', 'if ((_packAccess != null || delivery != null || _cargo != null || repair != null) &&')
change(command,'if (_cargo != null || repair != null) destination.WatchChangedOwners(transaction);','if (_packAccess != null || _cargo != null || repair != null) destination.WatchChangedOwners(transaction);')
change(command,'if (delivery != null || _cargo != null || repair != null) transaction.AfterCommit(Announce);','if (_packAccess != null || delivery != null || _cargo != null || repair != null) transaction.AfterCommit(Announce);')
s=ui.read_text().replace('CargoDeposit','DepositQuote').replace('quotedCargo','depositQuote')
i=s.index('                var containersAtFeet = InventorySystem.GetDepositContainers');j=s.index('            }\n\n            if (StorageLabels.CanEdit',i)
ui.write_text(s[:i]+'''                void AddDeposit(Entity container, string direction, PutInContainerCommand deposit)
                {
                    var quote = deposit?.Validate(new InventoryContext(PlayerEntity, CurrentZone));
                    actions.Add(new ItemAction
                    {
                        Label = $"Put in {container.GetDisplayName()}" + direction,
                        Command = "put_container",
                        Container = container,
                        DepositQuote = deposit,
                        DisabledReason = quote?.ErrorMessage
                    });
                }

                foreach (var container in InventorySystem.GetDepositContainers(PlayerEntity, CurrentZone))
                    AddDeposit(container, "", container.HasPart<PublicCargoStoragePart>() ? new PutInContainerCommand(container, item) : null);
                var at = CurrentZone.GetEntityCell(PlayerEntity);
                foreach (var container in InventorySystem.AdjacentPackStorage(PlayerEntity, CurrentZone))
                {
                    var cell = CurrentZone.GetEntityCell(container);
                    AddDeposit(container, " " + SoundingRodPart.Bearing(cell.X - at.X, cell.Y - at.Y),
                        new PutInContainerCommand(container, item, PlayerEntity, CurrentZone));
                }
'''+s[j:])
