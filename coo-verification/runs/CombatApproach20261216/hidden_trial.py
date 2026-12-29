from proofs import *
def run(w,variant):
 with session(w,'north-save') as j:
  original=act(j,'watch;charge;wait .12','before')
  aim=act(j,'stage-charge Cudgel paired '+variant+';wait .37;charge;tap Digit3;wait .28','aim',True)
  assert mode(aim)=='AwaitingDirection'
  result=act(j,'tap Numpad4;wait 1;charge','result',True)
  report=act(j,'tap F2;wait .34','history')
  if mode(report)=='LogHistoryOpen':
   capture(j,'report');act(j,'tap Escape;wait .22','returned')
  print(w,mode(result),place(result),brief(result)[-8:],flush=True)
  print([l for l in result.splitlines() if l.startswith('subject ')],flush=True)
  print((r/w/'charge.txt').read_text().splitlines()[-1][:108],flush=True)
  if mode(result)=='Normal':n.archive(j,j+'-save')
for tag in sys.argv[1:]:run(tag,tag.split('-')[-1])
