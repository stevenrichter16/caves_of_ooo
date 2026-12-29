from visit import *
def seat():
 w='your-saved-chair';start(w,'old-seat')
 try:
  rows=leaves(w,'Period','chair');assert 'stand up' in rows, rows
  capture(w,'stand-from-saved-seat');n.pick(w,rows,'stand up');game(w);log(w)
  rows=leaves(w,'Period','chair');assert 'sit in chair' in rows, rows;n.pick(w,rows,'sit in chair');game(w);log(w)
  n.archive(w,'old-seat-again')
 finally:n.step(w,'quit')
 w='chair-continued';start(w,'old-seat-again')
 try:
  rows=leaves(w,'Period','chair');assert 'stand up' in rows,rows
  n.pick(w,rows,'stand up');game(w);n.step(w,'tap A;wait 0.25')
  rows=leaves(w,'D','chair');capture(w,'beside-the-chair');print('beside',rows,flush=True)
 finally:n.step(w,'quit')
def bed():
 w='your-saved-bed';start(w,'old-bed')
 try:
  rows=leaves(w,'Period','bed');assert 'sleep in bed' in rows,rows
  capture(w,'on-a-free-bed');n.pick(w,rows,'sleep in bed');game(w);log(w);n.archive(w,'after-rest')
 finally:n.step(w,'quit')
def blocked(w,src,ident,kind):
 start(w,src)
 try:
  d=approach(w,ident);rows=leaves(w,d if d!='Numpad5' else 'Period',kind);print('adjacent',rows,flush=True);capture(w,'availability-beside')
  n.step(w,'tap S;wait 0.22');print(n.snap(w,'after-choice'),flush=True);capture(w,'chosen-refusal');log(w);game(w);n.archive(w,w+'-end')
 finally:n.step(w,'quit')
if __name__=='__main__':
 option=sys.argv[1]
 if option=='seat':seat()
 elif option=='bed':bed()
 elif option=='busy':blocked('occupied-at-gantry','gantry-rest-at','11100','bed')
 elif option=='sill':blocked('chair-in-sill','../PackedLoanReturns20261214/bought-satchel','52175','chair')
 elif option=='vault':blocked('bed-in-vault','free-bed-vault-beside','14717','bed')
