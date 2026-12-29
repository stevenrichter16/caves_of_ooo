import sys
from control import *
def choices(w):
 rows=look(w,'W','hearth')
 n.pick(w,rows,'ignite')
 a=n.snap(w,'sources')
 print('CHOICES',a,flush=True);return a
def run(w,way):
 start(w,'supplied')
 try:
  before=summarize('supplied','15346');items=packstats('supplied')
  a=choices(w)
  for pos in range(len(a)-1):
   if a[pos] not in ('torch','fire-moss') or a[pos+1] not in ('light coals','can spread'):continue
   hot=a[pos-1];tool=a[pos];mode=a[pos+1];print('row',hot,tool,mode,flush=True)
   if (tool,mode)!=('torch','can spread' if way=='blaze' else 'light coals'):continue
   number=sum(len(x)==1 and x.isalpha()for x in a[:pos])-1
   if number>0:n.step(w,f'rep {number} Down;wait 0.22')
   h=capturetext(w,'torch-selected');print('HINT',h[-372:],flush=True)
   assert ('40 standing' in h)==(way=='blaze')
   if way=='blaze':assert '1 fuel' in h
   else:assert 'cooking' in h
   n.step(w,'tap Enter;wait 0.37');watch(w);game(w);n.archive(w,w+'-lit')
   after=summarize(w+'-lit','15346')
   got=packstats(w+'-lit');assert any(bp=='Torch' and (f<50 if way=='blaze' else f<=50) for i,bp,c,f in got)
   assert after[0][3]==(-58 if way=='blaze' else -18) and after[0][4]==before[0][4]
   rows=look(w,'W','action')
   if any('raw meat' in x.lower() and 'cook' in x.lower()for x in rows):
    n.pick(w,rows,'cook')
   else:
    game(w);pack(w);select(w,'raw meat');print('cook options',itemopts(w),flush=True)
    if not any('cook' in x.lower() for x in itemopts(w)):return
    choose(w,'cook');capture(w,'cooking');n.step(w,'tap Enter;wait 0.36')
   watch(w);game(w);n.archive(w,w+'-meal')
   z=summarize(w+'-meal','15346');out=packstats(w+'-meal');print('COOKED',z[0],out,flush=True)
   return
  raise RuntimeError('No eligible choice')
 finally:n.step(w,'quit')
if __name__=='__main__':run(sys.argv[1],sys.argv[2])
