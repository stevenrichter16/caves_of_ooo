from prev import *
w='free-room'; s='../PackedTray20261215/full';start(w,s)
try:
 zero=show(s);locate(w);choose(w,'gather the vent scale')
 n.step(w,'tap Down;wait 0.2'); print('next',capturetext(w,'next')[-268:]);game(w);n.archive(w,'cancelled');assert show('cancelled')==zero
 drop(w,'watering grimoire');locate(w);choose(w,'gather the vent scale');print(capturetext(w,'fits')[-283:]);n.step(w,'tap Enter;wait 0.42');game(w);log(w);n.archive(w,'collected');assert show('collected')[6]==[('2734',4)]
finally:n.step(w,'quit')
w='kept';start(w,'collected')
try:
 n.archive(w,'continued');assert show('continued')==show('collected')
finally:n.step(w,'quit')
