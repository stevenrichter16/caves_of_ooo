from mire import *
def obs(src):
 a=read(r/src);f=a['field_ref'];items=a['entries']
 found=sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in items.values() if bp in ('Dagger','AcidCrust','RimeFlake') and f(b,'InInventory')==a['pid'])
 stocks=sorted((i,a['cells'].get(k),f(b,'Capacity'),f(b,'Available'),f(b,'LastTick')) for k,(i,bp,b) in items.items() if k in a['cells'] and b'SourceStock' in b)
 result=(a['metadata']['Turn'],a['cells'][a['pid']],a['metadata']['HPSummary'],next(f(b,'Volume') for i,bp,b in items.values() if i=='19084'),found,stocks)
 print(src,result,flush=True);return result
def saveobs(w,key):
 game(w);n.archive(w,w+'-'+key);return obs(w+'-'+key)
def main(w,mode,ref):
 src={'foot':'../GinmereMire20261215/shore-step-entered','bank':'../GinmereMire20261215/shore-step-edge','back':ref+'-foot-earned','rime':'../NestReturn20261215/first-by','cold':ref+'-rime-earned'}[mode]
 start(w,src)
 try:
  before=obs(src);trace(w)
  if mode in ('back','cold'):
   assert saveobs(w,'loaded')==before
   rows=n.cm(w,'Period','underfoot');print(rows[:14],flush=True)
   shot(w,'revisit');game(w);assert saveobs(w,'inspected')==before
  else:
   if mode=='rime':
    n.walk(w,src,61,4,w+'-vent');trace(w);before=obs(w+'-vent')
   verb='shave' if mode=='rime' else 'skim'
   dr='Numpad7' if mode=='bank' else 'Period'
   rows=n.cm(w,dr,'before')
   print(rows[:19],flush=True);shot(w,mode+'-menu')
   assert sum(verb in s.lower() and 'dagger' in s.lower() for s in rows)==1
   game(w);assert saveobs(w,'cancelled')==before
   rows=n.cm(w,dr,'choice');n.pick(w,rows,verb+' ');trace(w)
   after=saveobs(w,'earned')
   assert after[0]==before[0]+10 and after[1]==before[1] and after[3]==60
   assert ('2679','Dagger',1) in after[4]
   assert len(after[4])==len(before[4])+1 and any(bp==('RimeFlake' if mode=='rime' else 'AcidCrust') and qty==1 for _,bp,qty in after[4])
   assert len(after[5])==1 and after[5][0][2]==after[5][0][3]+1
  print('PASS',w,flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':main(*args[1:4])
