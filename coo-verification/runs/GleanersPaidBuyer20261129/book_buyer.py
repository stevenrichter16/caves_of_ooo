from play_helpers import *
from caravan_helpers import choose,back_out
import shutil

def state(name):
    s=call('buyer-state',name)
    print(name,{k:s[k] for k in ('tick','x','y','hp','bx','by','phase','Budget','Escrow','Payout','drams','cargo','holder','contained','Note','publicPhase','wellReady')},flush=True)
    return s

def marker(direction, target, receipt):
    keys('C',direction)
    m=call('world-actions'); keys_before={row['Command'] for row in m['rows']}
    if not any(cmd.startswith(('GleanersClay','steward-unavailable','LocalPorter')) for cmd in keys_before):
        if 'PickCell' in keys_before: choose(m,'PickCell'); m=call('world-actions')
        command=f'PickTarget:{target}'
        if any(row['Command']==command for row in m['rows']): choose(m,command)
    return call('world-actions',receipt)

def capture(name):
    call('capture');time.sleep(.55);shutil.copyfile(ROOT/'screens/current.png',ROOT/f'screens/{name}.png')

def archive(name):
    keys('F5');time.sleep(.65)
    subprocess.run([sys.executable,'archive.py',name,'fork-receipt.json','c6079358f8fc4e4d83fd8416612932e3'],check=True,capture_output=True)

if __name__=='__main__':
    s=state('start-before-packing')
    assert s['tick']==1060 and s['contained']==[] and s['phase']=='Open' and s['Budget']==16,s
    fish=next(item for item in s['inventory'] if item['BlueprintName'] in {'FireClay','PreparedLiningClay'} and item['count']==1)
    keys('I'); view=call('pack-cursor')
    for _ in range(5):
        if view['panel']==1: break
        keys('Tab'); view=call('pack-cursor')
    assert view['panel']==1,view
    keys('Slash','C','L','A','Y','Enter');view=call('pack-cursor','clay-search-view')
    target=next(i for i,r in enumerate(view['rows']) if r['bp']==fish['BlueprintName'] and r.get('id',fish['ID'])==fish['ID'])
    delta=target-view['cursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter'); menu=call('pack-cursor','well-box-deposit-menu')
    target=next(i for i,r in enumerate(menu['actions']) if r['command']=='put_container' and 'sale box' in r['display'].lower())
    delta=target-menu['popupCursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter');back_out();packed=state('player-packed-sale-box')
    assert packed['contained']==[fish],packed
    m=marker('RightArrow',s['post'],'purchase-quote');print(m,flush=True)
    cmd=next(r['Command'] for r in m['rows'] if r['Command'].startswith('GleanersClayBook:') and not r['IsDisabled'])
    capture('01-funded-quote');choose(m,cmd);back_out()
    booked=state('intact-booked'); assert booked['phase']=='Collecting' and booked['Escrow']==16 and booked['drams']==s['drams'],booked
    archive('Booked')
