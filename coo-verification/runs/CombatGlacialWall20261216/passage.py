from replay import *
def shot(w,tag,k,pic=True):
 n.step(w,k+';wait .4'+(';scene '+tag+';wait .21' if pic else ''))
 s=state(w);(r/w/(tag+'.txt')).write_text(s)
 print(tag,s.splitlines()[0][:101],s.splitlines()[1][:66],[x[:80] for x in s.splitlines() if x.startswith(('actor: Kesset Lowbank','actor: sari-snake','actor: marlback scrabbler'))][:4],[x[:110] for x in s.splitlines() if x.startswith('log:')][-2:],flush=True)
 return s
def ask(w,name,key):
 s=shot(w,name,'tap C;wait .18;tap '+key+';wait .28',False)
 capture(w,name);a=(r/w/(name+'.labels.txt')).read_text().splitlines()
 print(a[:19],flush=True);return a
def go(w,source,dir):
 start(w,'../CombatOrders20261216/'+source+'-save')
 try:
  shot(w,'before','wait .22')
  a=ask(w,'menu',dir)
  if not any('step aside' in t for t in a):return
  letter=n.key(a,'step aside')
  z=shot(w,'after','tap '+letter+';wait .45')
  if not z.startswith('input=Normal'):return
  n.archive(w,w+'-after')
  z=shot(w,'walk','tap '+dir+';wait .42')
 finally:n.step(w,'quit')
if __name__=='__main__':go(*sys.argv[1:])
