from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Items/EmergencyDousingActions.cs')
s=p.read_text()
def change(a,b):
 global s
 assert s.count(a)==1,a
 s=s.replace(a,b)
change('''                if (ValidateTarget(actor, target, zone, clay, true) != null) continue;
                string command = BuildCommand(actor, target, zone, clay, amount);''','''                if (ValidateTarget(actor, target, zone, clay, true) != null
                    || !TryContact(actor, target, zone, out var contact)) continue;
                string command = BuildCommand(actor, target, zone, clay, amount, contact);''')
change('''(clay ? "smother flames on " : "drench ") + (target == actor ? "yourself" : target.GetDisplayName())''','''(clay ? "smother flames on " : "drench ") + Recipient(actor, target, zone.GetEntityCell(actor), contact)''')
change('''        static string BuildCommand(Entity actor, Entity target, Zone zone, bool clay, int amount)
        {
            var origin = zone.GetEntityCell(actor); var cell = zone.GetEntityCell(target);
            return (clay ? ClayPrefix : WaterPrefix) + Uri.EscapeDataString(zone.ZoneID ?? "")''','''
        // Only the player's choice of another creature needs a visible contact.
        // A large creature's anchor may be out of sight while a closer cell is in reach.
        static bool TryContact(Entity actor, Entity target, Zone zone, out Cell contact)
        {
            contact = null;
            if (target == actor || !actor.HasTag("Player") || !target.HasTag("Creature")) return true;
            foreach (var cell in zone.GetOccupiedCells(target))
            {
                if (cell == null || SpatialQuery.DistanceToCell(zone, actor, cell.X, cell.Y) > 1
                    || !WorldResourceActions.DisclosedGroundOccupant(target, zone, cell)) continue;
                contact = cell;
                return true;
            }
            return false;
        }

        static string Recipient(Entity actor, Entity target, Cell origin, Cell contact)
        {
            if (target == actor) return "yourself";
            if (contact == null) return target.GetDisplayName();
            string direction = contact == origin ? "here" : SoundingRodPart.Bearing(contact.X - origin.X, contact.Y - origin.Y);
            return target.GetDisplayName() + " " + direction;
        }

        static string BuildCommand(Entity actor, Entity target, Zone zone, bool clay, int amount, Cell contact = null)
        {
            var origin = zone.GetEntityCell(actor); var cell = zone.GetEntityCell(target);
            string command = (clay ? ClayPrefix : WaterPrefix) + Uri.EscapeDataString(zone.ZoneID ?? "")''')
change('''+ "|" + Number(cell.X) + "|" + Number(cell.Y) + "|" + Number(amount);''','''+ "|" + Number(cell.X) + "|" + Number(cell.Y) + "|" + Number(amount);
            // A rescue must not become an unannounced provocation if the fire goes out.
            return contact == null ? command : command + "|" + Number(contact.X) + "|" + Number(contact.Y)
                + (!clay && Provokes(actor, target) ? "|provoke" : "|safe");''')
start=s.index('            if (fields.Length != 8')
end=s.index('            if (!tx.TryClaim',start)
s=s[:start]+'''            if (fields.Length != 8 && fields.Length != 11) return Reject(actor, item, "malformed-selection");
            var origin = zone.GetEntityCell(actor);
            var target = WorldResourceActions.ExactGround(zone, fields[4]);
            var targetCell = target == null ? null : zone.GetEntityCell(target);
            if (targetCell == null || !TryContact(actor, target, zone, out var contact)
                || command != BuildCommand(actor, target, zone, clay, amount, contact))
                return Reject(actor, item, "stale-selection");
            invalid = ValidateTarget(actor, target, zone, clay, true);
            if (invalid != null) return Reject(actor, item, invalid);
'''+s[end:]
change('''                && ValidateTarget(actor, target, zone, clay, false) == null''','''                && TryContact(actor, target, zone, out var currentContact) && currentContact == contact
                && ValidateTarget(actor, target, zone, clay, false) == null''')
change('''            tx.AfterCommit(() => MessageLog.AddObserved(actor, UseMessage(actor, target, clay)));''','''            string message = UseMessage(actor, target, clay, origin, contact);
            tx.AfterCommit(() => MessageLog.AddObserved(actor, message));''')
change('''        static bool Parse(string text, out int number) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
        static string UseMessage(Entity actor, Entity target, bool clay)
        {
            if (actor.HasTag("Player")) return clay ? "You smother the flames with fire clay. It leaves no protective coating."
                : "You soak " + (target == actor ? "yourself" : target.GetDisplayName()) + " with one water. Wetness conducts electricity.";''','''        static string UseMessage(Entity actor, Entity target, bool clay, Cell origin, Cell contact)
        {
            if (actor.HasTag("Player"))
            {
                if (clay && contact == null) return "You smother the flames with fire clay. It leaves no protective coating.";
                string who = Recipient(actor, target, origin, contact);
                return clay ? "You smother the flames on " + who + " with fire clay. It leaves no protective coating."
                    : "You soak " + who + " with one water. Wetness conducts electricity.";
            }''')
p.write_text(s)
