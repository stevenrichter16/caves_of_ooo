from pathlib import Path
d=Path('Docs'); h=d/'DesignLab/HOUSING-DELIVERY.md'
files={
 h:"At a provisioner, choose **Order parts** on a trail hut plan in either column. Enter on the drawing still buys or sells the paper. **Missing from pack** counts loose pieces you carry. It cannot see what you built elsewhere. **Full set** asks for another hut. Compare new stock, cost and load. Choose **Edit order** to change quantities or offer goods. Click the minus beside a marked row or press Left to leave off a piece. Review the offer before paying. A partial order leaves the gaps shown in the preview.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"The plan on either side of trade can now prepare a physical order. In Sill, four carried panels left 320 drams and 37 lb to buy. Keeping the box and awning off the order brought it down to 70 and 9 lb. A full set and a partial restock were separate choices. Five purchases kept both parties’ items and money after fresh Continue. No new public app. Next compare the trail hut to a smaller working shelter at a real rock wall. Keep the exact stock, quote and open-floor checks. Drafting, in-world placement guidance, visitor access and commissioned work remain open.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"A drawing supplies requirements and suggested quantities. Ordinary stock, shared eligibility checks, the editable offer and the transaction own every item and price. Buying never creates an installed building, transfers a drawing by default or reads a distant site. Keep the player’s substitutions explicit. A room’s function still comes from its pieces. This advances housing only. No change to the twelve machine dependencies or their acceptance.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"The same physical parts can be brought along, bought individually or ordered from a drawing. The traveler can save cash and weight by deferring the box and awning, keep four panels as spares by buying a full set, or offer personal goods. The workbench itself was the most valuable item in the even exchange. This makes giving it up a consequential choice for a future workshop. No porter access or machine production follows from a purchase.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"I have four panels and a trail hut drawing. Can the seller price the rest without adding another plan? Previously I had to read the list, remember counts and assemble the deal by hand. **Order parts** now opens an optional pack comparison. With just 9 lb free the player removed the box and cloth by mouse and bought the door and seven panels. An even exchange kept two drams but cost a bench, sheaf and grimoire. Confirmations list both sides, page through long offers and refuse a changed payment. A room back at camp remains outside the count."
}
for f,txt in files.items():
 s=f.read_text();needle='## December 17 · Buying the missing walls'
 assert s.count(needle)==1 and '## December 17 · Order parts from a drawing' not in s
 link=('../' if f==h else '')+'Verification/MachineSystems/HousingKitOffer20261217/README.md'
 s=s.replace(needle,'## December 17 · Order parts from a drawing\n\n'+txt+' [Trade screens and save checks]('+link+').\n\n'+needle)
 if f==h:
  orig='Custom quantities and a full hand-picked order worked in private play. Preset kits, drafting and saved custom layouts are open.'
  assert orig in s
  s=s.replace(orig,'The trail hut now has editable missing-part and full-set orders. A second design, placement aids, drafting and saved custom layouts remain open.')
 f.write_text(s)
with (Path(__file__).parent/'all').open('w') as out:
 out.write((Path(__file__).parent/'owned').read_text())
 for f in list(files)+sorted((d/'Verification/MachineSystems/HousingKitOffer20261217').iterdir()):print(f,file=out)
