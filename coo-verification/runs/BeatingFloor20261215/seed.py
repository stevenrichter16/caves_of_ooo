from wet import *
startpool='../SplitRinse20261215/release-ground-after'
def units(loc):
 a=read(r/loc);pid=a['pid'];f=a['field_ref'];c=a['cells'][pid]
 rows=sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==pid and bp in ['EmberwheatSeed','CandyCarrotSeed'])
 tile=sorted((i,bp,f(b,'Volume'))for tok,(i,bp,b) in a['entries'].items() if a['cells'].get(tok)==c and bp!='Player')
 result=(a['metadata']['Turn'],c,rows,tile);print(loc,result,flush=True);return result
def sow(w,key,src=startpool,step=False):
 start(w,src)
 try:
  units(src)
  if step:n.step(w,'tap D;wait 0.23')
  rows=n.cm(w,'Period','ground');print('C',rows[:28],flush=True)
  n.pick(w,rows,'plant a seed');print(capturetext(w,'plant')[-260:],flush=True)
  n.step(w,'tap '+key+';wait 0.36');game(w);log(w);n.archive(w,w+'-out');units(w+'-out')
  rows=n.cm(w,'Period','cell');print('cell',rows[:20],flush=True);capturetext(w,'planted')
 finally:n.step(w,'quit')
if __name__=='__main__':sow('early','A');sow('early-gladroot','B')
