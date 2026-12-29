from stow import *
w='key-visible';start(w,'key-in-satchel');pack(w);choose_category(w,'Containers');expand(w);select(w,'spare iron key');capture(w,'key-action');assert 'spare iron key in field satchel' in (r/w/'key-action.labels.txt').read_text();n.step(w,'quit')
w='oil-visible';start(w,'../WardOil20261214/at-still');pack(w);choose_category(w,'Reagents')
select(w,'lamp oil');n.step(w,'tap Escape;wait .20');capture(w,'oil-selected')
labels=(r/w/'oil-selected.labels.txt').read_text();assert 'lamp oil' in labels;n.step(w,'quit')
