from lightcheck import *
w,source=sys.argv[1:3]
start(w,source)
try:
 base=facts(source)
 st=n.step(w,'tap I;wait 0.3')
 assert 'inventory pane=0 ' in st
 n.step(w,'tap Space;wait 0.32')
 show(w,'gear')
 text=(r/w/'gear.labels.txt').read_text()
 if '50 per torch' not in text:
  n.step(w,'tap F;wait 0.28');show(w,'alternatives');text=(r/w/'alternatives.labels.txt').read_text()
 assert '21.4/50' in text and 'no light' in text and 'hand or pack' in text and '72 turns' in text
 game(w)
 assert save(w,'closed')==base
finally:n.step(w,'quit')
