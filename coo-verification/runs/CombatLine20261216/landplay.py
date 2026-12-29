from ground import *
def info(s):return sorted(l for l in s.splitlines() if l.startswith(('patch ','subject ','effects=')))
def essentials(s):return (place(s),packline(s),info(s),sorted(l for l in s.splitlines() if l.startswith('actor: sari-')))
def saved(sub):
 a=read(r/sub);p=a['pid'];f=a['field_ref']
 return sorted((i,bp,f(b,'Volume'),a['cells'].get(k),b'FrozenEffect' in b) for k,(i,bp,b) in a['entries'].items() if (k in a['cells'] and bp in ('SpringTrapLaid','PouredLiquidPool','SariSnake','Player')) or (f(b,'InInventory')==p and bp=='LiquidFlask'))
def trail(prefix,key):
 w=prefix+key
 controlled=key in ('pull','cancel','blocked','pad')
 with session(w,src) as j:
  a=state(w);(r/w/'initial.txt').write_text(a)
  print(w,'initial',place(a),info(a),flush=True)
  assert 'patch frame=19788 ice=False' in a and 'tick=3820' in a
  if controlled:
   a=act(w,'prepare-pull;wait .34','setup')
   assert 'Ready | Undertow' in a and 's1 at=42,12' in a
  if key=='cancel' or key=='pull':
   q=act(w,'tap Digit3;wait .28;tap Escape','declined')
   assert essentials(q)==essentials(a) and 'Ready | Undertow' in q and mode(q)=='Normal'
   if key=='cancel':return
  cmd=dict(step='tap Numpad6',around='tap Numpad2',south='padstep 0 -1',blocked='tap Digit3;wait .28;tap Numpad8',pull='tap Digit3;wait .26;tap Numpad6',pad='tap Digit3;wait .21;paddirected 1 0 South south-aim')[key]
  z=act(w,cmd+';wait 1.1','outcome',True)
  print('result',place(z),info(z),brief(z)[-11:],flush=True)
  if mode(z)!='Normal':return
  n.archive(w,w+'-save')
  lines=brief(z)
  assert sum('trap springs' in l for l in lines)==1
  assert 'patch frame=spent ice=True' in z
  fired=next(i for i,l in enumerate(lines) if 'trap springs' in l)
  assert 'frost lichen' in lines[fired] and fired<next(i for i,l in enumerate(lines) if 'frozen!' in l)
  if key in ('around','south'): assert 'sari-snake (northeast)' in lines[fired]
  if key in ('pull','pad','blocked'):
   assert 'sari-snake (east)' in lines[fired] and 'CD24' in z
   assert ('hauls 0 of 1' if key=='blocked' else 'hauls 1 of 1') in z
  if key=='step':assert 'under you' in lines[fired]
 if key in ('pad','south'):return
 with session(w+'-again',w+'-save') as j:
  b=state(j);(r/j/'continued.txt').write_text(b)
  print('continued',w,place(b),info(b),flush=True)
  assert essentials(b)==essentials(z),(essentials(b),essentials(z))
  if controlled:assert 'CD24' in b
  n.archive(j,w+'-resaved')
  if key in ('pull','around'):
   for idx in range(2):
    c=act(j,'tap Period;wait .78','follow'+str(idx),idx==1)
    print('follow',idx,place(c),info(c),brief(c)[-4:],flush=True)
    if mode(c)!='Normal' or 'hp=0 ' in c:break
    assert 'patch frame=spent' in c and sum('trap springs' in l for l in brief(c))<=1
 if not saved(w+'-save')==saved(w+'-resaved'):raise AssertionError('Changed custody')
 print(w,'saved',saved(w+'-save'),flush=True)
if __name__=='__main__':
 args=sys.argv[1:]
 for key in args[1:]:trail(args[0],key)
