from controlled import *
def check(w,keys):
 with entered(w,'live-natural-saved'):
  a=readguest(w,'loaded',True)
  mark(w,'self','tap L')
  clear(w)
  assert a.startswith('loaded tick=4020')
  for i,k in enumerate(keys.split(',')):
   mark(w,'turn'+str(i+1),'tap '+k)
   if 'You are dead.' in state(w):break
  print([x for x in state(w).splitlines() if x.startswith('log:') and ('shadow' in x or 'drops out' in x or 'sky-sari hits' in x or 'empty ground' in x)],flush=True)
if __name__=='__main__':check(*sys.argv[1:])
