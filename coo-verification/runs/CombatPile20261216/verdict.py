from pathlib import Path
import json,sys
r=Path(__file__).parent
def txt(w,n):return (r/(sys.argv[1]+'-'+w)/(n+'.txt')).read_text()
def log(s):return [row[5:] for row in s.splitlines() if row.startswith('log: ')]
def facts(s):return [row for row in s.splitlines() if row.startswith(('zone=','effects=','blocked=','visible-frog '))]
def outcomes(what,label):
 s=txt(what,label)
 return dict(state=facts(s),notices=[q for q in log(s) if any(v in q for v in ['sleep','wake','acid damage','jolted','HP remaining','fails to penetrate','stunned','static'])])
a={}
for b in ['cloud','once','acid','wait','frog']:
 c=txt(b,'first');held=txt(b+'-cont','held')
 assert facts(c)==facts(held)
 a[b]=[outcomes(b,'start'),outcomes(b,'first'),outcomes(b+'-cont','held')]
 if b!='frog':
  for i in range(4):
   try:a[b].append(outcomes(b+'-cont','next'+str(i)))
   except FileNotFoundError:break
 if b in ['once','acid']:
  last=outcomes(b+'-awake','held');assert last['state']==a[b][-1]['state'];a[b].append(last)
r.joinpath(sys.argv[1]+'-report.json').write_text(json.dumps(a,indent=1)+'\n')
for branch,x in a.items():
 print(branch)
 for y in x:print(' '.join(y['state']).split('tick=')[1],y['notices'][-2:])
