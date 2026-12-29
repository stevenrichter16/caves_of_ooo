from hollow import *
def contents(source):
 a=read(r/source);f=a['field_ref'];idx=next(i for i,(k,bp,b) in a['entries'].items() if k=='10336')
 data=(a['metadata']['Turn'],a['cells'][a['pid']],sorted((k,bp,('log' if f(b,'InInventory')==idx else 'pack' if f(b,'InInventory')==a['pid'] else 'other')) for i,(k,bp,b) in a['entries'].items() if k in ('7519','10337','10338') or f(b,'InInventory')==idx))
 print(source,data,flush=True);return data
def preview(w,tag):
 pack(w);select(w,'rough field haft');offer=itemopts(w);print(tag,offer,flush=True)
 assert len([o for o in offer if 'hollow log' in o])==1;choose(w,'hollow log');capture(w,tag)
def put(w):
 start(w,src)
 try:
  preview(w,'target');game(w);n.archive(w,w+'-cancel');assert contents(src)==contents(w+'-cancel')
  preview(w,'pay');n.step(w,'tap Enter;wait 0.27');watch(w);game(w);n.archive(w,w+'-deposited')
  assert contents(w+'-deposited')==contents('put-away')
  m=look(w,'D','east');n.pick(w,m,'open');print(n.snap(w,'inside')[:20],flush=True);capture(w,'three');game(w)
  n.step(w,'tap A;wait 0.26');watch(w);pack(w);select(w,'watering grimoire');print('after step',itemopts(w),flush=True);assert not any('hollow log' in o for o in itemopts(w));game(w)
  n.step(w,'tap D;wait 0.24');watch(w);n.archive(w,w+'-returned');assert contents(w+'-returned')[1:]==contents('put-away')[1:]
 finally:n.step(w,'quit')
def take(w,source):
 start(w,source)
 try:
  n.archive(w,w+'-fresh');assert contents(w+'-fresh')==contents(source)
  m=look(w,'D','east');n.pick(w,m,'open');s=n.snap(w,'inside');print(s,flush=True);capture(w,'restored')
  n.pick(w,s,'rough field haft');watch(w);game(w);n.archive(w,w+'-collected');assert contents(w+'-collected')[2]==contents(src)[2]
 finally:n.step(w,'quit')
if __name__=='__main__':
 w=sys.argv[1];put(w);take(w+'-fresh',w+'-returned')
