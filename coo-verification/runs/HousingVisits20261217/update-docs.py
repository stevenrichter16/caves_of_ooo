from pathlib import Path
import shutil
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
root=Path(__file__).parent
ref='Verification/MachineSystems/HousingBuild20261217'
proof=d/ref
proof.mkdir(exist_ok=True)
entries={
 h:"Choose **Build with panels** on a whole wall panel in the pack. Aim beside you. Green means you can place the panel. Red gives the reason. Confirm once per piece, then aim again or press Escape. The cursor stays on the last square. The count covers matching panels in your pack and drops after each success. C still works for a single panel.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"Repeated wall placement starts from the selected pack panel. The player built a corner, saved, returned, bumped the wall, lifted a piece and replaced it. Confirming twice on the same square did not use a second panel. The first mouse run failed with legacy pointer state. Matching the pack’s pointer source fixed the east and southeast clicks. Revisit the northwest corner refusal separately. Travel between two named sites, kits, visits and paid processing remain open.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"Repeated construction uses the direct placement rules and command for each physical piece. The builder pins the selected panel first, then matching pieces already in the pack. Installation history stays on each. A change in custody, damage or labeling interrupts the run. Choosing the next square costs nothing. No new stock ledger, building resource, recipe or machine dependency.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"The first shelter corner can be built from inside using three actual boards in three turns. Repositioning the cursor, an occupied square and cancellation cost nothing. The same parts were still there after Continue. A recovered piece and an unused one can serve in the same run. The cursor never substitutes a door or an unselected label.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"Building a corner meant choosing one direction from the pack and reopening it or using C again for the next panel. Build with panels keeps the cursor active. In Sill, northwest, north and west cost three turns and exactly three pieces. A held controller button placed one piece. Clicking occupied ground spent nothing. Recovered panels kept their identities. C remains available. A blocked corner still needs a visible way around it. The fieldwork check now compares the full registered fixture set with the blueprints and checks loose and standing versions, including both new structures."
}
for f,entry in entries.items():
 s=f.read_text();mid='## December 17 · What is overhead?'
 assert s.count(mid)==1 and '## December 17 · Build with panels' not in s
 link=('../' if f==h else '')+ref+'/README.md'
 s=s.replace(mid,'## December 17 · Build with panels\n\n'+entry+' [Three panels in Sill]('+link+').\n\n'+mid)
 f.write_text(s)
