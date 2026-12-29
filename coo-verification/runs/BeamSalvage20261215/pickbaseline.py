from pockets import *
def visit(w):
 src='pocket-check-beside';start(w,src)
 try:
  for d,t,target in [('A','plant','mendleaf plant'),('D','cache','compost find')]:
   rows=look(w,d,t+'-first');capture(w,t+'-summary')
   n.pick(w,rows,'everything here');rows=menu(w,t+'-all');print(rows[:20],flush=True);n.pick(w,rows,target);rows=menu(w,t+'-chosen');capture(w,t+'-single')
   if any('examine' in x for x in rows):n.pick(w,rows,'examine');print(capturetext(w,t+'-facts')[:480])
   game(w)
  print('back',save(w,'cancel'))
 finally:n.step(w,'quit')
if __name__=='__main__':visit('pick-check')
