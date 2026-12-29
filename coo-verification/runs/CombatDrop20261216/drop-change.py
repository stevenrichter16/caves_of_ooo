from pathlib import Path
D=Path(__file__).parent
t,skill,uq,drop=[Path(f) for f in (D/'owned').read_text().splitlines()]
def replace(s,b,a):
 assert s.count(b)==1,b
 return s.replace(b,a)
s=uq.read_text()
s=replace(s,'if (!actor.FireEventAndRelease(beforeUnequip))\n            {','if (!actor.FireEventAndRelease(beforeUnequip) || !StillBound(context, _item, rollbackState))\n            {')
s=replace(s,'if (!actor.FireEventAndRelease(beforeUnequip)) return false;', 'if (!actor.FireEventAndRelease(beforeUnequip) || !StillBound(context, item, rollbackState)) return false;')
anchor='        internal static bool TryForceUnequip('
s=replace(s,anchor,'''        // A BeforeUnequip listener may have moved this item, replaced the body,
        // or filled the old slot. Never detach the new occupant or strip its bonuses.
        private static bool StillBound(InventoryContext context, Entity item, EquippedStateSnapshot expected)
        {
            if (context.Actor.GetPart<InventoryPart>() != context.Inventory
                || context.Actor.GetPart<Body>() != context.Body || item.SpatialZone != null)
                return false;
            var current = CaptureEquippedState(context, item);
            if (current.LegacySlot != expected.LegacySlot || current.BodyParts.Count != expected.BodyParts.Count)
                return false;
            for (int i = 0; i < expected.BodyParts.Count; i++)
                if (current.BodyParts[i] != expected.BodyParts[i]) return false;
            return true;
        }

'''+anchor)
s=replace(s,'|| physics?.Equipped != null && physics.Equipped != context.Actor) return false;', '''|| physics?.Equipped != null && physics.Equipped != context.Actor
                || InventorySystem.IsEquipped(context.Actor, item)) return false;''')
uq.write_text(s)
s=drop.read_text()
s=replace(s,'        public Entity AudioItem => _item;', '''        // A forced loss shares the physical transfer and rollback with Drop.
        // Only a voluntary drop makes a request of the owner or fires AfterDrop.
        private readonly System.Func<bool> _contact;
        public Entity AudioItem => _item;''')
s=replace(s,'        public InventoryValidationResult Validate', '''        internal DropCommand(Entity item, System.Func<bool> forcedContact) : this(item)
        {
            _contact = forcedContact ?? throw new System.ArgumentNullException(nameof(forcedContact));
        }

        public InventoryValidationResult Validate''')
s=replace(s,'            // If equipped, unequip first and register rollback to re-equip.','''            var cell = zone.GetEntityCell(actor);
            bool StillHere() => cell != null && zone.GetEntityCell(actor) == cell
                && actor.GetPart<InventoryPart>() == inventory
                && _item.SpatialZone == null && (_contact == null || _contact());
            if (!StillHere()) return Interrupted();

            // If equipped, unequip first and register rollback to re-equip.''')
s=replace(s,'            if (equippedState.HasLocation)','''            if (_contact != null && !equippedState.HasLocation) return Interrupted();
            if (equippedState.HasLocation)''')
s=replace(s,'new UnequipCommand(_item).Execute','new UnequipCommand(_item, emitSuccessMessage: false).Execute')
a=s.index('            // Fire BeforeDrop.')
b=s.index('            var source =',a)
s=s[:a]+'''            if (!StillHere()) return Interrupted();
            if (_contact == null)
            {
                var beforeDrop = GameEvent.New("BeforeDrop");
                beforeDrop.SetParameter("Actor", (object)actor);
                beforeDrop.SetParameter("Item", (object)_item);
                if (!actor.FireEventAndRelease(beforeDrop))
                    return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "Drop was cancelled.");
            }

            var physics = _item.GetPart<PhysicsPart>();
            if (!StillHere() || !inventory.Objects.Contains(_item) || physics?.Equipped != null
                || physics?.InInventory != null && physics.InInventory != actor)
                return Interrupted();

'''+s[b:]
s=replace(s,'                MessageLog.Add("There is no room to drop that here.");','                if (_contact == null) MessageLog.Add("There is no room to drop that here.");')
a=s.index('            MessageLog.Add($"{actor.GetDisplayName()} drops')
b=s.index('            DispositionDiagnostics.Record',a)
s=s[:a]+'''            if (_contact == null)
            {
                MessageLog.Add($"{actor.GetDisplayName()} drops {_item.GetDisplayName()}.");
                var afterDrop = GameEvent.New("AfterDrop");
                afterDrop.SetParameter("Actor", (object)actor);
                afterDrop.SetParameter("Item", (object)_item);
                actor.FireEventAndRelease(afterDrop);
            }

'''+s[b:]
s=replace(s,'            return InventoryCommandResult.Ok();\n        }','''            return InventoryCommandResult.Ok();
        }

        private static InventoryCommandResult Interrupted() =>
            InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "The drop was interrupted.");''')
drop.write_text(s)
s=skill.read_text()
s=replace(s,'using CavesOfOoo.Core.Inventory;','using CavesOfOoo.Core.Inventory;\nusing CavesOfOoo.Core.Inventory.Commands;')
a=s.index(' Unequips via');b=s.index('</para>',a)
s=s[:a]+''' Detachment and ground
    /// placement use one inventory transaction at the original contact.''' +s[b:]
a=s.index('            // Unequip + drop')
b=s.index('            var disarmed =',a)
s=s[:a]+'''            var zone = ctx.Zone;
            var origin = zone.GetEntityCell(actor);
            bool ContactHolds() => SkillCombatHelpers.IsPlacedSkillOwner(actor, zone)
                && SkillCombatHelpers.IsPlacedSkillOwner(target, zone)
                && zone.GetEntityCell(actor) == origin && EquippedWeapon(actor) == weapon
                && !weaponEntity.HasPart<SpatialFootprintPart>();
            if (!InventorySystem.ExecuteCommand(new DropCommand(weaponEntity, ContactHolds), target, zone).Success)
            {
                EmitSkillRejectedDiag(ctx, "drop_interrupted");
                MessageLog.Add("The disarm was interrupted.");
                return false;
            }

'''+s[b:]
skill.write_text(s)
