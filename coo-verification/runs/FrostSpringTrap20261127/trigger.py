from play import *
S=json.loads((ROOT/'paired-site.json').read_text())

def restart(label):
    call('stop',label+'-prior-cleanup')
    await_ready(lambda s:not s['playing'] and not s['compiling'])
    start_checkpoint(label)

def tile(label): return probe(S['x'],S['y'],label)

armed0=json.loads((ROOT/'armed-over-water.json').read_text())['data']['result']
device0=next(o for o in armed0['target']['contents'] if o['armed'])
water0=next(o for o in armed0['target']['contents'] if o['liquid']=='water')
restart('ArmedWater')
armed=tile('armed-fresh')
assert armed['tick']==armed0['tick'] and armed['load']==armed0['load'] and armed['target']==armed0['target'],armed
keys(S['key'])
spent=tile('sprung-on-step')
assert (spent['x'],spent['y'])==(S['x'],S['y']),spent
assert spent['target']['ice']>0 and not any(o['BlueprintName']=='SpringTrapLaid' for o in spent['target']['contents']),spent
assert not any(o['BlueprintName'] in ('SpringTrap','FrostLichen') for o in spent['load']),spent
assert any(o['ID']==water0['ID'] and o['volume']==1 for o in spent['target']['contents']),spent
assert any('spring trap goes off' in line.lower() for line in spent['log']),spent
capture('06-trap-sprung')
take_save('SpentWater',spent)
restart('SpentWater')
fresh=tile('spent-fresh')
assert fresh['tick']==spent['tick'] and fresh['target']==spent['target'] and fresh['load']==spent['load'] and fresh['effects']==spent['effects'],fresh
restart('DirectIce')
immediate=tile('direct-fresh')
direct=json.loads((ROOT/'immediate-freeze.json').read_text())['data']['result']
assert immediate['tick']==direct['tick'] and immediate['target']==direct['target'] and immediate['load']==direct['load'],immediate
call('stop','field-finish-cleanup')
await_ready(lambda s:not s['playing'] and not s['compiling'])
print(call('final-environment','restored-editor'),flush=True)
