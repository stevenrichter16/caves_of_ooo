from harvest import *
src='second-bank-back'
def menu(w,title):
 rows=n.cm(w,'S',title)
 if any('everything here' in v for v in rows):
  n.pick(w,rows,'everything here');rows=n.snap(w,title+'-all');print('all',rows[:29],flush=True)
  if not any('whole bank gravel' in v for v in rows) and any('settling pocket' in v for v in rows):
   n.pick(w,rows,'settling pocket');rows=n.snap(w,title+'-pocket')
 return rows
def bank(w):
 start(w,src)
 try:
  a=check(src);b=contents(src);rows=menu(w,'deposit')
  print('Sill',rows[:18],flush=True);t=row(w,rows,'whole bank gravel','gravel')
  assert 'same deposit' in t and 'hand sieve' in t and 'Fits' in t,t
  game(w);assert arch(w,'back')==a and contents(w+'-back')==b
  rows=menu(w,'choose');n.pick(w,rows,'whole bank gravel');game(w);watch(w);end=arch(w,'taken')
  print('earned',set(contents(w+'-taken'))-set(b),flush=True)
  assert end[0]==a[0]+10 and any(bp=='SillBankGravel' for _,bp,*_ in contents(w+'-taken'))
  rows=menu(w,'after');print('remaining',rows[:15],flush=True)
  assert not any('whole bank gravel' in v or 'gather exposed silver' in v for v in rows)
  game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':bank('bank-carry')
