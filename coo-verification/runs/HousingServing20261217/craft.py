from bench import *
def finding(w,term,setup=''):
 keys=';'.join('tap '+letter.upper() for letter in term)
 n.step(w,(setup+';' if setup else '')+'pantry;tap I;tap Tab;tap Slash;'+keys+';tap Enter;tap Enter;wait .24')
 menu=n.snap(w,'menu')
 print('item',oset(w),menu[menu.index('ITEM ACTIONS'):][:10] if 'ITEM ACTIONS' in menu else menu[-9:],flush=True)
 assert any(') Craft with' in s for s in menu)
 return menu
def read(w,label,act=''):
 if act:n.step(w,act+';wait .26;pantry')
 ls=n.snap(w,label)
 (r/w/(label+'.txt')).write_text(state(w))
 print(label,oset(w),ls[ls.index('SELECTED RECIPE')+1:][:9] if 'SELECTED RECIPE' in ls else ls[-7:],flush=True)
 return ls
def visit(w,stock='carried-stock',word='clay',setup='',click=False):
 start(w,'../CampRecipeHints20261216/'+stock if '/' not in stock else stock)
 menu=finding(w,word,setup)
 if click:
  action=next(s for s in menu if ') Craft with' in s)
  n.step(w,'cook-click '+action+';wait .25')
 else:n.cmd(r/'play.py','pick',w,'Craft with')
 ls=read(w,'opened')
 print(ls[:ls.index('SELECTED RECIPE')][-34:] if 'SELECTED RECIPE' in ls else ls[:8],flush=True)
 return ls
def paid(w,act='tap Enter'):
 ls=read(w,'paid',act)
 print((r/w/'pantry.txt').read_text().splitlines()[-1][-313:],flush=True)
 print([s for s in state(w).splitlines() if s.startswith('log:')][-5:],flush=True)
 return ls
def rest(w,name):
 for i in range(6):
  if state(w).startswith('input=Normal'):break
  n.step(w,'tap Escape;wait .24')
 assert state(w).startswith('input=Normal')
 n.archive(w,name)
 n.step(w,'quit')
def again(w,src):
 start(w,src)
 n.step(w,'pantry')
 print(oset(w),(r/w/'pantry.txt').read_text()[-317:],flush=True)
 n.step(w,'quit')
