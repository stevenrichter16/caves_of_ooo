from quarter import *
src='../../checkpoints/FrostSpringTrap20261127/ArmedWater'
def report(w,base,steps,save=True):
 with session(w,base) as j:
  a=state(j);(r/w/'initial.txt').write_text(a)
  print(w,place(a),[l[:177] for l in a.splitlines() if l.startswith(('actor:','UI HotbarLedger'))][:5],flush=True)
  for tag,keys in steps:
   z=act(w,keys+';wait .73',tag,True)
   print(brief(z)[-9:],[l[:97] for l in z.splitlines() if l.startswith(('actor:','effects='))][:5],flush=True)
  if save and mode(z)=='Normal' and 'hp=0 ' not in z:n.archive(w,w+'-save')
if __name__=='__main__':
 report('original-step',src,[('step','tap Numpad6')])
 report('original-around',src,[('aside','tap Numpad2')])
