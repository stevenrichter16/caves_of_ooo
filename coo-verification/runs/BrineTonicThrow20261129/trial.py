import hashlib
import shutil
from caravan_helpers import back_out
from caravan_media import snap
from play_helpers import *
from start import start
from wild import stop

ZONE='Overworld.15.8.0'
TARGET=(32,20)

def open_throw():
    keys('I')
    for _ in range(7):
        view=call('pack-cursor')
        if view['panel']==1:
            break
        keys('Tab')
    assert view['panel']==1,view
    rows=[n for n,e in enumerate(view['rows']) if e['id']]
    target=next(n for n in rows if view['rows'][n]['id']=='23322')
    i=rows.index(target)-rows.index(view['cursor'])
    if i:
        keys(*(['DownArrow' if i>0 else 'UpArrow']*abs(i)))
    keys('Enter')
    menu=call('pack-cursor','tonic-item-menu')
    assert menu['rows'][menu['cursor']]['id']=='23322',menu
    i=next(n for n,row in enumerate(menu['actions']) if row['command'].lower()=='throw')-menu['popupCursor']
    if i:
        keys(*(['DownArrow' if i>0 else 'UpArrow']*abs(i)))
    keys('Enter')

def normalised(s):
    return {k:s[k] for k in ('zone','x','y','tick','hp','tonic','form','pool','film','area')}

def save():
    keys('F5')
    fork=json.loads((ROOT/'tonic-fork.json').read_text())['data']['result']
    slot=Path(fork['target'])
    data=json.loads((ROOT/'committed-throw.json').read_text())['data']['result']
    for _ in range(24):
        try:
            if json.loads((slot/'Quick.json').read_text())['Turn']==data['tick']:
                break
        except (OSError,ValueError):
            pass
        time.sleep(.25)
    else:
        raise RuntimeError('Private F5 was not committed')
    out=ROOT/'archives'/'AfterThrow'/slot.name
    out.mkdir(parents=True,exist_ok=True)
    pins={}
    for f in slot.glob('Quick.*'):
        shutil.copy2(f,out/f.name)
        pins[f.name]=hashlib.sha256(f.read_bytes()).hexdigest()
    assert len(pins)==4
    (ROOT/'post-throw-archive.json').write_text(json.dumps({'path':str(out),'files':pins},indent=2)+'\n')
    (ROOT/'fork-after.cs').write_text((ROOT/'fork-tonic.cs').read_text().replace(fork['checkpoint'],str(out)))

def field():
    start('fork-tonic','tonic-fork',ZONE)
    before=call('throw-state','before-stand-off')
    assert (before['x'],before['y'],before['tick'],before['hp'])==(33,19,6860,42),before
    assert before['tonic'] and 'Acidic' in before['tonic'] and 'Electrified' in before['tonic'],before
    assert before['dryEast'],before
    keys('RightArrow')
    stand=call('throw-state','dry-stand-off')
    assert (stand['x'],stand['y'],stand['tick'])==(34,19,6870),stand
    assert stand['hp']==before['hp']
    open_throw()
    cursor=call('throw-state')
    assert cursor['aim'],cursor
    if not cursor['aim']['ThrowGroundAim']:
        keys('Tab')
    d=(TARGET[0]-cursor['aim']['X'],TARGET[1]-cursor['aim']['Y'])
    inputs=['LeftArrow' if d[0]<0 else 'RightArrow']*abs(d[0])+['UpArrow' if d[1]<0 else 'DownArrow']*abs(d[1])
    if inputs:
        keys(*inputs)
    aim=call('throw-state','exact-aim')
    assert aim['tick']==stand['tick'] and aim['hp']==42 and aim['tonic']==stand['tonic'],aim
    preview=aim['aim']
    assert preview['ThrowGroundAim'] and not preview['Uncertain'] and preview['burst']==list(TARGET),preview
    assert [stand['x'],stand['y']] not in preview['splash'] and len(preview['splash'])>0,preview
    snap('01-safe-brine-throw-preview')
    keys('Enter')
    after=call('throw-state','committed-throw')
    assert after['tonic'] is None and after['tick']==6880,after
    assert after['pool']==stand['pool'],(stand,after)
    assert after['film'] and sum(x['units'] for x in after['film'])<=9,after
    assert all(x['liquid']=='acid' and 0<x['RemainingRounds']<=6 for x in after['film']),after
    save()
    print('Brine throw committed', after['hp'], 'HP',len(after['film']),'film cells',[(x['x'],x['y'],x['charge']) for x in after['area'] if x['charge']],flush=True)

def verify_continue():
    start('fork-after','post-throw-fork',ZONE)
    landed=json.loads((ROOT/'committed-throw.json').read_text())['data']['result']
    restored=call('throw-state','fresh-continue')
    assert normalised(restored)==normalised(landed),(normalised(landed),normalised(restored))
    print('Fresh Continue matches exact shot and pool.',flush=True)

if __name__=='__main__':
    for f in (field,verify_continue):
        try:
            f()
        finally:
            stop()
