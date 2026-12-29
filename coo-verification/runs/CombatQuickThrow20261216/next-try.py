from actionsquick import *
with session(sys.argv[1],'live-flask-save') as w:
 a=state(w)
 b=act(w,'tap C;tap Numpad3;wait .2;tap Enter','opening')
 capture(w,'pile')
 assert mode(b)=='PickupOpen'
 c=act(w,'tap F1','details')
 capture(w,'info')
 for tag in ['pile','info']:
  print(tag,(r/w/(tag+'.labels.txt')).read_text()[:375].replace('\n',' | '),flush=True)
 print(brief(c)[-3:],flush=True)
 assert place(a)==place(c) and packline(a)==packline(c)
