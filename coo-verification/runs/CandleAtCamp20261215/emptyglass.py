from groundplay import *
import sys
def add(w):
 start(w,original)
 try:
  before=check(original);pack(w);select(w,'liquid flask')
  for i in range(8):
   opts=itemopts(w);print(i,opts[:4],opts[-3:],flush=True)
   if opts[1].lower()=='throw' and any('drop' in q.lower() for q in opts):
    choose(w,'drop');n.step(w,'tap Enter;wait 0.41');rows=n.snap(w,'amount')
    print('DROP',rows[-10:],flush=True)
    if any('1 of 8' in s or '1 / 8' in s for s in rows):n.step(w,'tap Enter;wait 0.37')
    game(w);n.archive(w,w+'-three');trace(w+'-three')
    rows=inspectpile(w,False)
    assert any('empty' in s and 'flask' in s for s in rows)
    game(w);inspectpile(w,True);game(w);return
   n.step(w,'tap Escape;wait 0.2;tap Down;tap Enter;wait 0.25')
  raise ValueError('empty not found')
 finally:n.step(w,'quit')
if __name__=='__main__':add(sys.argv[1])
