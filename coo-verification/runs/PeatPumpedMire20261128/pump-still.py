from work import *
from clay_prep_entry import pick_torch, count_clay

def patch(s,x,y):
    return next(p for p in s['patches'] if (p['x'],p['y'])==(x,y))

def volume(s, id): return next((o['volume'] for o in s['objects'] if o['ID']==id),0)

def settled_name(o):return o['liquid']=='oil' and o['volume']==1

if __name__=='__main__':
    start=state('before-pump-approach')
    assert start['zone']=='Overworld.17.7.0' and obj(start,FLASK)['volume']==0,start
    pump=next(o['ID'] for o in start['objects'] if o['BlueprintName']=='HandPump' and o['held']==start['actor'])
    walk(53,2,'pump-stance')
    menu=work(53,3,'exact-inlet-menu')
    from_before=state('before-stroke')
    command='PumpLiquid|15136|54|2|'
    offer=seek(menu,by_prefix(command))
    assert 'Fill a compatible flask at the outlet' in offer['Hint'],offer
    current=call('world-actions')
    assert current['selected']==offer['Display']
    snap('01-pump-outlet-cue');keys('Enter')
    moved=state('stroke-paid')
    assert moved['tick']==from_before['tick']+10,moved
    assert not patch(moved,53,3)['mire'] and patch(moved,54,2)['mire'],moved
    output=next(o for o in moved['objects'] if (o['x'],o['y'])==(54,2) and o['liquid']=='bog-mire')
    assert output['volume']==12 and output['ID'] not in ('15135','15136'),moved
    assert volume(moved,'15136')==0 and volume(moved,'15135')==12 and volume(moved,FLASK)==0,moved
    menu=work(54,2,'output-fill-menu')
    fill=choose(menu,'FillLiquidVessel|'+output['ID']+'|bog-mire','02-outlet-fill-preview')
    assert fill['Hint']=='Draw 12 bog mire. 0 left in the source.',fill
    drawn=state('outlet-filled-and-retired')
    assert drawn['tick']==moved['tick']+10 and (drawn['x'],drawn['y'])==(53,2),drawn
    assert volume(drawn,FLASK)==12 and volume(drawn,output['ID'])==0 and volume(drawn,'15135')==12,drawn
    assert not patch(drawn,54,2)['mire'] and not patch(drawn,53,3)['mire'],drawn
    keys('DownArrow')
    crossed=state('cleared-shortcut-crossed')
    assert (crossed['x'],crossed['y'])==(53,3) and not patch(crossed,53,3)['mire'],crossed
    keys('DownArrow')
    assert (state()['x'],state()['y'])==(53,4)
    menu=work(54,5,'dry-still-placement')
    choose(menu,lambda r:r['Command'].startswith('SetDown|') and r['Command'].endswith('|'+KIT))
    pack_action(TORCH,'drop','pumped-stock-heat-torch-actions')
    ready=state('pumped-stock-pre-bake')
    assert obj(ready,TORCH)['flame'] and obj(ready,TORCH)['held'] is None and obj(ready,TORCH)['fuel']>15,ready
    menu=aims(work(54,5,'pumped-mire-ready'),KIT,'BakeClay|9873|12')
    choose(menu,'BakeClay|9873|12','03-pumped-mire-clay')
    baked=state('pumped-mire-clay-paid')
    assert volume(baked,FLASK)==4 and count_clay(baked)==1,baked
    menu=aims(work(54,5,'pumped-residue-menu'),KIT,'SettleLiquid|oil|9873|4')
    choose(menu,'SettleLiquid|oil|9873|4','04-residue-oil')
    settled=state('pumped-mire-oil-paid')
    assert settled_name(obj(settled,FLASK)) and count_clay(settled)==1 and volume(settled,'15135')==12
    assert not patch(settled,53,3)['mire'] and not patch(settled,54,2)['mire']
    assert obj(settled,pump)['held']==settled['actor']
    keep('SettledPumpedMire')
    print('Pumped, crossed, recovered, baked and settled',settled['tick'],settled['hp'],output['ID'],flush=True)
