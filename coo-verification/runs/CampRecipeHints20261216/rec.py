from bench import *
def steampage(w,src,steps=11):
 start(w,src)
 n.step(w,'pantry;tap I;rep 4 Tab;tap P;rep 2 Down;tap Enter;rep '+str(steps)+' Down;wait .25')
 ls=n.snap(w,'steam');print(w,oset(w),ls[ls.index('SELECTED RECIPE')+1:-1],flush=True)
 return ls
def readbook(w,src):
 start(w,src)
 n.step(w,'tap I;tap Tab;tap Slash;tap B;tap O;tap O;tap K;tap Enter;tap Enter;wait .2')
 assert 'a) read recipe book' in n.snap(w,'book')
 n.step(w,'tap Enter;wait .4')
 assert 'All recipes' in ' '.join(n.snap(w,'unlocked'))
 n.step(w,'tap Enter;wait .35;pantry')
 print(state(w)[:135]);assert state(w).startswith('input=Normal')
 n.archive(w,'read-full')
 n.step(w,'quit')
if __name__=='__main__':
 for w,src in [('before-split','split-stock'),('before-carried','carried-stock')]:
  steampage(w,src)
  n.step(w,'tap Escape;wait .21;quit')
 readbook('full-book','../CampBoxWater20261216/bench-full')
 steampage('before-full','read-full')
 n.step('before-full','tap Escape;wait .22;quit')
