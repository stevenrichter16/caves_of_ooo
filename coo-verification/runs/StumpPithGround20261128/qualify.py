from footing import *

def film(state,x,y,id='oil'):
    c=next(c for c in state['nearby'] if (c['x'],c['y'])==(x,y))
    return next((l['Turns'] for l in c['coatings'] or [] if l['Id']==id),0)

def pool(state,x,y,id):
    cell=next(c for c in state['nearby'] if (c['x'],c['y'])==(x,y))
    return next(p['volume'] for p in cell['objects'] if p['id']==id)

def assert_contents(state,pith):
    units={i['id']:i['n'] for i in state['items']}
    assert units=={'69510':pith,'69512':1,'7460':2},state

before=call('stump-state','new-before-wick')
assert (before['x'],before['y'])==(31,19) and film(before,30,19)==7,before
assert_contents(before,2)
assert pool(before,30,20,'7141')==120 and pool(before,31,20,'7146')==120,before
reader=read_ground('LeftArrow','new-slick-reader','wick-clue')
assert 'prismreed pith' in str(reader['sections']).lower(),reader
view=find_group(select_ground('LeftArrow','new-wick-action'),'new-wick-group')
snap('wick-action')
choose(view,material(view,'Wick'))
after=call('stump-state','after-ordinary-wick')
assert not film(after,30,19) and after['tick']==before['tick']+10,after
assert_contents(after,1)
assert pool(after,30,20,'7141')==120 and pool(after,31,20,'7146')==120,after
clean=read_ground('LeftArrow','new-dry-reader')
assert 'wick this thin' not in str(clean['sections']).lower() and 'slip chance' not in str(clean['sections']).lower(),clean
keys('LeftArrow')
walked=call('stump-state','after-footing')
assert (walked['x'],walked['y'])==(30,19) and walked['hp']==before['hp'],walked
assert not film(walked,30,19) and pool(walked,30,20,'7141')==120,walked
assert_contents(walked,1)
keep('Crossed')
snap('clear-footing')
print({k:walked[k] for k in ('zone','x','y','tick','hp')})
