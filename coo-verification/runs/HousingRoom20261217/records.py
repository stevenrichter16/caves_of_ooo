from pathlib import Path
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
ref='Verification/MachineSystems/HousingRoom20261217/README.md'
entries={
 h:"The same 5 by 5 Sill workshop used ten panels against rock or fifteen on grass. The north door opened, the same box fed the same bench and the condenser survived Continue. A walker squeezed out through one missing corner. Replacing it worked after lifting the next panel first. Next, help the traveler find such openings from inside. Treat a dark edge as unknown.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"At Sill a bench, box and working north door fit both perimeters. Stone saved five panels and nine building and walking turns. The traveler made a condenser and walked through a missing corner. Opening the door alone did not make that corner replaceable. The player had to lift the adjoining panel, replace the corner and restore its neighbor. Next show the gap without disclosing hidden terrain. Keep the actual detour check.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"A straight face of three visible solid stone walls can back the bench, awning, camp box or chest. Preserve the working side and recheck after placement callbacks. Open aligned home thresholds can serve a walkable kit. Solid storage still needs a visible detour and clear landings. This changes layout choices for existing equipment. Machine acceptance, overhead cover, security and worker permissions are unchanged.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"The player can save timber by using a suitable natural wall. Matched Sill workshops left the same bench, box and output. Opening a door and walking through a missing corner are distinct approaches. A shut door alone cannot certify a room, let alone a loaded route.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"A working bench fit against timber and failed against a continuous stone wall. Compact equipment now accepts a suitable stone face. In a narrow shed, building the bench before or after the through door also works. Compared stock, working sides, blocked approaches, disappearing support, exits, two Continue cycles and an actual recipe. Lifting a neighboring panel still matters for repairing a hard-to-see corner. A visible explanation remains open."}
for f,entry in entries.items():
 s=f.read_text()
 mid='## December 17 · '+('A door between rocks' if f==h else 'Recover the door brace directly')
 assert s.count(mid)==1 and '## December 17 · A workshop against stone' not in s
 if f==h:
  s=s.replace('Door verified in isolation. Full room comparison open.', 'Both workshops worked in private play. The corner repair needed a second panel lifted. Enclosure feedback is open.')
 link=('../' if f==h else '')+ref
 s=s.replace(mid,'## December 17 · A workshop against stone\n\n'+entry+' [Workshop comparison]('+link+').\n\n'+mid)
 f.write_text(s)
