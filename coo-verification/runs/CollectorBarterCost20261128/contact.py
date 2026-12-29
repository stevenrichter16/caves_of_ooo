from play_helpers import *
from caravan_helpers import choose,back_out,moves,keep
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
def nearby():
    for i in range(5):
        s=call('collector-state')
        bird=next(b for b in s['birds'] if b['ID']=='9891')
        assert bird['visible'] and bird['phase']=='Carrying' and bird['carriedItem']=='9897' and s['hp']==40,s
        delta=bird['x']-s['x'],bird['y']-s['y']
        dist=max(map(abs,delta))
        if dist==1: return s,bird,delta
        # Let the bird walk to us when the last step could meet it head-on.
        keys('Period' if dist==2 else moves[tuple((d>0)-(d<0) for d in delta)])
    raise RuntimeError(('Did not get next to the bird',s))
def menu(label):
    back_out()
    s,b,delta=nearby()
    if max(map(abs,delta))!=1: raise RuntimeError((s,b))
    keys('C')
    assert call('current')['mode']=='AwaitingTalkDirection'
    try:
        keys(moves[delta])
    except RuntimeError:
        observed=call('current')['mode']
        if observed=='AwaitingTalkDirection': keys(moves[delta])
        elif observed!='WorldActionMenuOpen': raise
    v=call('world-actions',label)
    id='PickTarget:'+b['ID']
    if any(r['Command']==id for r in v['rows']):
        choose(v,id)
        v=call('world-actions',label+'-bird')
    assert v['mode']=='WorldActionMenuOpen',v
    return v,s,b
if __name__=='__main__':
    s,b,delta=nearby()
    call('collector-state','ordinary-ready-with-food')
    keep('BarterReady')
    v,s,b=menu('old-offer')
    quote=next(r for r in v['rows'] if r['Command'].startswith('BarterCollector|'))
    print('Old quote',quote,flush=True)
    snap('old-exchange')
    choose(v,quote['Command'])
    end=call('collector-state','old-paid')
    assert any(x['ID']=='2704' and x['n']==1 for x in end['pack']) and any(x['ID']=='9897' and x['carriedBy']==end['player'] for x in end['pack']),end
    assert end['birds'][0]['phase']=='Stopped' and end['tick']==s['tick']+10,end
    print('Native barter paid',s['tick'],end['tick'],end['pack'],flush=True)
    back_out()
    keep('OldBartered')
