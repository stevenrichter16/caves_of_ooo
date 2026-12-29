from basket import *
s='../LampveinFanPreview20261127/archives/Thick'
def gas(src):
 a=read(r/src);f=a['field_ref'];q=a['pid'];m=a['metadata']
 result=(m['ActiveZoneID'],m['Turn'],a['cells'][q],m['HPSummary'],[(i,bp,a['cells'].get(k),f(b,'_density')) for k,(i,bp,b) in a['entries'].items() if a['cells'].get(k)==(44,12) and 'gasCloud' in bp])
 print(src,result,flush=True)
 return result
def view(w,tag,before):
 rows=n.cm(w,'D',tag+'-c');print(rows[:24],flush=True)
 if 'examine' not in rows or 'gas' not in rows[0].lower() or w.startswith('select'):
  if any(t.lower().startswith('<< everything') for t in rows):
   n.pick(w,rows,'<< everything');rows=snap(w,tag+'-all')
   n.pick(w,rows,'marsh gas');rows=snap(w,tag+'-chosen')
 expect='Density '+str(before[-1][0][-1])
 assert rows.count('examine')==1 and expect in ' '.join(rows), (expect,rows)
 assert any('wear a filter' in t for t in rows)
 capture(w,tag+'-menu')
 n.pick(w,rows,'examine');tx=' '.join(snap(w,tag+'-read'));capture(w,tag+'-inspect')
 assert expect in tx and 'thin cloud can poison' in tx,tx
 back(w);n.archive(w,w+'-'+tag)
 assert gas(w+'-'+tag)==before
def check(w,src,wait=False):
 before=gas(src);start(w,src)
 try:
  view(w,'first',before)
  if wait:
   n.step(w,'tap Period;wait 0.39');n.archive(w,w+'-wait');after=gas(w+'-wait')
   assert after[1]==before[1]+10
   if after[-1]:view(w,'second',after)
 finally:n.step(w,'quit')
if __name__=='__main__':check(*args[1:])
