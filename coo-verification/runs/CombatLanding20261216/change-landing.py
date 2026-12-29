from pathlib import Path
import sys
p,t,m,s,r=map(Path,sys.argv[1:])
def change(f,b,a):
 text=f.read_text()
 assert text.count(b)==1,(f,b)
 f.write_text(text.replace(b,a))
change(m,'''            string name = subject.GetDisplayName();
            int dx = contact.X - origin.X, dy = contact.Y - origin.Y;''','''            return DistinguishNeighbor(subject, other, zone, origin, contact);
        }

        // A landing can be at the edge of a large body, and a reaction may move
        // the entrant again. Resolve the visible name at the actual contact now.
        internal static string LandingName(Entity subject, Cell contact)
        {
            if (subject == null) return null;
            if (subject.HasTag("Player")) return subject.GetDisplayName();
            if (!ThrowTrajectory.IsKnownOwner(contact, subject)) return null;
            var zone = contact.ParentZone;
            if (zone != null && subject.HasTag("Creature"))
            {
                // The traveler need not be either participant in a ground reaction.
                for (int y = contact.Y - 1; y <= contact.Y + 1; y++)
                for (int x = contact.X - 1; x <= contact.X + 1; x++)
                {
                    var cell = zone.GetCell(x, y);
                    if (cell == null) continue;
                    foreach (var viewer in cell.Objects)
                        if (viewer.HasTag("Player"))
                            return DistinguishNeighbor(subject, viewer, zone, cell, contact);
                }
            }
            return subject.GetDisplayName();
        }

        static string DistinguishNeighbor(Entity subject, Entity other, Zone zone, Cell origin, Cell contact)
        {
            string name = subject.GetDisplayName();
            int dx = contact.X - origin.X, dy = contact.Y - origin.Y;''')
change(s,'''            LiquidDefinition def = null;
            // One decision''','''            LiquidDefinition def = null;
            Cell footing = null;
            // One decision''')
change(s,'''                if (def != null) break;''','''                if (def != null) { footing = contact; break; }''')
change(s,'''            MessageLog.Add(mover.GetDisplayName() + " slips on the " + def.DisplayName + "!");''','''            string name = MessageLog.LandingName(mover, footing);
            if (name != null) MessageLog.Add(name + " slips on the " + def.DisplayName + "!");''')
change(r,'''            if (SpringTrapKitPart.CartridgeFor(Kind) == "") return;
            // Mark the cartridge spent before reactions can call back into it.
            // Recovery must distinguish independent firing from its own removal.
            Armed = false;
            switch (Kind)''','''            string kind = Kind;
            string load = SpringTrapKitPart.WordFor(kind);
            if (load.Length == 0) return;
            // Commit once before log observers or ground reactions can re-enter.
            // Describe the trigger now. The ground determines the outcome.
            Armed = false;
            if (WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, at))
            {
                string name = MessageLog.LandingName(actor, at);
                MessageLog.Add(name == null ? $"The {load} trap springs." : $"The {load} trap springs under {name}.");
            }
            else if (actor?.HasTag("Player") == true) MessageLog.Add("A trap springs under you.");
            switch (kind)''')
change(r,'''            MessageLog.Add("A spring trap goes off under " + (actor?.GetDisplayName() ?? "something") + ".");
            Diag.Record("furniture", "SpringTrapSprung", actor, ParentEntity, new { kind = Kind, x = at.X, y = at.Y });''','''            Diag.Record("furniture", "SpringTrapSprung", actor, ParentEntity, new { kind, x = at.X, y = at.Y });''')
change(t,'''            Ice(zone, 11, 10);

            Assert.IsTrue(MovementSystem.TryMove(mover, zone, 1, 0), "the step itself succeeds");''','''            Ice(zone, 11, 10);
            zone.GetCell(11, 10).IsVisible = zone.GetCell(11, 10).Explored = true;

            Assert.IsTrue(MovementSystem.TryMove(mover, zone, 1, 0), "the step itself succeeds");''')
change(t,'''            // Box the ice cell in: walls on all 8 neighbours, INCLUDING''','''            zone.GetCell(11, 10).IsVisible = zone.GetCell(11, 10).Explored = true;
            // Box the ice cell in: walls on all 8 neighbours, INCLUDING''')
