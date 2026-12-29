from pathlib import Path
import json,shutil,xml.etree.ElementTree as ET
from field import read
r=Path(__file__).resolve().parent
repo=Path.cwd();out=repo/'Docs/Verification/MachineSystems'/r.name
def native(label):
 root=ET.parse(r/(label+'.xml')).getroot()
 return {k:int(root.get(k)) for k in ('total','passed','failed','skipped','inconclusive')}
def state(st):
 a=read(r/st); entries=a['entries']; f=a['field_ref']
 def item(id):
  i,bp,part=next(row for row in entries.values() if row[0]==id)
  owner=f(part,'InInventory')
  return dict(blueprint=bp,id=i,owner=entries[owner][0] if owner in entries else None,rented=b'CavesOfOoo.Core.RentalPart,' in part)
 return dict(tick=a['metadata']['Turn'],hp=a['metadata']['HPSummary'],zone=a['metadata']['ActiveZoneID'],position=a['cells'][a['pid']],ink=f(a['player'],'Ink'),drams=f(a['player'],'Drams'),sieve=item('95219'),satchel=item('52775'))
def write():
 counts={k:native(k) for k in ['red','quote-red','final']}
 assert counts['red']['total']==18 and counts['red']['failed']==17
 assert counts['quote-red']['failed']==2 and counts['quote-red']['total']==2
 final=counts['final'];assert final['total']>100 and final['passed']==final['total'],final
 states={k:state(k) for k in ['bought-satchel','sill-packed','tally-counter','ordinary-withdraw-withdrawn','ordinary-withdraw-continued','packed-direct-continued','packed-talk-continued','sill-counter','old-sill-unpaid','sill-talk-continued','exact-tally-continued']}
 before=states['tally-counter'];direct=states['packed-direct-continued'];talk=states['packed-talk-continued'];sill=states['sill-talk-continued']
 for v,desk in [(direct,'95125'),(talk,'95125'),(sill,'52910')]:
  assert v['ink']==42 and v['drams']==620 and v['sieve']['owner']==desk and not v['sieve']['rented'] and v['satchel']['owner']=='2703'
 assert before['sieve']['owner']=='52775' and before['sieve']['rented'] and states['ordinary-withdraw-continued']['tick']==direct['tick']
 assert states['exact-tally-continued']==talk
 compat=json.loads((r/'exact-save-compatibility.json').read_text())
 out.mkdir(exist_ok=True)
 data=dict(native=counts,matched_starts_and_results=states,current_traveler=dict(tick=compat['tick'],hp=compat['hp'],carried_entries=len(compat['inventory']),drams=compat['drams'],tempered=compat['tempered']),original_files=json.loads((r/'production-before.json').read_text()))
 (out/'receipt.json').write_text(json.dumps(data,indent=2)+'\n')
 photos={'tally-before.png':'using-the-satchel/before-return.png','return-one-at-tally.png':'packed-direct/return-this-sieve.png','tally-rack-after-continue.png':'packed-direct-reload/sieve-on-rack.png','sill-return-refund.png':'sill-talk/tell-the-quartermaster.png'}
 for name,path in photos.items():shutil.copy2(r/path,out/name)
 (out/'README.md').write_text(f"""# Return a rental from a carried bag

A traveler borrowed a hand sieve at Tine for 7 Ink. In Sill they bought a field satchel from Nerrel Ternfold for 17 drams and packed the sieve. They walked four map squares south to Tally, then crossed town to Ossik Pennel’s counter. With the sieve still inside the bag, his old dialogue said “No loans to return.” His world menu also omitted the return. Taking the tool out first made the ordinary return available.

The same traveler can now use **C → (+3 Ink) return hand sieve**, or tell the quartermaster **I’m here to return a loan** and accept the refund shown. Three branches began at (11,4) with 39 Ink and 620 drams. Returning the packed sieve with C took {direct['tick']-before['tick']} ticks, the same as withdrawing it and then using C. Returning it through the conversation took {talk['tick']-before['tick']} ticks. Each branch left the original sieve 95219 on Ossik’s rack, raised Ink to 42 and kept satchel 52775 and all 620 drams. Fresh Continue retained each result. In each branch the rack offered a new rental for 8 Ink with 4 back.

In Sill, Brinna Wethand’s old offer let the traveler say “Here you are” and kept the packed loan unpaid. The new dialogue showed the 3 Ink refund before taking it. From (9,6), that branch left the same original sieve with Brinna at tick {sill['tick']}. A fresh Continue retained the refund and the receiving quartermaster. The different towns were tested on separate branches of the same journey. The satchel purchase, loan, travel and counter visits used normal game actions in a private copy.

The native catalog checked the three loaner weapons, two loan grimoires, hand sieve, scraper and cast net across a field satchel, packed camp box and packed base chest. It also checked a second currency notification changing another loan’s terms or container during a bulk return. The settled first loan stayed returned while the second waited for a new quote. Seventeen of 18 cases exposed the original gap and both later notification cases reproduced on the first implementation. All {final['passed']} final focused cases passed. The final private Mac replayed Ossik’s dialogue after a further check for an unaffordable wallet credit. Sieve repayment is the live example. The other loan types, two larger vessels and callback cases were covered in native tests.

A separate copy of the current save continued and resaved at tick {compat['tick']} with {compat['hp']} HP, {compat['drams']} drams, {len(compat['inventory'])} carried entries and the three stored effects on the short sword. Four original save files matched their starting hashes. Screens show the menus. The saved state records the owners, refund and time.

[Old response](tally-before.png) · [Return one from the satchel](return-one-at-tally.png) · [Tally’s rack after Continue](tally-rack-after-continue.png) · [Sill’s refund](sill-return-refund.png) · [Recorded results](receipt.json)
""")
 docs={'MACHINE-SYSTEMS-EXECUTION-PLAN.md':f"**December 14 — Return a packed rental.** Ossik at Tally and Brinna at Sill each accepted the original sieve from a purchased satchel. The refund was 3 Ink at both desks and survived Continue. All {final['passed']} focused native checks passed.",'MACHINE-SYSTEMS-DESIGN.md':'**Return the tool from the bag that holds it.** A matching counter can take a specific rental from accessible carried storage. The original deposit decides the refund and the receiving rack keeps the tool. A changed offer needs a fresh choice.','WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':'**Second pass — Return field tools along the journey.** Borrow a sieve in Tine, pack it for travel and return it at Tally or Sill. The traveler can choose a convenient counter without unpacking the bag.'}
 link=' [Counter playtest](Verification/MachineSystems/'+r.name+'/README.md)\n\n'
 for name,text in docs.items():
  p=repo/'Docs'/name;s=p.read_text();assert text not in s;p.write_text(text+link+s)
 p=repo/'Docs/PLAYER-ACTION-AUDIT-PLAN.md';s=p.read_text();k=s.index('## Eat reachable food');p.write_text(s[:k]+"## Return a loan from a bag\n\nPack an actual rented tool, visit a matching counter and compare the refund to withdrawing it first. Check which original item the local rack has after Continue. Include changed prices, moved bags, library shelves and an unrelated keeper."+link+s[k:])
 (r/'commit-files').write_text((r/'owned').read_text()+'\n'.join('Docs/'+x for x in [*docs,'PLAYER-ACTION-AUDIT-PLAN.md'])+'\n'+'\n'.join(str(p.relative_to(repo)) for p in sorted(out.iterdir()))+'\n')
if __name__=='__main__':write()
