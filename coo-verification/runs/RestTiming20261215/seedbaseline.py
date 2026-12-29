from bedside import *
def inspect(s):
 a=read(r/s);p=a['pid'];c=a['cells'];f=a['field_ref'];q=c[p];print(s,a['metadata']['Turn'],q,[(i,bp,f(b,'StackCount')) for k,(i,bp,b) in a['entries'].items() if c.get(k)==q or (bp=='CandyCarrotSeed' and f(b,'InInventory')==p)],flush=True)
def tryit(w,src,bytool):
 start(w,src)
 try:
  inspect(src)
  if bytool:
   pack(w);select(w,'gladroot seed');opts=itemopts(w);print('seed',opts,flush=True)
   if any('plant here' in s.lower() for s in opts):
    choose(w,'plant here');capture(w,'packed');n.step(w,'tap Enter;wait 0.35')
  else:
   rows=look(w,'Period','place')
   if any('plant a seed here' in s for s in rows):
    n.pick(w,rows,'plant a seed here');opts=n.snap(w,'seeds');print('Choices',opts,flush=True)
    if 'gladroot seed' in opts:n.pick(w,opts,'gladroot seed')
  watch(w);game(w);n.archive(w,w+'-after');inspect(w+'-after')
  rows=look(w,'Period','consequence');capture(w,'now')
 finally:n.step(w,'quit')
if __name__=='__main__':
 tryit('seed-blanket','baseline-point',False)
 tryit('seed-grass','between-between',False)
 tryit('pack-blanket','baseline-point',True)
