from browse import *
poison=Path.home()/'coo-verification/checkpoints/SumpsieveGasPad20261127/Poisoned7160'
def stow(w,name):
 select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Stow from pack')
 cursor=0
 for t in range(20):
  labels=n.snap(w,'stow-page-'+str(t));options=[s for s in labels[labels.index('STOW INTO field satchel')+1:] if s.startswith('Stow ') or s in ('View contents','Back to pack')]
  page=next((re.search(r'(\d+)-(\d+) / (\d+) choices',s) for s in labels if 'choices - scroll' in s),None)
  begin=int(page[1])-1 if page else 0
  if 'Stow '+name in options:
   delta=begin+options.index('Stow '+name)-cursor
   if delta:n.step(w,f'rep {abs(delta)} '+('Down' if delta>0 else 'Up'))
   n.step(w,'tap Enter;wait .20;tap Escape;wait .20');return
  assert page,(labels,name)
  adv=min(5,int(page[3])-1-cursor);assert adv
  n.step(w,f'rep {adv} Down');cursor+=adv
def child(w):
 pack(w);choose_category(w,'Containers');select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Expand contents');select(w,'sumpsieve pad')
def setup():
 w='stage-satchel';start(w,poison);n.step(w,'stage-pad-fixture');n.archive(w,'loose-and-bag');print((r/w/'fixture-ids').read_text(),flush=True)
 pack(w);stow(w,'sumpsieve pad');game(w);n.archive(w,'poison-and-bag');n.step(w,'quit')
def old():
 w='prior-bag';start(w,'poison-and-bag');child(w);rows=n.snap(w,'before');print(rows[-10:],flush=True)
 assert 'Take to pack' in rows and not any(s.startswith('Apply one') for s in rows);capture(w,'before-options');n.step(w,'quit')
if __name__=='__main__': setup();old()
