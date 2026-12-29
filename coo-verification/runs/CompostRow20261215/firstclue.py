from campcheck import *
def clue(w,src,yes):
 start(w,src)
 try:
  base=sample(src)
  rows=look(w,'D','new-fire');print(row(w,rows,'relight coals','before-light'))
  assert ('dry brush' in (r/w/'before-light.labels.txt').read_text())==yes
  game(w)
  rows=look(w,'Numpad9','patch');capture(w,'gather')
  game(w)
  after=snap(w,'back');assert base[0:4]==after[0:4] and base[5]==after[5]
 finally:n.step(w,'quit')
if __name__=='__main__':clue('hint-check',edge,False)
