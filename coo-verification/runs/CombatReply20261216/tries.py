from recovery import *
def trykeys(w,keys):
 start(w,src)
 try:
  for key,shotname in keys:
   st=shot(w,key,shotname)
   print('  ', ' | '.join(k for k in st.splitlines() if k.startswith('log:'))[-295:],flush=True)
  if state(w).startswith('input=Normal\n'):
   n.archive(w,w+'-end');p=proof(w+'-end')
   print('kept turn + health',p[:4],flush=True)
 finally:n.step(w,'quit')
def probe(w):
 trykeys(w,[('tap Alpha2','choose'),('tap Escape','cancel'),('tap Alpha2;wait 0.2;tap W','empty'),('tap Alpha1;wait 0.2;tap W','second'),('tap Alpha3;wait 0.2;tap W','third')])
if __name__=='__main__':probe('before')
