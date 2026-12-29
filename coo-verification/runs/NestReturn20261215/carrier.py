from water import *
src='../PuddleAmount20261215/proof-grass-cancel'
def shot(w,tag):
 capture(w,tag)
 txt=(r/w/(tag+'.labels.txt')).read_text().splitlines();print('READ',tag,txt[:34],flush=True);return txt
def snap(w,tag):
 game(w);n.archive(w,w+'-'+tag);a=water(w+'-'+tag);print('STOCK',w,tag,a,flush=True);return a
def filllist(w,tag):
 rows=n.cm(w,'A','c-'+tag);print('TOP',rows,flush=True)
 n.pick(w,rows,'fill a vessel');return shot(w,tag)
def menu(w,s):
 pack(w);select(w,s);print('ITEM',s,itemopts(w),flush=True)
def examine(w,s,tag):
 menu(w,s);choose(w,'examine');n.step(w,'tap Enter;wait 0.3');lines=shot(w,tag);game(w);return ' '.join(lines)
def world(w,name):
 opts=filllist(w,'at-water');n.pick(w,opts,name);watch(w);game(w);shot(w,'result');return snap(w,'after')
def prepare():
 w='carrier-setup'
 start(w,src)
 try:
  print('START',water(src));n.step(w,'supply-carriers;wait 0.24');receipt=(r/w/'supplied.txt').read_text()
  print(receipt);assert receipt.count('True')==4
  before=snap(w,'stock');assert len(before[4])==4
  examine(w,'drawgourd shell','empty');examine(w,'sunbladder shell','small')
  world(w,'sunbladder shell');examine(w,'sunbladder shell','full')
 finally:n.step(w,'quit')
if __name__=='__main__':prepare()
