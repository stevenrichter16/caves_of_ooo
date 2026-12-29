from play_helpers import *
moves={(0,-1):'UpArrow',(0,1):'DownArrow',(-1,0):'LeftArrow',(1,0):'RightArrow',
       (-1,1):'Numpad1',(1,1):'Numpad3',(-1,-1):'Numpad7',(1,-1):'Numpad9'}
route=call('market-route','planned-market-walk')
assert route['Usable'] and len(route['steps'])<=15
keys(*[moves[tuple(pair)] for pair in route['steps']])
now=call('market-route','reached-market')
print(now,flush=True)
assert now['distance']==1,now
contact=(now['merchantX']-now['x'],now['merchantY']-now['y'])
keys('C',moves[contact])
print(call('dialogue','market-dialogue'),flush=True)
