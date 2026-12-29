from wild import *

BENCH='14414'

def state(label):
    s=call('oil-state',label)
    print(label,s['tick'],s['player'],s['hp'],s['bench'],[(o['ID'],o['BlueprintName'],o['count']) for o in s['contents'] if o['BlueprintName'] in ('FrogOil','LampOil','Torch')],flush=True)
    assert s['bench']==BENCH and s['at']==[59,5],s
    return s

def view(label):
    menu=work(59,5,label)
    if menu['target']!=BENCH: menu=aims(menu,BENCH,lambda _:False)
    assert menu['target']==BENCH,menu
    return call('world-actions',label)

def baseline():
    start('fork-after','baseline-fork',ZONE)
    s=state('baseline-old-checkpoint')
    assert s['tick']==3620 and s['player']==[59,6],s
    view('baseline-original-menu')
    keys('X')
    shown=call('read-ui','baseline-old-reader')
    assert shown['subject']==BENCH and any('Cold-strain' in row for row in shown['lines']),shown
    back_out()

if __name__=='__main__' and sys.argv[1:] == ['baseline']:
    try: baseline()
    finally: stop()

PREFIX='StrainFrogOil|'
MISSING='Bring 2 frog-oil gourds. You have 0 ready.'
GAME_ID='9ba2c3d179134acc9f898addede41f94'

def count(s,blueprint):
    return sum(o['count'] for o in s['contents'] if o['BlueprintName']==blueprint)

def unchanged(before,after):
    assert {k:v for k,v in before.items() if k!='log'}=={k:v for k,v in after.items() if k!='log'},(before,after)

def section(r,name):
    return next(s for s in r['sections'] if s['Heading']==name)

def examine(label,expected):
    keys('X')
    overview=call('read-ui',label+'-overview')
    assert overview['open'] and overview['subject']==BENCH and overview['page']==0,overview
    text=' '.join(overview['lines'])
    essential=(f'{expected}/2 frog-oil gourds','No heat or fee','1 measure of lamp oil in one action','residue is discarded')
    assert all(needle in text for needle in essential),overview
    assert '25 fuel' not in text and 'cloth-lined' not in text,overview
    snap('01-strainer-how-to' if expected==2 else '03-strainer-missing-oil')
    keys('Tab')
    details=call('read-ui',label+'-details')
    note=section(details,'Use notes')
    flavor=section(details,'Description')
    assert note['DetailsOnly'] and flavor['DetailsOnly'],details
    assert '25 fuel' in note['Text'] and 'unlit torch' in note['Text'] and 'cloth-lined' in flavor['Text'],details
    if expected==2: snap('02-strainer-details')
    keys('Escape')
    assert call('read-ui',label+'-overview-restored')['lines']==overview['lines']
    back_out()

def no_stock():
    start('fork-after','empty-fork',ZONE)
    before=state('empty-before-reading')
    assert before['tick']==3620 and before['player']==[59,6] and count(before,'FrogOil')==0,before
    menu=view('empty-menu')
    assert menu['status'].count(MISSING)==1 and not any(r['Command'].startswith(PREFIX) for r in menu['rows']),menu
    examine('empty',0)
    unchanged(before,state('empty-after-reading'))

def keep(receipt,tick):
    keys('F5')
    isolation=json.loads((ROOT/(receipt+'.json')).read_text())['data']['result']
    source=Path(isolation['root'])/GAME_ID/'Quick.json'
    for _ in range(16):
        if json.loads(source.read_text())['Turn']==tick:break
        time.sleep(.25)
    assert json.loads(source.read_text())['Turn']==tick
    subprocess.run([sys.executable,'archive.py','EarnedOil',receipt+'.json',GAME_ID],check=True,capture_output=True)

def ready():
    start('fork-before','ready-fork',ZONE)
    start_state=state('ready-native-source')
    assert start_state['tick']==3240 and count(start_state,'FrogOil')==2,start_state
    for x,y in ((60,3),(59,6)):
        walk(x,y,f'walk-to-strainer-{x}-{y}',minimum_health=10)
    before=state('ready-before-reading')
    menu=view('ready-menu')
    quote=next(r for r in menu['rows'] if r['Command'].startswith(PREFIX))
    assert set(quote['Command'].split('|')[1:])=={'13869','13870'},quote
    assert MISSING not in menu['status'] and not quote['IsDisabled'],menu
    examine('ready',2)
    unchanged(before,state('ready-after-reading'))
    menu=view('ready-ordinary-strain')
    choose(menu,quote['Command'],'04-strain-earned-oil')
    back_out()
    after=state('ready-after-straining')
    assert after['tick']==before['tick']+10 and after['weight']==before['weight']-1,(before,after)
    assert count(after,'FrogOil')==0 and count(after,'LampOil')==count(before,'LampOil')+1,(before,after)
    keep('ready-fork',after['tick'])

def verify_persistence():
    template=(ROOT/'fork-before.cs').read_text()
    old='/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/BatchB93AD8/BeforeBatchCheckpoint'
    new=str(ROOT/'archives'/'EarnedOil'/GAME_ID)
    (ROOT/'fork-strained.cs').write_text(template.replace(old,new))
    start('fork-strained','strained-fork',ZONE)
    saved=json.loads((ROOT/'ready-after-straining.json').read_text())['data']['result']
    latest=state('strained-fresh-continue')
    unchanged(saved,latest)
    quote=view('strained-menu-after-reload')
    assert quote['status'].count(MISSING)==1 and not any(r['Command'].startswith(PREFIX) for r in quote['rows']),quote
    back_out()

if __name__=='__main__' and sys.argv[1:]!=['baseline']:
    stages=sys.argv[1:] or ['ready','verify_persistence','no_stock']
    for stage in stages:
        try: globals()[stage]()
        finally: stop()
