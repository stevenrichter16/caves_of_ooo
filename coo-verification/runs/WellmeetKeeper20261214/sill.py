from revisit import *
from equip import buy
def say(w,ident,tag):
 d=approach(w,ident);n.step(w,'tap C;tap '+d+';wait 0.25');rows=n.snap(w,tag+'-contact');n.pick(w,rows,'chat');return ready(w,tag)
def main():
 w='sill-old';start(w,'../SillShopAccess20261214/continued')
 rows=say(w,'52890','elder');print('elder',rows,flush=True)
 for term in ['lantern oil recipe','lantern']:
  if any(term in s.lower() for s in rows):
   rows=select(w,rows,term,'elder-lantern');print('directions',rows,flush=True);break
 capture(w,'prior-elder-directions')
 for term in ['take','thank','yes']:
  if any(term in t.lower() for i,t in enumerate(rows) if i and re.fullmatch('[a-z]',rows[i-1])):
   rows=select(w,rows,term,'take-paper');print('gives',rows[-14:],flush=True);break
 close(w);n.archive(w,'after-elder')
 rows=merchant(w,'52895');print('wares',rows[:60],flush=True);buy(w,'ward oil','sill-oil');n.archive(w,'bought-oil');n.step(w,'quit')
if __name__=='__main__':main()
