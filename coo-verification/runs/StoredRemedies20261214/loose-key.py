from baseline import *
w='withdrawn-spare-key';start(w,'iron-box-doorstep')
pack(w);choose_category(w,'Containers');select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Expand contents');select(w,'spare iron key')
print(n.snap(w,'key-actions')[-13:],flush=True);n.cmd(r/'play.py','pick',w,'Take to pack');game(w)
menu=n.cm(w,'Numpad9','next-to-box');n.pick(w,menu,'unlock');print(state(w)[:1200],flush=True)
game(w);n.archive(w,'withdrawn-key-unlocked');n.step(w,'quit')
