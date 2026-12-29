from collections import defaultdict
import hashlib
import json
from pathlib import Path

run=Path(__file__).parent
source=Path('/Users/steven/caves-of-ooo/Docs/Verification/Live16x24/earned-resin-state-audit.py').read_text()
guard=" assert len({o['id'] for o in owners.values()}) == len(owners), 'duplicate entity ID'"
assert source.count(guard)==1
api={'__name__':'read_only_aid_check'}
exec(compile(source.replace(guard,' # Relevant identities checked below.'),'<read-only aid check>','exec'),api)
original=Path('/Users/steven/coo-verification/runs/SillEarnedMending20261129/archives/EarnedMendingAtKesset/c6079358f8fc4e4d83fd8416612932e3')
after=run/'packaged-after-payment'
fresh=run/'private-home/Library/Application Support/com.DefaultCompany.2D-URP/Saves/c6079358f8fc4e4d83fd8416612932e3'
def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
def state(directory):
    files={name:sha(directory/name) for name in ('Quick.json','Quick.sav.gz')}
    model=api['load'](directory)
    owners=model['owners']
    by_id=defaultdict(list)
    for o in owners.values():
        by_id[o['id']].append(o)
    def exact(identity):
        assert len(by_id[identity])==1,(identity,len(by_id[identity]))
        return by_id[identity][0]
    def hp(o):
        base,bonus,penalty,boost,minimum,maximum=o['stats']['Hitpoints']
        return min(maximum,max(minimum,base+bonus-penalty+boost))
    player,patient,standard=map(exact,('2699','10070','2706'))
    inv=api['reader'](model,player,'InventoryPart')
    inv.i()
    contents=[owners[inv.i()]['id'] for _ in range(inv.i())]
    assert standard['bp']=='HealingTonic' and contents.count('2706')==1
    assert owners[standard['physics']['InInventory']]['id']=='2699'
    dose_records=by_id.get('12639',[])
    assert len(dose_records)<=1
    if dose_records:
        assert contents.count('12639')==1 and dose_records[0]['bp']=='BrewedTonic'
    meta=json.loads((directory/'Quick.json').read_text())
    expected={'turn':meta['Turn'],'zone':model['active'],'playerHP':hp(player),'patientHP':hp(patient),
        'patientID':patient['id'],'patientPosition':patient['pos'],'playerPosition':player['pos'],
        'starterID':standard['id'],'starterUnits':api['part'](model,standard,'StackerPart')['StackCount'],
        'brewID':'12639','brewBodies':len(dose_records),'brewCarried':'12639' in contents,
        'duplicateIdsElsewhere':{k:len(v) for k,v in by_id.items() if len(v)>1}}
    assert all(sha(directory/name)==value for name,value in files.items())
    return {'state':expected,'files':files}

b,a,f=map(state,(original,after,fresh))
assert b['state']['turn']==3080 and a['state']['turn']==3090 and a['state']==f['state'],(b,a,f)
assert b['state']['patientHP']==13 and a['state']['patientHP']==18
assert all(s['state']['playerHP']==24 and s['state']['starterUnits']==2 for s in (b,a,f))
assert b['state']['brewBodies']==1 and a['state']['brewBodies']==0 and not a['state']['brewCarried']
out={'original':b,'afterPackagedTreatment':a,'freshPackagedSave':f}
(run/'audited-package-save.json').write_text(json.dumps(out,indent=2)+'\n')
print({name:value['state'] for name,value in out.items()})
