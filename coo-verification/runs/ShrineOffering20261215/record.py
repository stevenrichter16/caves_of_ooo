from pathlib import Path
import xml.etree.ElementTree as ET
w=Path(__file__).parent
r=ET.parse(w/'final.xml').getroot()
assert r.get('failed')=='0'
n=int(r.get('passed'))
assert n>900
p=Path('Docs/Verification/MachineSystems/ShrineOffering20261215/README.md')
t=p.read_text();assert 'focused Unity' not in t
p.write_text(t.replace('Candle and equipped variants have native coverage.',f'Candle and equipped variants have native coverage. All {n:,} focused Unity EditMode tests passed.'))
s=' [Play evidence](Verification/MachineSystems/ShrineOffering20261215/README.md)\n\n'
for name,h,b in [
('MACHINE-SYSTEMS-DESIGN','Start with the fire starter','A lit torch or wickrush candle, a dry striker and dry fire-moss can light a ready hearth directly from the item menu. Show the hearth and direction. Selecting the supply deliberately uses that exact supply, even if the traveler stands beside free heat.'),
('MACHINE-SYSTEMS-EXECUTION-PLAN','Cooking coals from the pack',f'Pack lighting reused the selected hearth action. Private visits spent one moss, one strike or no extra torch fuel. Continue preserved the coals for one cooked meal and the walk back. All {n:,} focused checks passed.'),
('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP','Keep the last moss for later','A traveler with one fire-moss and a lit torch could save the moss, light the cooking coals in one turn and make a meal after returning. A deliberate choice of moss still spends the moss. C keeps the option of nearby heat.')]:
 p=Path('Docs')/(name+'.md')
 t=p.read_text()
 assert t.startswith('## December 15') and 'ShrineOffering20261215' not in t
 p.write_text('## December 15 · '+h+'\n\n'+b+s+t)
p=Path('Docs/PLAYER-ACTION-AUDIT-PLAN.md');t=p.read_text()
i=t.index('## Next checks outdoors');j=t.index('## December 15 · A visible cost',i)
p.write_text(t[:i]+'## Next checks outdoors\n\n'+(w/'next-summary.txt').read_text().strip()+'''\n\n## December 15 · Use the fire starter already in hand

Light coals appears directly on a suitable carried supply at a visible cold hearth with fuel. Direction distinguishes nearby hearths. Choosing the torch saved the last moss. Choosing the flint took one strike even beside another hot fire. The same world choices are still available.'''+s+t[j:])
