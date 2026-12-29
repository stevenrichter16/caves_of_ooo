from basket import *
s='../CampGarden20261213/first-cut'
def save(w,tag):
 name=w+'-'+tag;n.archive(w,name);return info(name)
def info(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];m=a['metadata']
 print(src,m['ActiveZoneID'],m['Turn'],a['cells'][p],m['HPSummary'],[(i,b,a['cells'].get(k),f(t,'InInventory')==p,f(t,'StackCount')) for k,(i,b,t) in a['entries'].items() if i in ('15138','23329') or a['cells'].get(k)==(35,12)],flush=True);return a
def look(w,di,snapname):
 rows=n.cm(w,di,snapname);print(snapname,rows[:25],flush=True);return rows
def show(w):
 info(s);start(w,s)
 try:
  for di,tag in [('D','cleared'),('A','still'),('S','grass')]:
   rows=look(w,di,tag)
   if di=='A' and 'examine' in rows:n.pick(w,rows,'examine');snap(w,'still-info')
   back(w)
  save(w,'seen')
 finally:n.step(w,'quit')
if __name__=='__main__':show('scout')
