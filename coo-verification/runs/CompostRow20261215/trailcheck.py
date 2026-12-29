from campcheck import *
def standing(w,src):
 start(w,src)
 try:
  sample(src)
  rows=look(w,'Numpad7','both')
  capture(w,'standing')
  n.pick(w,rows,'kindle dry brush');watch(w);game(w)
  snap(w,'changed');look(w,'Numpad7','burning');capture(w,'burns')
  game(w);n.step(w,'tap Period;wait 0.35');watch(w)
  snap(w,'turn');look(w,'Numpad7','later');game(w)
 finally:n.step(w,'quit')
def heat(w,src,term):
 start(w,src)
 try:
  st=sample(src);assert st[0]==3500 and st[2]==(37,15)
  rows=look(w,'A','empty');n.pick(w,rows,'fuel fire');rows=menu(w,'two')
  assert 'brush kindling' in rows and '+5 fuel' in rows and any('10 fuel' in t for t in rows)
  if term=='brush kindling':
   n.step(w,'tap Down;wait 0.2')
  capture(w,'two-fuels')
  n.pick(w,rows,term);watch(w);game(w)
  st=snap(w,'fed')
  assert st[0]==3510 and st[4][0][3]==(5 if term=='brush kindling' else 10)
  rows=look(w,'A','cold');capture(w,'ignite')
  n.pick(w,rows,'fire-moss');watch(w);game(w)
  st=snap(w,'lit');assert st[0]==3520
  rows=look(w,'A','flame');capture(w,'camp')
  assert not any(item[1]=='FireMoss' for item in st[-1])
  game(w)
 finally:n.step(w,'quit')
def burntime(w,src):
 start(w,src)
 try:
  assert sample(src)==snap(w,'continue')
  rows=look(w,'A','back-again');capture(w,'kept')
  game(w);i=next(t for t in rows if 'Flame remaining:' in t)
  turns=int(re.search(r'\d+',i).group(0));assert 1<turns<=60,turns
  n.step(w,f'rep {turns-1} Period;wait 0.35');watch(w);snap(w,'last')
  rows=look(w,'A','last-turn');game(w)
  n.step(w,'tap Period;wait 0.35');watch(w);snap(w,'out')
  rows=look(w,'A','after');capture(w,'expired')
 finally:n.step(w,'quit')
if __name__=='__main__':
 standing('standing','field-stop-arrived')
 heat('small','field-stop-ready','brush kindling')
 heat('long','field-stop-ready','salvaged timber')
 burntime('small-continue','small-lit')
