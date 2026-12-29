from actions import *

def start(w,src):
 cmd(r/'play.py','start',w,src)
 out=step(w,'wait 0.65;tap C;wait 1.0')
 assert out.startswith('input=Normal'),out[:100]

w='hold-water';start(w,'growing-with-refill')
rows=cm(w,'D','early'); print('same starting choice',rows[-1],flush=True)
step(w,'tap Escape;rep 39 Period')
rows=cm(w,'D','needed');print('needed',rows[-1],flush=True);pick(w,rows,'water with')
step(w,'rep 8 Period');archive(w,'waited-ripe');step(w,'quit')

w='early-water';start(w,'growing-with-refill')
rows=cm(w,'D','first');print('early',rows[-1],flush=True);pick(w,rows,'water with')
step(w,'rep 39 Period')
rows=cm(w,'D','needed');print('again',rows[-1],flush=True);pick(w,rows,'water with')
step(w,'rep 7 Period');archive(w,'early-ripe');step(w,'quit')

w='capacity';start(w,'full-pack')
step(w,'tap I;tap Tab;wait 0.15');print('pack',snap(w,'full')[:8],flush=True);step(w,'tap Escape')
rows=cm(w,'D','full-gather');pick(w,rows,'harvest into your pack')
archive(w,'overflow');print((r/w/'state.txt').read_text().splitlines()[:7],flush=True);step(w,'quit')

w='overflow-return';start(w,'overflow');archive(w,'overflow-kept');step(w,'quit')

w='town-return';start(w,'sold')
archive(w,'sale-kept')
step(w,'tap LeftShift Comma;wait 0.3;tap S;wait 0.35;tap LeftShift Period;wait 0.95')
archive(w,'back-in-fen');print((r/w/'state.txt').read_text().splitlines()[:6],flush=True)
