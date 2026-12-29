from proofs import *
def play(w,kind,arrange):
 origin='earned-save' if kind=='charge' else 'study-'+kind+'-save'
 with session(w,origin) as j:
  def read(tag,keys,snap=False):
   z=act(j,keys+';wait .23;charge',tag,snap)
   print(tag,mode(z),place(z),[l for l in z.splitlines() if l.startswith('subject ')],flush=True)
   return z
  before=read('before','watch;wait .1')
  item='original' if kind=='back' else 'Cudgel'
  digit=3 if kind=='charge' else 4
  aim=read('aim',f'stage-charge {item} {arrange};wait .3;tap Digit{digit};wait .4')
  result=read('result',('tap Numpad8;' if mode(aim)=='AwaitingDirection' else '')+'wait 1.15',True)
  print(brief(result)[-16:],flush=True)
  assert mode(result)=='Normal'
  log=act(w,'tap F2;wait .32','history')
  assert mode(log)=='LogHistoryOpen'
  capture(w,'report')
  act(w,'tap Escape;wait .25','return')
  n.archive(j,j+'-save')
for spec in sys.argv[1:]:play(*spec.split(':'))
