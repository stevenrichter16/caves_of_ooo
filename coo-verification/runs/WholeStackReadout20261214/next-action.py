from browse import *
w='after-the-well';src='../SillRepairManuals20261214/sill-keeper-done';start(w,src)
try:
 d=approach(w,'10009');q=n.chat(w,d,'elder-after-repair');print('ELDER',q,flush=True)
 if any('still have those well records' in s.lower() for s in q):
  q=n.choose(w,q,'Do you still have those well records','about-manual');print('ANSWER',q,flush=True);capture(w,'elder-on-completed-well')
finally:n.step(w,'quit')
