from pathlib import Path
repo=Path('/Users/steven/caves-of-ooo')
run=Path(__file__).resolve().parent
root=repo/'Docs'
assert (run/'fresh-continue-after-rig-repair.json').is_file()
link='[Native Peat Works clay purchase](Verification/MachineSystems/PeatWorksPaidClay20261129/README.md)'
sections={
'MACHINE-SYSTEMS-EXECUTION-PLAN.md':f'''**Sell locally processed clay to Ressa — November 29, 2026, America/Chicago.**
The traveler baked and boxed one measure from the main cut. The original
cutter quoted 16 drams and walked the two-step shed route. Occupying the
landing kept the box, clay and funds in place through Continue. Moving
aside allowed collection, payout and ordinary repair with two measures.
This controlled replay retained earned materials and equipment, excluded
four pursuing animals and supplied an empty shed box. Next package this
playable set and qualify a paid route with live wildlife.
{link}

''',
'MACHINE-SYSTEMS-DESIGN.md':f'''**A camp still can supply one paid local repair.**
The saved Peat Works order reserves one compatible measure from the exact
planned box. Ressa checks both walking legs and loads at the recorded square.
Only pickup makes her finite 16-dram payment available. She returns with
both measures for ordinary Repair. The traveler can still repair directly.
The box keeps its identity. Work stock stays outside the cutter's retail
stock until the repair handoff or the bill closes. The shed trial qualifies
a local camping and logistics use. Full fractionating still acceptance,
repeated purchases and away collection remain open.
{link}

''',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':f'''**A portable still supplies an actual repair buyer for #21–27 and #41–45.**
At Peat Works the traveler boxed one compatible clay measure. Ressa held
16 drams while the exact landing was occupied, kept the booking through
Continue and collected it when the player moved. Her two returned measures
repaired the original rig through the ordinary action. The clear shed replay
used an additional empty box and excluded the four pursuers recorded during
the first attempt. Natural interruptions on a paid long route remain open.
{link}

'''}
for name, addition in sections.items():
    p=root/name;p.write_text(addition+p.read_text())
p=root/'SECURE-FIELD-SITES-AND-COLLECTION.md'
s=p.read_text();a='### Candidate production pickup at Peat Works\n\n';assert s.count(a)==1
s=s.replace(a,a+f'''**Finite shed pickup verified in controlled play.** Ressa buys one
compatible measure from the selected still's exact box for 16 drams. An
occupied landing pauses the same booking and keeps the escrow. She collects
only at the named square and leaves the box standing. The seller claims the
one payment from Ressa or the cutters' notice. If the traveler repairs the
rig independently after purchase, Ressa can keep the stock and the seller
still receives the payment. The earlier longer paths and the live pursuit
remain separate evidence. The short paid replay excluded the four pursuers.
{link}

''');p.write_text(s)
