from field import *
def atstate(w,name):
 return (r/w/(name+'.txt')).read_text()
def obs(w,name):
 return (r/w/(name+'.obs')).read_text().strip()
def doses(w,name):
 return [l for l in atstate(w,name).splitlines() if l.startswith("log: You ") and 'confused' in l.lower()]
def bag(src):
 a=read(r/src);f=a['field_ref'];p=a['pid'];return sorted((i,bp,f(b,'StackCount') or 1,f(b,'Volume')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p)
def check(w,name,penalty):
 value=obs(w,name)
 assert ('agi20:dv8:raw-2:cf' if penalty else 'agi22:dv11:raw0:cf:') in value.split('urqu')[0],value
if __name__=='__main__':
 print('old and new first entry',doses('old-throw','enter'),doses('new-throw','enter'))
 assert len(doses('old-throw','enter'))>=3
 assert doses('new-throw','enter')==['log: You are confused!']
 for w in ['new-throw','new-leaf','new-cover','new-both']:
  check(w,'enter',True);check(w,'base',False);check(w,'directed',True)
  assert '2699@38,12/' in obs(w,'directed')
  assert "Lower Agility" in atstate(w,'look') and 'dodge' in atstate(w,'look')
  assert len(doses(w,'look'))==1,(w,doses(w,'look'))
 for w in ['new-reload','new-wait']:
  check(w,'continued',True);check(w,'directed',True)
  assert obs(w,'continued')==obs('new-leaf','back')
 for w,t in [('new-leaf','used'),('new-reload','used'),('new-wait','out'),('new-throw','exit'),('older-fog','out'),('cure-kept','continue'),('natural-kept','continue')]:
  check(w,t,False)
  print(w,t,doses(w,t))
 a=bag('new-leaf-save');b=bag('new-reload-clean');c=bag('new-wait-clean')
 assert a==c and b==[x for x in a if x[1]!='AbsentmintLeaf'] and len(a)==len(b)+1
 assert b==bag('cure-kept-resaved') and c==bag('natural-kept-resaved')
 print('The existing saved confusion was retained and each recovery route persisted.')
