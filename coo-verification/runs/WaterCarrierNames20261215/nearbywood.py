from field import *
seen=set()
for x in sorted(r.parent.glob('*2026121[45]/*/*/Quick.json'),reverse=True):
 if not x.with_name('Quick.sav.gz').exists():continue
 if any(v in str(x) for v in ['traveler','copy','prod','/private-']):continue
 d=json.loads(x.read_text());zy=d["ActiveZoneID"];key=(zy,x.parents[0].name)
 if key in seen:continue
 a=read(x.parents[1]);p=a['pid'];f=a['field_ref'];pos=a['cells'].get(p)
 if not pos:continue
 has=any(bp=='Hatchet' and f(b,'InInventory')==p for i,bp,b in a['entries'].values())
 if not has and (key,False) in seen:continue
 seen.add((key,has))
 if has:seen.add(key)
 objs=[(i,bp,a['cells'].get(k))for k,(i,bp,b)in a['entries'].items()if bp in ('HitchingPost','BoatHookPost','OverturnedCart') and k in a['cells']]
 if objs:print(x.parents[1].relative_to(r.parent),d['Turn'],zy,pos,has,objs,flush=True)
