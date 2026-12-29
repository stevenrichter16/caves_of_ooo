from play_helpers import *
def snap(name):
    path=ROOT/'screens/current.png'
    path.unlink(missing_ok=True)
    call('capture')
    for _ in range(40):
        if path.is_file() and path.stat().st_size>0:
            time.sleep(.1)
            path.replace(ROOT/'screens'/f'{name}.png')
            return
        time.sleep(.15)
    raise RuntimeError('missing game screenshot')
call('stop','treated-stop')
await_ready(lambda s:not s['playing'] and s['root'] is None,45)
call('fork-treated','reload-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],48)
call('focus')
call('setup')
call('input-playtest')
time.sleep(.35)
if call('boot-state')['boot']: keys('C')
for _ in range(8):
    if not call('boot-state')['boot']: break
    keys('Enter')
await_ready(lambda s:s['playing'] and s['player'] is not None and s['zone'] is not None,50)
prior=json.loads((ROOT/'treated-after.json').read_text())['data']['result']
fresh=call('step-state','fresh-1070')
match=['tick','x','y','worker','ax','ay','health','phase','note','OrderID','Fare','source','holder','cargo','grit','oil','count','cost','hp']
assert all(prior[k]==fresh[k] for k in match),(prior,fresh)
print('Fresh Continue matched',len(match),'fields at',fresh['tick'],flush=True)
keys('X','LeftArrow')
snap('02-continued-porter-and-footing')
keys('Escape')
keys(*['Period']*27)
final=call('step-state','after-delivery')
assert final['phase']=='Delivered' and final['holder']=='2695' and final['source']=='2694' and final['cargo']==fresh['cargo'],final
assert final['Fare']==7 and final['worker']==fresh['worker']
print('Delivered the same box to the receiving shelf at',final['tick'],flush=True)
snap('03-delivered')
keys('F5')
time.sleep(.85)
subprocess.run([sys.executable,str(ROOT/'archive.py'),'Delivered1340','reload-receipt.json'],check=True,capture_output=True)
call('stop','delivered-stop')
await_ready(lambda s:not s['playing'] and s['root'] is None,45)
print(call('final-environment','cleanup-editor'),flush=True)
