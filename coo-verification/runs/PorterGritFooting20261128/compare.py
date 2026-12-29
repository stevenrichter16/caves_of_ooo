from play_helpers import *
case=sys.argv[1]
c=call('stage-film',case+'-fixture')
b=call('step-state',case+'-before')
assert b['tick']==1060 and b['cost']>0 and b['count']==1 and b['grit']==0 and b['oil']==40,b
print(case,'common start',b,flush=True)
dirs={(0,-1):'UpArrow',(1,0):'RightArrow',(0,1):'DownArrow',(-1,0):'LeftArrow'}
if case=='control':
    keys('Period')
else:
    point=(c['dx'],c['dy'])
    if point in dirs:
        keys('C',dirs[point])
        menu=call('world-actions','treated-scatter-menu')
    else:
        keys('I','Tab')
        raise RuntimeError(f'Need the carried menu for diagonal target {point}')
    chosen=next(i for i,r in enumerate(menu['rows']) if 'scatter grit' in r['Display'].lower() and not r['IsDisabled'])
    current=next(i for i,r in enumerate(menu['rows']) if r['Display']==menu['selected'])
    if chosen!=current: keys(*[('DownArrow' if chosen>current else 'UpArrow')]*abs(chosen-current))
    assert 'scatter grit' in call('world-actions','treated-scatter-selected')['selected'].lower()
    call('capture')
    time.sleep(.6)
    current_png=ROOT/'screens/current.png'
    if current_png.is_file(): current_png.replace(ROOT/'screens/01-scatter-grit.png')
    keys('Enter')
a=call('step-state',case+'-after')
print(case,'after',a,flush=True)
assert a['tick']==1070 and a['holder']==a['worker'] and a['cargo']==b['cargo'] and a['health']==b['health'] and a['oil']==39
assert ((a['ax'],a['ay'])==(a['x'],a['y']))==(case=='treated')
assert (a['grit'],a['count'])==((11,0) if case=='treated' else (0,1))
call('capture')
for _ in range(35):
    p=ROOT/'screens/current.png'
    if p.is_file() and p.stat().st_size>0:
        time.sleep(.15)
        p.replace(ROOT/'screens'/f'{case}-after.png')
        break
    time.sleep(.15)
if case=='treated':
    keys('F5')
    time.sleep(.9)
    subprocess.run([sys.executable,str(ROOT/'archive.py'),'Treated1070','fork-receipt.json'],check=True)
