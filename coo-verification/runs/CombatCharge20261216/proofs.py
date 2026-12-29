from fire import *
from again import check as compare
from live import snapshots as frame
def result(w):
 return (r/w/'fire.txt').read_text().strip().splitlines()[-1]
def proceed(j,menu,which,tag='choices'):
 code=n.key(menu,which)
 b=phys(j,tag,'tap '+code+';wait .30',True)
 bag.capture(j,'supplies')
 return rows(j,tag+'-ui')
def verify(w,method):
 with session(w,'learn-save') as j:
  variant={'water':'','town':'town','mouse':'town','clay':'clay','skin':'second clay','cancel':'second clay','dry':'dry','quiet':'clay quiet'}[method]
  start=setup(j,variant)
  initial=result(j)
  menu=context(j)
  assert '2260 ' in initial and result(j)==initial
  if method in ('dry','quiet'):
   assert not any('put out fire' in x for x in menu)
   assert not any(k in state(j) for k in ('DrenchCreature|','SmotherFire|'))
   bag.game(j)
   assert result(j)==initial
   return
  if method in ('water','mouse','town'):
   assert any('put out fire on Kesset' in x and '1 water' in x for x in menu)
   keys='aid-click' if method=='mouse' else 'tap '+n.key(menu,'put out fire on')
  else:
   pick=proceed(j,menu,'put out fire >>')
   assert 'fire clay' in pick and 'liquid flask' in pick and result(j)==initial
   if method=='cancel':
    z=phys(j,'back','pad East')
    assert 'put out fire >>' in z and result(j)==initial
    z=phys(j,'after','pad East')
    assert mode(z)=='Normal' and frame(z)==frame(start) and result(j)==initial
    n.archive(j,j+'-save')
    return
   if method=='clay':
    assert n.key(pick,'fire clay')=='A'
    keys='pad South'
   else:
    keys='tap '+n.key(pick,'waterskin')
  z=phys(j,'after',keys+';wait .55',True)
  line=result(j)
  assert line.startswith('2270 ') and mode(z)=='Normal'
  assert 'target=37,8/13/burn=//' in line and '10242=brine12' in line
  if method=='clay':
   assert 'clay=False' in line and 'water3' in line and 'target=37,8/13/burn=//wet=/' in line
  else:
   assert 'target=37,8/13/burn=//wet=0.99' in line and ('skin=1' in line and 'water3' in line if method=='skin' else 'water2' in line)
  if method=='mouse':assert 'put out fire' in (r/j/'pointer.txt').read_text()
  n.archive(j,j+'-save')
def reloaded(w,suffix):
 z=(r/w/'after.txt').read_text()
 with session(w+suffix,w+'-save') as j:
  b=phys(j,'continued')
  assert frame(b)==frame(z),(frame(b)[0:2],frame(z)[0:2])
  assert result(w)==result(j),(result(w),result(j))
  n.archive(j,j+'-resaved')
  if 'target=37,8/13/burn=//' in result(w):
   menu=context(j,pic=False)
   assert not any('put out fire' in x for x in menu)
   bag.game(j)
   z2=phys(j,'equal-time','tap Period;wait .38')
   print('same time',result(j),flush=True)
 assert compare(w+'-save')==compare(w+suffix+'-resaved')
 print('Continued',w,flush=True)
if __name__=='__main__':
 w,m=sys.argv[1:3]
 if m=='reload':reloaded(w,sys.argv[3] if len(sys.argv)>3 else '-again')
 else: verify(w,m)
