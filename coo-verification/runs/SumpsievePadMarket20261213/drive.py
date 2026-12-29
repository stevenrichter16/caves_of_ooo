from pathlib import Path
import subprocess,sys,re
r=Path(__file__).resolve().parent
def cmd(*v):return subprocess.check_output([sys.executable,*map(str,v)],text=True)
def step(who,keys):return cmd(r/'play.py','keys',who,keys)
def snap(who,id):step(who,'labels '+id);return (r/who/(id+'.labels.txt')).read_text().splitlines()
def key(row,want):
 for i,l in enumerate(row):
  if want.lower() in l.lower() and i and re.fullmatch('[a-z]',row[i-1]):return row[i-1].upper()
 raise RuntimeError((want,row))
def archive(who,name):
 step(who,'tap F5;wait 0.4')
 cmd(r/'play.py','archive',name)
def walk(who,src,x,y,name):
 moves=cmd(r/'walk.py',r/src,str(x),str(y)).strip()
 if moves: step(who,moves)
 archive(who,name)
 raw=(r/who/'state.txt').read_text();assert f'at={x},{y} ' in raw,raw[:180]
def chat(who,d,id):
 step(who,'tap C;tap '+d+';wait 0.3')
 items=snap(who,id+'-contact')
 step(who,'tap '+key(items,'chat')+';wait 1.6')
 return dialog(who,id)
def dialog(who,id):
 rows=snap(who,id)
 if any('Finish text' in l for l in rows):
  step(who,'tap Enter;wait 0.35');rows=snap(who,id+'-read')
 return rows
def choose(who,rows,term,nextid):
 step(who,'tap '+key(rows,term)+';wait 0.4')
 return dialog(who,nextid)
