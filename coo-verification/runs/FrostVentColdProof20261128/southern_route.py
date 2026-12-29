from frost_actions import *
from caravan_helpers import keep
def at(zone,x,y,label):
    s=call('safe-observe',label)
    print({k:s[k] for k in ('zone','x','y','tick','hp','creatures')},flush=True)
    assert (s['zone'],s['x'],s['y'])==(zone,x,y) and s['hp']>0,s
    return s
d3='Overworld.12.3.3'
at('Overworld.12.3.1',19,10,'d1-south-replay')
keys(*(['Numpad3']*3+['RightArrow']*12+['Numpad9']+['RightArrow']*5))
at('Overworld.12.3.1',40,12,'d1-south-downstairs')
keys('LeftShift+Period','Numpad1','LeftShift+Period')
at(d3,39,13,'d3-south-at-stairs')
keep('BeforeSouthApproach')
keys('Numpad3',*(['DownArrow']*5),*(['RightArrow']*6),'Numpad3','DownArrow')
at(d3,47,21,'d3-south-crossing-west')
keys(*(['RightArrow']*17))
at(d3,64,21,'d3-south-crossing-east')
keys('Numpad9',*(['UpArrow']*4))
at(d3,65,16,'d3-east-detour')
keys(*(['UpArrow']*3),'LeftArrow','LeftArrow','LeftArrow')
d=at(d3,62,13,'d3-east-vent')
keep('ReadyAtEastVent')
