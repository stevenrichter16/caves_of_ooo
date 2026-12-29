from clay import *
def inspect(w,item,name):
 pack(w);print('rows',' / '.join(x.strip() for x in inventory_rows(w) if 'clay' in x or 'grit' in x or 'sieve' in x),flush=True)
 select(w,item);o=itemopts(w);print('actions',item,o,flush=True)
 if any('screen' in q for q in o):choose(w,'screen')
 print(name,capturetext(w,name)[-395:],flush=True);game(w)
 return o
def take(w,src,wet=True):
 start(w,src)
 try:
  d,k,item=('A','gather loose','rain-loosened') if wet else ('W','harvest','dry clay spoil')
  rows=n.cm(w,d,'site');print(rows[:12],flush=True);row(w,rows,k,'gather');n.pick(w,rows,k);game(w);watch(w);arch(w,'gathered')
  choices=inspect(w,item,'packet')
  if not wet:return
  n.step(w,'tap D;rep 3 W;wait 0.34');watch(w);arch(w,'cloth')
  inspect(w,item,'shelter')
  rows=n.cm(w,'Numpad9','frame');print('frame',rows[:36],flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 for tag,w in [('wet',True),('dry',False)]:
  try:take('before-'+tag,'bank-start',w)
  except Exception as e:print('err',repr(e),flush=True)
