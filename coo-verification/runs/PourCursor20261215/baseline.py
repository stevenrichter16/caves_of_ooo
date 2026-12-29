from bank import *
src='../FlaskBank20261215/west-filled'
w='before'
start(w,src)
try:
 rows=glass(w);choose(w,'pour');capture(w,'old-menu');game(w);n.archive(w,w+'-cancel');assert stats(w+'-cancel')==stats(src)
finally:n.step(w,'quit')
