from proofs import *
def post(w,src,ticks,kind):
 with session(w,src) as j:
  a=phys(j,'before')
  opts=context(j)
  assert result(j).startswith(str(ticks)+' ')
  if kind=='time':
   assert any('1 turn left' in x and 'char' in x for x in opts),opts
   assert 'target=37,8/12/burn=1.15/1/' in result(j)
   b=phys(j,'after','tap Escape;wait .28;tap Period;wait .5',True)
   damage=int(re.findall(r'Kesset Lowbank, scribe takes (\d+) fire damage',b)[-1])
   assert 1<=damage<=4 and 'target=37,8/'+str(12-damage)+'/burn=//' in result(j)
   assert 'charred' in b and 'pools=37=' not in result(j)
   n.archive(j,j+'-save')
  elif kind=='cancel':
   assert any('2 turns left' in x and 'char' in x for x in opts)
   pick=proceed(j,opts,'put out fire >>')
   assert sum(l=='1 water · wet' for l in pick)==2
   assert not any('…' in x for x in pick)
   n.step(w,'tap Down;wait .35')
   bag.capture(j,'water-highlight')
   info=rows(j,'water-info')
   assert any('electric' in x for x in info)
   b=phys(j,'after','pad South;wait .45',True)
   assert 'target=37,8/13/burn=//wet=0.99' in result(j) and 'water2' in result(j) and 'skin=2' in result(j) and 'clay=True' in result(j)
   n.archive(j,j+'-save')
if __name__=='__main__':
 post('ember-end','wait-save',2270,'time')
 post('decision','stay-save',2260,'cancel')
 reloaded('decision','-again')
 reloaded('ember-end','-again')
