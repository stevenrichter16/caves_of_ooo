from pathlib import Path
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
files={
h:"Ask a provisioner about the **workroom plan**. Choose **Order parts** on the shop’s drawing or your own. Bring four wall panels if you want to finish with one standard delivery. A new 5 by 5 workshop takes 15 panels, a door, a box and a bench, 51 lb empty. A 22 lb bench only arrives if the provisioner has room after the usual supplies. You can also bring yours or try a tinker. Buy the drawing separately to read it in your pack.\n\nFor a north door, keep a clear path down the middle. Put the box west of center and the bench one step south of center. You can leave an extra box beside the door for finished tools. Check for overhead cover separately. If you already have a trail hut, try using the remaining square for a bench before spending anything on a new room.",
d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"Private Sill trial on an existing world with controlled money and carry limit. Bought a physical bench, door, box and eleven panels. Used four earlier panels to finish a north workroom beside the previous east hut. Resumed after ten new panels. Returned through both doors, moved a spike and clay, made a condenser from the new box, reloaded and walked back out with the tool. A separate branch put the traveler’s existing bench in the trail hut and made the same tool with fewer steps. Next, compare a plan against a chosen site without treating the pack count as installed progress. Keep public packaging for a coherent milestone.",
d/'MACHINE-SYSTEMS-DESIGN.md':"Each shelter drawing supplies its own relative layout. Its parts list, pack weight, two entrance orientations and editable order agree. Quote new, available fixtures only. A provisioner may carry one extra bench after ordinary stock, the heaviest rotating pair and the hut panels fit. A field room grants no crafting access on its own. The carried bench and the purchased one both worked with the same box recipe. Workshop construction and porter permission remain separate.",
d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"A second drawing now links real bench supply to workshop construction and processing. The 5 by 5 workroom leaves room for a second box. A 4 by 4 trail hut with a bench still made the same condenser. Old and new pieces worked together after a mid-build Continue. Drafting, adapted site guidance, permitted worker visits and commissions remain open.",
d/'PLAYER-ACTION-AUDIT-PLAN.md':"Can I bring my own bench or buy one with the other workshop parts? The original drawing described only a trail hut. A second drawing now orders just the parts the player lacks. Sill asked 189 drams with the bench and four panels in hand, 461 with four panels alone. A full new set was four panels short. The first reading split the drawing at the bench. Both complete layouts now come before the building advice. Existing shelter, paper-free purchases and outdoor work remain practical."
}
out=Path(__file__).parent
proof=d/'Verification/MachineSystems/HousingBenchPlan20261217'
for f,txt in files.items():
 s=f.read_text();needle='## December 17 · Workshop output'
 assert s.count(needle)==1 and '## December 17 · The workroom plan' not in s
 link=('../' if f==h else '')+'Verification/MachineSystems/HousingBenchPlan20261217/README.md'
 s=s.replace(needle,'## December 17 · The workroom plan\n\n'+txt+' [Workroom plan and play evidence]('+link+').\n\n'+needle)
 if f==h:
  a='One layout built by hand in two orientations. The drawing and every part sell separately. The trail hut now has editable missing-part and full-set orders. A second design, placement aids, drafting and saved custom layouts remain open.'
  assert s.count(a)==1
  s=s.replace(a,'Both drawings and their parts are for sale. The trail hut and workroom were built by hand and revisited. Placement aids, drafting and saved custom layouts remain open.')
 f.write_text(s)
with (out/'all').open('w') as target:
 target.write((out/'owned').read_text())
 for f in list(files)+sorted(proof.iterdir()): print(f,file=target)
