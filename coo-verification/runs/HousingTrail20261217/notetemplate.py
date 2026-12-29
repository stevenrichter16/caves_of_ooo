from pathlib import Path
d=Path('Docs')
h=d/'DesignLab/HOUSING-DELIVERY.md'
ref='Verification/MachineSystems/HousingTrail20261217'
proof=d/ref
proof.mkdir(exist_ok=True)
entries={
 h:"A four-by-four trail hut leaves four squares inside. Put the box across from the door and the awning next to the box. Leave one clear step inside the door. The bench and awning can each go beside your standing box or chest when there is a visible working side. Check the preview if a square turns red.",
 d/'MACHINE-SYSTEMS-EXECUTION-PLAN.md':"The small hut works on grass in both tested orientations. The player halted at seven panels, continued building, closed the door, set the box down before the cloth, saved, returned, walked out and back, and took one perch. Keep the straight rear wall in one continuous pass. Establish a useful plan and a choice of real materials before enabling kit sales. Neither sale nor automated layout is delivered here.",
 d/'MACHINE-SYSTEMS-DESIGN.md':"The order of placing a walkable bench or awning and a solid box or chest should not decide whether they fit together. The new placement case requires visible, installed player storage, no competing obstruction, usable access and a visible approach. Storage still blocks movement and detours. The work square remains walkable. No change to contracts, custody, time, machine dependencies or saved data.",
 d/'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"Compact storage and working space can coexist in a four-by-four hut in either order. Eleven panels, one door, a camp box and a shade awning are sufficient on a clear patch. Two orientations passed manual placement. Still to prove are the purchase, local materials, plan tools, more layouts, worker access and actual jobs.",
 d/'PLAYER-ACTION-AUDIT-PLAN.md':"I should be able to pitch shade beside a loaded box without hauling the box away first. Before, placing the cloth first worked and reversing the order did not. With the same pieces and a visible working side the two orders now work. Native countercases include a second obstruction, no visible approach, locked or reserved storage, changing custody, heat and an occupied target. North and east doors both allowed a return trip and a one-fish withdrawal."
}
for f,entry in entries.items():
 s=f.read_text();mid='## December 17 · Which camp has supplies?'
 title='## December 17 · Room beside storage'
 assert title not in s and s.count(mid)==1
 link=('../' if f==h else '')+ref+'/README.md'
 para=title+'\n\n'+entry+' [Trial hut]('+link+').\n\n'
 s=s.replace(mid,para+mid)
 if f==h:
  s=s.replace('change the plan. | Planned |','change the plan. | Trial hut assembled by hand in two orientations. Kit commerce and saved plans remain open. |')
 f.write_text(s)
