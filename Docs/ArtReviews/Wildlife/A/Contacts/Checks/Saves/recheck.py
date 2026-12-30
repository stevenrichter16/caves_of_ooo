"""Offline audit of recorded Batch A slot and display evidence. Python 3.9+."""
import csv
import gzip
import hashlib
import io
import json
import re
from pathlib import Path

# Blueprint, zone, initial animal x and y, texture, texture crop, attack row
SITES = {
    'graze': ('ReedbackGrazer','11.8.0',63,16,'reedback-grazer',[0,0,16,24],23),
    'hunt': ('Furrowstalker','12.6.0',55,4,'wild_furrowstalker',[0,0,16,16],26),
    'pond': ('GinFrog','17.0.0',22,14,'Peat Works relief',[480,1656,16,24],28),
    'ward': ('Riverwarden','2.7.2',22,14,'wild_riverwarden',[0,0,16,16],30),
    'thorn': ('PrickleBrowGecko','2.3.0',42,11,'wild_pricklebrow_gecko',[0,0,16,16],31)
}
BASELINE = '92f30a11b678bcba8308e08b616c8778de9a5fc4'
SHA = re.compile('[a-f0-9]{64}')
COLUMNS = 'index us tick hp animalHP energy animalEnergy ready travelerTurn travelerOwner animalOwner texture crop matrix pose strikes'.split()
JOBS = {'local':['local'], 'paired':['local','cross'], 'full':['local','restart','cross']}
FILES = ('Evidence.json.gz','Saves.csv','Loads.csv','Other.csv','README.md','recheck.py')

def check(condition, message):
    if not condition:
        raise ValueError(message)

def sha(b):
    return hashlib.sha256(b).hexdigest()

def table(rows, fields=None):
    out = io.StringIO()
    writer = csv.DictWriter(out,fieldnames=fields or list(rows[0]),lineterminator='\n')
    writer.writeheader()
    writer.writerows(rows)
    return out.getvalue().encode('utf-8')

def identity(x):
    return len(x)==6 and all(abs(a-b)<.001 for a,b in zip(x,[1,0,0,0,1,0]))

def check_slot(slot):
    check(set(slot)=={'data','meta','version'} and slot['version']==9 and
          all(SHA.fullmatch(slot[k]) for k in ('data','meta')),'Invalid slot receipt')

def roles(r, before='animal', after='traveler'):
    return r['actor']==before and r['target']==after

def paid(site, src):
    species, zone, x, y, normal, crop, row = SITES[site]
    state = src['state']
    challenge = site in ('pond','thorn') and not src['quiet']
    check(src['resident']==(site!='thorn') and
          (state['species'],state['zone'],state['seed'],state['px'],state['py'],state['x'],state['y']) ==
          (species,'Overworld.'+zone,65,x-1,y,x+int(site=='graze'),y),'Wrong owner or location')
    check(state['hp']>0 and state['animalHP']>0 and state['energy']>=1000 and
          state['weapon']=='NaturalWeapon_fist' and state['passive']==(site in ('graze','pond','thorn')),
          'Checkpoint health, turn, weapon or disposition')
    attempt = src['removed']+1
    check(1<=attempt<=9 and (attempt==1 or site in ('pond','thorn')) and
          src['quiet']==(site=='graze' or attempt==9),'Unexpected attempt history')
    if src['quiet']:
        check(not state['target'] and not state['personal'] and
              (not state['hostile'] or (site=='graze' and state['goal']=='BoredGoal' and state['status']=='Wander')),
              'Invalid passive state')
    else:
        check(state['target'] and state['goalTarget'] and state['hostile'] and state['goal']=='KillGoal' and
              (not challenge or state['personal']) and state['facing']=='West','Hostility or goal lost')
    events = src['play']
    check(events[0]['kind']=='entry' and events[0]['tick']==3610 and roles(events[0]) and
          events[0]['hp']==src['initialHP'] and events[0]['amount']==src['initialAnimal'] and
          events[-1]['kind']=='checkpoint' and events[-1]['detail']==src['paint'] and
          (events[-1]['hp'],events[-1]['tick'])==(state['hp'],state['tick']),'Entry or checkpoint')
    check(all(a['frame']<=b['frame'] for a,b in zip(events,events[1:])) and
          events[0]['phase']=='setup' and events[-1]['phase']=='save' and
          all(r['phase']=='play' for r in events[1:-1]),'Play order')
    check(roles(events[-1]) and events[-1]['current']=='traveler' and not events[-1]['action'] and
          (src['quiet'] or events[-2]['frame']==events[-1]['frame']),'Late or unresolved checkpoint')
    check(sorted({r['attempt'] for r in events[1:-1]})==list(range(1,attempt+1)),'Missing attempt')
    for i in range(1,attempt):
        failed = [r for r in events if r['attempt']==i]
        check([r['detail'] for r in failed if r['kind']=='input']==['LT+LB east'] and
              any(r['detail']=='lethal' and r['target']=='animal' and r['kind']=='damage' for r in failed)
              and failed[-1]['kind']=='removed','Invalid pre-save removal')
    played = [r for r in events[1:-1] if r['attempt']==attempt]
    inputs = [r for r in played if r['kind']=='input']
    turns = [r for r in played if r['kind']=='settled']
    n = len(inputs)
    check((n==2 if site=='graze' else 1<=n<=6) and n==len(turns) and turns[-1]['amount']==state['animalHP']
          and state['tick']==3610+10*n and played[0]==inputs[0] and played[-1]==turns[-1],'Turn count')
    for i,(a,b) in enumerate(zip(inputs,turns)):
        check(a['detail']==('LT+LB east' if challenge and i==0 else 'Period') and
              (a['tick'],b['tick'],a['amount'])==(3610+10*i,3620+10*i,i+1) and a['current']==b['current']=='traveler'
              and roles(a,'traveler','animal') and roles(b) and played.index(a)<played.index(b) and
              (i==0 or played.index(turns[i-1])<played.index(a)),'Paid turn or order')
    swings = [r for r in played if r['kind']=='attack' and roles(r)]
    provoked = [r for r in played if r['kind']=='attack' and roles(r,'traveler','animal')]
    check(len(swings)==int(not src['quiet']) and len(provoked)==int(challenge),'Unexpected attack count')
    for r in swings:
        check(r['current']=='animal' and 3610<=r['tick']<=state['tick'] and r['action'] and
              any(s['kind']=='sound' and s['action']==r['action'] and s['detail'].startswith('Swing') and roles(s)
                  for s in played),'No matching animal swing')
    impact = sum(r['amount'] for r in played if r['kind']=='sound' and roles(r) and r['amount']>0)
    damage = sum(r['amount'] for r in played if r['kind']=='damage' and r['target']=='traveler')
    check(src['initialHP']-damage==state['hp'] and damage==src['damage'] and impact==src['impact'],'Damage receipts')
    check(src['paint'] in (normal,'Melee contact','wildlife_followthrough') and
          (src['paint']!='wildlife_followthrough' or
           (swings and src['poseRow']==row and src['paintCrop'][1:]==[(31-row)*32,32,32])),'Wrong checkpoint body')
    return dict(inputs=n,firstInput=inputs[0]['detail'],challenges=len(provoked),animalAttacks=len(swings),
                attackTick=swings[0]['tick'] if swings else '',checkpointTick=state['tick'],
                beforeHP=src['initialHP'],travelerHP=state['hp'],animalHP=state['animalHP'],
                impactHP=impact,totalLoss=damage,goal=state['goal'],paint=src['paint'],
                effectNames=' '.join(state['effects']),removed=src['removed'])

def held(site, source, load, phase, slot):
    state = source['state']
    normal, crop = SITES[site][4:6]
    check(load['phase']==phase and load['slot']==slot and load['replay']==0,'Wrong load slot or replay')
    check(load['firstState']==load['heldState']==source['stateSHA256'] and
          all(SHA.fullmatch(load[k]) for k in ('firstPNG','heldPNG')),'Checkpoint or screenshot mismatch')
    events = load['events']
    check([r['kind'] for r in events]==['load','first','held'] and
          all(r['phase']==phase and not r['action'] for r in events) and
          all(r['tick']==state['tick'] and r['current']=='traveler' and r['hp']==state['hp'] and roles(r)
              for r in events[1:]),'Replay or change during load')
    samples = load['samples']
    check(len(samples)>=8 and all(len(r)==len(COLUMNS) for r in samples),'Missing samples')
    if phase=='control':
        check(events[0]['frame']==source['play'][-1]['frame'],'Delay before local load')
    check(events[1]['frame']==events[0]['frame']+1 and events[-1]['frame']-events[1]['frame']==len(samples)-1,
          'Frame gap at reload')
    span = samples[-1][1]
    check(samples[0][1]==0 and span>=519999,'Short hold')
    prev = -1
    poses = 0
    for i,record in enumerate(samples):
        r = dict(zip(COLUMNS,record))
        check(r['index']==i and r['us']>=prev and all(r[k]==state[k] for k in ('tick','hp','animalHP','energy','animalEnergy')),
              'Frame gap, unpaid turn or wrong status')
        prev = r['us']
        check(all(r[k] for k in ('ready','travelerTurn','travelerOwner','animalOwner')) and
              r['texture']==normal and r['crop']==crop and r['strikes']==0,'Wrong body, owner or strike')
        if r['pose'] or not identity(r['matrix']):
            poses+=1
            check(site=='ward' and state['grip'] and 'GrappledEffect' in state['effects'],'Unexpected transform or pose')
    return dict(phase=phase,frames=len(samples),holdMs=span/1000,texture=normal,gripFrames=poses,
                replays=load['replay'],slotSHA256=slot['data'],metadataSHA256=slot['meta'],
                stateSHA256=load['heldState'])

def tables(doc):
    check(doc['screen']==[1280,800] and doc['columns']==COLUMNS and doc['baseline']=='ABaseSThree','Wrong setup')
    a,b = doc['baseline'],doc['candidate']
    check(re.fullmatch('AR[0-9]+',b) and set(doc['builds'])=={a,b} and
          doc['builds'][a]['revision']==BASELINE and
          re.fullmatch('[a-f0-9]{40}',doc['builds'][b]['revision']) and
          doc['builds'][b]['revision']!=BASELINE,'Wrong build pair')
    for k in ('BSave.cs','DPaid.cs'):
        check(doc['builds'][a][k]==doc['builds'][b][k] and SHA.fullmatch(doc['builds'][b][k]),'Observer mismatch')
    modes = JOBS[doc['mode']]
    saves, loads = [], []
    check(set(doc['sources'])=={a,b},'Missing build')
    for src,dst in ((a,b),(b,a)):
        check(set(doc['sources'][src])==set(SITES),'Missing site')
        for site, spec in SITES.items():
            owner = doc['sources'][src][site]
            slot = owner['fixture']
            check_slot(slot)
            check(SHA.fullmatch(owner['stateSHA256']) and owner['savedState']==owner['stateSHA256'] and
                  re.fullmatch(r'[0-9]{1,4}',owner['series']),'Unmatched source checkpoint')
            code = 'W%02d' % (1+list(SITES).index(site))
            common = dict(source=src,subject=code,species=spec[0],series=owner['series'])
            saves.append(dict(**common,resident=owner['resident'],zone=spec[1],startX=spec[2],startY=spec[3],
                              **paid(site,owner),saveVersion=slot['version'],slotSHA256=slot['data'],
                              metadataSHA256=slot['meta'],stateSHA256=owner['stateSHA256']))
            check(set(owner['runs'])==set(modes),'Incomplete load modes')
            for mode in modes:
                job = owner['runs'][mode]
                observer = dst if mode=='cross' else src
                check(job['reader']==observer and job['fixture']==slot and job['series']==owner['series']
                      and job['source']==src and job['site']==site,'Unexpected handoff route')
                phases = ['control'] if mode=='local' else ['import','reload']
                check(len(job['loads'])==len(phases),'Wrong load count')
                if mode!='local':
                    check_slot(job['resave'])
                    check(job['resavedState']==owner['stateSHA256'],'Resave changed state')
                if len(phases)==2:
                    check(job['loads'][0]['events'][-1]['frame']==job['loads'][1]['events'][0]['frame'],
                          'Delay between a held import and its reload')
                for phase,load in zip(phases,job['loads']):
                    summary = held(site,owner,load,phase,job['resave'] if phase=='reload' else slot)
                    loads.append(dict(**common,reader=observer,mode=mode,**summary))
    check(len({s['slotSHA256'] for s in saves})==len(saves),'Repeated source slot')
    extra=set()
    for rec in doc['other']:
        key=(rec['source'],rec['site'],rec['series'])
        check(key not in extra and re.fullmatch('[0-9]{1,4}',key[2]) and
              doc['sources'][key[0]][key[1]]['series']!=key[2],'Duplicate attempt')
        extra.add(key)
        if rec['status']=='Second input unsettled at tick 3630 before save':
            check(key==('AR4','pond','1') and rec['inputs']==rec['replies']==2 and rec['animalHP']=='','Unexpected unsettled result')
        elif rec['status']=='Sequence ended before save':
            check(1<=rec['inputs']<=6 and rec['replies']>=0 and rec['animalHP']>0,'Other attempt')
        else:
            check(rec['status']=='Extra verified source outside comparison' and
                  rec['inputs']==rec['replies']==rec['animalHP']=='','Unexpected other result')
    return {'Saves.csv':table(saves),'Loads.csv':table(loads),
            'Other.csv':table(doc['other'],'source site series status inputs replies animalHP'.split())}

def verify(folder):
    names = [f'{sha((folder/f).read_bytes())}  {f}' for f in FILES]
    check((folder/'SHA256.txt').read_text().splitlines()==names,'Digest mismatch')
    doc = json.loads(gzip.decompress((folder/'Evidence.json.gz').read_bytes()))
    for name,data in tables(doc).items():
        check(data==(folder/name).read_bytes(),name+' mismatch')
    rows = list(csv.DictReader((folder/'Loads.csv').read_text().splitlines()))
    print('Verified',len(rows),'version 9 loads and',sum(int(r['frames']) for r in rows),'display samples.')
    print('Rechecked exported evidence only. Raw saves and the Unity player remain private.')

if __name__=='__main__':
    verify(Path(__file__).resolve().parent)
