from field import *
def at(name):
 a=read(r/name);f=a['field_ref'];es=a['entries']
 setup={i:(bp,a['cells'][k]) for k,(i,bp,b) in es.items() if k in a['cells'] and bp in ('TimberWallPanel','HingedTimberDoor','CampBench','CampBox','CampAwning')}
 contents={i:(bp,es[f(b,'InInventory')][0]) for k,(i,bp,b) in es.items() if f(b,'InInventory') in es and (f(b,'InInventory')==a['pid'] or es[f(b,'InInventory')][1]=='CampBox')}
 paper=next(b for i,bp,b in es.values() if i=='17653')
 assert (b"1:######oWo##BoB##ooo###D##" in paper)==(name not in ['full-home','two-bare']),name
 print(name,a['metadata']['Turn'],a['cells'][a['pid']],len(setup),sorted((i,bp,holder) for i,(bp,holder) in contents.items() if holder in ['17690','17689','17656','17671']))
 return setup,contents
i,pack=at('full-home')
assert at('sketched')==(i,pack)
a,b=at('field-ready')
assert a==i and set(b)>=set(pack)
new,made=at('new-room')
assert new.items()>=i.items() and (set(new)-set(i))==(set(b)-set(made)) and len(new)==len(i)+19
for ident,(bp,(x,y)) in i.items():
 if not 32<=x<=36:continue
 assert (bp,(x-8,y)) in new.values()
last,done=at('transferred')
assert last==new and set(made)-set(done)=={'17691','17692'} and set(done)-set(made)=={'17693'}
assert done['17693']==('SteamCondenser','17690')
assert all(done[k]==v for k,v in pack.items())
assert at('revisited')==(last,done)
print('Confirmed geometry, custody and direct item IDs.')
