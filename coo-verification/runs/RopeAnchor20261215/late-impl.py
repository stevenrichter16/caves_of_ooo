from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Exploration/SecondExplorationRoutes.cs')
s=p.read_text()
def replace(a,b):
 global s
 assert s.count(a)==1,a
 s=s.replace(a,b)
replace('        public ReaderScope Scope => ReaderScope.Both;', '''        protected override bool Current(Entity actor, Zone zone) => base.Current(actor, zone)
            && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, zone.GetEntityCell(ParentEntity));
        public ReaderScope Scope => ReaderScope.Both;''')
replace('''            return !string.IsNullOrEmpty(OtherZoneID) && manager?.CachedZones.ContainsKey(OtherZoneID) == false
                ? "Use the ordinary stairs to reach and check the other landing first."
                : "Both landings need to be clear and unrigged.";''','''            if (!string.IsNullOrEmpty(OtherZoneID) && manager?.CachedZones.ContainsKey(OtherZoneID) == false)
                return "Use the ordinary stairs to reach and check the other landing first.";
            if (zone.GetEntityCell(ParentEntity)?.BlocksMovement(ParentEntity) == true)
                return "Clear this landing first. Stand beside the anchor to rig it.";
            return "Both landings need to be clear and unrigged.";''')
replace('''            => AddChoice(actor, zone, actions, null, "");''','''        {
            if (actions == null) return;
            int before = actions.Actions.Count;
            AddChoice(actor, zone, actions, null, "");
            if (actions.Actions.Count > before) actions.Actions[before].AtVisibleEntity(zone, ParentEntity);
        }''')
replace('''            bool Available() => part != null && part.ParentEntity == owner && part.Current(actor, zone)
                && WorldResourceActions.DisclosedGroundOccupant(owner, zone, zone.GetEntityCell(owner));''','''            bool Available() => part != null && part.ParentEntity == owner && part.Current(actor, zone);''')
replace('''            bool hadFirstTag = ParentEntity.Tags.TryGetValue(firstTag, out string priorFirstTag);''','''            var owner = ParentEntity;
            bool hadFirstTag = owner.Tags.TryGetValue(firstTag, out string priorFirstTag);''')
replace('''manager.RemoveConnection(reverse); ParentEntity.RemovePart(first);''','''manager.RemoveConnection(reverse); owner.RemovePart(first);''')
replace('''if (hadFirstTag) ParentEntity.Tags[firstTag] = priorFirstTag; else ParentEntity.Tags.Remove(firstTag);''','''if (hadFirstTag) owner.Tags[firstTag] = priorFirstTag; else owner.Tags.Remove(firstTag);''')
replace('''            tx.AfterCommit(() => { MessageLog.Add("The rope now joins both landings. Use the ordinary stair travel controls at either anchor."); ZoneRenderHooks.MarkFullDirty("Rope.Installed"); }); return true;''','''            // Inventory observers can still interrupt after both ends have been staged.
            // Validate this exact crossing before the two lengths become payment.
            tx.BeforeCommit(() => ParentEntity == owner && owner.GetPart<RopeShortcutPart>() == this
                && Current(actor, zone) && counterpart.ParentEntity == other && other.GetPart<RopeShortcutPart>() == counterpart
                && WorldLocationContext.For(zone) == manager && other.SpatialZone == otherZone
                && first.ParentEntity == owner && second.ParentEntity == other && Connected(zone)
                && ClearLandings(zone, otherZone, other)
                && manager.GetConnections(zone.ZoneID).Contains(forward) && manager.GetConnections(zone.ZoneID).Contains(reverse)
                && manager.GetConnections(otherZone.ZoneID).Contains(forward) && manager.GetConnections(otherZone.ZoneID).Contains(reverse));
            tx.AfterCommit(() =>
            {
                MessageLog.Add("Rope rigged. Step onto either landing and interact underfoot to climb.");
                ZoneRenderHooks.MarkFullDirty("Rope.Installed");
            });
            return true;''')
p.write_text(s)
