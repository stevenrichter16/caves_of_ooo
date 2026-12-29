from prove import *
w='conduct';start(w,'film')
try:
 rows=ground(w,'W','menu');text=row(w,rows,'spread brine','traits')
 assert 'conducts electricity' in text and 'carries a charge' not in text
 game(w);assert keep(w,'back')==stock('film')
finally:n.step(w,'quit')
use('actual-charge','film','W','electrify ground','SparkRoot')
