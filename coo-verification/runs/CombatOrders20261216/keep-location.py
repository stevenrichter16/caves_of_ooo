from paired import *
def stats(w):
 s=check(w)
 a=read(r/w)
 s['contact']=sorted((i,bp,a['cells'][n],sorted(sub for sub in ('ElectrifiedEffect','StunnedEffect','ConfusedEffect','BleedingEffect','WetEffect') if sub.encode() in b))for n,(i,bp,b) in a['entries'].items() if n in a['cells'] and bp in ('HelmwoodFrog','MarlbackScrabbler','Reedfrog'))
 return s
def verify(k):
 w='final-'+k
 s=(r/w/'result.txt').read_text()
 old=(r/('old-'+k)/'result.txt').read_text()
 start=(r/w/'before.txt').read_text()
 assert (r/w/'roll.txt').read_text()==(r/('old-'+k)/'roll.txt').read_text()
 def ours(z):
  return [l for l in brief(z) if l.startswith('You [')][-1]
 mine=ours(s)
 expected=ours(old).replace('in the handwear','on the hands').replace('in the fore-right feet','on the fore-right foot')
 print('compared',k,mine,flush=True);assert mine==expected,(mine,expected)
 assert mode(s)=='Normal' and ('tick=24417' if k=='feet' else 'tick=507') in s
 victim='helmwood frog' if k=='feet' else 'marlback scrabbler'
 def person(t):return next(x for x in t.splitlines() if x.startswith('actor: '+victim+' at '+ ('67,15' if k=='feet' else '63,16')))
 assert person(s)==person(old)
 with session(w+'-again',w+'-save') as j:
  c=state(j);(r/j/'continued.txt').write_text(c)
  assert snapshots(s)==snapshots(c),(snapshots(s)[:2],snapshots(c)[:2])
  print('continued',k,place(c),person(c),flush=True)
  if k=='feet':
   assert any('helmwood frog' in line and 'ElectrifiedEffect' in line and 'StunnedEffect' in line for line in c.splitlines())
   capture_scene(j,'retained')
  n.archive(j,w+'-resaved')
 a=stats(w+'-save');b=stats(w+'-resaved');assert a==b,(a,b)
 (r/(w+'-verified.json')).write_text(json.dumps(a,indent=2)+'\n')
if __name__=='__main__':
 keys=sys.argv[1:]
 for k in keys:verify(k)
