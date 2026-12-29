import navigate as n
import importlib.util
spec=importlib.util.spec_from_file_location('freight',n.r/'freight-final.py')
f=importlib.util.module_from_spec(spec);spec.loader.exec_module(f)
for w,src in [('offer-light-final','by-client'),('offer-short-final','burden-client')]:
 n.w=w;f.spawn(w,src);rows=f.show_offer(w)
 assert 'both marked banks' in str(rows) and ('123 lb free' if w=='offer-light-final' else 'need 1 lb') in str(rows),rows
 n.step(w,'tap Q;wait 0.3')
 assert 'Keep any loose goods' in f.state(w)
 n.step(w,'quit')
w=n.w='held-final';f.spawn(w,'direct-load')
n.step(w,'tap LeftShift Comma;wait 0.35;tap A;wait 0.35;tap LeftShift Period;wait 0.95')
d=n.seek('23141')
n.pick(w,n.cm(w,d,'release-job'),'release this')
rows=f.show_offer(w);assert 'already carry' in str(rows)
n.step(w,'tap Q;wait 0.25');s=f.state(w);assert 'already carry' in s and 'The marked source is currently available' not in s
n.pick(w,n.cm(w,d,'sign-again'),'accept this')
n.pick(w,n.cm(w,d,'pay-again'),'deliver sealed');assert 'drams=21' in f.state(w)
n.archive(w,'final-delivery');n.step(w,'quit')
w=n.w='continue-final';f.spawn(w,'final-delivery');assert 'drams=21' in f.state(w)
n.archive(w,'final-continued');n.step(w,'quit')
