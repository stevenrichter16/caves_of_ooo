from routes import *
print(call('map-candidates','field-candidates'),flush=True)
for xi,yi in ((7,5),(5,7),(7,7),(4,6),(5,5),(6,4)):
    s=call('current')
    if s['zone']!='WorldMap': keys('LeftShift+Comma')
    r=call('current')
    assert r['zone']=='WorldMap',r
    x,y=xi+30,yi+3
    if r['x']!=x: batch('RightArrow' if r['x']<x else 'LeftArrow',abs(r['x']-x))
    if r['y']!=y: batch('DownArrow' if r['y']<y else 'UpArrow',abs(r['y']-y))
    current(f'map-{xi}-{yi}',zone='WorldMap',x=x,y=y)
    keys('LeftShift+Period')
    r=current(f'field-{xi}-{yi}',zone=f'Overworld.{xi}.{yi}.0')
    c=call('census',f'field-census-{xi}-{yi}')
    fungal=[e for e in c['relevant'] if e['fungal'] and e['BlueprintName']=='Rotling']
    if fungal:
        (ROOT/'found-fungal.json').write_text(json.dumps(fungal,indent=2)+'\n')
        print(fungal,flush=True)
        break
else:
    raise RuntimeError('No naturally generated rotling in bounded route.')
