from air import *
base='../CampGarden20261213/first-cut'
def check(w):
 start(w,base)
 try:
  rows=n.cm(w,'D','soil');print('bed',rows[:20]);n.pick(w,rows,'plant a seed');print('seed choices',n.snap(w,'seeds')[:17]);game(w)
  pack(w);print('pack',[x for x in inventory_rows(w) if 'seed' in x.lower()]);select(w,'sumpsieve seed')
  print('menu',itemopts(w));choose(w,'prepared');print('action',capturetext(w,'before')[-391:]);game(w)
  pack(w);select(w,'sumpsieve seed');choose(w,'plant here');n.step(w,'tap Enter;wait 0.32');print('result',state(w)[:419]);game(w);n.archive(w,w+'-tried')
 finally:n.step(w,'quit')
if __name__=='__main__':check('prior')
