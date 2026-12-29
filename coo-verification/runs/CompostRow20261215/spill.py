from verifyrope import *
hot='../RopeAnchor20261215/heat-water-after'
cool='../RopeAnchor20261215/grass-water-after'
spent='../ScraperChoice20261215/spent'
def flask(w,idx=1):
 pack(w)
 rows=inventory_rows(w);cursor=int(re.search(r'inventory pane=\d+ equip=\d+ cursor=(\d+)',state(w)).group(1))
 selectable=[(i,v.strip()) for i,v in enumerate(rows) if v.startswith(' ')]
 origin=next(j for j,(i,v) in enumerate(selectable) if i==cursor)
 matches=[(j,v)for j,(i,v) in enumerate(selectable)if 'liquid flask' in v.lower()]
 print('flasks',matches)
 target=matches[idx][0]
 if target!=origin:n.step(w,f'rep {abs(target-origin)} '+('Down' if target>origin else 'Up'))
 n.step(w,'tap Enter;wait 0.22')
 print('options',itemopts(w)[:25])
def pre(w,src):
 start(w,src)
 try:
  print(state(w)[:110]);flask(w);capture(w,'options')
 finally:n.step(w,'quit')
if __name__=='__main__':pre('old-flask',hot)
