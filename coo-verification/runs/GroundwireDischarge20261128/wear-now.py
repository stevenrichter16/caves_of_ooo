from screen import choose_pack_item
from caravan_helpers import *
wear=call('groundwire-state')
screen=next(i for i in wear['pack'] if i['bp']=='GroundwireScreen')
choose_pack_item('2704','unequip','release-buckler')
clear=call('groundwire-state','buckler-released')
assert all(i['id']!='2704' for i in clear['equipped']),clear
choose_pack_item(screen['id'],'equip_auto','equip-groundwire')
worn=call('groundwire-state','screen-equipped')
assert worn['resistance']==50 and any(i['id']==screen['id'] for i in worn['equipped']),worn
print('Screen in hand',screen['id'],'at',worn['tick'],worn['hp'],flush=True)
keep('ScreenWorn')
