from basketplay import *
w='wild-again'
start(w,wild)
try:
 z=readload(wild,'7178');assert z[:3]==(3900,(1,21),(1,22))
 rows=look(w,'S','south');assert any('take basket' in t for t in rows)
 game(w);n.step(w,'tap Down;wait 0.45');watch(w)
 if 'at=1,22 ' in state(w):n.step(w,'tap G;wait 0.34')
 else:
  rows=look(w,'S','beside');n.pick(w,rows,'take basket')
 watch(w);y=receipt(w,'moved','7178');assert y[2]=='pack' and y[3]==z[3]
finally:n.step(w,'quit')
