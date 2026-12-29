from route_walk import *
now=call('rope-state','fresh-round-trip')
previous=json.loads((ROOT/'new-rope-climbed.json').read_text())['data']['result']
for key in ('zone','x','y','tick','hp','drams','cord','anchors','stairs'):
    left,right=now[key],previous[key]
    if key=='stairs': left,right=sorted(left,key=lambda row:row['ID']),sorted(right,key=lambda row:row['ID'])
    assert left==right,(key,left,right)
assert (now['zone'],now['x'],now['y'])==('Overworld.2.7.1',23,18),now
keys('LeftShift+Period')
down=call('rope-state','fresh-descended')
assert (down['zone'],down['x'],down['y'])==('Overworld.2.7.2',23,18),down
keys('LeftShift+Comma')
up=call('rope-state','fresh-climbed')
assert (up['zone'],up['x'],up['y'])==('Overworld.2.7.1',23,18),up
assert (down['tick'],up['tick'])==(now['tick']+10,now['tick']+20),(now,down,up)
assert up['cord']==now['cord'] and (up['hp'],up['drams'])==(now['hp'],now['drams']),(now,up)
print('Both rope directions work after fresh Continue',now['tick'],up['tick'],flush=True)
