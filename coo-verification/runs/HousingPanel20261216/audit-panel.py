from housing import *
import field
def check(src,where,flask):
 a=field.read(r/src)
 by_id={'17604':('TimberWallPanel',where),'17599':('LiquidFlask',flask),'17605':('SteamCondenser','17597')}
 found={}
 for k,(i,bp,body) in a['entries'].items():
  if i not in by_id:continue
  assert i not in found
  found[i]=(bp,a['cells'].get(k) or a['entries'][a['field_ref'](body,'InInventory')][0])
 assert found==by_id,(src,found)
 print(src, a['metadata']['Turn'], '  '.join(str(k)+' '+v[0]+' '+str(v[1]) for k,v in sorted(found.items())))
print('Isolated Sill saves. 2699 is the traveler. 17597 is the camp box.')
check('work-final',(40,11),'2699')
check('taken-final','2699','2699')
check('before-reuse','2699','2699')
check('after-reuse',(40,11),'2699')
check('against',(40,11),(40,12))
check('unblocked','2699',(40,10))
for n in ['throwing','throw-clear']:
 print(n, next(row for row in (r/n/'aiming.txt').read_text().splitlines() if row.startswith('aim=')))
