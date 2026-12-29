from prove import *
def review(w,src,d,want):
 start(w,src)
 try:
  rows=ground(w,d,'now')
  row(w,rows,want,'traits');game(w);assert keep(w,'back')==stock(src)
 finally:n.step(w,'quit')
review('choice-oil',sill,'A','spread oil')
review('choice-brine','film','W','spread brine')
use('latest-frost','film','W','freeze wet ground','FrostLichen')
use('latest-clean',sill,'A','wick oil','PrismreedPith')
