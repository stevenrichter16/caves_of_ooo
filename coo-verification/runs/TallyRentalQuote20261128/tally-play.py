from play_helpers import *
from caravan_helpers import approach,use,reply,back_out,keep
from importlib.machinery import SourceFileLoader
import hashlib
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap

dagger_id='22542'
def state(label):
    s=call('tally-ledger',label)
    assert s['tick']==5480 and s['hp']==40,s
    print(label,'Ink',s['ink'],'rack',s['stock'],'loans',s['loans'],flush=True)
    return s

def open_talk():
    use(approach('tally-route'),'Chat')

def wares():
    reply("Show me what's on the rack")

def row(label, *parts):
    d=call('dialogue',label)
    assert any(all(piece.lower() in value.lower() for piece in parts) for value in d['choices']),d
    return d

def fork_saved(label):
    base=json.loads((ROOT/'source-pin.json').read_text())
    manifest=json.loads((ROOT/'archives'/label/'receipt.json').read_text())
    for name,digest in manifest['files'].items():
        assert hashlib.sha256((Path(manifest['archive'])/name).read_bytes()).hexdigest()==digest
    branch='fork-'+label
    (ROOT/(branch+'.cs')).write_text((ROOT/'fork-wayfarer.cs').read_text().replace(base['checkpoint'],manifest['archive']))
    subprocess.run([sys.executable,str(ROOT/'start-private.py'),branch],check=True)

def stop(label):
    call('stop',label+'-stop')
    await_ready(lambda s:not s['playing'] and s['root']==None,50)

phase=sys.argv[1]
if phase=='rent':
    s=state('quote-before')
    assert s['ink']==50 and s['loans']==[],s
    assert [item['cost'] for item in s['stock']]==[22,40,86],s
    open_talk(); wares()
    before=row('initial-rack-quote','Loaner longsword','86 Ink','43 back','short 36')
    row('initial-dagger-quote','Loaner dagger','22 Ink','11 back')
    snap('initial-rack-quote')
    reply('Loaner longsword')
    bad=state('after-short-refusal')
    assert bad==s,bad
    refusal=row('short-refusal-rows','Loaner longsword','short 36')
    assert any('You need 86 Ink' in entry['Text'] for entry in refusal['last']),refusal
    reply('Loaner dagger')
    rented=state('quote-rented')
    assert rented['ink']==28 and [l['id'] for l in rented['loans']]==[dagger_id] and rented['loans'][0]['paid']==22,rented
    assert all(i['id']!=dagger_id for i in rented['stock']),rented
    wares()
    row('rented-stock-row','Loaner dagger','out of stock')
    row('rented-short-row','Loaner spear','40 Ink','short 12')
    snap('rented-stock-row')
    back_out()
    keep('TallyQuotedRented')
    stop('quote-rent')
elif phase=='return':
    fork_saved('TallyQuotedRented')
    s=state('fresh-loan')
    assert s['ink']==28 and [l['id'] for l in s['loans']]==[dagger_id] and s['loans'][0]['paid']==22,s
    open_talk()
    reply("I'm here to return a weapon")
    row('return-quote-row','Return 1 loan','+11 Ink')
    snap('return-quote-row')
    reply('Return 1 loan')
    returned=state('quote-returned')
    assert returned['ink']==39 and returned['loans']==[] and sum(i['id']==dagger_id for i in returned['stock'])==1,returned
    back_out()
    keep('TallyQuotedReturned')
    stop('quote-return')
elif phase=='fresh':
    fork_saved('TallyQuotedReturned')
    s=state('fresh-return')
    assert s['ink']==39 and s['loans']==[] and sum(i['id']==dagger_id for i in s['stock'])==1,s
    open_talk(); wares()
    row('fresh-restocked-row','Loaner dagger','22 Ink','11 back')
    row('fresh-remaining-short-row','Loaner spear','40 Ink','short 1')
    snap('fresh-restocked-row')
    back_out()
    assert state('fresh-read-no-turn')==s
    stop('quote-fresh')
