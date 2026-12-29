from play_helpers import *
start('start-fixed')
dom=json.loads((ROOT/'outside.json').read_text())['data']['result']
pre=expect('fresh-continued',zone='WorldMap',x=45,y=11,tick=7160,hp=dom['hp'])
assert pre['gas']==dom['gas'] and pre['gas']['source']=='11384'
assert pre['pad']==[{'ID':'23316','count':1}]
identity=call('source-identity','fresh-identity')
assert identity['sameMire'] and identity['samePatient'],identity
keys('Period')
wait=expect('fresh-wait',zone='WorldMap',x=45,y=11,tick=7170,hp=pre['hp']-2)
after=pre['gas']['Duration']-1
assert wait['gas']==(dict(pre['gas'],Duration=after) if after>0 else None) and wait['pad']==pre['pad']
call('capture-wait')
call('stop','continued-cleanup')
