from air import *
from peat import capturetext,row
sill='../StumpPithGround20261128/archives/BeforeWick'
field='../ScraperChoice20261215/water-bank'
def check(w,src,key):
 start(w,src)
 try:
  rows=n.cm(w,key,'initial');print('before',rows[:31],flush=True)
  if src==field:
   n.pick(w,rows,'spread brine');game(w);log(w);n.archive(w,'film')
   rows=n.cm(w,key,'again');print('after',rows[:40],flush=True)
  capturetext(w,'top')
  if 'spread a material' in str(rows):
   n.pick(w,rows,'spread a material');print('spread',capturetext(w,'spread')[:700],flush=True)
  game(w)
  pack(w);select(w,'prismreed pith');print('pith',itemopts(w),flush=True);choose(w,'wick');capturetext(w,'pith')
 finally:n.step(w,'quit')
if __name__=='__main__':
 check('brine',field,'W')
 check('oil',sill,'A')
