from pathlib import Path
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
files={
 h:'Sill’s provisioner now stocks a hinged timber door, shade awning and empty camp box as separate goods. You can buy any of them without owning a plan. Fill the last 18 lb with a door and awning, or bring an extra 12 lb of space for the box. A box costs four timber to make yourself. At this counter making one saved 91 drams. You still need wall panels.',
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':'Two controlled orders at the same counter retained the exact parts and payment across Continue. The older recovered door also kept its identity when it gained the missing price. Next prove a useful order for several individual panels without a page of identical rows. Try seven panels and a door with 9 lb free, then all 41 lb of the trail hut. Keep the plan optional.',
 d/'MACHINE-SYSTEMS-DESIGN.md':'Ordinary provisioner stock supplies three loose fittings. An empty camp box is eligible for the same finite shelf check as an empty field satchel. A filled, altered or previously installed box never substitutes for a fresh one. The deal quotes marked units, outgoing goods and resulting weight. Actual transfers still enforce access and capacity. The sale gives no claim on a site, household inventory or a service.',
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':'A field builder can pay for an actual door and awning, supply their own box and keep their recovered walls. Sill trials used test money and matched stock. A complete kit, another design, visitor rights and paid room work remain open.',
 d/'PLAYER-ACTION-AUDIT-PLAN.md':'I wanted to buy only what I lacked. The provisioner had a drawing but no reliable door, cloth or camp box. The ordinary deal showed 271 drams before admitting the load was too heavy after confirmation. The seller now carries those pieces individually. The revised offer named the pieces, showed the extra 12 lb and let me drop just the box from the deal. The two remaining pieces cost 180 drams. Full packs, order of transfer, marked units, personalized boxes and legacy doors have focused checks.'}
for f,txt in files.items():
 s=f.read_text();needle='## December 17 · The trail hut plan'
 assert s.count(needle)==1
 link=('../' if f==h else '')+'Verification/MachineSystems/HousingOrders20261217/README.md'
 s=s.replace(needle,'## December 17 · Buying shelter parts separately\n\n'+txt+' [Two orders at Sill]('+link+').\n\n'+needle)
 if f==h:s=s.replace('Its reusable drawing is for sale. Physical orders, drafting and saved custom layouts are open.', 'The plan, door, awning and box sell separately. Ordering the walls, complete kits, drafting and saved custom layouts are open.')
 f.write_text(s)
with (Path(__file__).parent/'all').open('w') as out:
 out.write((Path(__file__).parent/'owned').read_text())
 for f in list(files)+sorted((d/'Verification/MachineSystems/HousingOrders20261217').iterdir()):print(f,file=out)
