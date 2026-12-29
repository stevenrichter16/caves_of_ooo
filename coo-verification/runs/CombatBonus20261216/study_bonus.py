from proofs import *
def buy(w,label,discipline,offset):
 with session(w,'earned-save') as j:
  act(j,f'watch;charge;tap X;wait .22;rep {discipline} E;wait .22;rep {offset} Down;wait .33','to')
  capture(j,'pick')
  print(w,[i for i in (r/j/'pick.labels.txt').read_text().splitlines() if i.startswith('>')],flush=True)
  assert '> '+label in (r/j/'pick.labels.txt').read_text()
  act(j,'tap Enter;wait .2;tap Right;tap Enter;wait .35','learn')
  capture(j,'learned')
  a=act(j,'tap Escape;wait .29;charge','earned')
  print(mode(a),brief(a)[-1],flush=True)
  assert mode(a)=='Normal' and 'Learned '+label in a
  n.archive(j,w+'-save')
for k in sys.argv[1:]:
 label,disc,o={'pound':('Ground Pound',5,9),'slam':('Slam',5,7),'back':('Backstab',12,9)}[k]
 buy('study-'+k,label,disc,o)
