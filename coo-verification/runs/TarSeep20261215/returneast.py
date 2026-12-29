from verifybog import *
def investigate(w,src):
 start(w,src)
 try:
  here=read(r/src)
  if here['cells'][here['pid']]!=(58,16):
   m=n.cmd(r/'walk.py',r/src,'58','16').strip();print('walk',m,flush=True);n.step(w,m+';wait 0.35');watch(w)
   assert store(w,'edge')[1]==(58,16)
  n.step(w,'tap D;wait 0.3');watch(w)
  s=store(w,'passed');print('possessions',counts(w+'-passed'),flush=True)
  if not s[3]['AcidicEffect']:return
  rows=look(w,'Period','feet');game(w)
  pack(w);select(w,'tonic flask');print('flask',itemopts(w),flush=True);capture(w,'flask-choices')
  if not any('rinse' in item.lower() for item in itemopts(w)) and any('drench yourself' in item.lower() for item in itemopts(w)):
   n.cmd(r/'play.py','pick',w,'drench yourself');watch(w);game(w)
   store(w,'soaked');print('supplies',counts(w+'-soaked'),flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 investigate('return','peat-pack-filled')
 if not observe('return-passed')[3]['AcidicEffect']:investigate('second','return-edge')
