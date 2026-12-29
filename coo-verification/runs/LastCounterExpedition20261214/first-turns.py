from tactics import *
from attrition import nearby
w=sys.argv[1];a=read(n.cur);q=a['cells'][a['pid']];target=next(t for t in nearby(a) if t[1]=='DuneLurker' and t[4]==9)
lob(w,'poison gas grenade',target[2],target[3]);n.step(w,'tap D;wait 0.18');n.step(w,'tap Digit4;tap Numpad7;wait 0.18');n.step(w,'tap F5;wait 0.18');a=read(n.cur);bird=next(t for t in nearby(a) if t[1]=='SkySari')
lob(w,'fire tonic',bird[2],bird[3]);n.step(w,'tap F5;wait 0.19');show(read(n.cur))
