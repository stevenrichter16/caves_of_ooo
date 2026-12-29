from visit import *
w='cleared-memory';rows=n.snap(w,'pick-person');n.pick(w,rows,'Ostrel');rows=n.snap(w,'person');n.pick(w,rows,'chat');rows=waittalk(w,'farmer-start')
rows=chooseLine(w,rows,'seed account at Tally','paid-answer');print('paid',rows,flush=True);assert 'paid for' in ' '.join(rows)
capture(w,'farmers-answer');end(w,'cleared-memory-continued')
remembered('notice-memory','notice-farmer-compared','wait for harvest')
