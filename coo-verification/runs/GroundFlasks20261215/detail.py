from hot import *
w='decide'
start(w,'earlier-near')
try:
 rows=look(w,'Numpad9','fire');n.pick(w,rows,'cook >>')
 n.step(w,'tap Down;wait 0.28');capture(w,'foods')
 n.step(w,'tap Escape;wait 0.27');assert 'cook >>' in n.snap(w,'back')
 game(w);n.archive(w,'decide-skipped');assert check('decide-skipped')==check('earlier-near')
finally:n.step(w,'quit')
