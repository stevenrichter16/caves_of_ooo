from cost import *
def collect(w):
 start(w,'walk-tar-beside')
 try:
  pack(w);select(w,'liquid flask')
  choose(w,'pour cold-proofing west')
  n.step(w,'tap Enter;wait 0.25');watch(w);game(w)
  n.archive(w,w+'-empty');stock(w+'-empty')
  rows=look(w,'D','oil');capture(w,'offer')
  if any('fill with oil' in l.lower()for l in rows):
   n.pick(w,rows,'fill with oil');watch(w);game(w);n.archive(w,w+'-full');stock(w+'-full')
   rows=look(w,'D','spent');capture(w,'reduced')
 finally:n.step(w,'quit')
collect('take-oil')
