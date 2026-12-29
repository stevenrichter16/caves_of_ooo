from groundcheck import *
base='../FireCookRows20261215/earlier-near'
def food(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];q=a['cells'][p]
 goods=sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and ('Perch' in bp or 'Salt' in bp))
 print('FOOD',src,goods,flush=True)
 return checkpoint(src),goods
def inspectmenu(w,src,name,term):
 start(w,src)
 try:
  b=food(src);pack(w);select(w,name);rows=itemopts(w);print('OPTIONS',rows,flush=True)
  if any(term in t.lower() for t in rows):choose(w,term)
  capture(w,'read');print((r/w/'read.labels.txt').read_text()[-780:],flush=True)
  game(w);n.archive(w,w+'-back');assert food(w+'-back')==b
 finally:n.step(w,'quit')
if __name__=='__main__':inspectmenu('before-fish',base,'lake perch','salt perch')
