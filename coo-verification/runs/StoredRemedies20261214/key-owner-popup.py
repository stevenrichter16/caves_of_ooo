from baseline import *
w='key-owner-popup';start(w,'stored-key-reloaded');pack(w);choose_category(w,'Containers');select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Expand contents')
rows=inventory_rows(w);cursor=int(re.search(r'inventory pane=\d+ equip=\d+ cursor=(\d+)',state(w)).group(1));choices=[(i,s.strip()) for i,s in enumerate(rows) if s.startswith(' ')]
before=next(j for j,(i,s) in enumerate(choices) if i==cursor);after=next(j for j,(i,s) in enumerate(choices) if 'spare iron key' in s)
if before!=after:n.step(w,f'rep {abs(after-before)} '+('Down' if after>before else 'Up')+';wait .2')
labels=n.snap(w,'on-key');assert 'spare iron key' in labels,labels
n.step(w,'tap Enter;wait .24');labels=n.snap(w,'selected-child');assert 'spare iron key in field satchel' in labels,labels;capture(w,'key-in-satchel');game(w);n.step(w,'quit')
