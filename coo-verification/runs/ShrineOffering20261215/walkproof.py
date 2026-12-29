from basketplay import *
w='wild-walk'
start(w,wild)
try:
 z=readload(wild,'7178');assert z[:3]==(3900,(1,21),(1,22))
 rows=look(w,'S','south');assert any('take basket' in t for t in rows)
 n.step(w,'tap Down;wait 0.2');capture(w,'take-from-side')
 game(w);n.step(w,'tap Down;wait 0.42');watch(w);assert 'at=1,22 ' in state(w),state(w)[:250]
 n.step(w,'tap G;wait 0.34');watch(w)
 y=receipt(w,'moved','7178');assert y[:3]==(3920,(1,22),'pack') and y[3]==z[3]
finally:n.step(w,'quit')
w='walk-return'
start(w,'wild-walk-moved')
try:
 assert receipt(w,'reloaded','7178')==y
 inspect(w,'brine-and-honeycomb')
finally:n.step(w,'quit')
