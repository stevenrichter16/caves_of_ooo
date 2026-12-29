from content import *
before(a,'        const string DoorBusy', '''        const string BedBusy = "bed-in-use";
        static bool BedInUse(Entity actor, Entity fixture, Zone zone)
            => fixture.GetPart<PackableFixturePart>()?.Kind == CampKinds.Bedroll
                && (fixture.GetPart<BedPart>() is not { Occupied: false } bed || bed.Owner != actor.ID
                    || PlayerFurnitureUse.HasOtherCreature(actor, fixture, zone));

''')
before(a,'                case DoorBusy:', '                case BedBusy: return "That bedroll is in use or reserved for someone else.";\n')
swap(a,'            if (ObstructedDoor(fixture, zone, cell))\n            {','''            string busy = BedInUse(actor, fixture, zone) ? BedBusy : ObstructedDoor(fixture, zone, cell) ? DoorBusy : null;
            if (busy != null)
            {''')
swap(a,'DoorBusy, Reason(DoorBusy)', 'busy, Reason(busy)',2)
st=a.read_text()
chunk=st[st.index('            // The label states the consequence'):st.index('            var camp = HeldWithin(zone, origin, PackUpReach);')]
swap(a,chunk,'''            if (part.Kind != CampKinds.Bedroll)
            {
'''+''.join('    '+l for l in chunk.splitlines(True))+'''            }
''')
before(a,'                else if (!CanLiftCamp(actor.GetPart<InventoryPart>(), camp))','''                else if (camp.Any(piece => BedInUse(actor, piece, zone)))
                    actions.AddDisabled("PackUpCamp", label, BedBusy, Reason(BedBusy), '\\0', 21);
''')
before(a,'            if (ObstructedDoor(fixture, zone, cell)) { code = DoorBusy;', '            if (BedInUse(actor, fixture, zone)) { code = BedBusy; return false; }\n')
before(a,'            DoorPart fitted = null;', '''            // A loose roll must never advertise a bed to an idle resident.
            if (def.Kind == CampKinds.Bedroll)
            {
                if (!actor.HasTag("Player") || string.IsNullOrEmpty(actor.ID) || kit.HasPart<BedPart>()
                    || kit.BlueprintName != def.Blueprint || def.Solid)
                    return Reject(actor, kit, command, PlacementCheck.State);
                var bed = new BedPart { Owner = actor.ID };
                tx.Do(() => kit.AddPart(bed), () => kit.RemovePart(bed));
                tx.BeforeCommit(() => zone.GetEntityCell(kit) == target && IsPlayerHeld(kit)
                    && kit.GetPart<BedPart>() == bed && !BedInUse(actor, kit, zone)
                    && kit.GetPart<PhysicsPart>() == physics && !physics.Takeable && !physics.Solid);
            }
''')
before(a,'            if (!InstallEvents.Allow(InstallEvents.BeforeUninstall, actor, fixture, zone, cell.X, cell.Y, PlayerOrigin, tx))','            if (BedInUse(actor, fixture, zone)) return Reject(actor, fixture, command, BedBusy);\n')
before(a,'            if (ObstructedDoor(fixture, zone, cell)) return Reject','            if (BedInUse(actor, fixture, zone)) return Reject(actor, fixture, command, BedBusy);\n')
swap(a,'            physics.Takeable = true; physics.Solid = false; fixture.Tags.Remove(OwnedTag);','''            physics.Takeable = true; physics.Solid = false; fixture.Tags.Remove(OwnedTag);
            if (def.Kind == CampKinds.Bedroll)
            {
                var bed = fixture.GetPart<BedPart>();
                tx.Do(() => fixture.RemovePart(bed), () => fixture.AddPart(bed));
            }''')
swap(a,'if (PackableFixturePart.IsStructure(fixture)) return Reject(actor, fixture, command, "stale-selection");','if (part.Kind == CampKinds.Bedroll || PackableFixturePart.IsStructure(fixture)) return Reject(actor, fixture, command, "stale-selection");')
before(a,'            if (camp.Any(IsReservedCampBox)) return Reject(actor, trigger, command, PickupReserved);','            if (camp.Any(piece => BedInUse(actor, piece, zone))) return Reject(actor, trigger, command, BedBusy);\n')
