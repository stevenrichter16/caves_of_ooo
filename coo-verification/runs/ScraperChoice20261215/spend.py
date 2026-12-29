from fieldcheck import *
def drain(w):
 start(w,'between')
 try:
  for j in range(6):
   rows=n.cm(w,'Numpad3','steam'+str(j))
   item=next((line for line in rows if 'scrape ' in line),'')
   print(j,item,flush=True)
   if not item or 'spent' in str(rows).lower() or 'blocked' in item.lower(): game(w);break
   n.pick(w,rows,'scrape vent');game(w)
   print(state(w).splitlines()[1],flush=True)
   if j==0:
    n.archive(w,'firstgrain');details('firstgrain');a=read(r/'firstgrain');remaining=next(a['field_ref'](b,'Available') for i,bp,b in a['entries'].values() if i=='2383')
    print('left',remaining)
   if j==remaining:break
  n.archive(w,'spent');details('spent')
  rows=n.cm(w,'Numpad9','ash');print('ash',rows[:17],flush=True);row(w,rows,'scrape vent','ash-c');game(w)
  look(w,'spent-pack')
  rows=n.cm(w,'Numpad9','ash-again');n.pick(w,rows,'scrape vent');game(w);log(w);n.archive(w,'oldpaid');details('oldpaid')
 finally:n.step(w,'quit')
if __name__=='__main__':drain('empty')
