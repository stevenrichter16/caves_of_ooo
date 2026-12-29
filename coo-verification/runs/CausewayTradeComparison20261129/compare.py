import subprocess, sys
from start import start
from work import *

def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda v:not v['playing'] and v['root'] is None,50)

def archive(branch,stage):
    keys('F5')
    subprocess.run([sys.executable,str(ROOT/'archive.py'),branch+stage,branch+'-fork.json'],check=True,capture_output=True)

def install(x,y):
    pred=lambda row:row['Command'].startswith('SetDown|') and row['Command'].endswith('|'+KIT)
    menu=work(x,y,'dry-still-menu')
    groups=[row for row in menu['rows'] if row['Command'].startswith('ToolGroup|') and any(word in row['Display'].lower() for word in ('down','place','set'))]
    if not any(pred(row) for row in menu['rows']) and groups:
        choose(menu,groups[0]['Command'])
        menu=call('world-actions','dry-still-group')
    choose(aims(menu,KIT,pred),pred)
    back_out()

def pick_torch():
    keys('G')
    if call('current')['mode']!='Normal':
        pick=call('pickup-state','torch-picker')
        target=next(i for i,row in enumerate(pick['items']) if row['ID']==TORCH)
        change=target-pick['cursor']
        if change: keys(*(['DownArrow' if change>0 else 'UpArrow']*abs(change)))
        keys('Enter')
        back_out()
    current=state()
    assert obj(current,TORCH)['held']==current['actor'],current

def production(branch):
    intro=state(branch+'-outcome')
    oldclay=[o for o in intro['objects'] if o['BlueprintName']=='FireClay' and o['held']==intro['actor']]
    assert not oldclay and obj(intro,FLASK)['volume']==0 and len([o for o in intro['objects'] if o['BlueprintName']=='FrogOil' and o['held']==intro['actor']])==(2 if branch=='covered' else 0),intro
    pool=(16,18) if branch=='quiet' else (15,18)
    if (intro['x'],intro['y'])!=(15,19):
        walk(15,19,branch+'-reach-flask')
    landing=state()
    source=next(o for o in landing['objects'] if (o['x'],o['y'])==pool and o['liquid']=='bog-mire' and o['volume']==20)
    q='FillLiquidVessel|'+source['ID']+'|bog-mire'
    choose(aims(work(*pool,branch+'-outlet-menu'),source['ID'],q),q)
    back_out()
    filled=state(branch+'-filled')
    assert obj(filled,FLASK)['volume']==12 and obj(filled,source['ID'])['volume']==8,filled
    walk(15,20,branch+'-dry-approach')
    install(16,21)
    s=state(branch+'-still-set')
    assert (obj(s,KIT)['x'],obj(s,KIT)['y'])==(16,21),s
    pack_action(TORCH,'drop',branch+'-drop-torch-row')
    heat=state(branch+'-grounded-flame')
    assert obj(heat,TORCH)['flame'] and obj(heat,TORCH)['held'] is None,heat
    q=f'BakeClay|{FLASK}|12'
    choose(aims(work(16,21,branch+'-bake-menu'),KIT,q),q,branch+'-one-bake')
    back_out()
    cooked=state(branch+'-bake-paid')
    clay=next(o for o in cooked['objects'] if o['BlueprintName']=='FireClay' and o['held']==cooked['actor'])
    assert clay['units']==1 and obj(cooked,FLASK)['volume']==4,cooked
    pred=by_prefix('TakeUp|')
    choose(aims(work(16,21,branch+'-pack-still-menu'),KIT,pred),pred)
    back_out()
    pick_torch()
    ready=state(branch+'-packed')
    assert obj(ready,KIT)['held']==ready['actor'] and ready['hp']>0 and obj(ready,FLASK)['volume']==4,ready
    archive(branch,'Baked')
    print(branch,'earned clay',clay['ID'],'HP',ready['hp'],'and time',ready['tick']-intro['tick'],flush=True)
    return clay['ID'], [o['ID'] for o in ready['objects'] if o['BlueprintName']=='FrogOil' and o['held']==ready['actor']]

def get_vendor(branch):
    keys('LeftShift+Comma')
    map=state(branch+'-atlas')
    assert (map['x'],map['y'],map['zone'])==(49,10,'WorldMap'),map
    keys('LeftArrow','LeftArrow','LeftArrow','LeftArrow','UpArrow')
    map=state(branch+'-sumphold-atlas')
    assert (map['x'],map['y'],map['zone'])==(45,9,'WorldMap'),map
    keys('LeftShift+Period')
    arrived=state(branch+'-sumphold-arrival')
    assert arrived['zone']=='Overworld.15.6.0',arrived
    vendor=next(e for e in arrived['merchants'] if 'Brinna' in e['name'])
    for turn in range(7):
        s=state(branch+'-merchant-scout-'+str(turn))
        vendor=next(e for e in s['merchants'] if e['ID']==vendor['ID'])
        if max(abs(vendor['x']-s['x']),abs(vendor['y']-s['y']))<=1:
            break
        g=call('grid')
        choices=[(vendor['x']-dx,vendor['y']-dy) for dx,dy in DIRECTIONS
                 if g['rows'][vendor['y']-dy][vendor['x']-dx] in '.@']
        x,y=min(choices,key=lambda q:max(abs(q[0]-s['x']),abs(q[1]-s['y'])))
        walk(x,y,branch+'-merchant-contact-'+str(turn))
    else:
        raise RuntimeError(('Brinna kept moving',vendor))
    archive(branch,'Market')
    choose(aims(work(vendor['x'],vendor['y'],branch+'-merchant-menu'),vendor['ID'],'Chat'),'Chat')
    d=call('dialogue',branch+'-merchant-dialogue')
    assert d['open'],d
    choice=next(i for i,t in enumerate(d['choices']) if 'trade' in t.lower())
    if choice: keys(*(['DownArrow']*choice))
    keys('Enter')
    t=call('trade-view',branch+'-entered-market')
    assert t['trade'] and t['vendor']['id']==vendor['ID'],t
    return s

def sell(id,label):
    s=call('trade-cursor')
    if s['panel']!=1:
        keys('Tab')
        s=call('trade-cursor')
    row=next(entry for entry in s['pack'] if entry['ID']==id)
    change=row['i']-s['right']
    if change: keys(*(['DownArrow' if change>0 else 'UpArrow']*abs(change)))
    selected=call('trade-cursor',label+'-selected')
    assert selected['right']==row['i'] and not selected['deal'],selected
    keys('Enter')
    q=call('trade-cursor',label+'-quote')
    assert q['confirm'],q
    snap(label)
    keys('Enter')
    completed=call('trade-cursor',label+'-paid')
    assert all(item['ID']!=id for item in completed['pack']) and completed['drams']>q['drams'],(q,completed)
    return completed['drams']-q['drams']

def run(branch):
    baked=(ROOT/'archives'/(branch+'Baked' )/'receipt.json').exists()
    suffix=branch+'-baked' if baked else branch
    start('fork-'+suffix,branch+'-fork','Overworld.19.7.0')
    if baked:
        packed=state(branch+'-resumed-baked')
        clay=next(o['ID'] for o in packed['objects'] if o['BlueprintName']=='FireClay' and o['held']==packed['actor'])
        oils=[o['ID'] for o in packed['objects'] if o['BlueprintName']=='FrogOil' and o['held']==packed['actor']]
    else:
        clay,oils=production(branch)
    s=get_vendor(branch)
    earned=sell(clay,branch+'-clay-sale')
    premium=[sell(oil,branch+'-oil-'+str(i+1)) for i,oil in enumerate(oils)]
    back_out()
    final=state(branch+'-after-market')
    assert final['drams']==s['drams']+earned+sum(premium),final
    archive(branch,'Sold')
    print(branch,'clay',earned,'loot premiums',premium,'HP',final['hp'],'at',final['tick'],flush=True)

if __name__=='__main__':
    for branch in (sys.argv[1:] or ['quiet','covered']):
        try:
            run(branch)
        finally:
            stop()
