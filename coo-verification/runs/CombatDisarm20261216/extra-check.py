from pathlib import Path
r=Path(__file__).resolve().parent
def logs(w,t):
 return [l[5:] for l in (r/w/(t+'.txt')).read_text().splitlines() if l.startswith('log: ')]
def line(w,t):return (r/w/(t+'.order')).read_text().strip()
debit='You take 1 damage from the bog mire coating.'
for i in range(4):
 k='after'+str(i)
 assert '40 coat=bog-mire/' in line('resist',k) and 'acid=100' in line('resist',k)
 assert debit not in logs('resist',k)
 assert logs('heal',k).count('You recover 1 HP from convalessence.')==1
 assert '40 coat=' in line('heal',k) and '39 coat=' in line('injury',k)
 assert logs('wash',k).count(debit)==min(i+1,2)
assert '3080 player=15,12/38 coat=water/3/' in line('wash','after2')
assert '3090 player=15,12/38 coat=//' in line('wash','after3')
assert '3080 player=16,12/37 coat=bog-mire/16/' in line('loaded-mire','continued')
for tag,hp,amount,n in [('dry0',36,9,4),('dry1',35,2,5),('dry2',35,0,5),('clean',35,0,5)]:
 coat='bog-mire/'+str(amount)+'/' if amount else '//'
 assert 'player=16,12/'+str(hp)+' coat='+coat in line('loaded-mire',tag)
 assert logs('loaded-mire',tag).count(debit)==n
assert logs('loaded-mire','clean').count('You are no longer coated in bog mire.')==1
print('Confirmed recovery, resistance, water substitution and expiration')
