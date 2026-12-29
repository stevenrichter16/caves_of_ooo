from depths import *
w='cut-rope'
start(w,stops+'cave-stone-on')
try:
 n.walk(w,stops+'cave-stone-on',50,7,w+'-near')
 rows=look(w,'D','old-pin');assert not any('climb' in row for row in rows)
 n.pick(w,rows,'examine');print(capturetext(w,'old-anchor')[:525])
 game(w);n.step(w,'tap D;wait 0.3');watch(w)
 rows=look(w,'Period','no-way-down');assert not any('climb' in row or 'descend stairs' in row for row in rows)
 game(w);n.archive(w,w+'-end');assert pose(w+'-end',False)[1]==(51,7)
 print('OK unrigged')
finally:n.step(w,'quit')
