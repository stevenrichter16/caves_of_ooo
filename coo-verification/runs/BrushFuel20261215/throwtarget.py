from fieldhaul import *
w='try-throw'
start(w,sled)
try:
 rows=look(w,'W','north');n.pick(w,rows,'throw');n.step(w,'wait 0.3');watch(w);print('text',capturetext(w,'choice')[:248]);n.step(w,'tap Enter;wait 0.35');watch(w);print(capturetext(w,'attempt')[:240]);n.step(w,'tap D;wait 0.16;tap Enter;wait 0.5');watch(w);print(capturetext(w,'result')[:230]);game(w)
 n.archive(w,w+'-back');assert details(w+'-back')==details(sled)
finally:n.step(w,'quit')
