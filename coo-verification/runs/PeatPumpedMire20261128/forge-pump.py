from work import *
import re
def transit(x,y,keys_list,phase):
    if call('current')['zone']!='WorldMap': keys('LeftShift+Comma')
    assert call('current')['zone']=='WorldMap'
    if keys_list: keys(*keys_list)
    q=call('current',phase+'-atlas')
    assert (q['x'],q['y'])==(x,y),q
    keys('LeftShift+Period')
    return call('current',phase+'-arrived')

def market(label=None): return call('market-live',label)

def approach(id,label):
    for attempt in range(6):
        v=market()
        e=next(r for r in v['entities'] if r['ID']==id)
        delta=(e['X']-v['x'],e['Y']-v['y'])
        if delta in DIRECTIONS:return e
        for stop in e['stops']:
            try: walk(stop['X'],stop['Y'],f'{label}-{attempt}');break
            except RuntimeError as r:
                if 'no path' not in str(r):raise
    raise RuntimeError(('could not approach vendor',id,market()))

def trade(id,label):
    e=approach(id,label)
    choose(aims(work(e['X'],e['Y'],label+'-menu'),id,'Chat'),'Chat')
    for _ in range(4):
        dialogue=call('dialogue',label+'-conversation')
        choices=dialogue['choices']
        t=next((i for i,row in enumerate(choices) if 'trade' in row.lower()),None)
        if t is None:
            keys('Enter')
        else:
            keys('abcdefghilmnopqrstuvwxyz'[t].upper())
            if call('current')['mode']=='TradeOpen': break
    else: raise RuntimeError(('no trade',label,dialogue))
    view=call('trade-cursor')
    if not view['deal']: keys('D')
    assert call('trade-cursor')['deal']

def offer(identity,to_sell=False,blueprint=None):
    state=call('trade-cursor')
    selection=1 if to_sell else 0
    if selection!=state['panel']:keys('Tab');state=call('trade-cursor')
    side=state['pack' if to_sell else 'shop']
    cur=state['right' if to_sell else 'left']
    item=next((row for row in side if row['ID']==identity),None)
    if item is None: item=next(row for row in side if blueprint and row['BlueprintName']==blueprint)
    diff=item['i']-cur
    if diff:keys(*(['DownArrow' if diff>0 else 'UpArrow']*abs(diff)))
    keys('Enter')
    return item

def net(v):
    s=v['summary']
    if m:=re.search(r'You pay (\d+) drams?',s): return int(m[1])
    if m:=re.search(r'You receive (\d+) drams?',s): return -int(m[1])
    if 'balance' in s.lower() or 'even' in s.lower(): return 0
    raise ValueError(s)

def approve():
    keys('O')
    assert call('trade-cursor')['confirm']
    keys('Y')
    back_out()

if __name__=='__main__':
    if call('current')['zone'] in ('Overworld.17.7.0','WorldMap'):
        view=call('current')
        route=[] if view['zone']=='WorldMap' and (view['x'],view['y'])==(40,13) else ['LeftArrow']*4+['B']*3
        a=transit(40,13,route,'to-sill')
        assert a['zone']=='Overworld.10.10.0',a
    o=market('sill-acquisition-entry')
    if not any(e['BlueprintName']=='CuredLeatherOffcut' for e in o['pack']):
        trade('9842','tanner')
        offer('9851',blueprint='CuredLeatherOffcut')
        for id in ('15130','15133','15126','15131'):
            if any(r['ID']==id for r in call('trade-cursor')['pack']):
                offer(id,True)
        q=call('trade-cursor','sill-offcut-and-salvage-quote')
        assert net(q)<=q['drams'],q
        approve()
        print('Offcut traded',q['summary'],flush=True)
        o=market('sill-offcut-paid')
    if not any(e['BlueprintName']=='IronSpikeComponent' for e in o['pack']):
        trade('10038','tinker')
        offer('10039',blueprint='IronSpikeComponent')
        q=call('trade-cursor','sill-spike-quote')
        assert net(q)<=q['drams'],q
        approve()
        print('Spike traded',q['summary'],flush=True)
        o=market('sill-spike-paid')
    binding=sum(e['units'] for e in o['pack'] if e['BlueprintName']=='LeatherBindingComponent')
    if binding<2:
        item=next(r['ID'] for r in o['pack'] if r['BlueprintName']=='CuredLeatherOffcut')
        pack_action(item,lambda r:r['command'].startswith('MaterialProcess|cut_binding|'),'binding-menu')
    e=approach('9855','sill-public-forge')
    input=next(r['ID'] for r in market('before-pump-forge')['pack'] if r['BlueprintName']=='IronSpikeComponent')
    pack_action(input,lambda r:r['command'].startswith('MaterialProcess|make_hand_pump|'),'pump-forge-menu')
    after=market('sill-pump-forged')
    assert any(e['BlueprintName']=='HandPump' for e in after['pack']),after
    print('Earned hand pump',next(e for e in after['pack'] if e['BlueprintName']=='HandPump'),flush=True)
    keep('HandPumpEarned')
    returned=transit(47,10,['U']*3+['RightArrow']*4,'return-to-peat')
    assert returned['zone']=='Overworld.17.7.0',returned
    keep('PumpAtPeat')
