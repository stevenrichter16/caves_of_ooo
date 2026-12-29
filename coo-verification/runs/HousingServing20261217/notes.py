from pathlib import Path
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
files={
 h:"Stand where you can reach the bench and both boxes. Use the supply box directly or open it and choose **Craft with** on an ingredient. Pick a tool and check the destination before making it. The second box might hold orders by a doorway, supplies for the next trip or simply enough room for a heavy tool. A label identifies the box. It grants nobody access. The same arrangement works outdoors. In the small hut the bench replaced the awning, and the remaining square did not offer a second box in the tested arrangement. A larger floor earns space for a working position and a separate approach.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"The player can now send finished tools from one placed camp box to another in reach. A two-box workshop and an open yard both worked with the pack and source full. The door box kept the exact tool through Continue. Another traveler trial took the condenser out through the north door. The sky-sari interrupted site trials in the Stump. Keep natural stone optional. Next verify ordinary bench supply and a route to the handoff before offering a second drawing. No guest authorization, automated work, second plan or public build here.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"A bench or working forge can now draw one recipe from a single accessible owned camp box and send its one tool to the pack, the same box or another eligible camp box in reach. Each quote names the chosen receiver. A different receiver has to have its own slot and retain permission through settlement. The same work is possible outdoors. Future commissioned work still requires separate worker rights and buyer terms. No machine acceptance status changes.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"A workshop can keep working stock and outgoing tools separate. A player built a second box from four timber, made a steam condenser from the first and left through the door with it after return. A full-pack trial left it in the second box instead. This tests where goods go before a pickup. It does not authorize collection or qualify a courier route.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"With a full pack, can I leave a finished tool by the door without mixing it into the ingredients? Previously Pack and the original box were the only choices. Now both the C menu and Craft with offer eligible other camp boxes in reach. The slower mouse trip also exposed a silent switch back to Pack. The first click on a choice row now holds it while crossing other rows. Confirm commits the exact destination. A marked box keeps its name when opened. Tested full and available packs, a still-full source, separate clay stacks, refusal, pointer, controller, keyboard, an open yard and a fresh Continue."
}
for f,txt in files.items():
 s=f.read_text();needle='## December 17 · Order parts from a drawing'
 assert s.count(needle)==1 and '## December 17 · Workshop output' not in s
 link=('../' if f==h else '')+'Verification/MachineSystems/HousingWorkroom20261217/README.md'
 s=s.replace(needle,'## December 17 · Workshop output\n\n'+txt+' [Workroom comparison and play evidence]('+link+').\n\n'+needle)
 if f==h:
  s=s.replace('Verify a second use with a different station or tool. | Planned |','Verify a second use with a different station or tool. | The player can separate supplies and finished work. Worker permission, buyer use and paid jobs remain open. |')
 f.write_text(s)
with (Path(__file__).parent/'all').open('w') as out:
 out.write((Path(__file__).parent/'owned').read_text())
 for f in list(files)+sorted((d/'Verification/MachineSystems/HousingWorkroom20261217').iterdir()):print(f,file=out)
