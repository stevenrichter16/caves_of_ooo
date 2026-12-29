from browse import *
def leaves(w,d,kind):
 rows=n.cm(w,d,'furniture')
 if not any(kind in x.lower() for x in rows[:1]) and any('everything here' in x for x in rows):
  n.pick(w,rows,'everything here');rows=n.snap(w,'pile');n.pick(w,rows,kind);rows=n.snap(w,'furniture-in-pile')
 print(rows,flush=True);return rows
def go(w,path,ident,kind):
 start(w,path)
 try:
  d=approach(w,ident);n.archive(w,w+'-beside');rows=leaves(w,d,kind);game(w);n.step(w,'tap '+d+';wait 0.23')
  a=snap_save(w,w+'-at');target=next(a['cells'][k] for k,(i,b,v) in a['entries'].items() if i==ident)
  print('underfoot',a['cells'][a['pid']],target,flush=True);assert a['cells'][a['pid']]==target
  rows=leaves(w,'Period',kind);action=next(x for x in rows if x in ('sit in chair','sleep in bed') or (kind=='bed' and ('sleep' in x or 'rest' in x) and 'band' not in x and 'until' not in x))
  n.pick(w,rows,action);game(w);log(w);n.archive(w,w+'-used')
 finally:n.step(w,'quit')
if __name__=='__main__':
 if sys.argv[1]=='chair':go('free-chair-tine','../RegionalToolReturns20261214/tine-arrival','95983','chair')
 else:go('free-bed-vault','../PackStorageCategories20261214/vault-resaved','14717','bed')
