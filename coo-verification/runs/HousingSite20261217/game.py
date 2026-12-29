from replay import *
def show(w,cmd='wait .14',tag=None,pic=False):
 n.step(w,cmd+';wait .22'+(';labels '+tag if tag else '')+(';scene '+tag if tag and pic else ''))
 t=state(w)
 if tag:(r/w/(tag+'.state')).write_text(t)
 print(w, next((k for k in t.splitlines() if k.startswith('zone=')),'unknown'),*[k for k in t.splitlines() if k.startswith('log:')][-2:],flush=True)
 return (r/w/(tag+'.labels.txt')).read_text().splitlines() if tag else t
def launch(w,src):
 start(w,src)
 show(w)
def finish(w):
 n.step(w,'quit')
def merchant(w,tag='shop',side='Numpad9',startAt='shop'):
 if startAt: launch(w,startAt)
 ls=n.chat(w,side,tag+'chat')
 rows=n.choose(w,ls,'Trade',tag+'list')
 print(rows[1],rows[10:52],flush=True)
 assert 'trail hut plan' in rows,rows[:58]
 return rows
def index(rows,name,buy=True):
 group=rows[rows.index('Drams')+1:rows.index('Sell from your pack')] if buy else rows[rows.index('Sell from your pack'):]
 if not buy: group=group[group.index('Drams')+1:]
 return sum(1 for x in group[:group.index(name)] if x.startswith('×'))
def mark(w,rows,name='trail hut plan',buy=True,tag='selected',pic=False):
 nav=index(rows,name,buy)
 seq='tap Tab;' if not buy else ''
 return show(w,seq+(f'rep {nav} Down' if nav else 'wait .1'),tag,pic)
