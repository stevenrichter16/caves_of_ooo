from catch import *
def season(w,src):
 start(w,src)
 try:
  status(src);d=approach(w,'7198');print(d,flush=True);log(w)
  n.archive(w,w+'-edge');s=status(w+'-edge')
  if s[0]<3600:
   n.step(w,'rep '+str((3600-s[0])//10)+' Period;wait 0.3');log(w);n.archive(w,w+'-rain');status(w+'-rain')
  rows=n.cm(w,d,'frame');print(rows[:26],flush=True);game(w)
  pack(w);select(w,'liquid flask');print('flask',itemopts(w)[:9],flush=True)
  choose(w,'drink water');n.step(w,'tap Enter;wait 0.4');game(w)
  n.archive(w,w+'-start');status(w+'-start')
  rows=n.cm(w,d,'now');print('now',rows[:26],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':season('showers',second)
