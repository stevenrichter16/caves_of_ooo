from play_helpers import *
start('start-fixed')
dom=json.loads((ROOT/'outside.json').read_text())['data']['result']
pre=expect('apply-continued',zone='WorldMap',tick=7160,hp=dom["hp"])
assert pre['gas']['source']=='11384' and pre['pad']==[{'ID':'23316','count':1}]
keys('I')
state=call('inventory-state','inventory-open')
if state['panel']==0:
    keys('Tab')
for key in ('Slash','P','A','D','Enter','Enter'):
    keys(key)
menu=call('action-popup','pad-menu')
assert any('Command=ApplyTonic' in row for row in menu['actions']),menu
keys('B')
outcome=expect('apply-after-reload',zone='WorldMap',tick=7170,hp=pre["hp"],gas=None,pad=[])
assert outcome['torch']['id']==pre['torch']['id'] and outcome['torch']['lit']
assert any('recover from the gas-poisoning' in line for line in outcome['log'])
call('capture-cured')
call('stop','applied-cleanup')
