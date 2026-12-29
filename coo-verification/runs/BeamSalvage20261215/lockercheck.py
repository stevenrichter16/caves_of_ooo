from fieldhaul import *
w='check-locker'
start(w,sled)
try:
 rows=look(w,'W','north');n.pick(w,rows,'throw');n.step(w,'wait 0.3');watch(w);print('text',capturetext(w,'choice')[:248]);game(w)
 pack(w);select(w,'cargo sled');print('sled',itemopts(w)[:6]);capture(w,'sled');game(w)
 n.archive(w,w+'-back');assert details(w+'-back')==details(sled)
finally:n.step(w,'quit')
