from farm import *
def oldfail():
 w='paid-loss';start(w,'paid-committed');rows=status(w);print('already paid',rows,flush=True);capture(w,'paid-but-can-abandon')
 rows=chooseLine(w,rows,'giving this up','lost');close(w);n.step(w,'tap Period;wait 0.2');rows=known(w,povra,'lost-report');print('after',rows,flush=True);close(w);n.archive(w,'lost-on-old');receipt('lost-on-old');n.step(w,'quit')
def check(w,src):
 start(w,src);travel(w,0,-4);n.archive(w,'back-in-sill');n.step(w,'quit');farm('notice-farmer','back-in-sill')
if __name__=='__main__':oldfail();check('with-words','letter-reported')
