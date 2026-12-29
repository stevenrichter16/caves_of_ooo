from browse import *
def details(a):
 f=a['field_ref'];e=a['entries'];actors={i:(k,bp,b) for k,(i,bp,b) in e.items()};target=actors.get('2707');timber=actors['15197']
 holder=lambda owner: e[f(owner,'InInventory')][0]
 return dict(tick=a['metadata']['Turn'],hp=a['metadata']['HPSummary'],meat=[holder(target[2]),f(target[2],'StackCount') or 1] if target else None,timber=[holder(timber[2]),f(timber[2],'StackCount') or 1],cell=a['cells'][a['pid']])
def select_stored(w,name):
 pack(w);select(w,name);n.cmd(r/'play.py','pick',w,'Expand contents');select(w,'dried meat')
def play(w,src,bag,receipt,cancel=False):
 start(w,src)
 try:
  before=details(read(r/src));select_stored(w,bag);rows=n.snap(w,'stored-food');print(rows[-12:],flush=True)
  if cancel:
   n.step(w,'tap Escape;wait 0.18');game(w);a=details(snap_save(w,w+'-after-cancel'));assert a==before
   select_stored(w,bag);rows=n.snap(w,'stored-food-reopened')
  capture(w,'eat-from-container')
  assert any('eat one' in x.lower() for x in rows[-12:]),rows[-12:]
  n.step(w,'tap Enter;wait 0.28');game(w)
  result=details(snap_save(w,receipt));print(before,result,flush=True);assert result['tick']==before['tick']+10 and result['meat']==[before['meat'][0],1] and result['timber']==before['timber']
  capture(w,'after-eating')
 finally:n.step(w,'quit')
 start(w+'-reload',receipt)
 try:assert details(snap_save(w+'-reload',receipt+'-continued'))==result
 finally:n.step(w+'-reload','quit')
if __name__=='__main__':
 if sys.argv[1]=='chest':play('eat-in-chest','../ItemFirstStow20261214/peat-chest-continued','wooden chest','chest-fed',True)
 else:play('eat-in-campbox','../ItemFirstStow20261214/peat-box-continued','camp box','campbox-fed')
