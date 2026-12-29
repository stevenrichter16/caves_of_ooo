from pathlib import Path
base=Path('Assets/Scripts/Gameplay')
def update(p,key,new):
 s=p.read_text()
 assert s.count(key)==1,(p,key[:40])
 p.write_text(s.replace(key,new))
p=base/'Concerns/ConcernWorld.cs'
update(p,'''        /// <summary>W3: Host approaches. The guest is placed once at the concern's place while
        /// the work is open, with a stable ID; a guest who later dies is not replaced.</summary>
        static int PlaceGuests(Entity player, Zone zone)
''','''        /// <summary>Invite just the guest of the job taken here, without replaying arrival encounters.</summary>
        internal static void InviteGuest(Entity player, Entity giver, ConcernData concern)
        {
            var zone = player?.SpatialZone;
            if (zone == null || concern == null || giver?.SpatialZone != zone) return;
            PlaceGuests(player, zone, concern.Id, zone.GetEntityCell(giver), TurnManager.Active);
        }

        /// <summary>Older saves can hold accepted work with no guest placed yet. Never replace a lost guest.</summary>
        public static int RestoreWaitingGuests(Entity player, Zone zone, TurnManager turns)
        {
            if (zone == null || player?.SpatialZone != zone) return 0;
            return PlaceGuests(player, zone, near: zone.GetEntityCell(player), turns: turns);
        }

        static int PlaceGuests(Entity player, Zone zone, string accepted = null, Cell near = null, TurnManager turns = null)
''')
update(p,'''                if (c.Place != place || ConcernConversation.StateOf(c, null, player) != ConcernConversation.State.Working) continue;
                foreach (var a in c.Approaches)
                {
                    if (!a.HasHost''','''                if (c.Place != place || (accepted != null && c.Id != accepted)) continue;
                if (!c.Approaches.Exists(a => a.HasHost) || ConcernConversation.StateOf(c, null, player) != ConcernConversation.State.Working) continue;
                foreach (var a in c.Approaches)
                {
                    if (!a.HasHost''')
update(p,'''                    if (guest == null || !FindCell(zone, out int x, out int y)) { Record("GuestNotPlaced", c, a, guest == null ? "missing_blueprint_or_factory" : "no_free_cell"); continue; }''','''                    int x, y;
                    if (guest == null || ((near == null || !FindCellNear(zone, near.X, near.Y, out x, out y))
                        && !FindCell(zone, out x, out y)))
                    {
                        Record("GuestNotPlaced", c, a, guest == null ? "missing_blueprint_or_factory" : "no_free_cell");
                        continue;
                    }''')
update(p,'''                    placed++;
                    Record("GuestPlaced"''','''                    // Ordinary travel registers all actors together. A guest joining an
                    // already active zone needs a turn and a working brain right away.
                    if (guest.GetPart<BrainPart>() is BrainPart brain)
                    {
                        brain.CurrentZone = zone;
                        brain.Rng = new System.Random();
                    }
                    if (turns?.IsRegistered(player) == true) turns.AddEntity(guest);
                    placed++;
                    Record("GuestPlaced"''')
update(base/'Concerns/ConcernConversation.cs','''            ConcernWorld.OnZoneEntered(listener, listener?.SpatialZone, arriving: false);''','''            ConcernWorld.OnZoneEntered(listener, listener?.SpatialZone, arriving: false);
            ConcernWorld.InviteGuest(listener, speaker, c);''')
update(Path('Assets/Scripts/Presentation/Bootstrap/GameBootstrap.cs'),'''            RewireLoadedBrains();''','''            RewireLoadedBrains();
            CavesOfOoo.Concerns.ConcernWorld.RestoreWaitingGuests(_player, _zone, _turnManager);''')
update(base/'Skills/Hospitality_ExtendCloth.cs','''            target.ApplyEffect(new UnderTheClothEffect(actor, sworn: true), actor, null);''','''            if (!target.ApplyEffect(new UnderTheClothEffect(actor, sworn: true), actor, ctx.Zone)
                || target.GetEffect<UnderTheClothEffect>()?.HostId != actor.ID)
            {
                EmitSkillRejectedDiag(ctx, "cloth_refused");
                if (actor.HasTag("Player"))
                    MessageLog.Add("The oath did not take hold. You can still act.");
                return false;
            }''')
p=Path('Assets/Resources/Content/Data/Concerns/FirstTent.json')
import json
o=json.loads(p.read_text())['Concerns'][0]
update(p,o['Pitch'],"There is water. There is shade. Sit, and let me tell you why my own clan waits at the poles. A salt-carrier walked off the pans with their salt. So they tell me. I never asked her business. She had my cloth for three days. My word has run its course, and still I stand between her and my kin. I would have her leave here in peace.")
update(p,o['Thanks'],"My clan stood up from the poles and went home. They left the carrier in peace. Nobody tore the cloth. Sit a little longer, if you will. The water is still cool.")
update(p,o['Approaches'][0]['Label'],"If sworn, stand beside the salt-carrier and use Extend the Cloth.")
update(p,o['Approaches'][0]['Objective'],"Stand beside the salt-carrier and use Extend the Cloth (sworn hosts only)")
p=Path('Assets/Tests/EditMode/Gameplay/Concerns/W3ContentTests.cs')
update(p,'''            Assert.GreaterOrEqual(ConcernWorld.OnZoneEntered(player, tent, arriving: true), 1, "the carrier is there while the work is open");''','''            Assert.NotNull(Guest(tent), "the carrier is present before leaving the conversation");
            ConcernWorld.OnZoneEntered(player, tent, arriving: true);''')
p=Path('Assets/Tests/EditMode/Gameplay/Concerns/W3HostAdversarialTests.cs')
update(p,'''            var wellmeet = new Zone(W3ContentTests.WellmeetZone);''','''            var invited = tent.GetAllEntities().Single(e => e.GetProperty(ConcernWorld.GuestProperty) != null);
            var wellmeet = new Zone(W3ContentTests.WellmeetZone);''')
update(p,'''            Assert.False(tent.GetAllEntities().Any(e => e.GetProperty(ConcernWorld.GuestProperty) != null), "a reload is not an arrival");''','''            Assert.AreSame(invited, tent.GetAllEntities().Single(e => e.GetProperty(ConcernWorld.GuestProperty) != null), "a reload cannot replace the guest");''')
