from exercise import *
w='tool-review'; start(w,'continued')
try:
 rows=n.chat(w,'Numpad7','opening');rows=n.choose(w,rows,'work tools','tools')
 see(w,'tap F1','out','none left')
 see(w,'tap Escape;tap Down;tap F1','tool','3 Ink short')
 game(w);n.archive(w,'after-tools');assert check('after-tools')==check('rented')
finally:n.step(w,'quit')
