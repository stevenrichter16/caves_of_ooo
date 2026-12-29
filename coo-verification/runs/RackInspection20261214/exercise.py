from browse import *
def check(name):
 a=read(r/name); f=a['field_ref']
 result=(a['metadata']['Turn'],f(a['player'],'Ink'),[(i,bp,f(b,'InInventory'),f(b,'InkPaid')) for i,bp,b in a['entries'].values() if bp=='LoanerSpear'])
 print(name,result,flush=True);return result
def see(w,k,name,want):
 n.step(w,k+';wait 0.20'); rows=n.snap(w,name);print(name,rows,flush=True)
 assert want in ' '.join(rows)
 capture(w,name)
def run(w,src):
 start(w,src)
 try:
  rows=n.chat(w,'Numpad7','opening')
  rows=n.choose(w,rows,"what's on the rack",'rack');print('offers',rows,flush=True)
  see(w,'tap Down;tap Down;tap F1','short','33 Ink short')
  see(w,'tap Escape;tap Up;tap Enter','inspect','Rent for 33 Ink')
  n.step(w,'tap Escape;wait 0.22');capture(w,'back')
  game(w);n.archive(w,'cancelled');assert check('cancelled')==check(src)
  rows=n.chat(w,'Numpad7','revisit');rows=n.choose(w,rows,"what's on the rack",'rack2')
  see(w,'tap B','ready','Rent for 33 Ink')
  n.step(w,'tap Enter;wait 0.3');print(n.snap(w,'after'),flush=True);game(w);n.archive(w,'rented');assert check('rented')[1]==6
 finally:n.step(w,'quit')
def reload(w):
 start(w,'rented')
 try:
  n.archive(w,'continued');assert check('continued')==check('rented')
  rows=n.chat(w,'Numpad7','opening');rows=n.choose(w,rows,'work tools','tools');print('tools',rows,flush=True)
  see(w,'tap F1','tool','Ink back')
  game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 run('tally','../FurnitureAvailability20261214/desk-before-reading')
 reload('remember')
