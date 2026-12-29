from plants import *
def trial(w,src,ident):
 start(w,src)
 try:
  d=approach(w,ident);print(w,d,state(w)[:160]);n.archive(w,w+'-beside')
  rows=n.cm(w,d,'tree');print('outside',rows,flush=True)
  game(w)
  pack(w);print('tools',[i for i in inventory_rows(w) if 'hatchet' in i.lower()])
  select(w,'hatchet');print('pack',itemopts(w));capture(w,'at-tree')
  choose(w,'Examine');n.step(w,'tap Enter;wait 0.3');capture(w,'examine-tool');print((r/w/'examine-tool.labels.txt').read_text()[:1200])
  game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':trial('grove-walk','../StumpFoundingTrust20261214/ascent-surface','82656')
