from proofs import *
def show(j,name,s):
 line=result(j)
 print('RESULT',j,name,line,flush=True)
 (r/j/(name+'.fire')).write_text(line+'\n')
 print([l for l in brief(s) if any(t in l for t in ['fire damage','burning','steam','drench','water','flame','sizzle'])][-5:],flush=True)
 return line
def kept(j,name):
 n.archive(j,j+'-save')
 (r/j/'saved.fire').write_text(result(j)+'\n')
 (r/j/'saved.txt').write_text((r/j/(name+'.txt')).read_text())
def trial(w,kind):
 with session(w,'learn-save') as j:
  how={'wade':'self pool','wait':'self pool','paid':'self pool','strong':'self pool strong','ally':'soaked','fierce':'soaked strong'}[kind]
  initial=setup(j,how)
  show(j,'initial',initial)
  if kind=='paid':
   from direct import packrow;packrow(j)
   print('choices',bag.itemopts(j),flush=True);bag.choose(j,'drench yourself')
   keys='tap Enter;wait .44'
  else:keys='tap Numpad6' if kind in ('wade','strong') else 'tap Period'
  after=phys(j,'after',keys,True);show(j,'after',after)
  if mode(after)!='Normal':print(rows(j,'decide')[:22],flush=True);bag.game(j)
  if kind in ('ally','fierce'):
   menu=context(j)
   print('rescue rows',[l for l in menu if 'put out fire' in l],flush=True)
   bag.game(j)
  kept(j,'after')
  if kind not in ('ally','fierce'):
   later=phys(j,'later','tap Period',True);show(j,'later',later)
def restore(j,src):
 with session(j,src) as w:
  a=phys(w,'returning','wait .14',True);show(w,'returning',a)
  if not src.startswith('../'):
   before=src[:-5];assert frame(a)==frame((r/before/'saved.txt').read_text())
   assert result(j)==(r/before/'saved.fire').read_text().strip()
   n.archive(j,j+'-resaved');assert compare(src)==compare(j+'-resaved')
   (r/j/'match.txt').write_text('Matched tick, HP, actors, position, fire and wetness, heat, coating, steam, char, camp bed, stock, carried and equipped items.\n')
  b=phys(j,'next','tap Period',True);show(j,'next',b)
  if src.startswith('../'):kept(j,'next')
if __name__=='__main__':
 for a in sys.argv[1:]:
  if ':' in a:restore(*a.split(':'))
  else:trial(a,a.split('-')[-1])
