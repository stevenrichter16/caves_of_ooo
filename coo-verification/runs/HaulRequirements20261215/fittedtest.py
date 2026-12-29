from haulplay import *
def onload(w,d,name):
 rows=look(w,d,name+'-first')
 if 'haul' in rows or 'let go' in rows:return rows
 if any('everything here' in l for l in rows):
  n.pick(w,rows,'everything here');rows=n.snap(w,name+'-pile');print('pile',rows[:14],flush=True)
 if any("cutters' surviving locker" in l for l in rows):
  n.pick(w,rows,"cutters' surviving locker");rows=n.snap(w,name+'-locker');print('piece',rows[:18],flush=True)
 return rows
if __name__=='__main__':
 w='picked-locker';start(w,'check-sled-fitted')
 try:
  rows=onload(w,'W','test');capture(w,'object');n.pick(w,rows,'haul');watch(w);game(w);rows=onload(w,'W','held');capture(w,'hauled')
  game(w);n.step(w,'tap S;wait 0.43');watch(w);rows=onload(w,'W','moved');n.pick(w,rows,'let go');watch(w);keep(w,'release')
 finally:n.step(w,'quit')
