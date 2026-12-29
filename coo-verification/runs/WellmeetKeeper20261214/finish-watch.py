from lamps import *
def waitline(w,tag):
 for attempt in range(12):
  rows=n.snap(w,tag)
  if not any('Finish text' in x for x in rows):return rows
  n.step(w,'wait 0.6')
 raise RuntimeError(rows)
w='warden-keeps-copy';start(w,'trained-warden');d=approach(w,'52928');rows=n.cm(w,d,'find');n.pick(w,rows,'chat');rows=waitline(w,'start')
n.pick(w,rows,'teach you');rows=waitline(w,'tell');n.pick(w,rows,'this copy');rows=waitline(w,'thanks');print('learned',rows,flush=True)
assert 'monthly re-warding' in ' '.join(rows)
n.pick(w,rows,'good hands');close(w);n.archive(w,'warden-caretaker');n.step(w,'quit')
before=holdings('met-scribe');after=holdings('warden-caretaker');print('custody',before,after,flush=True)
assert before.pop('53069')[0]=='GrimoireCopy' and before==after
inspect('visible-trained','warden-caretaker','52884','warden knows how to maintain')
unbound()
