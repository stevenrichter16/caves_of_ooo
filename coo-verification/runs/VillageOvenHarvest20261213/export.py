from pathlib import Path
import sys,json,hashlib,xml.etree.ElementTree as X,platform
r=Path(__file__).resolve().parent
out=Path('Docs/Verification/MachineSystems/VillageOvenHarvest20261213/observations.json')
inputs=json.loads((r/'pins.json').read_text())
assert all(hashlib.sha256(Path(p).read_bytes()).hexdigest()==v for p,v in inputs.items())
def snapshot(label):
 ns={'__name__':'snapshot'};sys.argv=['',str(r/label)]
 exec((r/'brief.py').read_text().split('print(source.name,')[0],ns)
 entries=ns['entries'];ref=ns['field_ref'];cells=ns['cells'];p=ns['player'];pid=ns['pid'];meta=ns['metadata']
 items=[]
 for k,(i,bp,data) in entries.items():
  owner=ref(data,'InInventory');who=entries.get(owner)
  if bp not in ('Hearthbulb','RoastedHearthbulb','OvenBuildersGuide','KnotflaxSeed','HearthbulbSeed','FireClay'):continue
  if not (owner==pid or (who and who[0]=='12553') or k in cells and bp=='Hearthbulb'):continue
  items.append({'id':i,'item':bp,'units':ref(data,'StackCount') or 1,'owner':who[0] if who else list(cells[k])})
 meal=None
 effect=p.rfind(b'PreparedMealEffect,')
 if effect>=0:
  block=p[effect:];i=block.index(b'PublicKeyToken=null')+len(b'PublicKeyToken=null')
  meal={'stat':'ColdResistance' if ns['string']('ColdResistance') in block else None,'duration':int.from_bytes(block[i:i+4],'little'),'bonus':ref(block,'Bonus'),'applied':ref(block,'AppliedBonus')}
 return {'tick':meta['Turn'],'zone':meta['ActiveZoneID'],'health':meta['HPSummary'],'player_drams':ref(p,'Drams'),'player_location':cells[pid],'items':items,'meal':meal}
def tests(p):
 d=X.parse(r/p);return {c.get('fullname'):c.get('result') for c in d.iter('test-case')}
before=tests('baseline-comparable.xml');after=tests('final-comparable.xml');assert before.keys()==after.keys()
names=['picked','single-at-farmer','traded','traded-reloaded','earned-at-oven','roasted','roasted-reloaded','pack-cooked','supper','supper-reloaded']
snaps={n:snapshot(n) for n in names}
assert snaps['supper-reloaded']['meal']=={'stat':'ColdResistance','duration':100,'bonus':20,'applied':20}
assert snaps['roasted']['items']==snaps['roasted-reloaded']['items'] and snaps['traded']['items']==snaps['traded-reloaded']['items']
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
xmls=['baseline-comparable.xml','final-comparable.xml']
files=['harvest/crop.labels.txt','harvest/agreed-barter.labels.txt','return-to-square/before-cook.labels.txt','release-cook/cook-at-rebuilt-oven.labels.txt','release-continue/roast-details.labels.txt']
data={'baseline':'0e99027f7','native_environment':'Unity 6000.3.4f1, Apple M5, macOS '+platform.mac_ver()[0], 'source_checkpoints_verified':len(inputs),'native':{'cases':len(after),'baseline_pass':list(before.values()).count('Passed'),'final_pass':list(after.values()).count('Passed'),'now_passing':[n for n in after if before[n]!=after[n]],'failed_on_both':[n for n in after if before[n]==after[n]=='Failed'],'raw_report_hashes':{f:sha(r/f) for f in xmls}},'play':snaps,'ordinary_input_receipts':{f:(r/f).read_text().splitlines() for f in files},'private_archive':str(r)}
out.write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n')
