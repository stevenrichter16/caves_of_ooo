from reload import *
def game(w,f='first'):
 return (r/w/(f+'.txt')).read_text()
def fight(w):
 return [l for l in game(w).splitlines() if l.startswith("log:")]
def take(a,t):
 return next(l for l in a if t in l)
def seen(w):
 a=info(w)
 return a['glow'][0][1],a['visible'],a['dropped'],a['light'],a['hp']
def verify(natural,prefix,recheck=False):
 print('Original',seen('firstwalk-approach'),seen('firstwalk-first'))
 assert seen('firstwalk-approach')==((22,1),0,0,True,'27/42')
 log=fight('firstwalk')
 assert log.index(take(log,'something misses'))<log.index(take(log,'drops from the ceiling'))
 assert seen(natural+'-approach')==((21,0),0,0,True,'27/42')
 assert 'glowmaw' not in take(game(natural,'look').splitlines(),'focus=').lower()
 c=fight(natural);print('Earned',seen(natural+'-approach'),seen(natural+'-first'),c[-6:])
 assert sum('drops from the ceiling' in s for s in c)==1
 assert not any('something' in s or 'glowmaw' in s for s in c[:c.index(take(c,'drops from the ceiling'))])
 assert seen(natural+'-first')[:4]==((21,1),1,1,False)
 for model,cell in [('open',(21,1)),('gap',(20,1)),('sealed',(21,0))]:
  w=prefix+'-'+model
  print(model,seen('old-'+model+'-first'),seen(w+'-first'))
  assert seen('old-'+model+'-first')==((21,3) if model=='sealed' else cell,1,1,False,'16/42')
  if model=='sealed':
   assert seen(w+'-first')==(cell,0,0,True,'27/42')
   assert not any('glowmaw' in x or 'something' in x for x in fight(w))
  else:
   assert seen(w+'-first')==(cell,1,1,False,'16/42')
   assert fight(w)==fight('old-'+model)
 if not recheck:return
 for w in [natural,prefix+'-gap',prefix+'-open',prefix+'-sealed']:
  f=r/('re-'+w)/'compared.json'
  a,b,c=json.loads(f.read_text())
  assert a==b
  assert a['turn']==9590
  reply=game('re-'+w,'reply')
  last=reply.split('log: Game saved.')[-1]
  assert 'drops from the ceiling' not in last
  if 'hp=0 ' in reply.splitlines()[1]:
   assert 'You are killed by glowmaw!' in reply and 'You are dead.' in reply
   assert c==b, 'Death should leave the earlier save alone'
   print('Reload',w,a['hp'],'defeated on the next turn, earlier save intact')
   continue
  assert c['turn']==9600,(w,c['turn'])
  assert a['dropped']==c['dropped'] and a['visible']==c['visible'] and a['light']==c['light']
  print('Reload',w,a['hp'],c['hp'],c['glow'],c['dropped'],c['light'])
if __name__=='__main__':verify(sys.argv[1],sys.argv[2],len(sys.argv)>3)
