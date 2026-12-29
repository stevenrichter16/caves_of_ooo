from bank import *
def same(w,src):
 start(w,src)
 try:
  b=arch(w,'loaded');assert b==check(src) and contents(src)==contents(w+'-loaded')
  rows=menu(w,'spent');print('on return',rows[:14],flush=True);assert not any('whole bank gravel' in v or 'gather exposed silver' in v for v in rows)
  game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 site('final-full',prev+'early-here')
 assert 'southwest' in (r/'final-full/hint.labels.txt').read_text()
 returned('final-continue','final-full-harvest')
 site('final-light',prev+'lighter-light',True)
 bank('final-gravel')
 same('final-return','final-gravel-taken')
