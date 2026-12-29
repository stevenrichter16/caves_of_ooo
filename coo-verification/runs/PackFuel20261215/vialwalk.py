from catch import *
def route(w,src):
 start(w,src)
 try:
  status(src);d=approach(w,'7199');print(d,flush=True);log(w)
  n.archive(w,w+'-fair');s=status(w+'-fair')
  rows=n.cm(w,d,'fair');print(rows[:19],flush=True);game(w)
  pack(w);print([z for z in inventory_rows(w) if 'vial' in z],flush=True);game(w)
  if s[0]<19200:
   n.step(w,'rep '+str((19200-s[0])//10)+' Period;wait 0.4');log(w);assert 'hp=0 ' not in state(w)
  n.archive(w,w+'-wet');status(w+'-wet')
  rows=n.cm(w,d,'wet');print(rows[:26],flush=True);game(w)
  pack(w);print([z for z in inventory_rows(w) if 'vial' in z],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':route('vial',vial)
