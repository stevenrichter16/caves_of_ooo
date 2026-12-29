from pathlib import Path
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
files={
 h:"At Sill, choose **timber wall panel** to buy one or set a quantity. To add a door, use **Compose deal**. Mark the door, select the panels, press A for all and Left to remove extras. Press O to see the price and weight before paying. The four panels I brought plus seven from the shop made one eleven-panel building selection. A single timber still makes a panel.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"A provisioner now offers up to one trail hut’s worth of fresh panels from normal stock. In Sill, seven and a door filled 9 lb for 70 drams. The full set of physical parts cost 348 and weighed 41 lb. Both trials used controlled funds. A separate sale of four seeds plus two starting drams paid for one panel. On returning to camp, the old and purchased pieces worked together. Next compare an editable list of missing parts with assembling the order line by line. Keep the earlier single-item route.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"The shop groups equivalent new panels for counting and keeps separate objects for commerce, placement and recovery. The quantity commits to the exact pieces in the order. Marked, used, damaged and reserved pieces cannot fill the fresh supply quota. Normal staples and a full rotation of specials take precedence. No new machine, automatic construction or porter access.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"The trail hut parts can come from different trips. At Sill the player kept four earlier panels, bought the other seven and a door, then took them back to camp. Buying an assembled list and saving custom layouts remain open. This work adds no new freight permissions.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"I had four walls and 9 lb free. The counter offered a door but no panels. I can now order seven individual walls and that door, or sell a couple of unused spares. The shop shows the requested weight. One extra pound let me edit without payment. A trip back to camp found an older save could offer only four of eleven for building. The panel price now loads in the same order on old and new pieces. A changed selection drops the affected group and leaves the rest to review."
}
for f,txt in files.items():
 s=f.read_text();needle='## December 17 · Buying shelter parts separately'
 assert s.count(needle)==1
 link=('../' if f==h else '')+'Verification/MachineSystems/HousingPanelsOrder20261217/README.md'
 s=s.replace(needle,'## December 17 · Buying the missing walls\n\n'+txt+' [Orders and return to camp]('+link+').\n\n'+needle)
 if f==h:
  orig='The plan, door, awning and box sell separately. Ordering the walls, complete kits, drafting and saved custom layouts are open.'
  assert orig in s
  s=s.replace(orig, 'The drawing and every part sell separately. Custom quantities and a full hand-picked order worked in private play. Preset kits, drafting and saved custom layouts are open.')
 f.write_text(s)
with (Path(__file__).parent/'all').open('w') as out:
 out.write((Path(__file__).parent/'owned').read_text())
 for f in list(files)+sorted((d/'Verification/MachineSystems/HousingPanelsOrder20261217').iterdir()):print(f,file=out)
