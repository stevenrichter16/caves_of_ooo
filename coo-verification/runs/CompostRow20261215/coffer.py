from verifyspill import *
trail='../WorkshopShift20261213/earned-working-box'
def walkto(w,src,x,y,name):
 m=n.cmd(r/'walk.py',r/src,x,y).strip();print('planned steps',m,flush=True);n.step(w,m+';wait 0.45');watch(w);game(w)
 n.archive(w,name);a=read(r/name);print('saved',a['metadata']['HPSummary'],a['metadata']['Turn'],a['cells'][a['pid']],flush=True)
 return a['cells'][a['pid']]==(x,y)
def investigate(w,src):
 start(w,src)
 try:
  a=read(r/src);print('initial',a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][a['pid']])
  if src==trail:
   if not walkto(w,src,29,3,w+'-chest'):return
   rows=look(w,'D','chest');capture(w,'lid');game(w);src=w+'-chest'
  if not walkto(w,src,72,7,w+'-coffer'):return
  rows=look(w,'D','coffer');capture(w,'weight')
  if 'examine' in rows:n.pick(w,rows,'examine');print(capturetext(w,'read')[:763]);game(w)
  if any('haul' in s.lower() for s in rows):
   rows=look(w,'D','haul');n.pick(w,rows,'haul');watch(w);game(w);n.step(w,'tap A;wait 0.3');watch(w);game(w);n.archive(w,w+'-moved');print('new pos',entities(read(r/(w+'-moved')),'StoneCoffer'))
 finally:n.step(w,'quit')
if __name__=='__main__':investigate(sys.argv[1],sys.argv[2] if len(sys.argv)>2 else trail)
