from work import *
archive=sys.argv[1] if len(sys.argv)>1 else 'exact-torch-refueled'
comparison=json.loads((ROOT/(archive+'.json')).read_text())['data']['result']
after=state('pumped-fresh-continue')
for k in ('zone','x','y','tick','hp','actor','weight','patches'):
    assert after[k]==comparison[k],(k,after[k],comparison[k])
def physical(s): 
    present=[o for o in s['objects'] if o['BlueprintName'] in ('HandPump','CampStill','FireClay','Torch','LiquidFlask','PouredLiquidPool') or o['ID']=='13481']
    return {p['ID']:{k:v for k,v in p.items() if k not in ('visible','temperature')} for p in present}
assert physical(after)==physical(comparison),(physical(after),physical(comparison))
print('Fresh matched at',after['tick'],after['hp'],list(physical(after)),flush=True)
