from coals import *
w='priorpack'
start(w,source)
try:
 pack(w);select(w,'fire-moss');print(itemopts(w));print(capturetext(w,'first')[-467:])
 choose(w,'ablaze');print('preview',capturetext(w,'blaze')[-620:])
 game(w);n.archive(w,w+'-cancel');assert result(w+'-cancel')==result(source)
finally:n.step(w,'quit')
