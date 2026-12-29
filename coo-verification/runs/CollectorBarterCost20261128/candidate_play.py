from contact import *

def select_pack(id,command,file):
    back_out(); keys('I','Tab')
    p=call('pack-cursor',file+'-pack')
    assert p['panel']==1,p
    items=[i for i,r in enumerate(p['rows']) if r['id'] is not None]
    index=next(i for i in items if p['rows'][i]['id']==id)
    d=items.index(index)-items.index(p['cursor'])
    if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
    keys('Enter')
    p=call('pack-cursor',file+'-choices')
    i=next(i for i,r in enumerate(p['actions']) if r['command']==command)
    delta=i-p['popupCursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter'); back_out()

mode=sys.argv[1]
if mode=='refusal':
    select_pack('2704','drop','set-food-down')
    v,s,b=menu('new-no-food-menu')
    st=call('collector-state','new-no-food-before')
    assert not any(p['food'] for p in st['pack']),st
    assert st['groundFood']==[{'ID':'2704','BlueprintName':'DriedMeat','n':2}],st
    target=next(i for i,r in enumerate(v['rows']) if r['IsDisabled'] and r['Command'].endswith('collector-needs-food'))
    cur=next(i for i,r in enumerate(v['rows']) if r['Display']==v['selected'])
    delta=target-cur
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    snap('01-needs-food')
    keys('Enter'); back_out()
    end=call('collector-state','new-no-food-after')
    assert {k:st[k] for k in st if k!='log'}=={k:end[k] for k in end if k!='log'},(st,end)
    print('No-food refusal left source and food at',st['tick'],flush=True)
elif mode=='paid':
    v,s,b=menu('new-paid-menu')
    quote=next(r for r in v['rows'] if r['Command'].startswith('BarterCollector|'))
    assert quote['Display']=='exchange one dried meat for cudgel',quote
    snap('02-one-food')
    choose(v,quote['Command'])
    end=call('collector-state','new-paid')
    assert any(x['ID']=='2704' and x['n']==1 for x in end['pack']) and any(x['ID']=='9897' and x['carriedBy']==end['player'] for x in end['pack']),end
    assert end['birds'][0]['phase']=='Stopped' and not end['birds'][0]['carriedItem'] and end['tick']==s['tick']+10,end
    back_out()
    b=end['birds'][0]
    delta=b['x']-end['x'],b['y']-end['y']
    if max(map(abs,delta))==1:
        keys('C')
        assert call('current')['mode']=='AwaitingTalkDirection'
        keys(moves[delta])
        v=call('world-actions','new-after-exchange')
        if any(row['Command']=='PickTarget:9891' for row in v['rows']):
            choose(v,'PickTarget:9891')
            v=call('world-actions','new-after-exchange-bird')
        assert not any('BarterCollector' in row['Command'] or row['Command'].endswith('collector-needs-food') for row in v['rows']),v
        back_out()
    keep('FinalBartered')
    print('Paid one item for the same carried cudgel at',end['tick'],flush=True)
elif mode=='fresh':
    end=call('collector-state','fresh-paid')
    before=json.loads((ROOT/'new-paid.json').read_text())['data']['result']
    for k in before:
        if k!='log': assert end[k]==before[k],(k,end[k],before[k])
    print('Fresh Continue kept the one meat, original cudgel and spent trade at',end['tick'],flush=True)
