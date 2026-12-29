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

