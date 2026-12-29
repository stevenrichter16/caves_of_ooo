from pathlib import Path
import shutil
out=Path(__file__).parent
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
proof=d/'Verification/MachineSystems/HousingSketch20261217'
for path,name in [('trace/proof-review','review'),('newsite/proof-field','field'),('buildsite/proof-yard','workshop'),('makeit/proof-destination','condenser'),('twolots/proof-both','order')]:
 shutil.copyfile(out/(path+'.png'),proof/(name+'.png'))
files={
h:'''Stand beside your working bench with a drawing the same size as the room. From the pack choose **Try plan here**. Align the outline with the walls. Choose **Trace room** (T or controller X), review the squares, then **Save sketch**. Escape cancels. The sheet keeps the original on the front. **Flip** (Tab or Y) switches sides both on site and when ordering parts. Confirm **Replace sketch** only if you want to overwrite the back.

The drawing remembers the layout. You still need the real parts and a place to put them. A second box lets you send finished tools straight to storage while keeping inputs separate. At the next site rotate or shift the sketch, check the entrance and use C to place each part. Building by eye still works. This first version needs visible personal timber walls, one door and a working bench in the room. Rock still counts toward a shelter where suitable. You cannot trace a rock wall yet.''',
d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':'''Traced a south workshop onto its carried drawing, checked the front, resumed the sketch and rebuilt all 19 pieces eight squares west. A separate condenser went to the new west box. The original east box kept its fish. A Sill order for two boxes bound both and left the third in stock. Private Mac play used supplied parts and extra capacity. Next compare one pickup on the porch with the same parcel inside a shut door. First verify which existing pickup sites allow a player workshop. Keep private goods, escrow, the service landing and actual entry distinct.''',
d/'MACHINE-SYSTEMS-DESIGN.md':'''A working bench can help the traveler record a timber room. The physical sheet carries one optional versioned grid on its reverse. Review binds visible fittings and their installation serials until confirmation. A new site checks its own terrain, occupants and access. No state, goods, permissions or job cross with the layout. Both faces use the same parts and order logic. Multi-piece orders now bind separate offers, and restocking keeps a marked sheet separate from a fresh one. This grants no worker access and changes no machine acceptance status.''',
d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':'''An extra output box changed both the physical work and the buyer’s shopping list. The same workroom drawing could guide a one-box workshop or a two-box version and order either from a provisioner. After rebuilding by hand, the traveler sent a condenser from east-box materials into the west box. A visitor still needs a separate permission and a walkable approach.''',
d/'PLAYER-ACTION-AUDIT-PLAN.md':'''Can I take my workshop layout with me and leave my goods behind? Turning the printed sheet could never account for my second box. A bench now lets me trace it on the back. Checking both faces before buying revealed another gap. The shop could count three boxes but offer only one. A sketch order now specifies both real boxes and shows a shortage if only one is left. Tested cancellation, a changed room, a partial order, sale and purchase, a separate rebuild and fresh Continue. Keep the bench optional for reading, shopping and placement.'''
}
for f,txt in files.items():
 s=f.read_text()
 needle='## December 17 · Try plan here'
 caption='## December 17 · Sketch a workshop'
 assert s.count(needle)==1 and caption not in s
 if f==h:
  s=s[:s.index('## Proposed next drawing tool')]+s[s.index(needle):]
  a='Drafting and saved custom layouts remain open.'
  assert s.count(a)==1
  s=s.replace(a,'The saved two-box workshop was rebuilt by hand at a second site. Rock-backed tracing and arbitrary designs remain open.')
 elif f.name=='PLAYER-ACTION-AUDIT-PLAN.md':needle='## December 17 · Moving the corner'
 elif f.name=='MACHINE-SYSTEMS-EXECUTION-PLAN.md':needle='## December 17 · Same room in three orders'
 assert s.count(needle)==1
 link=('../' if f==h else '')+'Verification/MachineSystems/HousingSketch20261217/README.md'
 s=s.replace(needle,caption+'\n\n'+txt+' [Workshop trial and screenshots]('+link+').\n\n'+needle)
 f.write_text(s)
(out/'all').write_text((out/'owned').read_text()+''.join(str(f)+'\n' for f in list(files)+sorted(proof.iterdir())))
