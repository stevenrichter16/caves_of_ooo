from play_helpers import *
call('stop','repaired-stopped')
await_ready(lambda s:not s['playing'] and not s['compiling'] and s['root'] is None,60)
call('fork-repaired','repaired-reopen')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],60)
call('focus'); call('input-playtest'); call('setup'); call('enable-owned-keyboard')
for _ in range(4):
    if not call('boot-state')['boot']: break
    keys('C'); time.sleep(.45)
await_ready(lambda s:s['zone']=='Overworld.17.7.0' and not call('boot-state')['boot'],35)
s=call('portable-clay-state','fresh-repaired')
original=json.loads((ROOT/'after-rig-repair.json').read_text())['data']['result']
for k in ('x','y','tick','hp','weight','capacity','zone'):
 assert original[k]==s[k],(k,original[k],s[k])
match=['9873','10242','13167','15138','15136','13481','5af19e50c1904d1bae18f0978a67e61a']
cols=['x','y','volume','held','fuel','standing','repaired']
for ident in match:
 a=next(x for x in original['objects'] if x['ID']==ident)
 b=next(x for x in s['objects'] if x['ID']==ident)
 assert all(a[k]==b[k] for k in cols),(a,b)
keys('C','N')
m=call('world-actions','fresh-ready-forge')
assert any(r['Command']=='CraftKit' and not r['IsDisabled'] for r in m['rows']),m
keys('Escape')
call('stop','fresh-stopped')
await_ready(lambda s:not s['playing'] and s['root'] is None,45)
print('Fresh Continue retained exact repaired rig, materials and kit at',s['tick'],flush=True)
