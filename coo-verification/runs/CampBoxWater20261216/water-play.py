from checkpoint import *
def unchanged(w):
 assert 'tick=4290' in oset(w)
 assert water(w)==['17599 2699 0/12', '9873 17597 12/12 water']
def got(w,left=0):
 assert 'tick=4300' in oset(w),oset(w)
 assert water(w)==['17599 2699 12/12 water',('9873 17597 '+str(left)+'/12'+(' water' if left else ''))],water(w)
def snap(w,name):
 capture(w,name)
def leave(w):n.step(w,'quit')
def reload(w,src,left):
 start(w,src)
 see(w,'resumed','pantry')
 got(w,left)
 rows=see(w,'open','tap C;tap A;wait .24;tap O;wait .23;tap Down')
 assert 'lake perch' in rows
 snap(w,'stored')
 see(w,'close','tap Escape')
 got(w,left)
 leave(w)
def run():
 w='at-box'
 begin(w)
 unchanged(w)
 answers=see(w,'question','pantry full;tap C;tap A;wait .25;rep 2 Down')
 assert any('12 water from' in s for s in answers)
 snap(w,'at-box')
 see(w,'back','pad East')
 unchanged(w)
 see(w,'again','tap C;tap A;wait .25;rep 2 Down')
 see(w,'paid','pad South;wait .35')
 got(w)
 n.archive(w,'after-box')
 leave(w)
 reload('box-load','after-box',0)
 w='from-pack'
 begin(w)
 answers=see(w,'pack','tap I;wait .25;tap Tab;wait .26;rep 8 Down;tap Enter;wait .26;tap Down')
 assert any('12 water from' in s for s in answers)
 snap(w,'from-pack')
 see(w,'paid','tap Enter;wait .34')
 got(w);leave(w)
 w='partial'
 begin(w)
 rows=see(w,'choose','partialtest full;tap C;tap A;wait .25;rep 2 Down')
 assert any('2 water from' in s for s in rows)
 snap(w,'partial')
 see(w,'paid','cook-click fill liquid flask;wait .34')
 got(w,10)
 n.archive(w,'after-top-up')
 leave(w)
 reload('partial-load','after-top-up',10)
if __name__=='__main__':run()
