from top import *
def feed(w,d):
 rows=look(w,d,'hearth');n.pick(w,rows,'fuel fire');return menu(w,'fuel')
def return_to(w,src,d):
 start(w,src)
 try:
  n.archive(w,w+'-resaved');assert stock(src)==stock(w+'-resaved');rows=look(w,d,'confirmed');capture(w,'confirmed');game(w)
 finally:n.step(w,'quit')
def wait_first(w):
 start(w,'south-hot')
 try:
  s=stock('south-hot');a=feed(w,'S');capture(w,'partial')
  assert '+0.5 fuel' in ' '.join(a) and '9.5 lost' in ' '.join(a)
  game(w);n.archive(w,w+'-back');assert stock(w+'-back')==s
  n.step(w,'rep 19 Period;wait 0.5');watch(w);n.archive(w,w+'-ready');stock(w+'-ready')
  a=feed(w,'S');capture(w,'enough');use(w,a,'timber');game(w);n.archive(w,w+'-fed');stock(w+'-fed');look(w,'S','more');game(w)
 finally:n.step(w,'quit')
def cold(w):
 start(w,'east-built')
 try:
  a=feed(w,'D');capture(w,'single');n.step(w,'tap Right;wait 0.25');b=menu(w,'full');capture(w,'all');n.step(w,'tap Enter;wait 0.28');watch(w);game(w);n.archive(w,w+'-loaded');stock(w+'-loaded');look(w,'D','cold');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 import sys
 tag=sys.argv[1]
 top(tag+'-feed','south-hot','S')
 wait_first(tag+'-wait')
 return_to(tag+'-return',tag+'-wait-fed','S')
 cold(tag+'-cold')
