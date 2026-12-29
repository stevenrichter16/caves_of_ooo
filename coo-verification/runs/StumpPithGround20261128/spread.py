from walk import walk
from footing import *
walk(31,19,'sill-footing')
before=call('stump-state','before-spread')
assert (before['x'],before['y'])==(31,19)
assert not next(c for c in before['nearby'] if (c['x'],c['y'])==(30,19))['objects']
view=find_group(select_ground('LeftArrow','west-open-ground'),'ordinary-spread')
choose(view,material(view,'Film'))
now=call('stump-state','film-established')
oil=next(c for c in now['nearby'] if (c['x'],c['y'])==(30,19))['coatings']
print('Oil on west ground',oil,flush=True)
assert oil and any(x['Id']=='oil' and x['Turns']>0 for x in oil),now
assert next(i for i in now['items'] if i['id']=='7460')['n']==2,now
keep('BeforeWick')
snap('oil-visible-on-path')
read_ground('LeftArrow','old-slick-reader','current-slick-reader')
