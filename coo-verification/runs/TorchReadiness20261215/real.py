from fire import *
def one(w):
 src='old-before';start(w,src)
 try:
  zero=obs(src)
  rows=n.cm(w,'Numpad5','ground');print('far',rows[:17],flush=True);n.step(w,'tap Down;wait 0.2');print('blocked',capturetext(w,'blocked')[-459:],flush=True)
  n.step(w,'tap Enter;wait 0.27');print('result',state(w)[:240],flush=True);game(w);n.archive(w,w+'-refused');assert obs(w+'-refused')==zero
  n.step(w,'tap A;wait 0.32');print('walk',state(w)[:123],flush=True)
  rows=n.cm(w,'D','right');print('warm',rows[:18],flush=True);n.step(w,'tap Down;wait 0.2');print('eligible',capturetext(w,'ready')[-362:],flush=True)
  assert any('light torch at nearby fire' in x for x in rows)
  n.pick(w,rows,'light torch at nearby fire');game(w);print('paid',state(w)[:311],flush=True)
  n.archive(w,w+'-lit');lit=obs(w+'-lit');assert lit[8]>300 and lit[4]==(35,11)
 finally:n.step(w,'quit')
 start(w+'-new',w+'-lit')
 try:
  c=w+'-new';n.archive(c,w+'-kept');assert obs(w+'-kept')==lit
  rows=n.cm(c,'D','torch');print('kept',rows[:17],flush=True);assert any('extinguish torch' in x for x in rows);n.pick(c,rows,'examine');print(capturetext(c,'lit')[:444],flush=True)
 finally:n.step(w+'-new','quit')
def read_gear(w):
 start(w,high)
 try:
  inspect(w);pack(w);select(w,'torch');choose(w,'light torch');print('carried',capturetext(w,'carry')[-372:],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 one('test');read_gear('wet')
