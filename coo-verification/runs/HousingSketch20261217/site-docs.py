from pathlib import Path
d=Path("Docs")
h=d/"DesignLab/HOUSING-DELIVERY.md"
files={
h:"In your pack, select the drawing and choose **Try plan here**. Shift the outline with arrows or the D-pad. Rotate with Enter or A. Look at the outside step and compare **Here**, **Pack** and **Need**. For a new room, keep the doorway clear while putting up the walls. When changing a finished corner, work toward an open doorway so there is still a way around the next panel. Check each actual placement with C.",
d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"Private play in the clearing found ten panels already in place for north and east, nine for south. Moved the panel at the south doorway, resumed and completed the workshop with the same eight remaining parts. Rechecked all 18 installed pieces, walked out and back, and compared saved identities. 1,817 focused passes. Next, explain visible placement refusals, then support drafting from physical pieces. Custom plans and guest access remain open.",
d/'MACHINE-SYSTEMS-DESIGN.md':"The two drawings now use the same local rotation for reading and comparing the site. Only the chosen footprint and its outside step are inspected. Visible stone can offset wall demand without becoming owned stock. A temporary hazard keeps an installed part in the count. The plan authorizes no placement, path or visitor access. Shop orders and the ordinary pack list remain independent.",
d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"A traveler can now try a hut or workshop at the site. Changing the entrance revealed a reusable panel at the proposed door. Recovered it by hand, finished the same room and walked out the new way. This is a materials and visibility check. Route permission, automatic placement and custom drawings are separate work.",
d/'PLAYER-ACTION-AUDIT-PLAN.md':"Do I have to buy ten more walls when ten are standing here already? A fresh order still quotes a new kit. **Try plan here** on either drawing now checks visible matches, pack pieces and the step outside. At the same starting tick, north and east fit all ten. South left one panel in the doorway. Taking it up supplied the missing panel. The workshop was completed with no new purchase. The last corner required a detour and two temporary lifts."
}
out=Path(__file__).parent
proof=d/'Verification/MachineSystems/HousingSite20261217'
for f,txt in files.items():
 s=f.read_text();needle='## December 17 · The workroom plan'
 assert s.count(needle)==1 and '## December 17 · Try plan here' not in s
 link=('../' if f==h else '')+'Verification/MachineSystems/HousingSite20261217/README.md'
 s=s.replace(needle,'## December 17 · Try plan here\n\n'+txt+' [Site trial and screenshots]('+link+').\n\n'+needle)
 if f==h:
  a='Placement aids, drafting and saved custom layouts remain open.'
  assert s.count(a)==1
  s=s.replace(a,'The local preview helped refit the south entrance. Drafting and saved custom layouts remain open.')
 f.write_text(s)
(out/'all').write_text((out/'owned').read_text()+''.join(str(f)+'\n' for f in list(files)+sorted(proof.iterdir())))
