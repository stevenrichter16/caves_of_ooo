from ice import *
def compare_turn(j,orig,tag,cmd):
 read(j,tag,cmd,False)
 values=[(r/k/(tag+'.ice')).read_text().strip().split(' | ') for k in (j,orig)]
 assert values[0][0]==values[1][0],values
 print('Scribe on replay vs original',*(x[1].split(' visible')[0] for x in values),flush=True)
for k in sys.argv[1:]:
 orig='move-stick' if k=='stick' else 'live-rest' if k=='rest' else 'turn-double'
 src=orig+'-save'
 with session('confirm-'+k,src) as j:
  a=read(j,'loaded','wait .22')
  assert frame(a)==frame((r/orig/'saved.txt').read_text())
  assert (r/j/'loaded.ice').read_text()==(r/orig/'saved.ice').read_text()
  for tag in (['next','third','fourth'] if k=='double' else ['next','third']):
   compare_turn(j,orig,tag,'padstep 1 0' if k=='stick' else 'tap Numpad6')
  (r/j/'verified').write_text('All following player actions matched, including time, condition, HP and movement. The bystander was free to wander.\n')
