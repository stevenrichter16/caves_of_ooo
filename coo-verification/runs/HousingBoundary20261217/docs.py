from pathlib import Path
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
ref='Verification/MachineSystems/HousingBoundary20261217/README.md'
entries={
 h:"Use C or Examine beside your installed fitting to check the walls from where you stand. A visible single opening gets a direction. A complete boundary gets one short line. Use the awning separately for overhead cover. A walker can squeeze diagonally between the ends of two walls. A room with an open door still works as a workshop.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"The local wall readout uses live sight and positions after loading. The first pass missed the closed door because it looked at the furniture solid flag. The reader now uses the same door state as movement. Next compare a covered bench to a courtyard and a closed room. Keep the corner-placement explanation, build targeting and two named travel destinations on the list.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"A nearby fitting reports the boundary around the viewer. A missing panel or open door is reported only when closing that visible square would bound the observed floor. Corners matter. Chests and people cannot complete the wall. No saved home rating, roof, visitor rights, route approval or change to machine dependencies.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"The traveler can notice the opening in a wall, walk through and check the same workshop on return. Use the actual placed boundary and the viewer’s position. Unseen edges cannot certify enclosure. A door and a roof serve separate purposes.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"A closed door hid the ground beyond while the traveler could still walk out through a missing corner. Use C or Examine on your nearby fitting for a direction when a single visible opening explains the gap. A hallway, unseen flank or open yard should not suggest a panel. The reader makes no promise of a safe placement."}
for f,entry in entries.items():
 s=f.read_text();mid='## December 17 · A workshop against stone'
 assert s.count(mid)==1
 if f==h:
  s=s.replace('Enclosure feedback is open.', 'Visible single openings and closed boundaries have local feedback.').replace('Next, help the traveler find such openings from inside. Treat a dark edge as unknown.', 'A dark edge remains unknown.')
 link=('../' if f==h else '')+ref
 s=s.replace(mid,'## December 17 · Check the walls from inside\n\n'+entry+' [Boundary check]('+link+').\n\n'+mid)
 f.write_text(s)
