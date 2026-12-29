from prove import *
w='final-pack'
start(w,'spent')
try:
 opts=menu(w,'choices');assert '(NE)' in opts[0] and 'unavailable' in opts[1]
 n.step(w,'tap Enter;wait 0.33');game(w);n.archive(w,w+'-after');assert facts(w+'-after')==facts('oldpaid')
finally:n.step(w,'quit')
w='final-continued';start(w,'final-pack-after')
try:
 n.archive(w,w+'-kept');assert facts(w+'-kept')==facts('oldpaid')
 pack(w);select(w,'scraper');choose(w,'examine');n.step(w,'tap Enter;wait 0.3');print(capturetext(w,'reader')[:770])
finally:n.step(w,'quit')
