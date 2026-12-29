from vine import *
from hashlib import sha256
def square(src):
 a=read(r/src);f=a['field_ref']
 active={i:(bp,a['cells'].get(k),f(b,'HP'),b'BurningEffect' in b)for k,(i,bp,b) in a['entries'].items()if k!=a['pid'] and k in a['cells'] and a['cells'][k] in [(58,17),(58,18),(58,19),(59,18)]}
 items={i:(bp,f(b,'StackCount')or 1)for i,bp,b in a['entries'].values()if f(b,'InInventory')==a['pid']}
 return (pose(src,False),active,items)
origin=square('reach-beside')
assert square('backed-out-saved')==origin
a=square('east-cut-saved');b=square('pack-cut-saved')
assert a==b
assert origin[1]['10296'][2]==14 and a[1]['10296'][2]==7 and a[0][0]==3480
assert a[2]==origin[2]
for src,at in [('second-cut-saved',(3490,(57,17))),('stepped-in-saved',(3500,(58,17))),('forced-end',(3610,(57,17)))]:
 d=square(src)
 assert d[0][:2]==at,(src,d[0])
 assert d[1]=={k:v for k,v in origin[1].items()if k!='10296'},(src,d[1])
 assert d[2]==origin[2] and d[0][2]=='40/40'
 print('OK',src,d[0][:3],d[1])
assert any(v[0]=='Rubble'for v in square('bump-end')[1].values())
assert square('lit-vines-after')[1]['10296'][3]
assert '10338' not in square('lit-vines-after')[2]
for name in ['after','wait1','wait3','wait6','wait12']:
 x=square('lit-vines-'+name);old=square('old-fire-'+name)
 print('Fire',name,x[0][:3],x[1].get('10296'),'baseline',old[0][:3],old[1].get('10296'))
assert 'You strike vine wall'not in (r/'lit-vines/played.txt').read_text()
assert 'You strike vine wall'in (r/'old-fire/played.txt').read_text()
assert 'You strike vine wall'in (r/'forced/played.txt').read_text()
print('OK matches, exact pack and no phantom strikes.')
