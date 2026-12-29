from inventoryfuel import *
def different(w,src):
 start(w,src)
 try:
  ini=stock(src);pack(w)
  if len([s for s in inventory_rows(w) if 'salvaged timber' in s.lower()])==1:n.step(w,'tap G;wait 0.2')
  print('timber',[s for s in inventory_rows(w) if 'salvaged timber' in s.lower()],flush=True)
  select(w,'salvaged timber (x10)')
  print('choices',itemopts(w)[:5],flush=True)
  choose(w,'campfire east');capture(w,'second')
  n.step(w,'tap Enter;wait 0.25');watch(w);game(w);n.archive(w,w+'-spent')
  final=stock(w+'-spent');assert final[0]==ini[0]+10
  assert [s[2] for s in final[1] if s[0]=='2287']==[9]
  assert [s[2] for s in final[1] if s[0]=='2267']==[8]
  assert any(s[2]==(16,15) and s[3]==10 for s in final[1])
 finally:n.step(w,'quit')
 return_to(w+'-cont',w+'-spent','D')
if __name__=='__main__':different(sys.argv[1],'b-pair-second')
