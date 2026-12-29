from verifygarden import *
def south(w):
 start(w,'garden-park')
 try:
  rows=look(w,'S','south');n.pick(w,rows,'plant a seed here');n.pick(w,snap(w,'seed'),'sumpsieve');back(w);save(w,'south');garden(w+'-south',7600,(35,12),False,False)
  rows=look(w,'S','growing')
  if 'move to bed (35, 12)' in '|'.join(rows):
   n.pick(w,rows,'move to bed (35, 12)');log(w);back(w);save(w,'moved');garden(w+'-moved',7610,(35,12),True,False)
 finally:n.step(w,'quit')
if __name__=='__main__':south('transplant')
